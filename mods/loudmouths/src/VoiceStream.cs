using Meitou.Game.Audio;

namespace Loudmouths;

/// <summary>
/// One shout as it plays. The audio thread reads it; the frame thread sets its targets, and it glides to them so nothing clicks.
/// </summary>
public sealed class VoiceStream(float[] samples, float pitch) : ISampleStream
{
    const float Rate = VoicePack.Rate;

    /// <summary>
    /// The room echo: comb filters of these lengths (samples; about 23 to 33 ms, a hut's walls) into two all-passes.
    /// </summary>
    static readonly int[] CombLengths = [1117, 1277, 1423, 1601], PassLengths = [241, 83];
    const float CombFeedback = 0.72f, PassGain = 0.6f, Damping = 0.35f;

    readonly float[][] _combs = [.. CombLengths.Select(n => new float[n])], _passes = [.. PassLengths.Select(n => new float[n])];
    readonly float[] _damped = new float[CombLengths.Length];
    readonly int[] _combAt = new int[CombLengths.Length], _passAt = new int[PassLengths.Length];

    double _at;
    float _gain = -1, _speed = -1, _room = -1, _wall = -1, _low1, _low2, _tail;
    volatile float _gainTo = 1, _speedTo = 1, _roomTo, _wallTo;
    volatile bool _finished;

    /// <summary>
    /// The loudness (distance and settings), 1 = as recorded.
    /// </summary>
    public float Gain { set => _gainTo = value; }
    /// <summary>
    /// The game's speed: the voice runs, and rises in pitch, with it. 0 holds it where it is.
    /// </summary>
    public float Speed { set => _speedTo = value; }
    /// <summary>
    /// How much room echo, 0 to 1.
    /// </summary>
    public float Room { set => _roomTo = value; }
    /// <summary>
    /// How much of a wall is between, 0 to 1: duller and quieter.
    /// </summary>
    public float Wall { set => _wallTo = value; }

    /// <summary>
    /// All said, and its echo gone.
    /// </summary>
    public bool Finished => _finished;

    public void Read(Span<float> buffer)
    {
        float speedTo = _speedTo, gainTo = _gainTo, roomTo = _roomTo, wallTo = _wallTo;
        if (_gain < 0) (_gain, _speed, _room, _wall) = (gainTo, speedTo, roomTo, wallTo);

        // Paused: silent and in place. (The game mutes effects while paused; this keeps the shout from running on unheard.)
        if (speedTo <= 0 || _finished)
        {
            buffer.Clear();
            return;
        }

        for (int i = 0; i < buffer.Length; i++)
        {
            // Glides of about 40 ms (loudness, speed) and 150 ms (room and wall: walking through a door).
            _gain += (gainTo - _gain) * 0.0005f;
            _speed += (speedTo - _speed) * 0.0005f;
            _room += (roomTo - _room) * 0.00014f;
            _wall += (wallTo - _wall) * 0.00014f;

            float x = 0;
            int n = (int)_at;
            if (n + 1 < samples.Length)
            {
                float f = (float)(_at - n);
                x = samples[n] + (samples[n + 1] - samples[n]) * f;
                _at += pitch * _speed;
            }
            else if ((_tail += 1) > (_room > 0.01f ? 0.6f : 0.02f) * Rate)
            {
                _finished = true;
                buffer[i..].Clear();
                return;
            }

            float y = x + Echo(x) * _room;

            // The wall: two one-pole low-passes at about 650 Hz, mixed in by how much of a wall there is.
            _low1 += (y - _low1) * 0.082f;
            _low2 += (_low1 - _low2) * 0.082f;
            y += (_low2 * 0.8f - y) * _wall;
            buffer[i] = Math.Clamp(y * _gain, -1, 1);
        }
    }

    float Echo(float x)
    {
        float sum = 0;
        for (int c = 0; c < _combs.Length; c++)
        {
            float[] line = _combs[c];
            float old = line[_combAt[c]];
            _damped[c] = old + (_damped[c] - old) * Damping;
            line[_combAt[c]] = x + _damped[c] * CombFeedback;
            if (++_combAt[c] == line.Length) _combAt[c] = 0;
            sum += old;
        }

        sum *= 0.25f;
        for (int p = 0; p < _passes.Length; p++)
        {
            float[] line = _passes[p];
            float old = line[_passAt[p]], v = sum + old * PassGain;
            line[_passAt[p]] = v;
            if (++_passAt[p] == line.Length) _passAt[p] = 0;
            sum = old - v * PassGain;
        }

        return sum;
    }
}
