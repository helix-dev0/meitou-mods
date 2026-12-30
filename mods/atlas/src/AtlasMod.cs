using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Meitou.Data.Ui;
using Meitou.Game;
using Meitou.Game.Ui;
using Meitou.Game.Ui.Hud;
using Meitou.Game.Ui.Kit;
using Meitou.Modding;
using Meitou.Simulation;

namespace Atlas;

public sealed class AtlasSettings
{
    [Setting("Map zoom", Hint = "How much closer the map zooms than in the plain game", Min = 1, Max = 6, Step = 0.5)]
    public double Zoom { get; set; } = 5;

    [Setting("Buildings on the map", Hint = "Show buildings, walls and ruins when the map is zoomed in")]
    public bool Structures { get; set; } = true;

    [Setting("Fog of war", Hint = "Show only the buildings in places someone of your faction has been to")]
    public bool Fog { get; set; } = true;
}

/// <summary>
/// The world map zooms in up to 5 times closer than the game's, gliding from step to step, and shows a picture that stays sharp all the way
/// (<see cref="MapPicture"/>). Two Harmony prefixes, as the map has no hook for either: WorldMap.MapScaleAt (the wheel and the zoom buttons) and
/// OverviewMapTab.DrawMapSurface (the Meitou interface's map picture). If either is gone, or anything of the game's that the mod reaches into
/// fails, the plain map shows and the log says so once.
/// </summary>
public sealed class AtlasMod : IMod
{
    /// <summary>The zoom reaches its goal as 1 - exp(-t / GlideSeconds): 95 % in 0.2 s.</summary>
    const float GlideSeconds = .065f;

    static readonly AtlasSettings s_settings = new();
    static ModContext s_context = null!;
    static MapPicture s_picture = null!;
    static StructureLayer s_structures = null!;
    static PlayerInterface? s_player;

    /// <summary>The picture or the zoom was given up after a failure: the game's own runs.</summary>
    static bool s_plainPicture, s_plainZoom;

    /// <summary>The once-a-frame work failed and is not tried again.</summary>
    static bool s_untended;

    /// <summary>The zoom in progress: the scale it heads for (WorldMap.MapScale units), the pixel that stays put, and when it last moved.</summary>
    static float s_goal;
    static Vector2 s_pivot;
    static bool s_gliding;
    static long s_glidedAt, s_drawnAt, s_slowestFrame;
    static int s_renderThread;

    public void Initialize(ModContext context)
    {
        s_context = context;
        context.AddSettings(s_settings);
        // Before anything that can give up: a server has no map, and it is the server that remembers.
        context.AddSystem("explored", build => new FogSystem(build.Data), SystemAnchor.End);
        context.RegisterSnapshotExtra("explored", new FogCodec());
        s_picture = new MapPicture(context, why =>
        {
            s_plainPicture = true;
            context.LogError($"the game's own map picture is shown: {why}");
        });

        s_structures = new StructureLayer(context);

        var scale = AccessTools.DeclaredMethod(typeof(WorldMap), "MapScaleAt");
        var surface = AccessTools.DeclaredMethod(typeof(OverviewMapTab), "DrawMapSurface");
        if (scale is null || surface is null)
        {
            context.LogError($"Meitou's map has changed ({(scale is null ? "WorldMap.MapScaleAt" : "OverviewMapTab.DrawMapSurface")} is gone): the plain map is shown");
            return;
        }

        context.Harmony.Patch(scale, prefix: new HarmonyMethod(typeof(AtlasMod), nameof(BeforeScale)));
        context.Harmony.Patch(surface, prefix: new HarmonyMethod(typeof(AtlasMod), nameof(BeforeSurface)));
        context.AddFrame(OnFrame);
        context.AddConsoleCommand("atlas", Usage,
            "the Atlas map: its figures, and steps for testing it (view: centre on a world point at so many times the plain game's closest zoom; at: the world point under a screen pixel)", Console);
        context.Log("map zoom and picture ready");
    }

    #region Zoom

    /// <summary>
    /// The wheel and the zoom buttons both come here with the scale they ask for. Steps grow with the zoom (the game's fixed step would take 100
    /// notches to the new end), the limit is the setting's, and with the Meitou map on screen the map glides there over the next frames
    /// (<see cref="Glide"/>) instead of jumping. Elsewhere (the Faithful interface) the game's own code jumps to the new scale.
    /// </summary>
    static bool BeforeScale(WorldMap __instance, Vector2 p, ref float scale)
    {
        if (s_plainZoom) return true;

        try
        {
            return Ask(__instance, p, ref scale);
        }
        catch (Exception e)
        {
            s_plainZoom = true;
            s_gliding = false;
            s_context.LogError($"the plain map zoom is used: {e.GetType().Name}: {e.Message}");
            return true;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static bool Ask(WorldMap map, Vector2 p, ref float scale)
    {
        float now = map.MapScale;
        if (now <= 0) return true;

        float least = map.MapMinScale, most = MathF.Max(least, 1.5f * map.UiScale * (float)s_settings.Zoom);
        float from = s_gliding ? s_goal : now;
        float goal = Math.Clamp(from + (scale - now) * MathF.Max(1, from / (.6f * map.UiScale)), least, most);

        // The game sets its limit again each frame (WorldMap.PrepareNativeViewport) but only a zoom step reads it (UiMapView.ZoomAt).
        map._mapView.MaxZoom = most / least;
        long time = Stopwatch.GetTimestamp();
        if (time - s_drawnAt > Stopwatch.Frequency / 4)
        {
            scale = goal;
            return true;
        }

        if (!s_gliding) s_glidedAt = time;
        (s_goal, s_pivot, s_gliding) = (goal, p, true);
        return false;
    }

    /// <summary>A frame's step of the zoom in progress, about the pixel the zoom was asked at.</summary>
    static void Glide(WorldMap map, long time)
    {
        if (!s_gliding) return;

        float now = map.MapScale;
        float seconds = MathF.Min((time - s_glidedAt) / (float)Stopwatch.Frequency, .1f);
        s_glidedAt = time;
        if (now <= 0)
        {
            s_gliding = false;
            return;
        }

        float next = now * MathF.Pow(s_goal / now, 1 - MathF.Exp(-seconds / GlideSeconds));
        if (MathF.Abs(s_goal / next - 1) < .002f) (next, s_gliding) = (s_goal, false);
        map._mapView.MaxZoom = MathF.Max(map._mapView.MaxZoom, next / map.MapMinScale);
        map._mapView.ZoomAt(map._mapViewport, s_pivot, next / now);
    }

    #endregion

    #region Picture

    /// <summary>Draws the map's picture in place of the game's; true lets the game draw its own.</summary>
    static bool BeforeSurface(KitCanvas canvas, PlayerInterface player, UiRect imageBounds)
    {
        if (s_plainPicture && s_plainZoom) return true;

        try
        {
            return Surface(canvas, player, imageBounds);
        }
        catch (Exception e)
        {
            s_plainPicture = s_plainZoom = true;
            s_gliding = false;
            s_context.LogError($"the plain map is shown: {e.GetType().Name}: {e.Message}");
            return true;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static bool Surface(KitCanvas canvas, PlayerInterface player, UiRect image)
    {
        long time = Stopwatch.GetTimestamp();
        if (time - s_drawnAt < Stopwatch.Frequency / 2) s_slowestFrame = Math.Max(s_slowestFrame, time - s_drawnAt);
        (s_drawnAt, s_player, s_renderThread) = (time, player, Environment.CurrentManagedThreadId);
        var map = player.WorldMap;
        bool drawn = false;
        if (!s_plainPicture)
        {
            // Where the zoom in progress ends: the pivot's image point stays under the pivot.
            var view = map._mapViewport;
            float goalWidth = image.Width * s_goal / MathF.Max(map.MapScale, 1e-6f), k = goalWidth / image.Width;
            var heading = s_gliding
                ? new MapPicture.Heading(true, goalWidth, s_pivot.X - (s_pivot.X - image.X) * k, s_pivot.Y - (s_pivot.Y - image.Y) * k)
                : default;
            float widest = 1.5f * map.UiScale * (float)s_settings.Zoom / map.MapScale * image.Width;
            drawn = s_picture.Draw(canvas, player, image, view, heading, MapPicture.FinestLevel(widest));
            // Over the picture, under the roads, markers and labels the game draws after this.
            if (drawn && s_settings.Structures) s_structures.Draw(canvas, player, image, view, heading);
        }

        if (!s_plainZoom) Glide(map, time);
        return !drawn;
    }

    /// <summary>Once a frame: reads the game's map file ahead of the map's first opening, and frees the tiles some time after the picture was
    /// last drawn (the map closed, or the picture given up).</summary>
    static void OnFrame(ModFrame frame)
    {
        if (s_untended) return;

        try
        {
            Tend(frame);
        }
        catch (Exception e)
        {
            s_untended = s_plainPicture = true;
            s_context.LogError($"the game's own map picture is shown: {e.GetType().Name}: {e.Message}");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Tend(ModFrame frame)
    {
        s_player = frame.Ui;
        if (!s_plainPicture)
        {
            s_picture.Prepare(frame.Ui);
            // Ahead of the map's first opening; an interface without textures (a server) has no map to draw on.
            if (frame.Ui.UiTextures is not null) s_structures.Watch(frame._host, s_settings.Structures, Explored(frame.Ui));
        }

        if (Environment.CurrentManagedThreadId != s_renderThread) return;

        s_picture.Idle();
        s_structures.Idle();
    }

    static readonly byte[] s_nothing = new byte[FogGrid.Bytes];
    static FogView? s_view;
    static string s_faction = "";
    static byte[] s_packed = [], s_explored = s_nothing;

    /// <summary>The cells the player's faction has explored, the same array while they are the same: nothing before the world has told; null with the
    /// fog off.</summary>
    static byte[]? Explored(PlayerInterface player)
    {
        if (!s_settings.Fog) return null;

        var snapshot = player.Session.CurrentSnapshot;
        FogView? view = null;
        foreach (var extra in snapshot.Extras) view = extra as FogView ?? view;
        string faction = snapshot.Viewer.FactionId;
        if (ReferenceEquals(view, s_view) && faction == s_faction) return s_explored;

        (s_view, s_faction) = (view, faction);
        byte[] packed = view?.Factions.FirstOrDefault(f => f.Faction == faction).Packed ?? [];
        if (packed.AsSpan().SequenceEqual(s_packed)) return s_explored;

        s_packed = packed;
        return s_explored = packed.Length == 0 ? s_nothing : FogGrid.Unpack(packed);
    }

    #endregion

    #region Console

    const string Usage = "atlas stats | view <x> <z> <times> | at <px> <py> | wheel <px> <py> <notches> | pan <dx> <dy> | picture on|off | structures on|off | fog on|off | structures near <x> <z> <radius> | structures dump <x> <z> <radius> <file> | bias <levels> | dump <level> <tx> <ty> <file>";

    static string Console(ConsoleCommandContext command)
    {
        var a = command.Arguments;
        float Number(int i) => float.Parse(a[i], CultureInfo.InvariantCulture);
        if (a.Count == 0) return Usage;

        if (a[0] == "stats")
        {
            // The longest gap between two draws of the map since the last call.
            double frame = s_slowestFrame * 1000.0 / Stopwatch.Frequency;
            s_slowestFrame = 0;
            return $"{s_picture.Stats()}; {s_structures.Stats()}; longest frame {frame:0.0} ms; scale {s_player?.WorldMap.MapScale:0.###} of "
                + $"{1.5f * (s_player?.WorldMap.UiScale ?? 0) * s_settings.Zoom:0.###}{(s_plainPicture ? "; plain picture" : "")}{(s_plainZoom ? "; plain zoom" : "")}";
        }

        if (a[0] == "picture" && a.Count == 2)
        {
            s_plainPicture = a[1] == "off";
            return s_plainPicture ? "the game's own picture" : "the Atlas picture";
        }

        if (a[0] == "structures" && a.Count == 2)
        {
            s_settings.Structures = a[1] == "on";
            return s_settings.Structures ? "buildings on the map" : "no buildings on the map";
        }

        if (a[0] == "fog" && a.Count == 2)
        {
            s_settings.Fog = a[1] == "on";
            return s_settings.Fog ? "only explored places" : "every place";
        }

        if (a[0] == "fog")
        {
            if (s_player is { } player) Explored(player);
            return $"faction '{s_faction}': {s_explored.Sum(b => BitOperations.PopCount(b))} cells explored, {s_packed.Length} bytes; {s_view?.Factions.Count ?? -1} factions: "
                + string.Join(", ", (s_view?.Factions ?? []).Select(f => $"{f.Faction}={FogGrid.Unpack(f.Packed).Sum(b => BitOperations.PopCount(b))}"));
        }

        if (a[0] == "structures" && a.Count == 5 && a[1] == "near") return s_structures.Near(Number(2), Number(3), Number(4));

        if (a[0] == "structures" && a.Count == 6 && a[1] == "dump") return s_structures.Dump(Number(2), Number(3), Number(4), a[5]);

        if (a[0] == "bias" && a.Count == 2) return s_picture.Bias(Number(1));

        if (a[0] == "dump" && a.Count == 5) return s_picture.Dump((int)Number(1), (int)Number(2), (int)Number(3), a[4]);

        if (s_player?.WorldMap is not { } map) return "no map yet";

        switch (a[0])
        {
            case "view" when a.Count == 4:
                s_gliding = false;
                map._mapView.MaxZoom = 1.5f * map.UiScale * MathF.Max(Number(3), (float)s_settings.Zoom) / map.MapMinScale;
                map._mapView.ZoomTo(1.5f * map.UiScale * Number(3) / map.MapMinScale);
                map._mapView.CentreOn(WorldMap.MapPoint(new Vector3(Number(1), 0, Number(2))));
                return $"scale {map.MapScale:0.###}";
            case "wheel" when a.Count == 4:
                return map.MapWheel(new Vector2(Number(1), Number(2)), Number(3)) ? $"goal {s_goal:0.###}" : "not over the map";
            case "at" when a.Count == 3:
                return map.WorldAt(new Vector2(Number(1), Number(2))) is { } world
                    ? string.Create(CultureInfo.InvariantCulture, $"{world.X:0.0} {world.Z:0.0}") : "not over the map";
            case "pan" when a.Count == 3:
                map.PanBy(new Vector2(Number(1), Number(2)));
                return "panned";
            default:
                return Usage;
        }
    }

    #endregion
}
