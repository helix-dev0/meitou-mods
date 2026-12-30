using System.Buffers;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using Meitou.Data.Textures;
using Meitou.Data.Ui;
using Meitou.Data.World;
using Meitou.Game;
using Meitou.Game.Rendering.Gpu;
using Meitou.Game.Rendering.Ui;
using Meitou.Game.Ui.Kit;
using Meitou.Modding;

namespace Atlas;

/// <summary>
/// The map's picture at every zoom, drawn in place of the game's single texture (OverviewMapTab.DrawMapSurface):
/// <list type="bullet">
/// <item>Up to 8192 pixels across: the game's own <c>GUI_Map.dds</c> with the mipmaps the file already has (the game uploads its top level only, so
/// its map crawls when shown small), read half a level sharper than the rule (<see cref="BaseBias"/>).</item>
/// <item>Past that: tiles of 256 pixels at 16384, 32768 (and 65536) across, made on worker threads from the game's files (<see cref="TileMaker"/>)
/// for the part in view and kept in a small cache. Each tile texture has two levels, its own and the level below over the same ground, and a
/// trilinear sampler, so the detail blends in with the zoom and a change of tile level happens where both show the same pixels.</item>
/// </list>
/// A tile that is not made yet shows what lies under it (the game's map, its parent or its children) and fades in when it arrives. Render thread,
/// except where noted.
/// </summary>
sealed class MapPicture
{
    const int Side = TileMaker.Side, HalfSide = TileMaker.HalfSide, TopBytes = Side * Side * 4, HalfBytes = HalfSide * HalfSide * 4;

    /// <summary>The game's map: pixels a side, and the name it is found by.</summary>
    const int MapSize = 8192, PerSide = MapSize / TileMaker.Content;
    const string MapFile = "GUI_Map.dds";

    /// <summary>Tiles uploaded per frame at most (0.35 MB each), seconds a new tile takes to fade in, the least tiles kept, and the seconds without
    /// a draw after which the tiles' memory is given back.</summary>
    const int UploadsPerFrame = 8, LeastTiles = 64;
    const float FadeSeconds = .2f, IdleSeconds = 20;

    /// <summary>The mipmap bias the game's map is read with: half a level sharper than the rule, so that down to 71 % of its size (the plain
    /// game's closest zoom shows it at 90 %) it is the top level alone, as the plain game reads it, and crisper than plain trilinear below that,
    /// at the price of a little of the crawl the mipmaps are there to remove. (The plain game's picture still differs by up to half a pixel in
    /// place: its renderer rounds a picture's edges to whole pixels, and <see cref="Draw"/> keeps the picture exactly under the markers.)</summary>
    const float BaseBias = -.5f;

    /// <summary>The map's width, as a share of the game's picture, from which the ground tint files around the view's middle are read ahead.</summary>
    const float WarmFrom = .45f;

    readonly ModContext _context;
    readonly Action<string> _fail;

    IGpuContext? _gpu;
    GpuSampler _sampler;
    Task<DdsFile>? _reading;
    GpuTexture? _base;
    SampledTexture _baseSampled;
    long _baseBytes;
    bool _failed;
    float _baseBias = BaseBias;

    /// <summary>A tile on the GPU.</summary>
    sealed class Tile
    {
        public int Key;
        public required GpuTexture Texture;
        public SampledTexture Sampled;
        public long ReadyAt;
        public int LastUsed;
    }

    readonly Dictionary<int, Tile> _tiles = [];
    readonly List<(int Key, float Order)> _plan = [];
    readonly List<int> _uploaded = [];
    readonly int[] _warmNext = [-1, -1, -1, -1];
    static readonly Comparison<(int Key, float Order)> s_byOrder = (a, b) => a.Order.CompareTo(b.Order);
    int _frame, _capacity = LeastTiles;
    long _lastDraw;

    // Shared with the workers, under _gate.
    readonly object _gate = new();
    readonly List<int> _wanted = [];
    readonly int[] _warm = [-1, -1, -1, -1];
    readonly HashSet<int> _busy = [], _seen = [];
    readonly ConcurrentQueue<(int Key, byte[] Top, byte[] Half)> _made = new();
    TileMaker? _maker;
    HeightCache? _heights;
    TintCache? _tints;
    Thread[]? _workers;
    long _retryAt;
    int _told;

    // Figures for "atlas stats".
    long _makeTicks, _heightTicks, _tintTicks, _slowestMake, _slowestDraw, _drawTicks, _uploadedBytes;
    int _makes, _uploads, _mostTiles, _holes, _used, _draws, _gc0, _gc2;
    TimeSpan _gcPause;

    public MapPicture(ModContext context, Action<string> fail) => (_context, _fail) = (context, fail);

    static int KeyOf(int level, int tx, int ty) => level << 28 | ty << 14 | tx;

    /// <summary>The finest tile level worth making when the map can be <paramref name="widest"/> pixels across: the last one is shown enlarged by
    /// up to 1.5.</summary>
    public static int FinestLevel(float widest) => Math.Clamp((int)MathF.Ceiling(MathF.Log2(widest / (MapSize * 1.5f))), 1, 3);

    #region The game's map and the workers

    /// <summary>Starts reading the game's map file in the background, once (any thread that owns the interface).</summary>
    public void Prepare(PlayerInterface player)
    {
        if (_reading is not null || _failed || player.UiTextures is not { } textures) return;

        if (textures._resolve(MapFile) is not { } path)
        {
            Fail($"{MapFile} not found");
            return;
        }

        _reading = Task.Run(() => DdsReader.ReadFile(path));
    }

    void Fail(string why)
    {
        if (_failed) return;

        _failed = true;
        _fail(why);
    }

    /// <summary>The game's map with its mipmaps on the GPU, and the workers started; false while the file is still being read or when it is not
    /// the picture this mod knows (then the game draws its own).</summary>
    bool Ready(PlayerInterface player, UiTextureStore textures)
    {
        if (_failed) return false;

        var gpu = textures._overlay.Gpu;
        if (!ReferenceEquals(gpu, _gpu))
        {
            // Another device (a new interface): what was made on the old one is gone with it.
            _tiles.Clear();
            _base = null;
            _gpu = gpu;
            _sampler = gpu.Samplers.Get(SamplerDesc.Clamped(TextureMinFilter.LinearMipmapLinear, TextureMagFilter.Linear));
        }

        if (_base is not null) return true;

        Prepare(player);
        if (_reading is not { IsCompleted: true } reading) return false;

        if (reading.IsFaulted)
        {
            Fail($"{MapFile} could not be read: {reading.Exception!.InnerException?.Message}");
            return false;
        }

        var dds = reading.Result;
        if (dds is not { Format: DdsFormat.Bc1, Width: MapSize, Height: MapSize, IsCubemap: false, IsVolume: false } || dds.MipCount < 2)
        {
            Fail($"{MapFile} is not the game's {MapSize} x {MapSize} BC1 picture with mipmaps ({dds})");
            return false;
        }

        // Levels down to 4 x 4 (a BC1 block).
        int levels = Math.Min(dds.MipCount, BitOperations.Log2(MapSize) - 1);
        using (var upload = gpu.Uploads.Begin())
        {
            _base = upload.Create(new TextureDesc(InternalFormat.CompressedRgbaS3TcDxt1Ext, MapSize, MapSize, Levels: levels, Name: "Atlas map"));
            _baseBytes = 0;
            for (int level = 0; level < levels; level++)
            {
                var surface = dds.Surface(0, level);
                upload.Write(_base, level, 0, new PixelRect(0, 0, (uint)surface.Width, (uint)surface.Height), dds.SurfaceData(surface));
                _baseBytes += surface.Length;
            }
        }

        _baseSampled = new SampledTexture(gpu.Samplers.Get(_sampler.Desc with { LodBias = _baseBias }), _base.View());
        if (_maker is null)
        {
            _tints = new TintCache(_context);
            _heights = new HeightCache(_context.Terrain);
            _maker = new TileMaker(dds.Data, dds.Surface(0, 0).Offset, MapSize, (column, row, columns, rows, samples) =>
            {
                long start = Stopwatch.GetTimestamp();
                _heights.Read(column, row, columns, rows, samples);
                Interlocked.Add(ref _heightTicks, Stopwatch.GetTimestamp() - start);
            }, (x, y) =>
            {
                long start = Stopwatch.GetTimestamp();
                byte[]? tint = _tints.Get(x, y);
                Interlocked.Add(ref _tintTicks, Stopwatch.GetTimestamp() - start);
                return tint;
            });
            _workers = new Thread[Math.Clamp(Environment.ProcessorCount / 4, 2, 4)];
            for (int i = 0; i < _workers.Length; i++)
            {
                _workers[i] = new Thread(Work) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Atlas tiles" };
                _workers[i].Start();
            }
        }

        return true;
    }

    /// <summary>A worker: makes the first wanted tile nobody else is making, again and again; with none to make, reads a ground tint file the
    /// view is heading for (a background thread, for the game's lifetime).</summary>
    void Work()
    {
        var scratch = new TileMaker.Scratch();
        while (true)
        {
            int key = -1, warm = -1;
            lock (_gate)
            {
                while (true)
                {
                    if (Stopwatch.GetTimestamp() >= _retryAt)
                    {
                        foreach (int wanted in _wanted)
                        {
                            if (_busy.Contains(wanted)) continue;

                            key = wanted;
                            break;
                        }

                        for (int i = 0; key < 0 && warm < 0 && i < _warm.Length; i++)
                            if (_warm[i] >= 0 && !_tints!.Known(_warm[i])) warm = _warm[i];
                    }

                    if (key >= 0 || warm >= 0) break;

                    Monitor.Wait(_gate, 500);
                }

                if (key >= 0) _busy.Add(key);
            }

            if (key < 0)
            {
                try
                {
                    _tints!.Get(warm % TerrainMaps.OverlayTiles, warm / TerrainMaps.OverlayTiles);
                }
                catch (Exception)
                {
                    // No world yet: the tiles that need it say so.
                    lock (_gate) _retryAt = Stopwatch.GetTimestamp() + 3 * Stopwatch.Frequency;
                }

                continue;
            }

            byte[] top = ArrayPool<byte>.Shared.Rent(TopBytes), half = ArrayPool<byte>.Shared.Rent(HalfBytes);
            try
            {
                long start = Stopwatch.GetTimestamp();
                _maker!.Make(key >> 28, key & 0x3FFF, key >> 14 & 0x3FFF, scratch, top, half);
                long took = Stopwatch.GetTimestamp() - start;
                Interlocked.Add(ref _makeTicks, took);
                Interlocked.Increment(ref _makes);
                long slowest;
                while (took > (slowest = Interlocked.Read(ref _slowestMake)) && Interlocked.CompareExchange(ref _slowestMake, took, slowest) != slowest) { }
                _made.Enqueue((key, top, half));
            }
            catch (Exception e)
            {
                // The ground cannot be read (no world yet, a file gone): try again in a few seconds, say so once.
                ArrayPool<byte>.Shared.Return(top);
                ArrayPool<byte>.Shared.Return(half);
                lock (_gate)
                {
                    _busy.Remove(key);
                    _retryAt = Stopwatch.GetTimestamp() + 3 * Stopwatch.Frequency;
                }

                if (Interlocked.Exchange(ref _told, 1) == 0) _context.LogError($"a map tile could not be made, trying again: {e.Message}");
            }
        }
    }

    #endregion

    #region Drawing

    /// <summary>What <see cref="Draw"/> is told about a zoom in progress: the map's width and corner it is heading for.</summary>
    public readonly record struct Heading(bool Moving, float Width, float X, float Y);

    /// <summary>
    /// Draws the map into <paramref name="image"/> (its on-screen square), within <paramref name="view"/>; false when the game must draw its own.
    /// </summary>
    public bool Draw(KitCanvas canvas, PlayerInterface player, UiRect image, UiRect view, in Heading heading, int finest)
    {
        if (player.UiTextures is not { } textures || !Ready(player, textures) || image.Width < 1) return false;

        long now = Stopwatch.GetTimestamp();
        _lastDraw = now;
        _frame++;
        var renderer = canvas.Renderer;

        // The part of the image in view, on whole pixels.
        double size = image.Width, left = image.X, top = image.Y;
        int x0 = Math.Max((int)Math.Round(left), (int)Math.Floor(view.X)), y0 = Math.Max((int)Math.Round(top), (int)Math.Floor(view.Y));
        int x1 = Math.Min((int)Math.Round(left + size), (int)Math.Ceiling(view.X + view.Width));
        int y1 = Math.Min((int)Math.Round(top + size), (int)Math.Ceiling(view.Y + view.Height));
        if (x1 <= x0 || y1 <= y0) return true;

        Upload(now);

        // The game's map under everything.
        renderer.Texture(_baseSampled, new UiRect(x0, y0, x1 - x0, y1 - y0),
            new Vector4((float)((x0 - left) / size), (float)((y0 - top) / size), (float)((x1 - left) / size), (float)((y1 - top) / size)), Vector4.One);

        _plan.Clear();
        _used = 0;
        float ratio = (float)size / MapSize;
        if (ratio > 1.0005f)
        {
            int level = Math.Clamp((int)MathF.Ceiling(MathF.Log2(ratio)), 1, finest);
            float detail = MathF.Log2((MapSize << level) / (float)size);     // 0: the level's own pixels, 1: the level below's
            DrawLevel(renderer, level, left, top, size, x0, y0, x1, y1, now);

            // Ahead of a zoom out, the level below (what it shows first is what is on screen now); ahead of a zoom in, the level above only
            // just before it is due, as its first pixels are this level's; and a ring around the view for panning.
            if (level > 1 && detail > .5f) Want(level - 1, left, top, size, x0, y0, x1, y1, 0, 3);
            if (level < finest && detail < .15f) Want(level + 1, left, top, size, x0, y0, x1, y1, 0, 4);
            Want(level, left, top, size, x0, y0, x1, y1, 1, 2);
        }
        else if (ratio > .93f)
        {
            // Just short of the game's picture's own size (past the plain game's closest zoom at most settings): the first tiles.
            Want(1, left, top, size, x0, y0, x1, y1, 0, 4);
        }

        // Where a zoom in progress will end.
        if (heading.Moving && heading.Width > MapSize * 1.0005f)
        {
            int level = Math.Clamp((int)MathF.Ceiling(MathF.Log2(heading.Width / MapSize)), 1, finest);
            Want(level, heading.X, heading.Y, heading.Width, view.X, view.Y, view.X + view.Width, view.Y + view.Height, 0, 1);
        }

        // The ground tint files (a quarter of a second each to read) around the middle of the view, or of the view a zoom in is heading for,
        // ahead of the first tile that needs them.
        float midX = view.X + view.Width / 2, midY = view.Y + view.Height / 2;
        if (heading.Moving && heading.Width > size && heading.Width > MapSize * WarmFrom)
            Warm((midX - heading.X) / heading.Width, (midY - heading.Y) / heading.Width);
        else if (ratio > WarmFrom) Warm((float)((midX - left) / size), (float)((midY - top) / size));
        else Array.Fill(_warmNext, -1);

        Publish();
        Trim();
        _mostTiles = Math.Max(_mostTiles, _tiles.Count);
        long took = Stopwatch.GetTimestamp() - now;
        _slowestDraw = Math.Max(_slowestDraw, took);
        _drawTicks += took;
        _draws++;
        return true;
    }

    /// <summary>The tiles of <paramref name="level"/> in view: each drawn, or what lies under it while it is missing or fading in.</summary>
    void DrawLevel(MeitouUiRenderer renderer, int level, double left, double top, double size, int x0, int y0, int x1, int y1, long now)
    {
        int count = PerSide << level;
        double step = size / count;
        int tx0 = Math.Clamp((int)Math.Floor((x0 - left) / step), 0, count - 1), tx1 = Math.Clamp((int)Math.Ceiling((x1 - left) / step) - 1, 0, count - 1);
        int ty0 = Math.Clamp((int)Math.Floor((y0 - top) / step), 0, count - 1), ty1 = Math.Clamp((int)Math.Ceiling((y1 - top) / step) - 1, 0, count - 1);
        float cx = (float)(((x0 + x1) * .5 - left) / step), cy = (float)(((y0 + y1) * .5 - top) / step);
        for (int ty = ty0; ty <= ty1; ty++)
        {
            for (int tx = tx0; tx <= tx1; tx++)
            {
                // The tile's rectangle on whole pixels, within the view. Neighbours share their rounded edges, so there is no gap or overlap.
                int rx0 = Math.Max((int)Math.Round(left + tx * step), x0), rx1 = Math.Min((int)Math.Round(left + (tx + 1) * step), x1);
                int ry0 = Math.Max((int)Math.Round(top + ty * step), y0), ry1 = Math.Min((int)Math.Round(top + (ty + 1) * step), y1);
                if (rx1 <= rx0 || ry1 <= ry0) continue;

                _tiles.TryGetValue(KeyOf(level, tx, ty), out var tile);
                float alpha = tile is null ? 0 : Fade(tile, now);
                if (alpha < 1)
                {
                    if (tile is null)
                    {
                        _plan.Add((KeyOf(level, tx, ty), Order(0, tx, ty, cx, cy)));
                        _holes++;
                    }

                    // Under it: its parent, enlarged, then whichever children there are, shrunk (after a zoom out they hold this level's
                    // pixels in their second level).
                    if (level > 1 && _tiles.TryGetValue(KeyOf(level - 1, tx >> 1, ty >> 1), out var parent))
                        DrawTile(renderer, parent, level - 1, tx >> 1, ty >> 1, left, top, size, rx0, ry0, rx1, ry1, Fade(parent, now));
                    for (int c = 0; c < 4; c++)
                    {
                        int ctx = tx * 2 + (c & 1), cty = ty * 2 + (c >> 1);
                        if (!_tiles.TryGetValue(KeyOf(level + 1, ctx, cty), out var child)) continue;

                        double half = step / 2;
                        int qx0 = Math.Max((int)Math.Round(left + ctx * half), rx0), qx1 = Math.Min((int)Math.Round(left + (ctx + 1) * half), rx1);
                        int qy0 = Math.Max((int)Math.Round(top + cty * half), ry0), qy1 = Math.Min((int)Math.Round(top + (cty + 1) * half), ry1);
                        if (qx1 > qx0 && qy1 > qy0) DrawTile(renderer, child, level + 1, ctx, cty, left, top, size, qx0, qy0, qx1, qy1, Fade(child, now));
                    }
                }

                if (tile is not null) DrawTile(renderer, tile, level, tx, ty, left, top, size, rx0, ry0, rx1, ry1, alpha);
            }
        }
    }

    /// <summary>How opaque a tile is: it fades in over <see cref="FadeSeconds"/> from its upload.</summary>
    static float Fade(Tile tile, long now)
    {
        float t = (now - tile.ReadyAt) / (FadeSeconds * Stopwatch.Frequency);
        return t >= 1 ? 1 : t <= 0 ? 0 : t * t * (3 - 2 * t);
    }

    /// <summary>Draws the part of a tile that covers screen pixels [x0, x1) x [y0, y1), each pixel reading the ground that belongs there.</summary>
    void DrawTile(MeitouUiRenderer renderer, Tile tile, int level, int tx, int ty, double left, double top, double size, int x0, int y0, int x1, int y1,
        float alpha)
    {
        Touch(tile);
        if (alpha <= 0) return;

        double step = size / (PerSide << level), ex = left + tx * step, ey = top + ty * step, k = TileMaker.Content / step;
        const double gutter = TileMaker.Gutter, side = Side;
        renderer.Texture(tile.Sampled, new UiRect(x0, y0, x1 - x0, y1 - y0),
            new Vector4((float)((gutter + (x0 - ex) * k) / side), (float)((gutter + (y0 - ey) * k) / side),
                (float)((gutter + (x1 - ex) * k) / side), (float)((gutter + (y1 - ey) * k) / side)), new Vector4(1, 1, 1, alpha));
    }

    /// <summary>The tile is of use this frame: it stays in the cache.</summary>
    void Touch(Tile tile)
    {
        if (tile.LastUsed == _frame) return;

        tile.LastUsed = _frame;
        _used++;
    }

    static float Order(int rank, int tx, int ty, float cx, float cy)
    {
        float dx = tx + .5f - cx, dy = ty + .5f - cy;
        return rank * 1e6f + dx * dx + dy * dy;
    }

    /// <summary>Asks for the tiles of <paramref name="level"/> over screen pixels [x0, x1) x [y0, y1) of a map drawn <paramref name="size"/> wide at
    /// (left, top), <paramref name="ring"/> more tiles around, and keeps those there are.</summary>
    void Want(int level, double left, double top, double size, double x0, double y0, double x1, double y1, int ring, int rank)
    {
        int count = PerSide << level;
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
                if (_tiles.TryGetValue(key, out var tile)) Touch(tile);
                else _plan.Add((key, Order(rank, tx, ty, cx, cy)));
            }
        }
    }

    /// <summary>The four ground tint tiles nearest the point (u, v) of the map (0 to 1 each way) are worth reading ahead.</summary>
    void Warm(float u, float v)
    {
        const int n = TerrainMaps.OverlayTiles;
        int x = Math.Clamp((int)MathF.Round(u * n), 1, n - 1), y = Math.Clamp((int)MathF.Round(v * n), 1, n - 1);
        (_warmNext[0], _warmNext[1], _warmNext[2], _warmNext[3]) = (y * n + x, y * n + x - 1, (y - 1) * n + x, (y - 1) * n + x - 1);
    }

    /// <summary>Hands the frame's wishes to the workers, the most urgent first. Never waits for a worker: one that was put aside by the system
    /// while it held the list would hold the frame up, so then the list waits for the next frame.</summary>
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
            bool warm = !_warmNext.AsSpan().SequenceEqual(_warm);
            _warmNext.CopyTo(_warm, 0);
            if (_wanted.Count > 0 || warm) Monitor.PulseAll(_gate);
            _capacity = Math.Max(LeastTiles, (_used + _wanted.Count) * 5 / 4);
        }
        finally
        {
            Monitor.Exit(_gate);
        }
    }

    /// <summary>Takes the tiles the workers finished onto the GPU, a few a frame.</summary>
    void Upload(long now)
    {
        for (int i = 0; i < UploadsPerFrame && _made.TryDequeue(out var made); i++)
        {
            if (!_tiles.TryGetValue(made.Key, out var tile))
            {
                tile = Recycle();
                using var upload = _gpu!.Uploads.Begin();
                if (tile is null)
                {
                    var texture = upload.Create(new TextureDesc(InternalFormat.Rgba8, Side, Side, Levels: 2, Name: "Atlas tile", Streamed: true));
                    tile = new Tile { Texture = texture, Sampled = new SampledTexture(_sampler, texture.View()) };
                }

                upload.Write(tile.Texture, 0, 0, new PixelRect(0, 0, Side, Side), made.Top.AsSpan(0, TopBytes));
                upload.Write(tile.Texture, 1, 0, new PixelRect(0, 0, HalfSide, HalfSide), made.Half.AsSpan(0, HalfBytes));
                (tile.Key, tile.ReadyAt, tile.LastUsed) = (made.Key, now, _frame);
                _tiles[made.Key] = tile;
                _uploads++;
                _uploadedBytes += TopBytes + HalfBytes;
            }

            ArrayPool<byte>.Shared.Return(made.Top);
            ArrayPool<byte>.Shared.Return(made.Half);
            _uploaded.Add(made.Key);
        }
    }

    /// <summary>With the cache full, the tile unused for longest (never one of the last frames) leaves it and gives its texture to the next.</summary>
    Tile? Recycle()
    {
        if (_tiles.Count < _capacity) return null;

        Tile? oldest = null;
        foreach (var tile in _tiles.Values)
            if (tile.LastUsed < _frame - 2 && (oldest is null || tile.LastUsed < oldest.LastUsed)) oldest = tile;
        if (oldest is not null) _tiles.Remove(oldest.Key);
        return oldest;
    }

    /// <summary>Gives back a tile a frame while there are more than the view needs.</summary>
    void Trim()
    {
        if (_tiles.Count <= _capacity) return;

        Tile? oldest = null;
        foreach (var tile in _tiles.Values)
            if (tile.LastUsed < _frame - 120 && (oldest is null || tile.LastUsed < oldest.LastUsed)) oldest = tile;
        if (oldest is null) return;

        _tiles.Remove(oldest.Key);
        oldest.Texture.Dispose();
    }

    /// <summary>Once a frame, drawn or not (render thread): with the map closed for a while, the tiles' memory goes back, and what was read of
    /// the ground with it (so the next opening also sees ground a mod has reshaped since).</summary>
    public void Idle()
    {
        if (_tiles.Count == 0 || Stopwatch.GetTimestamp() - _lastDraw < (long)(IdleSeconds * Stopwatch.Frequency)) return;

        if (!Monitor.TryEnter(_gate)) return;

        _wanted.Clear();
        Array.Fill(_warm, -1);
        Monitor.Exit(_gate);
        foreach (var tile in _tiles.Values) tile.Texture.Dispose();
        _tiles.Clear();
        _heights?.Clear();
        _tints?.Clear();
    }

    #endregion

    #region For the console

    /// <summary>The figures since the last call, one line.</summary>
    public string Stats()
    {
        double ms = 1000.0 / Stopwatch.Frequency;
        long tileBytes = _tiles.Count * (long)(TopBytes + HalfBytes);
        string text = $"tiles {_tiles.Count} (most {_mostTiles}, room {_capacity}), gpu {(_base is null ? 0 : _baseBytes) / 1048576.0:0.0} MB map + "
            + $"{tileBytes / 1048576.0:0.0} MB tiles (most {_mostTiles * (long)(TopBytes + HalfBytes) / 1048576.0:0.0}); made {_makes}, "
            + $"{(_makes == 0 ? 0 : _makeTicks * ms / _makes):0.0} ms each (of it reading heights {(_makes == 0 ? 0 : _heightTicks * ms / _makes):0.0}, tint {(_makes == 0 ? 0 : _tintTicks * ms / _makes):0.0}), slowest {_slowestMake * ms:0.0}; uploaded {_uploads} "
            + $"({_uploadedBytes / 1048576.0:0.0} MB); tile-frames drawn before the tile was made {_holes}; "
            + $"draw {(_draws == 0 ? 0 : _drawTicks * ms / _draws):0.000} ms a frame, longest {_slowestDraw * ms:0.00}; workers {_workers?.Length ?? 0}; "
            + $"garbage collections {GC.CollectionCount(0) - _gc0}, full {GC.CollectionCount(2) - _gc2}, paused {(GC.GetTotalPauseDuration() - _gcPause).TotalMilliseconds:0.0} ms";
        (_gc0, _gc2, _gcPause) = (GC.CollectionCount(0), GC.CollectionCount(2), GC.GetTotalPauseDuration());
        (_makeTicks, _heightTicks, _tintTicks, _slowestMake, _slowestDraw, _drawTicks, _uploadedBytes, _makes, _uploads, _mostTiles, _holes, _draws) =
            (0, 0, 0, 0, 0, 0, 0, 0, 0, _tiles.Count, 0, 0);
        return text;
    }

    /// <summary>Another mipmap bias for the game's map, to compare (render thread).</summary>
    public string Bias(float bias)
    {
        _baseBias = bias;
        if (_base is not null && _gpu is not null)
            _baseSampled = new SampledTexture(_gpu.Samplers.Get(_sampler.Desc with { LodBias = bias }), _base.View());
        return $"bias {bias}";
    }

    /// <summary>Makes one tile now and writes its two levels as PNG files (for checking the maths against tools/ref.py).</summary>
    public string Dump(int level, int tx, int ty, string path)
    {
        if (_maker is null) return "open the map first";

        byte[] top = new byte[TopBytes], half = new byte[HalfBytes];
        _maker.Make(level, tx, ty, new TileMaker.Scratch(), top, half);
        PngWriter.Write(path + ".top.png", Side, Side, top);
        PngWriter.Write(path + ".half.png", HalfSide, HalfSide, half);
        return $"wrote {path}.top.png and .half.png";
    }

    #endregion
}

/// <summary>
/// The ground's height samples, read through the mod API in blocks and kept for the last few. The game reads a whole row of the world (16385
/// samples, with its repairs and patches) for every row asked, so a block as wide as the view and shared by the tiles along it costs a fraction
/// of a read per tile. Worker threads.
/// </summary>
sealed class HeightCache(ModTerrain terrain)
{
    /// <summary>A block's columns and rows (powers of two), blocks kept (1 MB each), and the last sample's index.</summary>
    const int Columns = 2048, Rows = 256, Kept = 24, Last = 16384;

    sealed class Block
    {
        public ushort[]? Samples;
        public long Stamp;
    }

    readonly Dictionary<int, Block> _blocks = [];
    long _clock;

    /// <summary>As ModTerrain.ReadSamples, into <paramref name="raw"/>: columns x rows samples from (column0, row0), row-major, the edge's
    /// samples repeated outside.</summary>
    public void Read(int column0, int row0, int columns, int rows, ushort[] raw)
    {
        int key = -1;
        ushort[] block = [];
        for (int j = 0; j < rows; j++)
        {
            int r = Math.Clamp(row0 + j, 0, Last), at = j * columns;
            for (int i = 0; i < columns;)
            {
                int c = Math.Clamp(column0 + i, 0, Last), k = r / Rows * 64 + c / Columns;
                if (k != key) (key, block) = (k, Get(k));
                int from = r % Rows * Columns + c % Columns;

                // The run within this block; outside the world one sample at a time (the edge's, repeated).
                int run = column0 + i < 0 || column0 + i >= Last ? 1 : Math.Min(columns - i, Math.Min(Columns - c % Columns, Last - c));
                Array.Copy(block, from, raw, at + i, run);
                i += run;
            }
        }
    }

    ushort[] Get(int key)
    {
        Block? block;
        lock (_blocks)
        {
            if (!_blocks.TryGetValue(key, out block))
            {
                if (_blocks.Count >= Kept)
                {
                    int oldest = -1;
                    long stamp = long.MaxValue;
                    foreach (var (k, b) in _blocks)
                        if (b.Stamp < stamp) (oldest, stamp) = (k, b.Stamp);
                    _blocks.Remove(oldest);
                }

                _blocks[key] = block = new Block();
            }

            block.Stamp = ++_clock;
        }

        lock (block) return block.Samples ??= terrain.ReadSamples(key % 64 * Columns, key / 64 * Rows, Columns, Rows);
    }

    public void Clear()
    {
        lock (_blocks) _blocks.Clear();
    }
}

/// <summary>
/// The brightness of the game's ground tint tiles (<c>overlaymaps/colour.X.Y.png</c>, 2048 pixels each, 8 x 8 of them), read when a tile maker
/// first asks (or ahead of it, <see cref="MapPicture.Warm"/>) and kept for the last few. Worker threads.
/// </summary>
sealed class TintCache(ModContext context)
{
    const int Kept = 12, Size = 2048;

    sealed class Entry
    {
        public bool Loaded;
        public byte[]? Brightness;
        public long Stamp;
    }

    readonly Dictionary<int, Entry> _entries = [];
    long _clock;

    public byte[]? Get(int x, int y)
    {
        int key = y * TerrainMaps.OverlayTiles + x;
        Entry? entry;
        lock (_entries)
        {
            if (!_entries.TryGetValue(key, out entry))
            {
                if (_entries.Count >= Kept)
                {
                    int oldest = -1;
                    long stamp = long.MaxValue;
                    foreach (var (k, e) in _entries)
                        if (e.Stamp < stamp) (oldest, stamp) = (k, e.Stamp);
                    _entries.Remove(oldest);
                }

                _entries[key] = entry = new Entry();
            }

            entry.Stamp = ++_clock;
        }

        lock (entry)
        {
            if (!entry.Loaded)
            {
                entry.Brightness = Load(x, y);
                entry.Loaded = true;
            }

            return entry.Brightness;
        }
    }

    /// <summary>Whether tile <paramref name="key"/> (y * 8 + x) is here or being read.</summary>
    public bool Known(int key)
    {
        lock (_entries) return _entries.ContainsKey(key);
    }

    public void Clear()
    {
        lock (_entries) _entries.Clear();
    }

    /// <summary>A tile's brightness (0.299 R + 0.587 G + 0.114 B in 8 bits), or null when the install has no such file of that size. Throws
    /// before a world has started (the install is not known yet), so that the tile is tried again.</summary>
    byte[]? Load(int x, int y)
    {
        var install = context.Terrain._host.Install ?? throw new InvalidOperationException("no world yet");
        string path = TerrainMaps.OverlayTile(install, "colour", x, y);
        if (!File.Exists(path)) return null;

        if (TintPng.Brightness(path, Size) is { } read) return read;

        // Not the kind of PNG the game ships: the game's loader reads any.
        var image = TextureLoader.LoadImageFile(path);
        if (image.Width != Size || image.Height != Size) return null;

        var rgba = MemoryMarshal.Cast<byte, uint>(image.Pixels.AsSpan());
        var brightness = new byte[Size * Size];
        for (int i = 0; i < brightness.Length; i++)
        {
            uint p = rgba[i];
            brightness[i] = (byte)((77 * (p & 255) + 150 * (p >> 8 & 255) + 29 * (p >> 16 & 255) + 128) >> 8);
        }

        return brightness;
    }
}
