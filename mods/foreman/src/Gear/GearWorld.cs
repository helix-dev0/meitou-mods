using System.Numerics;
using Foreman.Core;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Items;
using Meitou.Simulation.Locks;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;

namespace Foreman.Gear;

/// <summary>What the trips read from the world and do to it: storages, what people wear, enemies, and the one swap that moves items.</summary>
sealed partial class GearKeeper
{
    /// <summary>A clan's complete storage building, open to Foreman or not.</summary>
    readonly record struct Store(BuildSite Site, Machine Machine, Inventory Storage);

    /// <summary>A piece lying in a storage.</summary>
    readonly record struct Piece(Store Store, ItemInstance Item, GearSlot Slot);

    /// <summary>Someone being dressed.</summary>
    readonly record struct Dressed(Worker Worker, IReadOnlyList<SlotRule> Rules, Vector3 At);

    enum Outcome { Done, NoFit, NoRoom }

    static readonly GearSlot[] Worn = [GearSlot.Head, GearSlot.Body, GearSlot.Shirt, GearSlot.Legs, GearSlot.Boots, GearSlot.Weapon, GearSlot.Crossbow];
    static readonly GearSlot[] AmmoSlot = [GearSlot.Bolts];

    /// <summary>The equipment section of an armour slot; "back" stands for the two a weapon may go in.</summary>
    static string Section(GearSlot slot) => slot switch
    {
        GearSlot.Head => "head",
        GearSlot.Body => "armour",
        GearSlot.Shirt => "shirt",
        GearSlot.Legs => "legs",
        GearSlot.Boots => "boots",
        _ => "back",
    };

    #region Storages

    static List<Store> StoresOf(World world, PlayerFaction faction)
    {
        var stores = new List<Store>();
        foreach (var machine in world.Machines.All)
            if (machine.Data.IsStorage && machine.Storage is { } storage && StoreAt(world, faction.Index, machine.Site) is { } site)
                stores.Add(new(site, machine, storage));
        stores.Sort(static (a, b) => string.CompareOrdinal(a.Site.Id, b.Site.Id));
        return stores;
    }

    static BuildSite? StoreAt(World world, int faction, string id) =>
        world.Buildings.Find(id) is { Complete: true, Destroyed: false, Hibernated: false } site && site.Owner == faction
        && !world.Players.InnRentals.IsBlockedFor(id, faction) ? site : null;

    /// <summary>The storage of that building, if it is still the clan's and open to Foreman.</summary>
    static Store? OpenStore(World world, Crew crew, string id) =>
        !crew.State.ClosedStores.Contains(id) && StoreAt(world, crew.Faction.Index, id) is { } site
        && world.Machines.Find(id) is { Data.IsStorage: true, Storage: { } storage } machine ? new Store(site, machine, storage) : null;

    static CharacterId Anyone(Crew crew) => crew.Workers.Count > 0 ? crew.Workers[0].Id : default;

    /// <summary>Whether the game keeps them out of that storage, for taking out or putting in (World.StorageRank, as its own searches ask it).</summary>
    static bool Forbidden(World world, CharacterId who, string storage, StorageUse use, string? record) =>
        world.StorageRank(who, storage, use, record) == StoragePriority.Forbidden;

    /// <summary>The same piece again: in its cell when it is still there, else one just like it.</summary>
    static ItemInstance? Find(Inventory storage, Wanted p, HashSet<ItemInstance> taken)
    {
        ItemInstance? other = null;
        foreach (var i in storage.Items)
        {
            if (i.Section != "main" || taken.Contains(i) || i.Record != p.Record || i.Level != p.Level || i.Quality != p.Quality
                || i.CompanyId != p.Company || i.MaterialId != p.Material || i.Tags != p.Tags) continue;
            if (i.X == p.X && i.Y == p.Y) return i;
            other ??= i;
        }
        return other;
    }

    /// <summary>Whether a player has something from that storage or that person on the mouse: then nothing is moved until they put it down.</summary>
    static bool Held(World world, string site, CharacterId who) => world.Players.Seats.Any(seat => seat.Held is { From: var from }
        && (from.Holder == ItemHolder.Site && from.Site == site || from.Holder == ItemHolder.Character && from.Character == who));

    #endregion

    #region What they wear

    /// <summary>The slot an item is for; null for everything Foreman leaves alone: bags, shackles, limbs, anything locked.</summary>
    GearSlot? SlotOf(ItemInstance item)
    {
        if (item.IsLocked || item.Lock is not null || item.Contents is not null) return null;
        if (_ammo!.Contains(item.Record)) return GearSlot.Bolts;
        if (item.Quantity != 1) return null;

        return item.Type switch
        {
            FcsRecordType.Crossbow => GearSlot.Crossbow,
            FcsRecordType.Weapon => _scores!.IsWeapon(item.Record) ? GearSlot.Weapon : null,
            FcsRecordType.Armour => ArmourSlot(item.AttachSlot),
            _ => null,
        };

        static GearSlot? ArmourSlot(int attach)
        {
            for (var slot = GearSlot.Head; slot <= GearSlot.Boots; slot++)
                if (InventoryCommands.SectionSlot(Section(slot)) == attach) return slot;
            return null;
        }
    }

    /// <summary>
    /// The piece a slot's rule speaks of. A weapon or crossbow is on the back, else on the hip; with one on the back, what is on the hip is a spare and
    /// stays where it is.
    /// </summary>
    static ItemInstance? Current(Inventory own, GearSlot slot)
    {
        if (slot is not (GearSlot.Weapon or GearSlot.Crossbow)) return own.Items.Find(i => i.Section == Section(slot));

        var type = slot == GearSlot.Weapon ? FcsRecordType.Weapon : FcsRecordType.Crossbow;
        return own.Items.Find(i => i.Section == "back" && i.Type == type) ?? own.Items.Find(i => i.Section == "hip" && i.Type == type);
    }

    Wearer WearerOf(CharacterCold cold)
    {
        if (cold.Stats is not { } s) return default;
        return new Wearer(s.Stored(StatsEnumerated.Strength), s.Stored(StatsEnumerated.Dexterity), s.Stored(StatsEnumerated.Crossbows),
            s.Stored(StatsEnumerated.Katanas), s.Stored(StatsEnumerated.Sabres), s.Stored(StatsEnumerated.Hackers),
            s.Stored(StatsEnumerated.HeavyWeapons), s.Stored(StatsEnumerated.Blunt), s.Stored(StatsEnumerated.Polearms));
    }

    float? Score(in Wearer who, Focus focus, GearSlot slot, ItemInstance item) => slot switch
    {
        GearSlot.Weapon => focus == Focus.Fists ? null : _scores!.Weapon(focus, who, item.Record, item.CompanyId, item.MaterialId, item.Level),
        GearSlot.Crossbow => _scores!.Crossbow(who, item.Record, item.Level),
        _ => _scores!.Armour(focus, item.Record, item.Level),
    };

    Has? HasIn(Inventory own, in Wearer who, GearSlot slot, SlotRule rule)
    {
        var item = Current(own, slot);
        // The named weapon carried as the spare is as good as in hand.
        if (rule.Mode == SlotMode.Item && slot is GearSlot.Weapon or GearSlot.Crossbow && item?.Record != rule.Item)
            item = own.Items.Find(i => i.Section is "back" or "hip" && i.Record == rule.Item) ?? item;
        if (item is null) return null;
        // It is the spare, another one on the back: a better copy would go in that one's place, so the slot is left alone.
        bool spare = item.Section == "hip" && item != Current(own, slot);

        // Something that cannot be judged is left where it is.
        float score = rule.Mode == SlotMode.Best ? Score(who, rule.Focus, slot, item) ?? float.PositiveInfinity : 0;
        return new Has(item.Record, Scores.Grade(item.Level), score, spare || item.IsLocked || item.LockedOn);
    }

    /// <summary>Bolts are not worn but carried: what counts is whether they have any that do.</summary>
    Has? Ammo(Inventory own, string? bow, SlotRule rule)
    {
        foreach (var i in own.All())
        {
            if (rule.Mode == SlotMode.Item ? i.Record == rule.Item : bow is not null && _scores!.AmmoRank(bow, i.Record) >= 0)
                return new Has(i.Record, int.MaxValue, float.PositiveInfinity, false);
        }
        return null;
    }

    static bool Wearable(CharacterCold cold, Inventory own, GearSlot slot, ItemInstance item)
    {
        string section = Section(slot);
        if (InventoryCommands.SectionClosedFor(cold, section, item) || !item.WearableBy(WearAsks.Of(cold, item.Record, section))) return false;
        return slot is not (GearSlot.Weapon or GearSlot.Crossbow) || Fits(own, Current(own, slot), item);
    }

    /// <summary>A cell of the back or hip where it lies free, as if the two named were not there.</summary>
    static (int X, int Y)? Room(Inventory own, string section, ItemInstance item, ItemInstance? gone, ItemInstance? moved = null)
    {
        int width = item.Rotated ? item.Height : item.Width, height = item.Rotated ? item.Width : item.Height;
        var size = InventoryCommands.SectionSize(section);
        for (int y = 0; y + height <= size.Height; y++)
            for (int x = 0; x + width <= size.Width; x++)
                if (!own.Items.Exists(i => i != gone && i != moved && i.Section == section && x < i.X + i.Width && i.X < x + width && y < i.Y + i.Height && i.Y < y + height))
                    return (x, y);
        return null;
    }

    /// <summary>The blade that would have to go from the back to the hip so that a crossbow, which only the back takes, can go on; null when none has to or can.</summary>
    static ItemInstance? MakesWay(Inventory own, ItemInstance? old, ItemInstance bow) =>
        bow.Type == FcsRecordType.Crossbow && Room(own, "back", bow, old) is null && Room(own, "hip", bow, old) is null
        && own.Items.Find(i => i != old && i.Section == "back" && i.Type == FcsRecordType.Weapon && !i.IsLocked && !i.LockedOn) is { } blade
        && Room(own, "hip", blade, old) is not null && Room(own, "back", bow, old, blade) is not null ? blade : null;

    /// <summary>Whether a weapon or crossbow has room on the back or the hip once the one it replaces is off.</summary>
    static bool Fits(Inventory own, ItemInstance? old, ItemInstance item) =>
        Room(own, "back", item, old) is not null || Room(own, "hip", item, old) is not null || MakesWay(own, old, item) is not null;

    #endregion

    #region Choosing

    /// <summary>
    /// Puts what the world holds into the plain inputs of <see cref="Chooser"/> and gives its answer back. Bolts are chosen after the rest, for the
    /// crossbow they will then have.
    /// </summary>
    /// <param name="near">Only storages within reach of where they stand (a trip under way is not asked again).</param>
    /// <param name="outside">Storages outside the walls: only for those who may leave them, or whom a player sent for gear.</param>
    List<(int Person, int Piece)> Pick(World world, IReadOnlyList<Dressed> people, IReadOnlyList<Piece> pool, bool near, Func<string, bool>? outside = null)
    {
        var closed = new Dictionary<(int Person, string Store, string Record), bool>();
        var candidates = pool.Select(p => new Candidate(p.Slot, p.Item.Record, Scores.Grade(p.Item.Level))).ToList();
        var wearers = people.Select(p => WearerOf(p.Worker.Cold)).ToList();
        var wanters = new List<Wanter>(people.Count);
        for (int k = 0; k < people.Count; k++)
        {
            var has = new Has?[Outfit.SlotCount];
            if (people[k].Worker.Cold.Inventory is { } own)
                foreach (var slot in Worn)
                    has[(int)slot] = HasIn(own, wearers[k], slot, people[k].Rules[(int)slot]);
            wanters.Add(new Wanter(people[k].Rules, has));
        }

        var bows = new string?[people.Count];
        float? Judge(int w, int p)
        {
            var (worker, rules, at) = people[w];
            var piece = pool[p];
            var rule = rules[(int)piece.Slot];
            if (worker.Cold.Inventory is not { } own) return null;
            if (near && Flat(at, piece.Store.Site.Position) > StoreReach) return null;
            if (outside?.Invoke(piece.Store.Site.Id) == true && !worker.Leaves && !_state.Asked.Contains(worker.Lasting)) return null;
            if (_state.Resting.TryGetValue(worker.Lasting, out var rest) && rest.Avoid.TryGetValue(piece.Store.Site.Id, out double until) && until > _now) return null;
            // A storage whose "Take priority" is Forbidden, or that another mod's filter keeps them out of: not even when they are told to equip now.
            var key = (w, piece.Store.Site.Id, piece.Item.Record);
            if (!closed.TryGetValue(key, out bool shut)) closed[key] = shut = Forbidden(world, worker.Id, piece.Store.Site.Id, StorageUse.Take, piece.Item.Record);
            if (shut) return null;

            if (piece.Slot == GearSlot.Bolts)
            {
                int rank = bows[w] is { } bow ? _scores!.AmmoRank(bow, piece.Item.Record) : -1;
                if (rank < 0 && rule.Mode == SlotMode.Best) return null;
                return -rank;
            }
            if (!Wearable(worker.Cold, own, piece.Slot, piece.Item)) return null;
            return rule.Mode == SlotMode.Item ? 0 : Score(wearers[w], rule.Focus, piece.Slot, piece.Item);
        }

        var chosen = Chooser.Choose(wanters, candidates, Worn, Judge);
        for (int k = 0; k < people.Count; k++)
        {
            if (people[k].Worker.Cold.Inventory is not { } own) continue;

            int got = chosen.FindIndex(c => c.Wanter == k && pool[c.Piece].Slot == GearSlot.Crossbow);
            var bow = got >= 0 ? pool[chosen[got].Piece].Item : Current(own, GearSlot.Crossbow);
            bows[k] = bow is not null && _scores!.NeedsBolts(bow.Record) ? bow.Record : null;
            wanters[k].Worn[(int)GearSlot.Bolts] = Ammo(own, bows[k], people[k].Rules[(int)GearSlot.Bolts]);
        }
        chosen.AddRange(Chooser.Choose(wanters, candidates, AmmoSlot, Judge));
        return chosen;
    }

    #endregion

    #region Swapping

    /// <summary>
    /// The piece out of storage and on, the old one into that storage or else into their own things: all of it in this one call, or nothing at all.
    /// </summary>
    Outcome Swap(World world, Worker worker, Store store, ItemInstance item, GearSlot slot)
    {
        var cold = worker.Cold;
        var own = cold.Inventory!;
        var storage = store.Storage;
        if (slot == GearSlot.Bolts)
        {
            // What does not fit stays where it was.
            if (InventoryCommands.MoveUnits(storage, item, 0, own) == 0) return Outcome.NoRoom;
        }
        else
        {
            var old = Current(own, slot);
            int from = storage.Items.IndexOf(item);
            var (section, x, y, turned) = (item.Section, item.X, item.Y, item.Rotated);
            storage.Items.RemoveAt(from);

            int at = -1;
            var (oldSection, oldX, oldY) = ("", 0, 0);
            if (old is not null)
            {
                at = own.Items.IndexOf(old);
                (oldSection, oldX, oldY) = (old.Section, old.X, old.Y);
                own.Items.RemoveAt(at);
            }

            // A crossbow only goes on the back: the blade there moves to the hip.
            var blade = slot == GearSlot.Crossbow ? MakesWay(own, null, item) : null;
            var (bladeX, bladeY) = (blade?.X ?? 0, blade?.Y ?? 0);
            if (blade is not null && Room(own, "hip", blade, null) is var (hipX, hipY)) (blade.Section, blade.X, blade.Y) = ("hip", hipX, hipY);

            void Undo()
            {
                if (blade is not null) (blade.Section, blade.X, blade.Y) = ("back", bladeX, bladeY);
                (item.Section, item.X, item.Y) = (section, x, y);
                item.Rotated = turned;
                storage.Items.Insert(from, item);
                if (old is null) return;
                (old.Section, old.X, old.Y) = (oldSection, oldX, oldY);
                own.Items.Insert(at, old);
            }

            if (!InventoryCommands.TryEquip(own, item, cold))
            {
                Undo();
                return Outcome.NoFit;
            }
            if (old is not null)
            {
                old.Section = "main";
                old.Death = false;
                // What a player could put there by hand. (The haulers' filter is narrower: a general chest asks them for no gear at all.)
                // Nor into one whose "Put priority" is Forbidden.
                if (!(store.Machine.Data.TakesByHand(old.Record, old.Type) && !Forbidden(world, worker.Id, store.Site.Id, StorageUse.Put, old.Record)
                        && storage.AddTo("main", old)) && !own.Add(old))
                {
                    own.Items.Remove(item);
                    Undo();
                    return Outcome.NoRoom;
                }
            }
        }
        CharacterRefresh.Refresh(_data!, cold, CharacterRefreshKind.Equipment);
        world.Machines.Touch();
        return Outcome.Done;
    }

    #endregion

    #region Danger

    /// <summary>Knocked out, held, carried or carrying. Someone in bed is left there, unless they were asked (<paramref name="wake"/>): the order gets them up.</summary>
    internal static bool Down(CharacterCold cold, bool wake) => cold.Medical is { Incapacitated: true } or { Dead: true }
        || cold.InSomething != HeldState.None && !(wake && cold.InSomething == HeldState.Bed)
        || !cold.CarriedBy.IsNone || !cold.Carrying.IsNone || cold.IsImprisoned;

    /// <summary>Whether someone who is after the clan is near that spot.</summary>
    bool Enemies(World world, PlayerFaction faction, Vector3 at) => Enemies(world, _data!.Relations, faction, at);

    internal static bool Enemies(World world, FactionRelations relations, PlayerFaction faction, Vector3 at)
    {
        var look = new Look(world, relations, world.SystemOf<CombatSystem>(), faction.Index);
        world.Grid.QueryWithin(at.X, at.Z, EnemyReach, ref look, static (int slot, ref Look l) => l.Found = l.Found || l.IsEnemy(slot));
        return look.Found;
    }

    /// <summary>As Latchkey's gate looks: one able to act whose faction is hostile to the clan's, or who fights one of the clan's.</summary>
    struct Look(World world, FactionRelations relations, CombatSystem? combat, int owner)
    {
        public bool Found;

        public readonly bool IsEnemy(int slot)
        {
            var table = world.Characters;
            ref readonly var n = ref table.Next[slot];
            if (!n.Alive || table.Cold(slot) is not { IsImprisoned: false, Departed: false } c || c.Faction == owner) return false;
            if (!c.CarriedBy.IsNone || c.Medical is { Incapacitated: true } or { Dead: true }) return false;
            if (relations.Knows(owner) && relations.Knows(c.Faction) && relations.IsHostile(owner, c.Faction)) return true;

            return combat?.TargetOf(slot, n.Generation) is { Slot: >= 0 } target && target.Slot < table.HighWater && table.Next[target.Slot].Alive
                && table.Next[target.Slot].Generation == target.Generation && table.Cold(target.Slot)?.Faction == owner;
        }
    }

    static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new(a.X, a.Z), new(b.X, b.Z));

    #endregion
}
