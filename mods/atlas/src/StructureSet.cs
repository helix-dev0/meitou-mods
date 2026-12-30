using System.Numerics;
using Meitou.Content;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Ogre;
using Meitou.Data.World;

namespace Atlas;

/// <summary>How a structure is drawn.</summary>
public enum StructureKind : byte { Field, Ruin, Building, Wall }

/// <summary>
/// One structure seen from above: its outlines in world X/Z and where it stands. <see cref="Middle"/> is what the fog of war
/// asks about.
/// </summary>
public sealed class Structure
{
    public required string Key;
    public required string Name;
    public required StructureKind Kind;
    public required Vector2 Position;

    /// <summary>Closed loops in world (X, Z); outer loops turn one way and holes the other (nonzero fill).</summary>
    public required Vector2[][] Rings;

    public required Vector2 Min, Max;

    /// <summary>The middle of the box round it.</summary>
    public Vector2 Middle => (Min + Max) / 2;

    /// <summary>The longer side of the box round it, in world units: what decides whether it can be read at a zoom.</summary>
    public float Size => MathF.Max(Max.X - Min.X, Max.Y - Min.Y);
}

/// <summary>What a pass over the world found, and why placements were left out.</summary>
public sealed class StructureCounts
{
    public int Placements, Buildings, Walls, Ruins, Fields, Features;
    public int NoRecord, Items, NoParts, NoShape, Small, Natural;
    public int Total => Buildings + Walls + Ruins + Fields;

    public override string ToString() =>
        $"{Total} structures ({Buildings} buildings, {Walls} wall pieces, {Ruins} ruins and wrecks, {Fields} farms; {Features} of them map features) "
        + $"of {Placements} placements; left out: {NoParts} without a mesh part (ore nodes and the like), {Small} too small, {Natural} natural or "
        + $"hidden map features, {Items} loose items, {NoRecord} without a record, {NoShape} with no readable mesh";
}

/// <summary>
/// The structures of the world as the 3D world has them (the level files' buildings after the factions' swaps and ruins, what the running game has
/// changed, and the man-made map features), each with its outline seen from above, traced from the meshes it is drawn with. No engine types: the
/// caller hands in the placements. One thread at a time.
/// </summary>
public sealed class StructureBuilder(GameInstall install, GameDatabase db, WorldLevelData levels)
{
    /// <summary>Horizontal size (world units) under which a thing is never drawn (2 screen pixels at the closest zoom), and the same for furniture.</summary>
    const float LeastSize = 30, LeastFurniture = 60;

    /// <summary>How far under the ground at its middle a part of a building, or of a map feature, is still drawn.</summary>
    const float Sunk = 40, FeatureSunk = 5;

    /// <summary>A rotation whose up axis leans more than 6 degrees is projected as it stands, not as a plan turned about the vertical.</summary>
    const float Upright = .9945f;

    readonly Lazy<AssetLocator> _assets = new(() => new AssetLocator(install));
    readonly Dictionary<string, Vector2[][]?> _outlines = new(StringComparer.Ordinal);
    /// <summary>The lowest point of each set of parts and pose traced, relative to where it stands.</summary>
    readonly Dictionary<string, float> _lowest = new(StringComparer.Ordinal);
    readonly Dictionary<string, Vector3[]> _meshes = new(StringComparer.Ordinal);
    readonly Dictionary<BuildingPlacement, Structure?> _built = new();
    readonly Dictionary<BuildingPlacement, Why> _left = new();
    List<Structure>? _features;
    int _featuresDrawn, _featuresNatural, _featuresSmall, _featuresNoShape;

    enum Why : byte { None, NoRecord, Item, NoParts, NoShape, Small }

    public int Outlines => _outlines.Count;

    /// <summary>Time spent reading meshes and tracing outlines, and the records left out for want of a readable shape (for the report).</summary>
    public long ReadTicks, TraceTicks;
    public readonly Dictionary<string, int> Unshaped = new(StringComparer.Ordinal);

    /// <summary>All structures of <paramref name="placements"/>, then the map features. Placements seen before (the same object) cost a lookup.</summary>
    public List<Structure> Build(IEnumerable<BuildingPlacement> placements, IEnumerable<(string Key, MapFeature Feature)> features, StructureCounts counts)
    {
        using var ground = TerrainHeightmap.Open(install);
        var result = new List<Structure>(12000);
        foreach (var b in placements)
        {
            if (b.Position == Vector3.Zero) continue;

            counts.Placements++;
            if (!_built.TryGetValue(b, out var made))
            {
                _built[b] = made = Make(b, ground, out var why);
                if (why != Why.None) _left[b] = why;
            }

            if (made is null)
            {
                switch (_left.GetValueOrDefault(b))
                {
                    case Why.NoRecord: counts.NoRecord++; break;
                    case Why.Item: counts.Items++; break;
                    case Why.NoParts: counts.NoParts++; break;
                    case Why.Small: counts.Small++; break;
                    default: counts.NoShape++; break;
                }

                continue;
            }

            result.Add(made);
            Count(counts, made.Kind);
        }

        _features ??= MakeFeatures(features, ground);
        counts.Placements += _featuresDrawn + _featuresNatural + _featuresSmall + _featuresNoShape;
        counts.Features = _featuresDrawn;
        counts.Natural += _featuresNatural;
        counts.Small += _featuresSmall;
        counts.NoShape += _featuresNoShape;
        foreach (var f in _features)
        {
            result.Add(f);
            Count(counts, f.Kind);
        }

        // The meshes were only needed for the tracing.
        _meshes.Clear();
        return result;
    }

    static void Count(StructureCounts counts, StructureKind kind)
    {
        if (kind == StructureKind.Wall) counts.Walls++;
        else if (kind == StructureKind.Ruin) counts.Ruins++;
        else if (kind == StructureKind.Field) counts.Fields++;
        else counts.Buildings++;
    }

    Structure? Make(BuildingPlacement b, TerrainHeightmap ground, out Why why)
    {
        why = Why.None;
        if (db.Find(b.BuildingId) is not { } record)
        {
            why = Why.NoRecord;
            return null;
        }

        if (record.Type != FcsRecordType.Building)
        {
            why = Why.Item;
            return null;
        }

        // As WorldObjects.LayPlacement: the state says whether it stands, and the position seeds the choice among part variants.
        var state = b.StateIn(levels);
        bool destroyed = b.DestroyedOverride ?? state?.GetBool("destroyed") ?? false;
        var parts = WorldObjectLayout.Building(db, record, b.InstanceId, b.Position, Quaternion.Identity, new BuildingState(destroyed) { Identity = b.Key });
        parts.RemoveAll(p => p.RenderHidden);
        if (parts.Count == 0)
        {
            why = Why.NoParts;
            return null;
        }

        var q = b.Rotation.LengthSquared() < 1e-12f ? Quaternion.Identity : Quaternion.Normalize(b.Rotation);
        bool upright = Vector3.Transform(Vector3.UnitY, q).Y > Upright;
        // What is under the ground does not show from above (the foot of a fallen dome): the ground at its middle, less a margin for slopes.
        float floor = (b.WorldY is { } y ? ground.HeightAt(b.Position.X, b.Position.Z) - y : -b.Position.Y) - Sunk;
        var rings = Outline(parts, b.Position, upright ? Quaternion.Identity : q, floor);
        if (rings is not { Length: > 0 })
        {
            // Null: no mesh could be read. Empty: too little to outline (a post).
            if (rings is null) Unshaped[record.Name] = Unshaped.GetValueOrDefault(record.Name) + 1;
            why = rings is null ? Why.NoShape : Why.Small;
            return null;
        }

        var kind = destroyed ? StructureKind.Ruin : KindOf(record);
        var made = Placed(b.Key, record.Name, kind, new Vector2(b.Position.X, b.Position.Z), rings, upright ? q : Quaternion.Identity);
        bool furniture = record.GetBool("is interior furniture") || record.GetBool("is exterior furniture");
        if (made.Size < (furniture && kind != StructureKind.Field ? LeastFurniture : LeastSize))
        {
            why = Why.Small;
            return null;
        }

        return made;
    }

    static StructureKind KindOf(GameRecord record)
    {
        if (record.GetReferences("farm data").Count > 0) return StructureKind.Field;
        bool wall = record.GetBool("is gateway") || (record.GetBool("links together") && !record.GetBool("is feature"))
            || record.Name.StartsWith("Defensive Wall", StringComparison.Ordinal);
        return wall ? StructureKind.Wall : StructureKind.Building;
    }

    /// <summary>
    /// The man-made map features (wrecks, ruined walls, bridges, towers): those whose mesh is among the game's <c>Buildings</c> or <c>Things</c>
    /// assets. Rocks and cliffs are elsewhere; bones, plants and hanging growth under <c>Things</c> are left out by name, as are the hidden markers.
    /// </summary>
    static bool ManMade(GameRecord record)
    {
        if (record.GetBool("hidden")) return false;
        string mesh = record.GetPath("mesh").Replace('\\', '/');
        if (!mesh.Contains("/Assets/Things/", StringComparison.OrdinalIgnoreCase)
            && !mesh.Contains("/Assets/Buildings/", StringComparison.OrdinalIgnoreCase)) return false;

        foreach (var natural in (ReadOnlySpan<string>)["Fossil", "Bones", "Ribs", "Stem", "Grunge", "Dangler", "Plant", "Placer", "Marker", "__"])
            if (record.Name.Contains(natural, StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    List<Structure> MakeFeatures(IEnumerable<(string Key, MapFeature Feature)> features, TerrainHeightmap ground)
    {
        var result = new List<Structure>();
        foreach (var (key, feature) in features)
        {
            if (db.Find(feature.StringId) is not { Type: FcsRecordType.MapFeatures } record || !ManMade(record))
            {
                _featuresNatural++;
                continue;
            }

            if (WorldObjectLayout.Feature(db, feature, key) is not { } mesh)
            {
                _featuresNoShape++;
                continue;
            }

            // Wrecks lie half buried.
            float floor = ground.HeightAt(feature.Position.X, feature.Position.Z) - feature.Position.Y - FeatureSunk;
            var rings = Outline([mesh], feature.Position, Quaternion.Identity, floor);
            if (rings is not { Length: > 0 })
            {
                if (rings is null) _featuresNoShape++;
                else _featuresSmall++;
                continue;
            }

            var made = Placed(key, record.Name, StructureKind.Ruin, new Vector2(feature.Position.X, feature.Position.Z), rings, Quaternion.Identity);
            if (made.Size < LeastSize)
            {
                _featuresSmall++;
                continue;
            }

            _featuresDrawn++;
            result.Add(made);
        }

        return result;
    }

    static Structure Placed(string key, string name, StructureKind kind, Vector2 position, Vector2[][] local, Quaternion yaw)
    {
        var rings = new Vector2[local.Length][];
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        for (int r = 0; r < local.Length; r++)
        {
            var ring = rings[r] = new Vector2[local[r].Length];
            for (int i = 0; i < ring.Length; i++)
            {
                var p = Vector3.Transform(new Vector3(local[r][i].X, 0, local[r][i].Y), yaw);
                ring[i] = position + new Vector2(p.X, p.Z);
                min = Vector2.Min(min, ring[i]);
                max = Vector2.Max(max, ring[i]);
            }
        }

        return new Structure { Key = key, Name = name, Kind = kind, Position = position, Rings = rings, Min = min, Max = max };
    }

    /// <summary>The outline, relative to <paramref name="origin"/>, of the parts' triangles after <paramref name="tilt"/>, seen from above;
    /// triangles wholly below <paramref name="floor"/> (relative height) are left out. Traced once per set of parts and pose.</summary>
    Vector2[][]? Outline(List<PlacedMesh> parts, Vector3 origin, Quaternion tilt, float floor)
    {
        var back = Matrix4x4.CreateTranslation(-origin);
        var turn = Matrix4x4.CreateFromQuaternion(tilt);
        var key = new System.Text.StringBuilder(256);
        var local = new (string Path, Matrix4x4 Pose)[parts.Count];
        for (int i = 0; i < parts.Count; i++)
        {
            var m = parts[i].Transform * back * turn;
            local[i] = (parts[i].MeshPath, m);
            key.Append(parts[i].MeshPath).Append(System.Globalization.CultureInfo.InvariantCulture,
                $"|{m.M11:0.00},{m.M13:0.00},{m.M21:0.00},{m.M23:0.00},{m.M31:0.00},{m.M33:0.00},{m.M41:0},{m.M43:0};");
        }

        // Parts that stay above the floor share one outline whatever the floor; a sunk set is traced for its own floor, to 20 units.
        string name = key.ToString();
        if (_lowest.TryGetValue(name, out float known) && known >= floor && _outlines.TryGetValue(name, out var whole)) return whole;

        floor = MathF.Round(floor / 20) * 20;
        string cut = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{name}^{floor:0}");
        if (_outlines.TryGetValue(cut, out var done)) return done;

        var corners = new List<Vector2>();
        bool read = false;
        float lowest = float.MaxValue;
        foreach (var (path, pose) in local)
        {
            var mesh = Corners(path);
            read |= mesh.Length > 0;
            for (int t = 0; t + 2 < mesh.Length; t += 3)
            {
                var a = Vector3.Transform(mesh[t], pose);
                var b = Vector3.Transform(mesh[t + 1], pose);
                var c = Vector3.Transform(mesh[t + 2], pose);
                lowest = MathF.Min(lowest, MathF.Min(a.Y, MathF.Min(b.Y, c.Y)));
                if (a.Y < floor && b.Y < floor && c.Y < floor) continue;

                corners.Add(new Vector2(a.X, a.Z));
                corners.Add(new Vector2(b.X, b.Z));
                corners.Add(new Vector2(c.X, c.Z));
            }
        }

        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        var traced = read ? Silhouette.Trace(corners) : null;
        TraceTicks += System.Diagnostics.Stopwatch.GetTimestamp() - start;
        _lowest[name] = lowest;
        return _outlines[lowest >= floor ? name : cut] = traced;
    }

    /// <summary>A mesh file's triangle corners, found as the renderer finds it (BuildingFootprints.MeshFile); none when it cannot be read.</summary>
    Vector3[] Corners(string meshPath)
    {
        if (_meshes.TryGetValue(meshPath, out var corners)) return corners;

        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        corners = [];
        var path = Meitou.Data.Physics.CollisionPaths.Resolve(install, meshPath) ?? _assets.Value.Find(Path.GetFileName(meshPath.Replace('\\', '/')));
        if (path is not null)
        {
            try
            {
                using var mesh = OgreMeshReader.ReadFile(path);
                corners = mesh.TriangleCorners();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or OgreFormatException)
            {
                corners = [];
            }
        }

        ReadTicks += System.Diagnostics.Stopwatch.GetTimestamp() - start;
        return _meshes[meshPath] = corners;
    }
}
