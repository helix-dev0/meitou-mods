using System.Numerics;
using Foreman.Core;
using Meitou.Data.Gameplay.Ai;
using Meitou.Simulation;
using Meitou.Simulation.Ai;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;

namespace Foreman.Gear;

/// <summary>
/// The gear side: who should wear what (their outfit), what of it lies in the clan's storages, and the trips to fetch it (from OutfitSystem.cs and
/// Planner.cs of Meitou Auto Equip by Sivert Gullberg Hansen). Gear comes from storage only. An item is in the storage or on its wearer, never in between:
/// a trip holds no item, only where it lies and what it is.
/// </summary>
sealed partial class GearKeeper(IWork work) : IGear
{
    /// <summary>The mod's id (meitou.json): the squad tag that holds a squad's outfit.</summary>
    const string Mod = "helix.foreman";
    /// <summary>The storages are looked through this often (30 seconds) for what no observer tells of.</summary>
    const int SlowTicks = ForemanSystem.StepTicks * 90;
    /// <summary>Game hours (109 seconds each) to get to one storage.</summary>
    const double TripHours = 2;
    /// <summary>
    /// A walk that ends short of the storage is ordered again after 11 seconds, a few times: a shut gate ends the order at once, and it opens only once
    /// someone walks up to it.
    /// </summary>
    const double RetryHours = 0.1;
    const int MostTries = 6;
    /// <summary>A base's storages: nobody sets off for one further than this.</summary>
    const float StoreReach = 3000;
    /// <summary>50 metres, as far as Latchkey keeps a gate shut.</summary>
    const float EnemyReach = 500;
    /// <summary>4 metres from where the order sent them.</summary>
    const float ArriveReach = 40;
    // Game hours before someone is looked at again.
    const double RestDown = 0.25, RestEnemies = 0.5, RestOrdered = 0.5, RestUnreachable = 1, AvoidUnreachable = 6, RestFailed = 2;

    readonly GearState _state = new();
    // Only shown: made anew by the steps, never read to decide anything.
    readonly Dictionary<ulong, string> _notes = [];
    readonly Dictionary<string, List<StoreRow>> _storeRows = new(StringComparer.Ordinal);
    readonly Dictionary<string, List<StockRow>> _stockRows = new(StringComparer.Ordinal);
    // Made from the game's data on first use.
    PopulationData? _data;
    Scores? _scores;
    HashSet<string>? _ammo;
    /// <summary>The game hour of the call being run.</summary>
    double _now;
    // What each of the clan's trips finds in the storages, in the trips' order; null: to be looked up again. Kept within one step only.
    Dictionary<ulong, List<(Wanted Wanted, ItemInstance Item)>>? _found;

    public int Version => 1;
    public void Write(BinaryWriter w) => _state.Write(w);
    public void Read(BinaryReader r, int version)
    {
        if (version != Version) throw new InvalidDataException($"Straw Boss's gear data has version {version}, this build reads {Version}.");
        _state.Read(r);
    }

    bool Bind(World world)
    {
        _now = world.GameHours;
        if (_data is not null) return true;
        if (world.SystemOf<PopulationSystem>()?.Data is not { } data) return false;

        _data = data;
        var c = data.Bodies.Constants;
        _scores = new Scores(data.Combat, c.WeightStrengthDiffMax, c.WeightStrengthDiff1X, c.MinStrengthXpMult);
        _ammo = [.. data.Combat.Crossbows.SelectMany(x => Enumerable.Range(0, x.AmmoCount).Select(x.AmmoAt))];
        return true;
    }

    public void Step(World world, Crew crew)
    {
        if (!Bind(world)) return;

        Trips(world, crew);
        if (crew.State.GearDue || world.Tick % SlowTicks == 0)
        {
            crew.State.GearDue = false;
            Plan(world, crew);
        }
        // After a load the window would wait for the next look: fill what it shows, and change nothing.
        else if (!_storeRows.ContainsKey(crew.Clan)) Plan(world, crew, act: false);
    }

    /// <summary>Planned at once, so the order is given even while the game is paused.</summary>
    public void EquipNow(World world, Crew crew, IReadOnlyList<Worker> people)
    {
        foreach (var worker in people)
        {
            _state.Asked.Add(worker.Lasting);
            _state.Resting.Remove(worker.Lasting);
            _notes[worker.Lasting] = "Equip now";
        }
        if (people.Count == 0) return;

        if (Bind(world)) Plan(world, crew);
        else crew.State.GearDue = true;
    }

    public void Abandon(World world, Worker worker)
    {
        ulong who = worker.Lasting;
        if (_state.Errands.Remove(who, out var errand)) TakeBack(world, worker.Slot, worker.Cold, errand);
        _state.Asked.Remove(who);
        _state.Resting.Remove(who);
        _notes.Remove(who);
    }

    public void Alarm(World world, Worker worker)
    {
        if (_state.Errands.TryGetValue(worker.Lasting, out var errand)) Cancel(world, worker, errand, 0, "");
    }

    /// <summary>A player pressed Stop on them: an empty queue would look like our order ran out, and they would be sent again.</summary>
    public void Stopped(World world, Worker worker)
    {
        if (!Bind(world)) return;

        _state.Asked.Remove(worker.Lasting);
        if (_state.Errands.TryGetValue(worker.Lasting, out var errand)) Cancel(world, worker, errand, RestOrdered, "Stopped");
    }

    public void Stays(World world, Crew crew, Worker worker)
    {
        if (!_state.Errands.TryGetValue(worker.Lasting, out var errand) || !errand.Pieces.Any(p => work.Outside(crew, p.Site))) return;

        _state.Asked.Remove(worker.Lasting);
        Cancel(world, worker, errand, 0, "");
    }

    #region Shown

    public string Note(Worker worker) =>
        _state.Errands.TryGetValue(worker.Lasting, out var e)
            ? e.Pieces.Count > 1 ? $"Fetching {e.Pieces[0].Name} +{e.Pieces.Count - 1}" : $"Fetching {e.Pieces[0].Name}"
            : _notes.GetValueOrDefault(worker.Lasting, "");

    /// <summary>The rows of the last look, "Forbidden" read now: the panel is changed between two looks and the window has to follow.</summary>
    public IReadOnlyList<StoreRow> Stores(World world, Crew crew)
    {
        var rows = _storeRows.GetValueOrDefault(crew.Clan) ?? [];
        var anyone = Anyone(crew);
        return [.. rows.Select(r => r with { Forbidden = Forbidden(world, anyone, r.Site, StorageUse.Take, null) })];
    }
    public IReadOnlyList<StockRow> Stock(Crew crew) => _stockRows.GetValueOrDefault(crew.Clan) ?? [];

    void Show(Crew crew, List<Store> stores, List<Piece> pieces)
    {
        _storeRows[crew.Clan] = [.. stores.Select(s => new StoreRow(s.Site.Id, s.Site.CustomName is { Length: > 0 } own ? own : s.Site.Name, true))];

        var stock = new SortedDictionary<string, StockRow>(StringComparer.Ordinal);
        foreach (var (_, item, slot) in pieces)
        {
            string key = $"{(int)slot}|{item.Record}";
            var row = stock.GetValueOrDefault(key) ?? new StockRow(item.Record, slot, 0, 0);
            stock[key] = row with { Best = Math.Max(row.Best, item.Level), Count = row.Count + item.Quantity };
        }
        _stockRows[crew.Clan] = [.. stock.Values];
    }

    #endregion

    #region Planning

    /// <summary>The rules of the outfit they are to wear; null when there is none or it leaves everything alone.</summary>
    static IReadOnlyList<SlotRule>? Rules(World world, Crew crew, Worker worker)
    {
        int id = worker.Data.Outfit;
        if (id == Outfit.AsSquad)
            id = world.Squads.Find(worker.Cold.SquadId) is { } squad ? Ticks.Of(squad, Mod) ?? Outfit.None : Outfit.None;

        return crew.State.Outfits.TryGetValue(id, out var outfit) && outfit.Slots.Any(s => s.Mode != SlotMode.Leave) ? outfit.Slots : null;
    }

    internal static bool Ordered(CharacterCold cold) => cold.OrderQueue.Count > 0 || !cold.FollowOrder.IsNone;

    /// <summary>A player turned their jobs off since Foreman took them: they are to be left to rest, as the work side does.</summary>
    internal static bool Rests(Worker worker) => worker.Data.Original is { Written: true } && (worker.Cold.Orders & CharacterOrders.Jobs) == 0;

    /// <summary>Whether their gear is seen to without being asked: by the clan's switch, or by Optimize being on for their squad.</summary>
    static bool Upkeep(World world, Crew crew, Worker worker) => crew.State.Settings.HasFlag(BaseSettings.KeepUpGear)
        || world.Squads.Find(worker.Cold.SquadId) is { } squad && Ticks.Auto(squad, Mod).HasFlag(AutoParts.Gear);

    /// <param name="act">False: only what the window shows is made; no state changes.</param>
    void Plan(World world, Crew crew, bool act = true)
    {
        var stores = StoresOf(world, crew.Faction);
        var open = new List<Piece>();
        // What is in one whose "Take priority" is Forbidden is no stock for the window. Who may take which piece is asked per person in Pick.
        var anyone = Anyone(crew);
        var forbidden = stores.Where(s => Forbidden(world, anyone, s.Site.Id, StorageUse.Take, null)).Select(s => s.Site.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var store in stores)
        {
            if (crew.State.ClosedStores.Contains(store.Site.Id)) continue;
            foreach (var item in store.Storage.Items)
                if (item.Section == "main" && SlotOf(item) is { } slot) open.Add(new(store, item, slot));
        }
        Show(crew, stores, [.. open.Where(p => !forbidden.Contains(p.Store.Site.Id))]);

        if (act) Forget();
        var people = new List<Dressed>();
        foreach (var worker in crew.Workers)
        {
            ulong who = worker.Lasting;
            bool asked = _state.Asked.Contains(who);
            if (_state.Errands.ContainsKey(who) || worker.Guarding || !asked && (!Upkeep(world, crew, worker) || Rests(worker))) continue;

            if (Rules(world, crew, worker) is not { } rules)
            {
                if (act && _state.Asked.Remove(who)) _notes[who] = "No outfit";
                else _notes.Remove(who);
                continue;
            }
            if (_state.Resting.TryGetValue(who, out var rest) && rest.Until > _now) continue;

            var at = world.Characters.Next[worker.Slot].Position;
            if (worker.Cold.Inventory is null || worker.Claimed(world) || Down(worker.Cold, asked)) continue;
            if (worker.Cold.InCombat || Enemies(world, crew.Faction, at))
            {
                _notes[who] = "Enemies near";
                continue;
            }
            // Automatic upkeep does not pull anyone off a player's order; Equip now does.
            if (!asked && Ordered(worker.Cold)) continue;

            people.Add(new(worker, rules, at));
        }
        if (people.Count == 0) return;

        // Spoken for by trips under way.
        var taken = new HashSet<ItemInstance>();
        foreach (var (_, errand) in _state.Errands.Where(e => crew.Find(e.Key) is not null))
            foreach (var wanted in errand.Pieces)
                if (world.Machines.Find(wanted.Site)?.Storage is { } storage && Find(storage, wanted, taken) is { } item) taken.Add(item);

        var pool = open.Where(p => !taken.Contains(p.Item)).ToList();
        // The better of two alike first; then in an order that is the same every time.
        pool.Sort(static (a, b) => a.Slot != b.Slot ? a.Slot.CompareTo(b.Slot) : a.Item.Level != b.Item.Level ? b.Item.Level.CompareTo(a.Item.Level)
            : string.CompareOrdinal(a.Store.Site.Id, b.Store.Site.Id) is var site && site != 0 ? site
            : a.Item.Y != b.Item.Y ? a.Item.Y.CompareTo(b.Item.Y) : a.Item.X.CompareTo(b.Item.X));

        var chosen = Pick(world, people, pool, near: true, site => work.Outside(crew, site));
        var safe = new SortedDictionary<string, bool>(StringComparer.Ordinal);
        bool Safe(Store store) => safe.TryGetValue(store.Site.Id, out bool known) ? known
            : safe[store.Site.Id] = !Enemies(world, crew.Faction, store.Site.Position);

        for (int k = 0; k < people.Count; k++)
        {
            var (worker, rules, at) = people[k];
            ulong who = worker.Lasting;
            var mine = chosen.Where(c => c.Person == k).Select(c => pool[c.Piece]).ToList();
            string note = Missing(worker, rules, mine);
            mine = [.. mine.Where(p => Safe(p.Store))];
            if (mine.Count == 0)
            {
                if (act && _state.Asked.Remove(who) && note.Length == 0) note = "Nothing better in storage";
                _notes[who] = note;
                continue;
            }
            if (!act)
            {
                _notes[who] = note;
                continue;
            }

            // The nearest storage first, and there everything that comes from it.
            mine.Sort((a, b) => a.Store.Site.Id == b.Store.Site.Id ? a.Slot.CompareTo(b.Slot)
                : Flat(at, a.Store.Site.Position).CompareTo(Flat(at, b.Store.Site.Position)) is var near && near != 0 ? near
                : string.CompareOrdinal(a.Store.Site.Id, b.Store.Site.Id));
            bool asked = _state.Asked.Contains(who);
            var errand = new Errand
            {
                Clan = crew.Clan, Asked = asked, Since = _now,
                Pieces = [.. mine.Select(p => new Wanted(p.Slot, p.Store.Site.Id, p.Item.Record, p.Item.Name.Trim(), p.Item.CompanyId, p.Item.MaterialId,
                    p.Item.Tags, p.Item.Level, p.Item.Quality, p.Item.X, p.Item.Y))],
            };
            _state.Errands[who] = errand;
            _notes[who] = note;
            worker.Claim(world, TripHours);
            Send(world, worker, errand);
        }
    }

    /// <summary>Drops the rests that are over, so the save does not collect them.</summary>
    void Forget()
    {
        foreach (var (who, rest) in _state.Resting.ToList())
        {
            foreach (var (site, until) in rest.Avoid.ToList())
                if (until <= _now) rest.Avoid.Remove(site);
            if (rest.Until <= _now && rest.Avoid.Count == 0) _state.Resting.Remove(who);
        }
    }

    /// <summary>What their outfit names, they do not have and there is none of to get.</summary>
    string Missing(Worker worker, IReadOnlyList<SlotRule> rules, List<Piece> coming)
    {
        var none = new List<string>();
        foreach (var slot in Enum.GetValues<GearSlot>())
        {
            var rule = rules[(int)slot];
            if (rule.Mode != SlotMode.Item || coming.Any(p => p.Slot == slot)) continue;
            if (worker.Cold.Inventory!.All().Any(i => i.Record == rule.Item && (slot == GearSlot.Bolts || i.Section is not ("main" or "backpack_content"))))
                continue;

            none.Add(_data!.Db.Find(rule.Item)?.Name.Trim() ?? rule.Item);
        }
        return none.Count == 0 ? "" : "Cannot get " + string.Join(", ", none);
    }

    #endregion

    #region Trips

    /// <summary>Moves the clan's trips on, in the order of the lasting ids.</summary>
    void Trips(World world, Crew crew)
    {
        if (_state.Errands.Count == 0) return;

        _found = null;
        foreach (var (who, errand) in _state.Errands.Where(e => e.Value.Clan == crew.Clan).ToList())
        {
            if (crew.Find(who) is { } worker) Trip(world, crew, worker, errand);
            else if (Gone(world, crew, who))
            {
                _state.Errands.Remove(who);
                _found = null;
                _state.Asked.Remove(who);
                if (crew.State.People.TryGetValue(who, out var person)) person.ClaimedUntil = 0;
            }
            else
            {
                // Away with their player (or nobody of the clan is online): the trip waits for them, and reserves nothing meanwhile.
                errand.Since = _now;
                errand.Tries = 0;
            }
        }
    }

    /// <summary>Dead, or forgotten by Foreman: there will be nobody to give orders to.</summary>
    internal static bool Gone(World world, Crew crew, ulong who) =>
        !crew.State.People.ContainsKey(who)
        || world.Characters.TryResolveNext(world.LastingIds.Find(new LastingId(who)), out int slot) && world.Characters.Cold(slot)?.Medical is { Dead: true };

    void Trip(World world, Crew crew, Worker worker, Errand errand)
    {
        var cold = worker.Cold;
        ulong who = worker.Lasting;
        if (!errand.Asked && (!Upkeep(world, crew, worker) || Rests(worker)))
        {
            Cancel(world, worker, errand, 0, "");
            return;
        }
        if (Down(cold, false) || cold.Inventory is null)
        {
            Cancel(world, worker, errand, RestDown, "Could not go on");
            return;
        }
        var at = world.Characters.Next[worker.Slot].Position;
        if (cold.InCombat || Enemies(world, crew.Faction, at))
        {
            Cancel(world, worker, errand, RestEnemies, "Enemies near");
            return;
        }

        // A player's order wins. (A stumble or getting up is the body's own and passes.)
        bool ours = errand.Sent && cold.OrderQueue.Any(o => Ours(o, errand));
        if (!ours && cold.OrderQueue.Front is { Row: not (TaskType.GetUp or TaskType.Aoeu or TaskType.StumbleTaskForced or TaskType.GetOutOfBed) })
        {
            _state.Asked.Remove(who);
            Cancel(world, worker, errand, RestOrdered, "Given another order");
            return;
        }

        // Is it all still there and still wanted? The storages, the items, the outfit and what they wear can all have changed.
        _found ??= LookUp(world, crew);
        var there = new List<(Wanted Wanted, Piece Piece)>();
        foreach (var (wanted, item) in _found[who])
            if (OpenStore(world, crew, wanted.Site) is { } store && SlotOf(item) == wanted.Slot)
                there.Add((wanted, new(store, item, wanted.Slot)));
        var still = Rules(world, crew, worker) is { } rules
            ? Pick(world, [new(worker, rules, at)], [.. there.Select(t => t.Piece)], near: false, site => work.Outside(crew, site)).Select(c => c.Piece).ToHashSet()
            : [];
        var pieces = there.Where((_, k) => still.Contains(k)).ToList();
        string aimed = errand.Pieces[0].Site;
        if (pieces.Count != errand.Pieces.Count) _found = null;
        errand.Pieces.Clear();
        errand.Pieces.AddRange(pieces.Select(p => p.Wanted));
        if (pieces.Count == 0)
        {
            Cancel(world, worker, errand, 0, "");
            crew.State.GearDue = true;
            return;
        }

        var (first, target) = pieces[0];
        // The order was for another storage (nothing is left to fetch there): it says nothing about this one.
        if (errand.Sent && first.Site != aimed)
        {
            TakeBack(world, worker.Slot, worker.Cold, errand);
            (errand.Since, errand.Tries, ours) = (_now, 0, false);
        }
        if (_now - errand.Since > TripHours)
        {
            GiveUp(world, worker, errand, first.Site);
            return;
        }
        if (Enemies(world, crew.Faction, target.Store.Site.Position))
        {
            Cancel(world, worker, errand, RestEnemies, "Enemies near");
            return;
        }

        // Looked at every 10 ticks only, so their jobs may have walked them a few steps on since the order ended: near the spot counts.
        var here = world.Characters.Next[worker.Slot].Position;
        bool arrived = errand.Sent && Vector3.Distance(here, errand.Goal) < ArriveReach
            || world.SystemOf<ProductionSystem>()?.AtInventory(world, world.Characters.Next[worker.Slot], first.Site) == true;
        bool held = Held(world, first.Site, worker.Id);
        if (arrived && !held)
        {
            Arrive(world, crew, worker, errand, [.. pieces.Where(p => p.Wanted.Site == first.Site).Select(p => p.Piece)]);
            return;
        }
        if (!ours)
        {
            // Our order ended without getting them there, or was never given: a few more tries, a little apart, their jobs walking them on meanwhile.
            if (!held && errand.Tries > 0 && _now - errand.Tried < RetryHours)
            {
                worker.Claim(world, TripHours - (_now - errand.Since) + 0.1);
                return;
            }
            if (!held && errand.Tries >= MostTries)
            {
                GiveUp(world, worker, errand, first.Site);
                return;
            }
            Send(world, worker, errand);
            if (!_state.Errands.ContainsKey(who)) return;
            // While a player holds something there they are kept by the storage, and no try is used up.
            if (held) errand.Tries--;
        }
        worker.Claim(world, TripHours - (_now - errand.Since) + 0.1);
    }

    /// <summary>Looked up over all the clan's trips in their order, so two never settle on the same piece.</summary>
    Dictionary<ulong, List<(Wanted, ItemInstance)>> LookUp(World world, Crew crew)
    {
        var taken = new HashSet<ItemInstance>();
        var found = new Dictionary<ulong, List<(Wanted, ItemInstance)>>();
        foreach (var (who, trip) in _state.Errands)
        {
            if (crew.Find(who) is null) continue;
            var mine = found[who] = [];
            foreach (var wanted in trip.Pieces)
                if (world.Machines.Find(wanted.Site)?.Storage is { } storage && Find(storage, wanted, taken) is { } item)
                {
                    taken.Add(item);
                    mine.Add((wanted, item));
                }
        }
        return found;
    }

    void Arrive(World world, Crew crew, Worker worker, Errand errand, List<Piece> here)
    {
        ulong who = worker.Lasting;
        _found = null;
        TakeBack(world, worker.Slot, worker.Cold, errand);
        string failed = "";
        foreach (var piece in here)
        {
            var outcome = Swap(world, worker, piece.Store, piece.Item, piece.Slot);
            if (outcome == Outcome.NoFit) failed = $"Cannot wear {piece.Item.Name.Trim()} now";
            if (outcome == Outcome.NoRoom) failed = "No room for the old gear";
        }
        errand.Pieces.RemoveAll(p => p.Site == here[0].Store.Site.Id);
        errand.Since = _now;
        errand.Tries = 0;

        if (failed.Length > 0)
        {
            _state.Asked.Remove(who);
            RestFor(who, RestFailed);
            _notes[who] = failed;
        }
        else if (errand.Pieces.Count > 0)
        {
            worker.Claim(world, TripHours);
            return;      // on to the next storage with the next step
        }
        _state.Errands.Remove(who);
        worker.EndClaim();
        crew.State.GearDue = true;
    }

    void Send(World world, Worker worker, Errand errand)
    {
        var from = world.Characters.Next[worker.Slot].Position;
        if (world.SystemOf<ProductionSystem>()?.MachineGoal(world, errand.Pieces[0].Site, from) is not { } to)
        {
            GiveUp(world, worker, errand, errand.Pieces[0].Site);
            return;
        }
        world.GiveOrder(worker.Id, TaskType.MoveCusOrdered, point: to);
        errand.Goal = worker.Cold.OrderQueue.Front is { Row: TaskType.MoveCusOrdered } order ? order.Point : to;
        errand.Sent = true;
        errand.Tries++;
        errand.Tried = _now;
    }

    static bool Ours(OrderEntry order, Errand errand) => order.Row == TaskType.MoveCusOrdered && Vector3.Distance(order.Point, errand.Goal) < 1;

    /// <summary>Takes our order back, and only ours.</summary>
    static void TakeBack(World world, int slot, CharacterCold cold, Errand errand)
    {
        if (!errand.Sent) return;
        errand.Sent = false;
        if (cold.OrderQueue.Front is not { } front || !Ours(front, errand)) return;

        if (cold.OrderQueue.Count == 1) PlayerOrders.Stop(world, slot, cold);
        else
        {
            // Orders the player queued behind ours stay.
            cold.OrderQueue.PopFront();
            TaskStart.End(world, slot, TaskEnd.Stopped);
        }
    }

    void Cancel(World world, Worker worker, Errand errand, double rest, string note)
    {
        TakeBack(world, worker.Slot, worker.Cold, errand);
        _state.Errands.Remove(worker.Lasting);
        _found = null;
        worker.EndClaim();
        if (rest > 0) RestFor(worker.Lasting, rest);
        _notes[worker.Lasting] = note;
    }

    void GiveUp(World world, Worker worker, Errand errand, string site)
    {
        Cancel(world, worker, errand, RestUnreachable, "Could not get to the storage in time");
        _state.Resting[worker.Lasting].Avoid[site] = _now + AvoidUnreachable;
    }

    void RestFor(ulong who, double hours)
    {
        if (!_state.Resting.TryGetValue(who, out var rest)) _state.Resting[who] = rest = new Rest();
        rest.Until = _now + hours;
    }

    #endregion
}
