using Foreman.Work;
using Meitou.Simulation;
using Meitou.Simulation.Player;
using Meitou.Simulation.Production;

namespace Foreman.Core;

/// <summary>
/// A part of the simulation side. One object per world. Everything here runs on the tick's thread in a serial phase and follows the determinism rules
/// (Meitou's wiki, Writing-code-mods): no wall clock, no System.Random, no unordered enumeration, no files. State that decides anything later goes in
/// <see cref="Write"/>, whose bytes are also what is hashed.
/// </summary>
interface IPart
{
    /// <summary>Raise it when <see cref="Write"/> changes; <see cref="Read"/> gets the one the save was made with.</summary>
    int Version { get; }
    /// <summary>During a save: read <see cref="CharacterCold.LastingId"/>, never ask for an id.</summary>
    void Write(BinaryWriter w);
    /// <summary>Before the world is ready: keep lasting ids and building ids, look nobody up yet.</summary>
    void Read(BinaryReader r, int version);
}

/// <summary>The work side: who works where. Implemented in Work/.</summary>
interface IWork : IPart
{
    /// <summary>The first row of the grid for someone just taken over, one value per <see cref="Category"/>. Also runs while paused: only read.</summary>
    byte[] FirstFill(World world, Worker worker);

    /// <summary>
    /// The rows of the grid Optimize would give <paramref name="people"/>, by lasting id (<see cref="Priority"/> per <see cref="Category"/>). Also runs
    /// while paused: only read. Cells in <see cref="Person.Kept"/> come back as they are.
    /// </summary>
    /// <param name="keep">For a look by itself: who has a 1 now keeps it unless someone is clearly better, so numbers do not flip with every level.</param>
    IReadOnlyDictionary<ulong, byte[]> Optimize(World world, Crew crew, IReadOnlyList<Worker> people, bool keep);

    /// <summary>
    /// Every <see cref="ForemanSystem.StepTicks"/> ticks for each clan with a ticked squad, never while paused. Plans when <see cref="ClanState.WorkDue"/>
    /// is set (and clears it) or by its own cadence, and writes lists with <see cref="Worker.SetJobs"/> only.
    /// </summary>
    void Step(World world, Crew crew);

    /// <summary>
    /// The Guard column, every step and before the parts' own: sounds the alarm, shares out the turrets and puts the turret job on top of the lists
    /// of those at one or called to one, or takes it off.
    /// </summary>
    /// <param name="drop">Ends the errand of someone who is wanted at a turret.</param>
    void Watch(World world, Crew crew, Action<Worker> drop);

    /// <summary>For the window: the name of the turret they are at or called to (""), whether the alarm rings at their outpost, and whether they are
    /// a 1 for whom there is no turret. Called while publishing.</summary>
    (string Turret, bool Alarm, bool NoTurret) PostOf(World world, Worker worker);

    /// <summary>The base's stations for the window, as the last <see cref="Step"/> left them. Called while publishing: return a kept list.
    /// The settings in it need not be fresh, the core puts the present ones in.</summary>
    IReadOnlyList<StationRow> Stations(Crew crew);

    /// <summary>What holds the work up and who stands without work for it, as the last plan found them. Also read while publishing.</summary>
    IReadOnlyList<Holdup> Holdups(Crew crew);
    IdleWhy Idle(Crew crew, ulong lasting);

    /// <summary>The column a station's work belongs to; null: no station.</summary>
    Category? KindOf(World world, string site);

    /// <summary>The base as cleaning up sees it. Reads it anew: ask once per step at most.</summary>
    Ground GroundOf(World world, Crew crew);

    /// <summary>A storage outside the walls, where only those go by themselves who may leave them (<see cref="Worker.Leaves"/>); as the last plan found
    /// it, saved with it.</summary>
    bool Outside(Crew crew, string site);
}

/// <summary>The gear side: outfits and trips to storage. Implemented in Gear/.</summary>
interface IGear : IPart
{
    /// <summary>As <see cref="IWork.Step"/>, with <see cref="ClanState.GearDue"/>; runs before the work side. Trips move on here too.</summary>
    void Step(World world, Crew crew);

    /// <summary>Equip now, also while paused: only note who is due, the trips start in <see cref="Step"/>.</summary>
    void EquipNow(World world, Crew crew, IReadOnlyList<Worker> people);

    /// <summary>
    /// The person is leaving Foreman's hands (unticked, excluded, moved, released), also while paused: drop their trip and take back its order. Their
    /// claim ends and their own jobs come back right after.
    /// </summary>
    void Abandon(World world, Worker worker);

    /// <summary>They are wanted at a turret: a trip of theirs ends there, to be taken up again when they are free.</summary>
    void Alarm(World world, Worker worker);

    /// <summary>A player pressed Stop on them, also while paused: a trip of theirs ends there.</summary>
    void Stopped(World world, Worker worker);

    /// <summary>A player told them to stay inside the walls, also while paused: a trip of theirs to a storage outside ends there.</summary>
    void Stays(World world, Crew crew, Worker worker);

    /// <summary>The short note in the person's row. Called while publishing.</summary>
    string Note(Worker worker);
    /// <summary>The storages of the base and what outfits could take from them. Called while publishing: return kept lists.</summary>
    IReadOnlyList<StoreRow> Stores(World world, Crew crew);
    IReadOnlyList<StockRow> Stock(Crew crew);
}

/// <summary>The clean-up side: strips dead enemies at the outposts and burns them. Implemented in Clean/. It claims people as the gear side does.</summary>
interface IClean : IPart
{
    /// <summary>As <see cref="IWork.Step"/>; runs after the gear side and before the work side.</summary>
    void Step(World world, Crew crew);
    /// <summary>As <see cref="IGear.Abandon"/>. What they hold stays with them.</summary>
    void Abandon(World world, Worker worker);
    /// <summary>As <see cref="IGear.Alarm"/>. What they hold stays listed, to be put away.</summary>
    void Alarm(World world, Worker worker);
    /// <summary>As <see cref="IGear.Stopped"/>.</summary>
    void Stopped(World world, Worker worker);
    /// <summary>As <see cref="IGear.Stays"/>: a trip of theirs that leads outside ends. What they hold stays listed, to be put away.</summary>
    void Stays(World world, Crew crew, Worker worker);
    /// <summary>The short note in the person's row. Called while publishing.</summary>
    string Note(Worker worker);
}

/// <summary>
/// Someone Foreman manages: in a ticked squad, not excluded, alive, here (neither offline nor suspended), not an animal. Good for the step it was handed
/// out in; keep <see cref="Lasting"/>, not the worker.
/// </summary>
sealed class Worker(int slot, CharacterId id, CharacterCold cold, ulong lasting, Person data)
{
    public int Slot => slot;
    public CharacterId Id => id;
    public CharacterCold Cold => cold;
    /// <summary>The lasting id: the key for anything that is kept.</summary>
    public ulong Lasting => lasting;
    public Person Data => data;

    /// <summary>May leave the walls for their work. Not yet settled counts as staying.</summary>
    public bool Leaves => data.Walls == WallRule.Leave;

    public byte PriorityOf(Category category) => data.Priorities is { } grid ? grid[(int)category] : Priority.Off;

    /// <summary>At a turret, or called to one (<see cref="Person.Posted"/>): no errand starts for them.</summary>
    public bool Guarding => data.Posted.Length > 0;

    #region Errands

    /// <summary>
    /// Whether the gear or the clean-up side has them now. The work side leaves such a person alone: no new job list, and the station they had stays theirs.
    /// </summary>
    public bool Claimed(World world) => data.ClaimedUntil > world.GameHours;

    /// <summary>
    /// Takes them for an errand of at most <paramref name="hours"/> game hours; past that they are free again by themselves, so a lost trip never keeps
    /// anyone from work. Their jobs wait behind the errand's order (orders come first) and go on by themselves after it.
    /// </summary>
    public void Claim(World world, double hours) => data.ClaimedUntil = world.GameHours + hours;

    public void EndClaim() => data.ClaimedUntil = 0;

    #endregion

    /// <summary>
    /// Gives them this job list, in this order, no job twice. A job they keep is not disturbed, the one they are at included (<see cref="JobWriter"/>).
    /// False when nothing had to change or they are on an errand (the plan is then due again after it).
    /// </summary>
    public bool SetJobs(World world, IReadOnlyList<PermaJob> wanted)
    {
        if (Claimed(world) || data.Original is not { } original) return false;

        // The game turns the switch on with every job given (PermaJobs.Add). Here once: a player who turns it off later wants them to rest.
        if (!original.Written)
        {
            original.Written = true;
            if (!Orders.Has(cold, CharacterOrders.Jobs))
            {
                original.SwitchedOn = true;
                original.SwitchBefore = cold.Orders & Roster.Switches;
                Orders.SetJobs(cold, true);
            }
        }
        return JobWriter.Write(world, slot, cold, wanted);
    }
}

/// <summary>A clan's workers, by lasting id, with its settings.</summary>
sealed class Crew(string clan, PlayerFaction faction, ClanState state, IReadOnlyList<Worker> workers)
{
    /// <summary>The faction's record id: the key for anything a part keeps per clan.</summary>
    public string Clan => clan;
    public PlayerFaction Faction => faction;
    public ClanState State => state;
    public IReadOnlyList<Worker> Workers => workers;
    public Worker? Find(ulong lasting) => workers.FirstOrDefault(w => w.Lasting == lasting);
}
