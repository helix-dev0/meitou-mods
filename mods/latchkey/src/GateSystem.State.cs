using Meitou.Simulation;

namespace Latchkey;

/// <summary>What of the gates is hashed and saved. Walkers are not saved: after a load a gate waits only for those who ask for their way again.</summary>
sealed partial class GateSystem
{
    const int Version = 1;

    public void Hash(ref StateHasher hasher)
    {
        hasher.Add(_open.Count);
        foreach (var (id, gate) in _open)
        {
            hasher.Add(Rng.StableHash(id));
            hasher.Add((int)gate.By);
            hasher.Add(gate.Age);
            hasher.Add(gate.ClearFor);
        }
        hasher.Add(_alarm.Count);
        foreach (var (id, left) in _alarm)
        {
            hasher.Add(Rng.StableHash(id));
            hasher.Add(left);
            hasher.Add(_warned.Contains(id));
        }
        hasher.Add(_walkers.Count);
        foreach (var (id, walkers) in _walkers)
        {
            hasher.Add(Rng.StableHash(id));
            foreach (var (slot, (generation, side)) in walkers)
            {
                hasher.Add(slot);
                hasher.Add(generation);
                hasher.Add(side);
            }
        }
    }

    public void Write(Stream stream)
    {
        using var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        w.Write(Version);
        w.Write(_open.Count);
        foreach (var (id, gate) in _open)
        {
            w.Write(id);
            w.Write((byte)gate.By);
            w.Write(gate.Age);
            w.Write(gate.ClearFor);
        }
    }

    public void Read(Stream stream)
    {
        using var r = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
        if (r.ReadInt32() != Version) return;
        for (int left = r.ReadInt32(); left > 0; left--)
            _open[r.ReadString()] = new OpenGate { By = (OpenedBy)r.ReadByte(), Age = r.ReadSingle(), ClearFor = r.ReadSingle() };
    }
}
