using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Data.World;
using Meitou.Game;
using Meitou.Game.Rendering.Gpu;
using Meitou.Game.Rendering.Objects;
using Meitou.Game.Rendering.Ui;
using Meitou.Game.Ui.Kit;
using Meitou.Modding;

namespace Atlas;

/// <summary>
/// The buildings, walls and ruins drawn over the map's picture and under the game's roads, markers and labels: a transparent layer of its own, in
/// tiles (<see cref="StructureTiles"/>) made on one background thread, which also gathers the structures from the running world
/// (<see cref="StructureBuilder"/>). A tile's texture is only as large as what is drawn on it, and an empty tile has none. It fades in as the map is zoomed in, and a change in
/// the world (a building put up, a town ruined) redraws the tiles it touches, the old ones staying until then. Render thread, except where noted.
/// </summary>
sealed class StructureLayer(ModContext context)
{
    const int Side = StructureTiles.Side, HalfSide = StructureTiles.HalfSide, TopBytes = Side * Side * 4, HalfBytes = HalfSide * HalfSide * 4;

    /// <summary>The map's width in screen pixels where the layer starts to show and where it is fully there: the plain game's closest zoom is
    /// about 7400 at 1440p.</summary>
    const float ShowFrom = 3000, FullAt = 5500;

    const int UploadsPerFrame = 8, LeastTiles = 48, MadeAhead = 2 * UploadsPerFrame;
    const float FadeSeconds = .2f, IdleSeconds = 20, RebakeSeconds = 2;

    sealed class Tile
    {
        public int Key, LastUsed;
        public GpuTexture? Texture;
        public SampledTexture Sampled;
        public Box Box;
        public long ReadyAt;
        public bool Stale;
    }

    /// <summary>The part of a tile with something drawn on it, in its pixels, in steps of 8 so that the half level lines up.</summary>
    readonly record struct Box(int X, int Y, int Width, int Height)
    {
        public int Bytes => Width * Height * 4;
    }

    /// <summary>What the worker hands back, in order: the areas a new gathering changed (null: everything), or a made tile (no buffers: nothing on
    /// it).</summary>
    readonly record struct Made(int Key, byte[]? Top, byte[]? Half, Box Box, List<(Vector2 Min, Vector2 Max)>? Changed,
        bool Gathered);

    // Render thread.
    readonly Dictionary<int, Tile> _tiles = [];
    readonly List<(int Key, float Order)> _plan = [];
    readonly List<int> _uploaded = [];
    static readonly Comparison<(int Key, float Order)> s_byOrder = (a, b) => a.Order.CompareTo(b.Order);
    IGpuContext? _gpu;
    GpuSampler _sampler;
    WorldObjects? _world;
    int _seenVersion, _frame, _capacity = LeastTiles, _used, _textured;
    long _textureBytes;
    bool _changed, _failed;
    long _lastDraw, _askedAt;
    byte[]? _fogSeen;

    // Shared with the worker, under _gate.
    readonly object _gate = new();
    readonly List<int> _wanted = [];
    readonly HashSet<int> _busy = [], _seen = [];
    readonly ConcurrentQueue<Made> _made = new();
    WorldObjects? _request;
    /// <summary>What is explored (<see cref="FogGrid"/>): only the structures there are drawn; null draws all. The worker has yet to take it up while
    /// <see cref="_fogMoved"/>.</summary>
    byte[]? _fog;
    bool _fogMoved;
    Thread? _worker;

    // Figures for "atlas stats", written by the worker.
    volatile string _report = "not gathered yet";
    volatile List<Structure> _list = [];
    long _makeTicks, _slowestMake, _drawTicks, _slowestDraw, _slowestWatch;
    int _makes, _draws, _empties;

    static int KeyOf(int level, int tx, int ty) => level << 28 | ty << 14 | tx;

    static int PerSide(int level) => (StructureTiles.Narrowest << level) / StructureTiles.Content;

    #region The world

    /// <summary>Once a frame: asks for the structures to be gathered when there is a new world, and again after it changed while the map is in
    /// use. <paramref name="fog"/>: the explored cells (never changed once handed over), or null to draw everything.</summary>
    public void Watch(GameHost host, bool enabled, byte[]? fog)
    {
        if (_failed || !enabled) return;

        if (!ReferenceEquals(fog, _fogSeen))
        {
            _fogSeen = fog;
            lock (_gate)
            {
                (_fog, _fogMoved) = (fog, true);
                Monitor.PulseAll(_gate);
            }
        }

        var objects = host.Scene.Objects;
        if (objects is null) return;

        long now = Stopwatch.GetTimestamp();
        if (!ReferenceEquals(objects, _world))
        {
            _world = objects;
            _seenVersion = objects.PlacementVersion;
            _changed = false;
            Drop();
            Ask(now);
        }
        else
        {
            if (objects.PlacementVersion != _seenVersion)
            {
                _seenVersion = objects.PlacementVersion;
                _changed = true;
            }

            if (_changed && now - _lastDraw < Stopwatch.Frequency / 2 && now - _askedAt > (long)(RebakeSeconds * Stopwatch.Frequency))
            {
                _changed = false;
                Ask(now);
            }
        }

        _slowestWatch = Math.Max(_slowestWatch, Stopwatch.GetTimestamp() - now);
    }

    void Ask(long now)
    {
        _askedAt = now;
        lock (_gate)
        {
            _request = _world;
            Monitor.PulseAll(_gate);
        }

        if (_worker is not null) return;

        _worker = new Thread(Work) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Atlas structures" };
        _worker.Start();
    }

    /// <summary>The placements as the 3D world lays them out (WorldObjects.BuildZone): each zone's level buildings with the running game's over
    /// them. Worker thread.</summary>
    static IEnumerable<BuildingPlacement> Placements(WorldObjects objects)
    {
        var zones = new HashSet<ZoneCoordinate>(objects._buildingsByZone.Keys);
        zones.UnionWith(objects._runtimeByZone.Keys);
        foreach (var zone in zones)
            foreach (var placement in BuildingPlacements.Overlay(objects.FixedIn(zone), objects.RuntimeIn(zone)))
                yield return placement;
    }

    void Work()
    {
        var tiles = new StructureTiles();
        StructureBuilder? builder = null;
        WorldObjects? world = null;
        var all = new List<Structure>();
        var drawn = new HashSet<Structure>();
        string gathered = "";
        var top = ArrayPool<byte>.Shared.Rent(TopBytes);
        var half = ArrayPool<byte>.Shared.Rent(HalfBytes);
        while (true)
        {
            WorldObjects? request;
            byte[]? fog;
            bool sort;
            int key = -1;
            lock (_gate)
            {
                while (true)
                {
                    request = _request;
                    _request = null;
                    fog = _fog;
                    sort = request is not null || _fogMoved && world is not null;
                    if (sort)
                    {
                        _fogMoved = false;
                        break;
                    }

                    // No further ahead of the uploads than they can use: the next frame wakes this again.
                    foreach (int wanted in _made.Count < MadeAhead ? _wanted : [])
                    {
                        if (_busy.Contains(wanted)) continue;

                        key = wanted;
                        break;
                    }

                    if (key >= 0) break;

                    Monitor.Wait(_gate, 500);
                }

                if (key >= 0) _busy.Add(key);
            }

            try
            {
                if (sort)
                {
                    bool fresh = false;
                    if (request is { } objects)
                    {
                        long start = Stopwatch.GetTimestamp();
                        fresh = !ReferenceEquals(objects, world);
                        if (fresh)
                        {
                            world = objects;
                            builder = new StructureBuilder(objects.Install, objects.Database, objects.Levels);
                            drawn = [];
                        }

                        var counts = new StructureCounts();
                        all = builder!.Build(Placements(objects), objects.Features.All().Select(f => ($"feature {f.Zone} {f.Feature.Position}", f.Feature)), counts);
                        gathered = $"{counts}; gathered in {Stopwatch.GetElapsedTime(start).TotalMilliseconds:0} ms, {builder.Outlines} outlines";
                        if (fresh) context.Log($"structures: {gathered}");
                    }

                    var list = fog is null ? all : all.Where(s => FogGrid.Has(fog, FogGrid.CellOf(s.Middle.X, s.Middle.Y))).ToList();
                    var now = new HashSet<Structure>(list);
                    var changed = fresh ? null : now.Except(drawn).Concat(drawn.Except(now)).Select(s => (s.Min, s.Max)).ToList();
                    drawn = now;
                    tiles.SetStructures(list);
                    _list = list;
                    _report = $"{(fog is null ? "no fog" : "fog")}, {list.Count} of {all.Count} shown; {gathered}" + (changed is null ? "" : $", {changed.Count} changed");
                    _made.Enqueue(new Made(0, null, null, default, changed is { Count: > 400 } ? null : changed, true));
                    continue;
                }

                long begin = Stopwatch.GetTimestamp();
                bool any = tiles.Make(key >> 28, key & 0x3FFF, key >> 14 & 0x3FFF, top, half);
                long took = Stopwatch.GetTimestamp() - begin;
                Interlocked.Add(ref _makeTicks, took);
                Interlocked.Increment(ref _makes);
                if (took > Interlocked.Read(ref _slowestMake)) Interlocked.Exchange(ref _slowestMake, took);
                if (!any || Drawn(top, half) is not { } box)
                {
                    _made.Enqueue(new Made(key, null, null, default, null, false));
                    continue;
                }

                var own = Cut(top, Side, box);
                var under = Cut(half, HalfSide, new Box(box.X / 2, box.Y / 2, box.Width / 2, box.Height / 2));
                _made.Enqueue(new Made(key, own, under, box, null, false));
            }
            catch (Exception e)
            {
                // The map stays without structures; the picture and the zoom go on.
                _failed = true;
                context.LogError($"no buildings on the map: {e.GetType().Name}: {e.Message}\n{e.StackTrace}");
                return;
            }
        }
    }

    /// <summary>The box round what either level of a tile shows, with a clear rim for the filtering; null when both are clear. Worker
    /// thread.</summary>
    static Box? Drawn(byte[] top, byte[] half)
    {
        int x0 = Side, y0 = Side, x1 = 0, y1 = 0;
        void Look(byte[] pixels, int side, int size)
        {
            for (int y = 0; y < side; y++)
            {
                for (int x = 0; x < side; x++)
                {
                    if (pixels[(y * side + x) * 4 + 3] == 0) continue;

                    (x0, y0) = (Math.Min(x0, x * size), Math.Min(y0, y * size));
                    (x1, y1) = (Math.Max(x1, (x + 1) * size), Math.Max(y1, (y + 1) * size));
                }
            }
        }

        Look(top, Side, 1);
        Look(half, HalfSide, 2);
        if (x1 <= x0) return null;

        (x0, y0) = (Math.Max(0, x0 - 4) & ~7, Math.Max(0, y0 - 4) & ~7);
        (x1, y1) = (Math.Min(Side, x1 + 4 + 7 & ~7), Math.Min(Side, y1 + 4 + 7 & ~7));
        return new Box(x0, y0, x1 - x0, y1 - y0);
    }

    /// <summary>A box of an RGBA square as its own tightly packed, pooled buffer. Worker thread.</summary>
    static byte[] Cut(byte[] pixels, int side, Box box)
    {
        var cut = ArrayPool<byte>.Shared.Rent(box.Bytes);
        for (int y = 0; y < box.Height; y++)
            pixels.AsSpan(((box.Y + y) * side + box.X) * 4, box.Width * 4).CopyTo(cut.AsSpan(y * box.Width * 4));
        return cut;
    }

    #endregion

    #region Drawing

    /// <summary>Draws the layer over the picture just drawn into <paramref name="image"/>, within <paramref name="view"/>.</summary>
    public void Draw(KitCanvas canvas, PlayerInterface player, UiRect image, UiRect view, in MapPicture.Heading heading)
    {
        if (_failed || _world is null || player.UiTextures is not { } textures || image.Width < 1) return;

        long now = Stopwatch.GetTimestamp();
        var gpu = textures._overlay.Gpu;
        if (!ReferenceEquals(gpu, _gpu))
        {
            _tiles.Clear();
            (_textured, _textureBytes) = (0, 0);
            _gpu = gpu;
            _sampler = gpu.Samplers.Get(SamplerDesc.Clamped(TextureMinFilter.LinearMipmapLinear, TextureMagFilter.Linear));
        }

        _lastDraw = now;
        _frame++;
        _used = 0;
        Upload(now);

        double size = image.Width, left = image.X, top = image.Y;
        int x0 = Math.Max((int)Math.Round(left), (int)Math.Floor(view.X)), y0 = Math.Max((int)Math.Round(top), (int)Math.Floor(view.Y));
        int x1 = Math.Min((int)Math.Round(left + size), (int)Math.Ceiling(view.X + view.Width));
        int y1 = Math.Min((int)Math.Round(top + size), (int)Math.Ceiling(view.Y + view.Height));
        _plan.Clear();
        float alpha = Smooth(((float)size - ShowFrom) / (FullAt - ShowFrom));
        if (x1 > x0 && y1 > y0 && alpha > 0)
        {
            int level = LevelFor(size);
            float detail = MathF.Log2((StructureTiles.Narrowest << level) / (float)size);
            DrawLevel(canvas.Renderer, level, left, top, size, x0, y0, x1, y1, alpha, now);
            if (level > 0 && detail > .5f) Want(level - 1, left, top, size, x0, y0, x1, y1, 0, 3);
            if (level < StructureTiles.Levels - 1 && detail < .15f) Want(level + 1, left, top, size, x0, y0, x1, y1, 0, 4);
            Want(level, left, top, size, x0, y0, x1, y1, 1, 2);
        }

        // Where a zoom in progress will end.
        if (heading.Moving && heading.Width > ShowFrom)
            Want(LevelFor(heading.Width), heading.X, heading.Y, heading.Width, view.X, view.Y, view.X + view.Width, view.Y + view.Height, 0, 1);

        Publish();
        Trim();
        long took = Stopwatch.GetTimestamp() - now;
        _slowestDraw = Math.Max(_slowestDraw, took);
        _drawTicks += took;
        _draws++;
    }

    static int LevelFor(double size) =>
        Math.Clamp((int)Math.Ceiling(Math.Log2(size / StructureTiles.Narrowest)), 0, StructureTiles.Levels - 1);

    static float Smooth(float t) => t >= 1 ? 1 : t <= 0 ? 0 : t * t * (3 - 2 * t);

    void DrawLevel(MeitouUiRenderer renderer, int level, double left, double top, double size, int x0, int y0, int x1, int y1, float alpha, long now)
    {
        int count = PerSide(level);
        double step = size / count;
        int tx0 = Math.Clamp((int)Math.Floor((x0 - left) / step), 0, count - 1), tx1 = Math.Clamp((int)Math.Ceiling((x1 - left) / step) - 1, 0, count - 1);
        int ty0 = Math.Clamp((int)Math.Floor((y0 - top) / step), 0, count - 1), ty1 = Math.Clamp((int)Math.Ceiling((y1 - top) / step) - 1, 0, count - 1);
        float cx = (float)(((x0 + x1) * .5 - left) / step), cy = (float)(((y0 + y1) * .5 - top) / step);
        for (int ty = ty0; ty <= ty1; ty++)
        {
            for (int tx = tx0; tx <= tx1; tx++)
            {
                // On whole pixels, neighbours sharing their edges: an overlap would darken the see-through ink twice.
                int rx0 = Math.Max((int)Math.Round(left + tx * step), x0), rx1 = Math.Min((int)Math.Round(left + (tx + 1) * step), x1);
                int ry0 = Math.Max((int)Math.Round(top + ty * step), y0), ry1 = Math.Min((int)Math.Round(top + (ty + 1) * step), y1);
                if (rx1 <= rx0 || ry1 <= ry0) continue;

                _tiles.TryGetValue(KeyOf(level, tx, ty), out var tile);
                float fade = tile is null ? 0 : Fade(tile, now);
                if (tile is null) _plan.Add((KeyOf(level, tx, ty), Order(0, tx, ty, cx, cy)));
                else if (tile.Stale) _plan.Add((tile.Key, Order(0, tx, ty, cx, cy)));

                if (fade < 1)
                {
                    float under = alpha * (1 - fade);
                    if (level > 0 && _tiles.TryGetValue(KeyOf(level - 1, tx >> 1, ty >> 1), out var parent))
                        DrawTile(renderer, parent, level - 1, tx >> 1, ty >> 1, left, top, size, rx0, ry0, rx1, ry1, under * Fade(parent, now));
                    else
                    {
                        for (int c = 0; c < 4 && level < StructureTiles.Levels - 1; c++)
                        {
                            int ctx = tx * 2 + (c & 1), cty = ty * 2 + (c >> 1);
                            if (!_tiles.TryGetValue(KeyOf(level + 1, ctx, cty), out var child)) continue;

                            double half = step / 2;
                            int qx0 = Math.Max((int)Math.Round(left + ctx * half), rx0), qx1 = Math.Min((int)Math.Round(left + (ctx + 1) * half), rx1);
                            int qy0 = Math.Max((int)Math.Round(top + cty * half), ry0), qy1 = Math.Min((int)Math.Round(top + (cty + 1) * half), ry1);
                            if (qx1 > qx0 && qy1 > qy0)
                                DrawTile(renderer, child, level + 1, ctx, cty, left, top, size, qx0, qy0, qx1, qy1, under * Fade(child, now));
                        }
                    }
                }

                if (tile is not null) DrawTile(renderer, tile, level, tx, ty, left, top, size, rx0, ry0, rx1, ry1, alpha * fade);
            }
        }
    }

    static float Fade(Tile tile, long now) => Smooth((now - tile.ReadyAt) / (FadeSeconds * Stopwatch.Frequency));

    void DrawTile(MeitouUiRenderer renderer, Tile tile, int level, int tx, int ty, double left, double top, double size, int x0, int y0, int x1,
        int y1, float alpha)
    {
        Touch(tile);
        if (alpha <= 0 || tile.Texture is null) return;

        double step = size / PerSide(level), ex = left + tx * step, ey = top + ty * step, k = StructureTiles.Content / step;
        const double gutter = StructureTiles.Gutter;
        var box = tile.Box;
        // Only as far as the drawn box reaches; its own rim is clear.
        x0 = Math.Max(x0, (int)Math.Floor(ex + (box.X - gutter) / k));
        y0 = Math.Max(y0, (int)Math.Floor(ey + (box.Y - gutter) / k));
        x1 = Math.Min(x1, (int)Math.Ceiling(ex + (box.X + box.Width - gutter) / k));
        y1 = Math.Min(y1, (int)Math.Ceiling(ey + (box.Y + box.Height - gutter) / k));
        if (x1 <= x0 || y1 <= y0) return;

        renderer.Texture(tile.Sampled, new UiRect(x0, y0, x1 - x0, y1 - y0),
            new Vector4((float)((gutter + (x0 - ex) * k - box.X) / box.Width), (float)((gutter + (y0 - ey) * k - box.Y) / box.Height),
                (float)((gutter + (x1 - ex) * k - box.X) / box.Width), (float)((gutter + (y1 - ey) * k - box.Y) / box.Height)),
            new Vector4(1, 1, 1, alpha));
    }

    void Touch(Tile tile)
    {
        if (tile.LastUsed == _frame) return;

        tile.LastUsed = _frame;
        if (tile.Texture is not null) _used++;
    }

    static float Order(int rank, int tx, int ty, float cx, float cy)
    {
        float dx = tx + .5f - cx, dy = ty + .5f - cy;
        return rank * 1e6f + dx * dx + dy * dy;
    }

    void Want(int level, double left, double top, double size, double x0, double y0, double x1, double y1, int ring, int rank)
    {
        int count = PerSide(level);
        double step = size / count;
        int tx0 = Math.Clamp((int)Math.Floor((x0 - left) / step) - ring, 0, count - 1);
        int tx1 = Math.Clamp((int)Math.Ceiling((x1 - left) / step) - 1 + ring, 0, count - 1);
        int ty0 = Math.Clamp((int)Math.Floor((y0 - top) / step) - ring, 0, count - 1);
        int ty1 = Math.Clamp((int)Math.Ceiling((y1 - top) / step) - 1 + ring, 0, count - 1);
        if ((tx1 - tx0 + 1) * (ty1 - ty0 + 1) > 500) return;

        float cx = (float)(((x0 + x1) * .5 - left) / step), cy = (float)(((y0 + y1) * .5 - top) / step);
        for (int ty = ty0; ty <= ty1; ty++)
        {
            for (int tx = tx0; tx <= tx1; tx++)
            {
                int key = KeyOf(level, tx, ty);
                if (_tiles.TryGetValue(key, out var tile))
                {
                    Touch(tile);
                    if (!tile.Stale) continue;
                }

                _plan.Add((key, Order(rank, tx, ty, cx, cy)));
            }
        }
    }

    void Publish()
    {
        if (!Monitor.TryEnter(_gate)) return;

        try
        {
            foreach (int key in _uploaded) _busy.Remove(key);
            _uploaded.Clear();
            _plan.Sort(s_byOrder);
            _wanted.Clear();
            _seen.Clear();
            foreach (var (key, _) in _plan)
                if (_seen.Add(key)) _wanted.Add(key);
            if (_wanted.Count > 0) Monitor.PulseAll(_gate);
            _capacity = Math.Max(LeastTiles, _used * 3 / 2 + 8);
        }
        finally
        {
            Monitor.Exit(_gate);
        }
    }

    void Upload(long now)
    {
        for (int i = 0; i < UploadsPerFrame && _made.TryDequeue(out var made); i++)
        {
            if (made.Gathered)
            {
                Invalidate(made.Changed);
                continue;
            }

            Take(made, now);
            if (made.Top is not null) ArrayPool<byte>.Shared.Return(made.Top);
            if (made.Half is not null) ArrayPool<byte>.Shared.Return(made.Half);
            _uploaded.Add(made.Key);
        }
    }

    void Take(in Made made, long now)
    {
        if (!_tiles.TryGetValue(made.Key, out var tile)) _tiles[made.Key] = tile = new Tile { Key = made.Key, ReadyAt = now, LastUsed = _frame };

        tile.Stale = false;
        if (made.Top is null)
        {
            if (tile.Texture is not null) Free(tile);
            _empties++;
            return;
        }

        var box = made.Box;
        using var upload = _gpu!.Uploads.Begin();
        // A tile made again keeps showing at once; only a new one fades in.
        if (tile.Texture is null) tile.ReadyAt = now;
        else if (tile.Box.Width != box.Width || tile.Box.Height != box.Height) Free(tile);
        if (tile.Texture is null)
        {
            tile.Box = box;
            tile.Texture = upload.Create(new TextureDesc(InternalFormat.Rgba8, box.Width, box.Height, Levels: 2, Name: "Atlas structures",
                Streamed: true));
            tile.Sampled = new SampledTexture(_sampler, tile.Texture.View());
            _textured++;
            _textureBytes += box.Bytes * 5L / 4;
        }

        tile.Box = box;
        upload.Write(tile.Texture, 0, 0, new PixelRect(0, 0, (uint)box.Width, (uint)box.Height), made.Top.AsSpan(0, box.Bytes));
        upload.Write(tile.Texture, 1, 0, new PixelRect(0, 0, (uint)box.Width / 2, (uint)box.Height / 2), made.Half!.AsSpan(0, box.Bytes / 4));
    }

    void Free(Tile tile)
    {
        tile.Texture!.Dispose();
        tile.Texture = null;
        _textured--;
        _textureBytes -= tile.Box.Bytes * 5L / 4;
    }

    /// <summary>The tiles over the changed areas (all, for null) are to be made again; they are shown as they are until then.</summary>
    void Invalidate(List<(Vector2 Min, Vector2 Max)>? changed)
    {
        const float world = 294912;
        foreach (var tile in _tiles.Values)
        {
            if (changed is null)
            {
                tile.Stale = true;
                continue;
            }

            int level = tile.Key >> 28, count = PerSide(level);
            float step = world / count, pad = step * 8 / StructureTiles.Content;
            var min = new Vector2((tile.Key & 0x3FFF) * step - world / 2 - pad, (tile.Key >> 14 & 0x3FFF) * step - world / 2 - pad);
            var max = min + new Vector2(step + 2 * pad);
            foreach (var (a, b) in changed)
            {
                if (a.X > max.X || b.X < min.X || a.Y > max.Y || b.Y < min.Y) continue;

                tile.Stale = true;
                break;
            }
        }
    }

    /// <summary>With more tiles than the view needs, the one unused for longest goes (a textured one, and any long-unused empty ones).</summary>
    void Trim()
    {
        bool crowded = _tiles.Count - _textured > 4000;
        if (_textured <= _capacity && !crowded) return;

        Tile? oldest = null;
        foreach (var tile in _tiles.Values)
            if (tile.LastUsed < _frame - 120 && (tile.Texture is not null) == (_textured > _capacity) && (oldest is null || tile.LastUsed < oldest.LastUsed))
                oldest = tile;
        if (oldest is null) return;

        _tiles.Remove(oldest.Key);
        if (oldest.Texture is not null) Free(oldest);
    }

    /// <summary>Forgets all tiles.</summary>
    void Drop()
    {
        if (Monitor.TryEnter(_gate))
        {
            _wanted.Clear();
            Monitor.Exit(_gate);
        }

        foreach (var tile in _tiles.Values) tile.Texture?.Dispose();
        _tiles.Clear();
        (_textured, _textureBytes) = (0, 0);
    }

    /// <summary>Once a frame: with the map closed for a while, the tiles' memory goes back.</summary>
    public void Idle()
    {
        if (_tiles.Count == 0 || Stopwatch.GetTimestamp() - _lastDraw < (long)(IdleSeconds * Stopwatch.Frequency)) return;

        while (_made.TryDequeue(out var made))
        {
            if (made.Gathered) continue;

            if (made.Top is not null) ArrayPool<byte>.Shared.Return(made.Top);
            if (made.Half is not null) ArrayPool<byte>.Shared.Return(made.Half);
            _uploaded.Add(made.Key);
        }

        Drop();
        _plan.Clear();
        Publish();
    }

    #endregion

    #region For the console

    public string Stats()
    {
        double ms = 1000.0 / Stopwatch.Frequency;
        string text = $"structures: {_report}; tiles {_textured} textured ({_textureBytes / 1048576.0:0.0} MB), "
            + $"{_tiles.Count - _textured} empty; made {_makes}, {(_makes == 0 ? 0 : _makeTicks * ms / _makes):0.0} ms each, slowest {_slowestMake * ms:0.0}; "
            + $"draw {(_draws == 0 ? 0 : _drawTicks * ms / _draws):0.000} ms a frame, longest {_slowestDraw * ms:0.00}; watch longest {_slowestWatch * ms:0.00} ms";
        (_makeTicks, _slowestMake, _drawTicks, _slowestDraw, _slowestWatch, _makes, _draws, _empties) = (0, 0, 0, 0, 0, 0, 0, 0);
        return text;
    }

    /// <summary>The structures within <paramref name="radius"/> of a point, nearest first (for checking their places).</summary>
    public string Near(float x, float z, float radius)
    {
        var at = new Vector2(x, z);
        var near = _list.Where(s => Vector2.Distance(s.Position, at) <= radius).OrderBy(s => Vector2.Distance(s.Position, at)).ToList();
        return $"{near.Count}: " + string.Join("; ", near.Take(40).Select(s => FormattableString.Invariant(
            $"{s.Name} [{s.Kind}] at {s.Position.X:0.0},{s.Position.Y:0.0} box {s.Min.X:0},{s.Min.Y:0}..{s.Max.X:0},{s.Max.Y:0}")));
    }

    /// <summary>Writes the outlines of the structures within <paramref name="radius"/> of a point, in world units, as JSON.</summary>
    public string Dump(float x, float z, float radius, string path)
    {
        var at = new Vector2(x, z);
        var near = _list.Where(s => Vector2.Distance(s.Position, at) <= radius).ToList();
        File.WriteAllText(path, "[" + string.Join(",\n", near.Select(s => FormattableString.Invariant(
            $"{{\"key\":\"{s.Key.Replace("\"", "")}\",\"name\":\"{s.Name.Replace("\"", "")}\",\"kind\":\"{s.Kind}\",\"x\":{s.Position.X:0.0},\"z\":{s.Position.Y:0.0},\"rings\":[")
            + string.Join(",", s.Rings.Select(r => "[" + string.Join(",", r.Select(p => FormattableString.Invariant($"[{p.X:0.0},{p.Y:0.0}]"))) + "]"))
            + "]}")) + "]");
        return $"wrote {near.Count} structures to {path}";
    }

    #endregion
}
