using System.Buffers.Binary;
using System.IO.Compression;

namespace Atlas;

/// <summary>
/// Reads a ground tint tile (a PNG of 8-bit RGB or RGBA, not interlaced) straight to its brightness, a row at a time. The game's image loader
/// would do, but it holds the whole file, the whole decoded picture and its own working copy at once (40 MB of large arrays for one tile) and
/// takes several times as long, and the map waits for these files. Worker threads.
/// </summary>
static class TintPng
{
    /// <summary>
    /// The brightness ((77 R + 150 G + 29 B + 128) >> 8) of the <paramref name="size"/> x <paramref name="size"/> picture at
    /// <paramref name="path"/>, row-major; null when the file is another kind of PNG or another size (the caller then asks the game's loader).
    /// </summary>
    public static byte[]? Brightness(string path, int size)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, FileOptions.SequentialScan);
        Span<byte> head = stackalloc byte[29];
        if (file.ReadAtLeast(head, head.Length, throwOnEndOfStream: false) < head.Length) return null;

        // Signature, then the IHDR chunk (up to its CRC): width, height, bit depth, colour type, compression, filter, interlace.
        if (BinaryPrimitives.ReadUInt64BigEndian(head) != 0x89504E470D0A1A0A || BinaryPrimitives.ReadUInt32BigEndian(head[12..]) != 0x49484452) return null;

        int width = BinaryPrimitives.ReadInt32BigEndian(head[16..]), height = BinaryPrimitives.ReadInt32BigEndian(head[20..]);
        int channels = head[25] switch { 2 => 3, 6 => 4, _ => 0 };
        if (width != size || height != size || head[24] != 8 || channels == 0 || head[26] != 0 || head[27] != 0 || head[28] != 0) return null;

        var brightness = new byte[size * size];
        int stride = width * channels;
        byte[] row = new byte[stride + 1], before = new byte[stride + 1];
        using var data = new ZLibStream(new Idat(file), CompressionMode.Decompress);
        for (int y = 0; y < height; y++)
        {
            data.ReadExactly(row);
            Unfilter(row[0], row.AsSpan(1), before.AsSpan(1), channels);
            var to = brightness.AsSpan(y * width, width);
            for (int x = 0, i = 1; x < to.Length; x++, i += channels)
                to[x] = (byte)((77 * row[i] + 150 * row[i + 1] + 29 * row[i + 2] + 128) >> 8);
            (row, before) = (before, row);
        }

        return brightness;
    }

    /// <summary>Undoes a row's PNG filter in place; <paramref name="up"/> is the row above, unfiltered (zeros for the first).</summary>
    static void Unfilter(byte filter, Span<byte> row, ReadOnlySpan<byte> up, int bpp)
    {
        int n = row.Length;
        switch (filter)
        {
            case 0:
                break;
            case 1:
                for (int i = bpp; i < n; i++) row[i] += row[i - bpp];
                break;
            case 2:
                for (int i = 0; i < n; i++) row[i] += up[i];
                break;
            case 3:
                for (int i = 0; i < bpp; i++) row[i] += (byte)(up[i] >> 1);
                for (int i = bpp; i < n; i++) row[i] += (byte)((row[i - bpp] + up[i]) >> 1);
                break;
            case 4:
                for (int i = 0; i < bpp; i++) row[i] += up[i];
                for (int i = bpp; i < n; i++)
                {
                    int a = row[i - bpp], b = up[i], c = up[i - bpp];
                    int pa = Math.Abs(b - c), pb = Math.Abs(a - c), pc = Math.Abs(a + b - 2 * c);
                    row[i] += (byte)(pa <= pb && pa <= pc ? a : pb <= pc ? b : c);
                }

                break;
            default:
                throw new InvalidDataException($"PNG row filter {filter}");
        }
    }

    /// <summary>The PNG's IDAT chunks as one stream (the compressed picture); starts with the file at the IHDR chunk's CRC.</summary>
    sealed class Idat(Stream file) : Stream
    {
        int _left;
        bool _ended;

        public override int Read(Span<byte> buffer)
        {
            Span<byte> header = stackalloc byte[8];
            while (_left == 0 && !_ended)
            {
                // Past the last chunk's CRC to the next chunk's length and type; chunks that are not IDAT are skipped, IEND ends it.
                file.Seek(4, SeekOrigin.Current);
                if (file.ReadAtLeast(header, 8, throwOnEndOfStream: false) < 8) _ended = true;
                else
                {
                    int length = BinaryPrimitives.ReadInt32BigEndian(header);
                    uint type = BinaryPrimitives.ReadUInt32BigEndian(header[4..]);
                    if (type == 0x49444154) _left = length;
                    else if (type == 0x49454E44 || length < 0) _ended = true;
                    else file.Seek(length, SeekOrigin.Current);
                }
            }

            if (_left == 0) return 0;

            int read = file.Read(buffer[..Math.Min(buffer.Length, _left)]);
            if (read == 0) _ended = true;
            _left -= read;
            return read;
        }

        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
