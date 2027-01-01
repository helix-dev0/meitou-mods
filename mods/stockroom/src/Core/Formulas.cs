using Meitou.Data.Gameplay.Construction;
using Meitou.Simulation;
using Meitou.Simulation.Production;

namespace Stockroom.Core;

/// <summary>The most a machine makes a day, and what holds it up: the game's own rules (ProductionSystem.ProduceStep, CraftStep, FarmTick,
/// HarvestStep), read and never written.</summary>
static class Formulas
{
    /// <summary>Game seconds per game hour (World.SecondsPerGameHour).</summary>
    public const float HourSeconds = (float)World.SecondsPerGameHour;

    /// <summary>A new crop's plants start up to this far below 0 (ProductionSystem.Replant), and it ripens with the last of them.</summary>
    const float Sown = 0.2f;

    /// <summary>Every spot filled by workers of skill factor 1, power and supplies never short. A furnace makes what is put in: 0.</summary>
    public static float MostPerDay(World world, ProductionSystem production, Machine m, int owner)
    {
        var data = m.Data;
        if (data.IsFurnace) return 0;
        int spots = Math.Max(1, data.MaxOperators);
        float speed = production._constants.ProductionSpeed;
        if (data.Farm is { } farm) return m.Farm is { } crop ? Farm(m, farm, crop.Plants.Length, speed, spots) : 0;

        // One worker's work a second: Data.Rate is already divided by the spots of a machine with several.
        float rate = data.Rate * m.Health * world.Players.UpgradeOf(data.Id, owner).ProductionMult * speed * production.Settings.ProductionOption * spots;
        if (data.Craft is not null)
            return m.Craft?.NextCraft is { Seconds: > 0 } job ? rate * MachineData.DaySeconds / job.Seconds : 0;
        return m.Output is null ? 0 : m.Yield * rate * MachineData.DaySeconds;
    }

    static float Farm(Machine m, FarmData farm, int plants, float speed, int spots)
    {
        if (plants <= 0 || m.Yield <= 0 || m.Health <= 0 || farm.HarvestRate <= 0 || speed <= 0) return 0;

        // At farming 50 the skill's share of a roll is 1.25, cut to 1 before the crop match and the fertility (ProductionSystem.PlantYield).
        float chance = Math.Clamp(m.CropMatch * m.Yield, 0, 1);
        float per = farm.OutputPerPlant > 0 ? MathF.Ceiling(farm.OutputPerPlant) * chance + (farm.OutputPerPlant - (int)farm.OutputPerPlant) : 0;
        float growing = (1 + Sown * plants / (plants + 1)) * farm.GrowthTime / m.Yield;
        if (m.Data.IsConsumer) growing /= m.Health;    // a farm that uses power grows at its health
        float harvest = plants / (farm.HarvestRate * speed * m.Health * spots);
        return plants * per / (growing / 24 + harvest);
    }

    /// <summary>Units of an input a day at a farm: it draws water all the time, ripe or growing (ProductionSystem.DrawWater).</summary>
    public static float WaterPerDay(Machine m) => m.WaterRate * MachineData.DaySeconds;

    /// <summary>The first that applies, in the enum's order; with what is lacking.</summary>
    public static (Holdup, string) Holds(World world, ProductionSystem production, Machine m)
    {
        var data = m.Data;
        var farm = m.Farm;
        var job = m.Craft?.NextCraft;
        if (data.Output is null && data.Craft is null && farm is null && data.Inputs.Count == 0) return (Holdup.None, "");

        if (m.Broken || m.Health <= 0) return (Holdup.Broken, "");
        if (data.IsConsumer && (!m.PowerOn || m.Power <= 0 || !production.MachinePowered(world, m))) return (Holdup.NoPower, "");

        if (farm is not null ? farm.Status == FarmStatus.OutputFull || m.Output is { Full: true }
            : m.Craft is { } bench ? job is not null && ProductionSystem.OutputFull(bench, job.Option)
            : m.Output is { } output && (output.Full || data.IsFurnace && m.Status == 1)) return (Holdup.Full, "");

        if (farm is not null)
        {
            // A ripe crop is harvested without water.
            if (farm.Status == FarmStatus.NoWater && farm.Growth < 1 && m.Inputs.Length > 0) return (Holdup.Lacks, m.Inputs[0].Item);
        }
        else
        {
            // How much of one unit of the output (or of the craft in hand) is still to do.
            float left = job is not null ? 1 - job.Progress : m.Output is { } made ? 1 - made.Progress : 0;
            foreach (var input in m.Inputs)
            {
                if (input.Idle || input.Rate <= 0) continue;
                bool makes = job is not null || m.Craft is null && m.Output is not null;
                if (makes ? input.Level + input.Count < input.Rate * left - 0.001f : input.Count == 0 && input.Level <= 0.001f)
                    return (Holdup.Lacks, input.Item);
            }
        }

        if (m.Craft is not null && job is null) return (Holdup.NoOrder, "");
        if (farm is not null && data.Farm is { } crop)
        {
            bool work = farm.Growth >= 1 || farm.Death >= crop.DeathThreshold;
            if (!work) return (Holdup.Growing, "");
            if (m.Operators == 0) return (Holdup.Ripe, "");
        }
        if (Spots(m) > 0 && m.Operators == 0) return (Holdup.Nobody, "");
        return (Holdup.None, "");
    }

    /// <summary>0: it runs by itself.</summary>
    public static int Spots(Machine m) => m.Data.IsAutomatic || m.Data.Unattended ? 0 : m.Data.MaxOperators;
}
