using System.Numerics;
using Foreman.Core;
using Foreman.Gear;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Carrying;
using Meitou.Simulation.Crime;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Items;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;

namespace Foreman.Clean;

/// <summary>What cleaning up reads from the world and does to it: bodies, what is on them, and where it goes.</summary>
sealed partial class Cleaner
{
    /// <summary>A severed limb (docs/game/buildings-production.md "Item furnace"): what haulers bring to an Item Furnace.</summary>
    const int LimbFunction = 17;
    /// <summary>Below this level a piece shows one of the two lowest grades (<see cref="Scores.Grade"/>).</summary>
    const int PoorLevel = 38;
    /// <summary>Game hours without a new piece after which a furnace Foreman fills is lit all the same.</summary>
    const double IdleHours = 12;

    /// <summary>
    /// Something on it goes somewhere now; something has no place; something only waits for a furnace to burn out; nothing is left that anybody would
    /// take.
    /// </summary>
    enum State { Dressed, Full, Waiting, Bare }

    #region Bodies

    /// <summary>The dead the clan may clear away: enemies whose looting is no crime. Not animals, nobody of a player's, nobody carried, in a bed or a cage.</summary>
    static List<int> Bodies(World world, CharacterCold looter)
    {
        var bodies = new List<int>();
        foreach (int slot in world.Characters.AnyBitSlots(ColdColumn.Posture, (byte)PostureBits.Dead))
            if (IsBody(world, slot) && CrimeSystem.LootAllowed(looter, world.Characters.Cold(slot)!) && !PlayerAt(world, slot)) bodies.Add(slot);
        return bodies;
    }

    static bool IsBody(World world, int slot) => world.Characters.Next[slot].Alive
        && world.Characters.Cold(slot) is { Medical.Dead: true, IsPlayer: false, Departed: false, InSomething: HeldState.None, Inventory: not null } body
        && CarrySystem.CanBeLifted(body) && !SquadRegistry.IsAnimal(body) && !world.Players.IsHuman(body.Faction);

    /// <summary>A player has the body's things open, is on the way to them, or holds one on the mouse.</summary>
    static bool PlayerAt(World world, int slot)
    {
        var id = world.Characters.IdOf(slot);
        return world.Players.Seats.Any(s => s.OpenLoot == id || s.OpeningLoot == id
            || s.Held is { From: var from } && from.Holder == ItemHolder.Character && from.Character == id);
    }

    static int BodySlot(World world, CleanTrip trip) =>
        trip.Body != 0 && world.Characters.TryResolveNext(world.LastingIds.Find(new LastingId(trip.Body)), out int slot) ? slot : -1;

    #endregion

    #region What is on them

    /// <summary>Everything a hand could take off them: what is in the backpack before the backpack. Nothing locked on, and no bag with something in it.</summary>
    static List<(Inventory Owner, ItemInstance Item)> Pieces(CharacterCold body)
    {
        var pieces = new List<(Inventory, ItemInstance)>();
        var own = body.Inventory!;
        if (own.Backpack?.Contents is { } bag)
            foreach (var item in bag.Items) pieces.Add((bag, item));
        foreach (var item in own.Items)
        {
            if (item.LockedOn) continue;
            if (InventoryCommands.LimbSlotOf(item.Section) is >= 0 and var limb
                ? body.Medical?.LimbPart(limb) is { Limb: LimbState.Replaced } part && part.ReplacementItem == item
                : InventoryCommands.IsMovableSection(item.Section)) pieces.Add((own, item));
        }
        return pieces;
    }

    State Look(World world, Crew crew, Worker worker, CharacterCold body, int home)
    {
        var state = State.Bare;
        foreach (var (owner, item) in Pieces(body))
        {
            if (PlayerSystem.BecomesCats(world, worker.Cold, item)) return State.Dressed;
            if (item.Contents is { Items.Count: > 0 } || Rubbish(world, crew, body, owner, item)) continue;
            if (PlaceFor(world, crew, worker, item, home, default, out bool waits) is not null) return State.Dressed;
            if (waits) state = state == State.Bare ? State.Waiting : state;
            else if (Keeps(world, crew, worker, item, home)) state = State.Full;
        }
        return state;
    }

    /// <summary>
    /// Whether a piece with no place now is waited for: gear always, other things when the outpost has a storage for them, one outside included, or
    /// whoever stays inside would burn what others can put away. The rest burns.
    /// </summary>
    bool Keeps(World world, Crew crew, Worker worker, ItemInstance item, int home) => IsGear(item) || Stores(world, crew, worker, item, home, true).Any();

    static bool IsGear(ItemInstance item) => item.Type is FcsRecordType.Weapon or FcsRecordType.Armour or FcsRecordType.Crossbow or FcsRecordType.LimbReplacement
        || item.Contents is not null;

    /// <summary>Whether their pack takes all, and any, of what there is to take off the body.</summary>
    (bool All, bool Any) Holds(World world, Crew crew, Worker worker, CharacterCold body, int home)
    {
        var pack = worker.Cold.Inventory!.Copy();
        var (all, any) = (true, false);
        foreach (var (owner, item) in Pieces(body))
        {
            if (item.Contents is { Items.Count: > 0 }) continue;
            bool cash = PlayerSystem.BecomesCats(world, worker.Cold, item);
            if (!cash && (Rubbish(world, crew, body, owner, item) || PlaceFor(world, crew, worker, item, home, default, out _) is null)) continue;
            if (cash || pack.Add(item.Copy())) any = true;
            else all = false;
        }
        return (all, any);
    }

    /// <summary>
    /// Everything there is a place for, off the body and into their pack, as much as fits; the number of pieces. What the game does around a player's own
    /// take (<c>CarrySystem.TakeLoot</c>) is done here too: money to the clan, the stolen mark, telling other mods, and how the body looks after.
    /// </summary>
    int Strip(World world, Crew crew, Worker worker, int slot, int home)
    {
        var (cold, own) = (worker.Cold, worker.Cold.Inventory!);
        var body = world.Characters.Cold(slot)!;
        var id = world.Characters.IdOf(slot);
        bool marks = CrimeSystem.MarksTheft(world, cold, body), worn = false;
        int pieces = 0;
        foreach (var (owner, item) in Pieces(body))
        {
            if (PlayerSystem.CashTaken(world, _data, cold, owner, item))
            {
                pieces++;
                continue;
            }
            if (item.Contents is { Items.Count: > 0 } || Rubbish(world, crew, body, owner, item) || PlaceFor(world, crew, worker, item, home, default, out _) is null) continue;

            var (mark, section, loot) = (item.Mark, item.Section, Loot.Of(item, 0));
            int limb = InventoryCommands.LimbSlotOf(section);
            if (marks && mark == StolenMark.None) item.Mark = StolenMark.Of(body, id);
            int moved = InventoryCommands.MoveUnits(owner, item, 0, own);
            if (owner.Items.Contains(item)) item.Mark = mark;      // what stays keeps its mark
            if (moved == 0) continue;

            pieces++;
            GoodsTakenObservers.Report(world, worker.Id, body.Faction, id, "", loot.Record, moved, caught: false);
            if (limb >= 0) body.Medical!.RemoveReplacement(limb);
            NpcRedress.Taken(world, cold, body, section);
            worn |= limb >= 0 || InventoryCommands.IsEquipmentSection(section);
            Hold(worker.Lasting, loot with { Count = moved });
        }
        if (worn) CharacterRefresh.Refresh(_data!, body, CharacterRefreshKind.Equipment);
        return pieces;
    }

    void Hold(ulong who, Loot loot)
    {
        if (!_state.Loads.TryGetValue(who, out var load)) _state.Loads[who] = load = [];
        int same = load.FindIndex(l => l with { Count = 0 } == loot with { Count = 0 });
        if (same < 0) load.Add(loot);
        else load[same] = loot with { Count = load[same].Count + loot.Count };
    }

    #endregion

    #region Where it goes

    /// <summary>
    /// The outpost's open storages for such a thing: those made for it, and the general ones. By hand it would also go into another kind's (a helmet in a
    /// crossbow locker), where nobody looks for it. Not one whose "Put priority" is Forbidden.
    /// </summary>
    IEnumerable<Machine> Stores(World world, Crew crew, Worker worker, ItemInstance item, int home, bool leaves) => At(world, crew).Stores(home, leaves)
        .Where(m => !crew.State.ClosedStores.Contains(m.Site)
            && (m.Data.Accepts(item.Record, item.Type) || m.Data.ItemTypeLimit == FcsRecordType.Item && m.Data.TakesByHand(item.Record, item.Type))
            && world.StorageRank(worker.Id, m.Site, StorageUse.Put, item.Record) != StoragePriority.Forbidden);

    static bool General(Machine m) => m.Data.StorageLimit.Count == 0 && m.Data.ItemTypeLimit == FcsRecordType.Item;

    /// <summary>
    /// The place for a piece now. Poor metal, when the clan wants it melted: an Item Furnace with room for it; else one to light, the piece not going in
    /// beside what is there; else, while one burns or a player has something out of it, none yet (<paramref name="waits"/>). Anything else, and poor metal that no furnace will take: the
    /// nearest storage with room, one made for such things before a general one. Null: none.
    /// </summary>
    Machine? PlaceFor(World world, Crew crew, Worker worker, ItemInstance item, int home, Vector3 from, out bool waits)
    {
        waits = false;
        bool leaves = worker.Leaves;
        if (Melts(world, crew, item))
        {
            var furnaces = At(world, crew).ItemFurnaces(home, from, leaves).Where(m => Holdable(m, item)).ToList();
            if ((furnaces.Find(m => Takes(world, crew, m, item)) ?? furnaces.Find(m => FullUp(world, crew, m))) is { } furnace) return furnace;
            if (waits = furnaces.Exists(m => BurnsOut(world, m) || Held(world, m))) return null;
        }
        return Stores(world, crew, worker, item, home, leaves).Where(m => m.Storage!.HasRoomIn("main", item)).OrderBy(m => General(m) ? 1 : 0)
            .ThenBy(m => Vector3.DistanceSquared(m.Position, from)).ThenBy(m => m.Site, StringComparer.Ordinal).FirstOrDefault();
    }

    /// <summary>What of their load is still in their pack, with where it lies; the list is brought in line with it.</summary>
    List<(Inventory Owner, ItemInstance Item, int Count)> Held(Worker worker)
    {
        var held = new List<(Inventory, ItemInstance, int)>();
        if (!_state.Loads.TryGetValue(worker.Lasting, out var load)) return held;

        var own = worker.Cold.Inventory!;
        var left = new List<Loot>();
        foreach (var loot in load)
        {
            int count = 0;
            foreach (var owner in new[] { own, own.Backpack?.Contents })
                foreach (var item in owner?.Items ?? [])
                {
                    if (count == loot.Count || item.Section is not ("main" or "backpack_content") || !loot.Is(item)) continue;
                    int some = Math.Min(item.Quantity, loot.Count - count);
                    held.Add((owner!, item, some));
                    count += some;
                }
            if (count > 0) left.Add(loot with { Count = count });
        }
        if (left.Count > 0) _state.Loads[worker.Lasting] = left;
        else _state.Loads.Remove(worker.Lasting);
        return held;
    }

    /// <summary>
    /// Where to go next with what they hold; null: nowhere, or they hold nothing any more. With nowhere to go, only gear is kept for later: materials and
    /// the like are then theirs, or one stack with no storage would keep them from every body.
    /// </summary>
    Machine? Destination(World world, Crew crew, Worker worker)
    {
        int home = At(world, crew).Home(worker);
        if (home < 0) return null;

        var here = world.Characters.Next[worker.Slot].Position;
        var held = Held(worker);
        if (held.Select(h => PlaceFor(world, crew, worker, h.Item, home, here, out _)).OfType<Machine>().FirstOrDefault() is { } to) return to;

        _state.Loads.Remove(worker.Lasting);
        foreach (var (_, item, count) in held)
            if (IsGear(item)) Hold(worker.Lasting, Loot.Of(item, count));
        return null;
    }

    /// <summary>What to say when what they hold goes nowhere now.</summary>
    string Stuck(World world, Crew crew, Worker worker, int home) =>
        Held(worker).TrueForAll(h => PlaceFor(world, crew, worker, h.Item, home, default, out bool waits) is null && waits)
            ? "Waiting for the furnace" : "No room for gear";

    /// <summary>
    /// Puts down at that storage or furnace what belongs there; a furnace that a piece of theirs does not go into any more is lit. The number of units.
    /// </summary>
    int Drop(World world, Crew crew, Worker worker, string site)
    {
        int home = At(world, crew).Home(worker), units = 0;
        if (home < 0 || world.Machines.Find(site) is not { Storage: { } storage } machine) return 0;

        // Where they stand, so that of two alike it is this one.
        var here = machine.Position;
        bool furnace = machine.Data.IsFurnace;
        foreach (var (owner, item, count) in Held(worker))
        {
            if (furnace ? !(Melts(world, crew, item) && Takes(world, crew, machine, item))
                : PlaceFor(world, crew, worker, item, home, here, out _)?.Site != site) continue;

            var loot = Loot.Of(item, 0);
            int moved = InventoryCommands.MoveUnits(owner, item, count, storage);
            if (moved == 0) continue;
            units += moved;
            Hold(worker.Lasting, loot with { Count = -moved });
        }
        if (_state.Loads.TryGetValue(worker.Lasting, out var load) && load.RemoveAll(l => l.Count <= 0) > 0 && load.Count == 0) _state.Loads.Remove(worker.Lasting);
        if (units > 0) world.Machines.Touch();

        if (furnace)
        {
            if (units > 0) _state.Furnaces[site] = (crew.Clan, _now);
            // The next piece does not fit: it is as full as it gets.
            if (Held(worker).Exists(h => Melts(world, crew, h.Item) && Holdable(machine, h.Item) && !Takes(world, crew, machine, h.Item))
                && FullUp(world, crew, machine)) Light(world, crew, machine);
        }
        return units;
    }

    /// <summary>Materials left over from their own work make room for the gear: they go to a storage first. False when that frees nothing.</summary>
    bool Unload(World world, Crew crew, Worker worker, CleanTrip trip)
    {
        foreach (var item in ProductionSystem.Ditchable(world, worker.Cold, worker.Cold.Inventory!).Where(i => i.ItemFunction != FeedSystem.FoodFunction).ToList())
            Hold(worker.Lasting, Loot.Of(item, item.Quantity));
        if (Destination(world, crew, worker) is not { } to) return false;
        Next(trip, CleanStep.Store, to.Site);
        return true;
    }

    #endregion

    #region The Item Furnace

    /// <summary>Poor weapons and armour, which a clan that melts its poor gear does not keep. Not a piece some outfit names.</summary>
    static bool Poor(Crew crew, ItemInstance item) => crew.State.Settings.HasFlag(BaseSettings.MeltScrap)
        && item.Type is FcsRecordType.Weapon or FcsRecordType.Armour && item.Level < PoorLevel && item.Contents is null && !item.LockedOn
        && !crew.State.Outfits.Values.Any(o => o.Slots.Any(s => s.Mode == SlotMode.Item && s.Item == item.Record));

    static float Metal(World world, ItemInstance item) => world.SystemOf<ProductionSystem>()!.MetalOf(item);
    static bool Melts(World world, Crew crew, ItemInstance item) => Poor(crew, item) && Metal(world, item) > 0;
    /// <summary>
    /// Poor clothing and leather on the body: nothing to melt and not worth a place, so it stays on and burns with it. Not what lies in their backpack,
    /// which would keep the bag from being taken and burn it too.
    /// </summary>
    static bool Rubbish(World world, Crew crew, CharacterCold body, Inventory owner, ItemInstance item) =>
        owner == body.Inventory && Poor(crew, item) && item.Type == FcsRecordType.Armour && Metal(world, item) == 0;

    /// <summary>The Raw Iron the load in it pays: whole units, the rest is lost (<c>ProductionSystem.FurnaceStep</c>).</summary>
    static int Iron(World world, Machine m) => (int)world.SystemOf<ProductionSystem>()!.FurnaceMetal(m.Storage!);
    /// <summary>What its output still takes. A load that pays more is held, burning, until there is room.</summary>
    static int Room(Machine m) => m.Output!.Recipe.Capacity - m.Output.Count;
    static bool Powered(World world, Machine m) => world.SystemOf<ProductionSystem>()!.MachinePowered(world, m);
    /// <summary>Whether the piece fits its grid at all, an empty one.</summary>
    static bool Holdable(Machine m, ItemInstance item) => m.Storage is { } grid && item.Width <= grid.Width && item.Height <= grid.Height;

    /// <summary>A player has something out of it on the mouse, which goes back in when they let go.</summary>
    static bool Held(World world, Machine m) => world.Players.Seats.Any(s => s.Held is { From: var from } && from.Holder == ItemHolder.Site && from.Site == m.Site);

    /// <summary>
    /// Whether Foreman may fill and light it: idle (a burning one's grid is closed), with power and room in its output, nothing of it on a player's
    /// mouse, and nothing in it but severed limbs and poor metal. Burning takes all that lies in it, so never one with something of a player's.
    /// </summary>
    static bool Usable(World world, Crew crew, Machine m) => m is { Closed: false, Storage: { } grid, Output.Full: false }
        && grid.Items.TrueForAll(i => i.ItemFunction == LimbFunction || Melts(world, crew, i)) && !Held(world, m) && Powered(world, m);

    static bool Takes(World world, Crew crew, Machine m, ItemInstance item) => Usable(world, crew, m) && m.Storage!.HasRoomIn("main", item)
        && (int)(world.SystemOf<ProductionSystem>()!.FurnaceMetal(m.Storage) + Metal(world, item)) <= Room(m);

    /// <summary>
    /// Whether it is lit for a piece that does not go in. Not a load that pays no iron, unless it takes more than half the grid: limbs or scraps that will
    /// hardly ever pay, and would bar the furnace for good.
    /// </summary>
    static bool FullUp(World world, Crew crew, Machine m) => Usable(world, crew, m) && m.Storage!.Items.Count > 0 && Iron(world, m) <= Room(m)
        && (Iron(world, m) >= 1 || m.Storage.Items.Sum(i => i.Width * i.Height) * 2 > m.Storage.Width * m.Storage.Height);

    /// <summary>One that burns and will come to an end: a piece no furnace has room for meanwhile is waited with.</summary>
    static bool BurnsOut(World world, Machine m) => m is { Closed: true, Storage: not null, Output.Full: false } && Iron(world, m) <= Room(m) && Powered(world, m);

    void Light(World world, Crew crew, Machine m)
    {
        ProductionSystem.Incinerate(m);
        // Kept until it is empty: a load does not go on burning over a save and reload, and a player may put it out.
        _state.Furnaces[m.Site] = (crew.Clan, _now);
        world.Machines.Touch();
    }

    /// <summary>A furnace Foreman put something in, with no new piece for <see cref="IdleHours"/>, is lit if that pays iron.</summary>
    void LightIdle(World world, Crew crew)
    {
        // Nothing of a clan with nobody here is touched.
        if (crew.Workers.Count == 0) return;

        foreach (var (site, (_, since)) in _state.Furnaces.Where(f => f.Value.Clan == crew.Clan).ToList())
        {
            if (world.Machines.Find(site) is not { Data.IsFurnace: true, Storage: { } grid } m
                || world.Buildings.Find(site) is not { Complete: true, Destroyed: false } built || built.Owner != crew.Faction.Index
                || !m.Burning && grid.Items.Count == 0) _state.Furnaces.Remove(site);
            else if (_now - since >= IdleHours && built is { Stowed: false, Hibernated: false } && Usable(world, crew, m)
                && Iron(world, m) is var iron && iron >= 1 && iron <= Room(m)) Light(world, crew, m);
        }
    }

    #endregion
}
