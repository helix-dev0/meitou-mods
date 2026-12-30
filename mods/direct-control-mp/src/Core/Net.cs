using System.Numerics;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace Meitou.DirectControl;

/// <summary>
/// MP fork: the mod's commands and its snapshot extra cross between a joined player's game and the server (docs/modding.md "Networked commands",
/// "Networked snapshot extras", API 9). Without this a joined player's commands never leave the machine, and its game has no local world for the
/// original to read, so direct control switched itself off at once.
/// </summary>
static class Net
{
    public static void Register(ModContext context)
    {
        context.RegisterCommand("control", new ControlCodec(), (w, c) => ControlSystem.Allow(w, c));
        context.RegisterCommand("steer", new SteerCodec(), (w, c) => ControlSystem.Allow(w, c));
        context.RegisterCommand("press", new PressCodec(), (w, c) => ControlSystem.Allow(w, c));
        context.RegisterCommand("stance", new StanceCodec(), (w, c) => ControlSystem.Allow(w, c));
        context.RegisterCommand("swap", new SwapCodec(), (w, c) => ControlSystem.Allow(w, c));
        context.RegisterSnapshotExtra("drivers", new ViewsCodec());
    }

    static void Write(BinaryWriter w, CharacterId id)
    {
        w.Write(id.Slot);
        w.Write(id.Generation);
    }

    static CharacterId ReadId(BinaryReader r) => new(r.ReadInt32(), r.ReadInt32());

    sealed class ControlCodec : ICommandCodec<ControlCommand>
    {
        public void Write(BinaryWriter w, ControlCommand c)
        {
            Net.Write(w, c.Character);
            w.Write(c.Manual);
            var t = c.Tuning;
            foreach (int ms in new[] { t.AttackWindowMs, t.AttackApproachMs, t.AttackRecoveryMs, t.BlockCooldownMs, t.PerfectBlockWindowMs,
                         t.PerfectBlockRewardMs, t.DodgeWindowMs, t.DodgeCooldownMs, t.DodgeRecoveryMs })
                w.Write(ms);
            w.Write(t.DodgeSkillBonus);
            w.Write(t.AiBlocks);
            w.Write(t.AiDodges);
            w.Write(t.SpeedCap);
            w.Write(t.SpeedMult);
            w.Write(t.Directional);
            w.Write(c.Take);
        }

        public ControlCommand Read(BinaryReader r, long tick)
        {
            var id = ReadId(r);
            bool manual = r.ReadBoolean();
            var ms = new int[9];
            for (int k = 0; k < ms.Length; k++) ms[k] = r.ReadInt32();
            var t = new Tuning(ms[0], ms[1], ms[2], ms[3], ms[4], ms[5], ms[6], ms[7], ms[8], r.ReadSingle(), r.ReadBoolean(), r.ReadBoolean(),
                r.ReadBoolean(), r.ReadSingle(), r.ReadBoolean());
            return new ControlCommand(id, manual, t, r.ReadBoolean()) { Tick = tick };
        }
    }

    sealed class SteerCodec : ICommandCodec<SteerCommand>
    {
        public void Write(BinaryWriter w, SteerCommand c)
        {
            Net.Write(w, c.Character);
            w.Write(c.Direction.X);
            w.Write(c.Direction.Y);
            w.Write(c.Mode.HasValue);
            w.Write(c.Mode ?? 0);
            w.Write(c.Face);
            w.Write(c.FaceYaw);
        }

        public SteerCommand Read(BinaryReader r, long tick)
        {
            var id = ReadId(r);
            var direction = new Vector2(r.ReadSingle(), r.ReadSingle());
            bool hasMode = r.ReadBoolean();
            byte mode = r.ReadByte();
            return new SteerCommand(id, direction, hasMode ? mode : null, r.ReadBoolean(), r.ReadSingle()) { Tick = tick };
        }
    }

    sealed class PressCodec : ICommandCodec<CombatPress>
    {
        public void Write(BinaryWriter w, CombatPress c)
        {
            Net.Write(w, c.Character);
            w.Write((byte)c.Kind);
            w.Write(c.Direction);
            w.Write(c.Approach);
            w.Write(c.Guard);
        }

        public CombatPress Read(BinaryReader r, long tick) =>
            new(ReadId(r), (PressKind)r.ReadByte(), r.ReadInt32(), r.ReadBoolean(), r.ReadBoolean()) { Tick = tick };
    }

    sealed class StanceCodec : ICommandCodec<StanceCommand>
    {
        public void Write(BinaryWriter w, StanceCommand c)
        {
            Net.Write(w, c.Character);
            w.Write(c.Sheathed);
        }

        public StanceCommand Read(BinaryReader r, long tick) => new(ReadId(r), r.ReadBoolean()) { Tick = tick };
    }

    sealed class SwapCodec : ICommandCodec<SwapWeaponCommand>
    {
        public void Write(BinaryWriter w, SwapWeaponCommand c) => Net.Write(w, c.Character);

        public SwapWeaponCommand Read(BinaryReader r, long tick) => new(ReadId(r)) { Tick = tick };
    }

    sealed class ViewsCodec : ISnapshotExtraCodec<DriverViews>
    {
        public void Write(BinaryWriter w, DriverViews extra)
        {
            w.Write(extra.Views.Count);
            foreach (var v in extra.Views)
            {
                Net.Write(w, v.Character);
                w.Write(v.RewardShown);
                w.Write(v.Stuck);
                w.Write(v.LastPerfect);
                w.Write(v.Seat);
            }
        }

        public DriverViews Read(BinaryReader r)
        {
            int n = r.ReadInt32();
            if (n is < 0 or > 1024) throw new InvalidDataException("bad driver count");

            var views = new DriverView[n];
            for (int k = 0; k < n; k++) views[k] = new DriverView(ReadId(r), r.ReadBoolean(), r.ReadBoolean(), r.ReadInt64(), r.ReadInt32());
            return new DriverViews(views);
        }
    }
}
