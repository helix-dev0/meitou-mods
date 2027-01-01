using Foreman.Core;
using Meitou.Data.Ui;
using Meitou.Modding;
using Meitou.Simulation;

namespace Foreman.Window;

/// <summary>The Gear tab: who wears what, the outfits, and the storages gear may come from.</summary>
sealed class GearView(ClientModel model, Board board, Paint paint)
{
    const string WearList = "wear", OutfitList = "outfits", PickList = "pick", StoreList = "stores";
    const float Choice = 250, Equip = 250 + 260, Note = Equip + 110, SquadRow = 30;

    /// <summary>An outfit's texts and widget ids.</summary>
    sealed class Card(int id)
    {
        public readonly string Id = "outfit" + id;
        public string Name = "", AsSquad = "";
        public Fitted Fit;
    }

    sealed class SlotIds(GearSlot slot)
    {
        public readonly string Leave = "leave" + slot, Best = "best" + slot, Item = "item" + slot, Less = "fl" + slot, More = "fm" + slot, Pick = "choose" + slot;
        public Fitted Fit;
    }

    sealed record Ware(string Id, string Record, string Name, string Detail);

    sealed class Store(string site)
    {
        public readonly string Site = site, Id = "store" + site;
        public string Name = "";
        public bool Used, Forbidden;
        public Fitted Fit;
    }

    readonly Dictionary<int, Card> _cards = [];
    readonly List<int> _outfits = [];
    readonly List<int> _choices = [];
    readonly SlotIds[] _slots = [.. Enum.GetValues<GearSlot>().Select(s => new SlotIds(s))];
    readonly List<Ware> _wares = [];
    readonly Dictionary<string, string> _itemNames = [];
    readonly Dictionary<string, Store> _stores = [];
    ClanView? _clan;
    Asked<Outfit?> _edited;

    int _chosen;
    int _picking = -1;
    bool _choosingNew;
    int _known;
    long _asked;

    public void Close() => (_picking, _asked) = (-1, 0);

    void Read()
    {
        if (ReferenceEquals(_clan, model.Clan)) return;

        _clan = model.Clan;
        var outfits = _clan.Outfits;
        _outfits.Clear();
        _choices.Clear();
        _choices.Add(Outfit.AsSquad);
        _choices.Add(Outfit.None);
        int newest = 0;
        for (int i = 0; i < outfits.Count; i++)
        {
            var outfit = outfits[i];
            var card = CardOf(outfit.Id);
            if (card.Name != outfit.Name) (card.Name, card.AsSquad) = (outfit.Name, "Squad's: " + outfit.Name);
            _outfits.Add(outfit.Id);
            _choices.Add(outfit.Id);
            newest = Math.Max(newest, outfit.Id);
        }
        // The one just asked for has the highest number there is now.
        if (_choosingNew && newest > _known) (_chosen, _choosingNew, _picking) = (newest, false, -1);
        if (!_outfits.Contains(_chosen)) (_chosen, _picking) = (_outfits.Count > 0 ? _outfits[0] : 0, -1);

        for (int i = 0; i < _clan.Stores.Count; i++)
        {
            var row = _clan.Stores[i];
            if (!_stores.TryGetValue(row.Site, out var store)) _stores[row.Site] = store = new Store(row.Site);
            (store.Name, store.Used, store.Forbidden) = (row.Name, row.Used, row.Forbidden);
        }
        if (_picking >= 0) Fill((GearSlot)_picking);
    }

    Card CardOf(int id) => _cards.TryGetValue(id, out var card) ? card : _cards[id] = new Card(id);
    string NameOf(int outfit) => outfit == Outfit.None ? "Nothing" : _cards.TryGetValue(outfit, out var card) ? card.Name : "?";

    string Label(int choice, int squads) => choice switch
    {
        Outfit.AsSquad => squads != Outfit.None && _cards.TryGetValue(squads, out var card) ? card.AsSquad : "Squad's: nothing",
        _ => NameOf(choice),
    };

    int Next(int now, int step, int first)
    {
        // The first entries of the list are "as the squad" and "nothing"; a squad has no "as the squad".
        int count = _choices.Count - first, at = Math.Max(0, _choices.IndexOf(now) - first);
        return _choices[first + (at + step + count) % count];
    }

    #region Who wears it

    /// <summary>True: the player asks for the outfits page.</summary>
    public bool Wearers(UiRect area)
    {
        Read();
        var ui = paint.Ui;
        float s = paint.S, x = area.X + 4 * s;
        bool go = false;
        paint.Text("Worker", x + 26 * s, area.Y, 20 * s, paint.Head, 11);
        paint.Text("Wears", x + Choice * s, area.Y, 20 * s, paint.Head, 11);
        paint.Text("Gear news", x + Note * s, area.Y, 20 * s, paint.Head, 11);

        var list = new UiRect(area.X, area.Y + 22 * s, area.Width, area.Height - 22 * s);
        var lines = board.Lines;
        float height = 8 + (_outfits.Count == 0 ? 32 : 0);
        for (int i = 0; i < lines.Count; i++) height += lines[i].Kind == LineKind.Squad ? SquadRow : Paint.Row;

        float y = paint.BeginList(WearList, list, height * s);
        try
        {
            if (_outfits.Count == 0)
            {
                paint.Text("No outfits yet. An outfit says what to wear in each slot.", x + 4 * s, y, 26 * s, paint.Bright, 13);
                if (ui.Button("first-outfit", paint.At(x, y, Choice + 130, 2, 130, 22), "Make an outfit")) go = true;
                y += 32 * s;
            }
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                float tall = (line.Kind == LineKind.Squad ? SquadRow : Paint.Row) * s;
                if (Paint.Visible(list, y, tall))
                {
                    if (line.Kind == LineKind.Squad) Squad(line.Squad!, x, y, list.Width - 18 * s);
                    else if (line.Kind == LineKind.Person) Person(line.Face!, line.Squad!, x, y, list);
                    else paint.Text(line.Text, x + 24 * s, y, tall, paint.Dim, 11);
                }
                y += tall;
            }
        }
        finally { paint.EndList(WearList, list, height * s); }
        return go;
    }

    void Squad(Block squad, float x, float y, float width)
    {
        var ui = paint.Ui;
        float s = paint.S;
        ui.Rule(x, y + 1 * s, width, true);
        paint.Text(paint.Fit(ref squad.FitName, squad.Name, 200 * s, 13), x + 4 * s, y + 2 * s, 28 * s, paint.Bright, 13);
        if (squad.Autonomous) paint.Text("Run by Squad Autonomy, so Taskmaster leaves it alone", x + Choice * s, y + 2 * s, 28 * s, paint.Dim, 11);
        else if (!squad.Managed) paint.Text("Not managed. Tick this squad on the Work tab.", x + Choice * s, y + 2 * s, 28 * s, paint.Dim, 11);
        if (!squad.Managed || squad.Autonomous) return;

        int step = paint.Stepper(squad.LessId, squad.MoreId, paint.At(x, y, Choice, 5, 240, 22), NameOf(squad.Outfit),
            "What this squad wears, unless someone has their own", _outfits.Count > 0, _outfits.Count > 0);
        if (step != 0)
        {
            int next = Next(squad.WantedOutfit.From(squad.Outfit), step, 1);
            squad.WantedOutfit.Ask(next);
            model.Send(new SquadOutfit(squad.Id, next) { Tick = model.Tick });
        }
        if (ui.Button(squad.EquipId, paint.At(x, y, Equip, 5, 96, 22), "Equip all", disabled: squad.Ready.Count == 0,
                tooltip: "Everyone of this squad fetches their outfit now"))
            model.Send(new EquipNow([.. squad.Ready]) { Tick = model.Tick });
    }

    void Person(Face who, Block squad, float x, float y, UiRect list)
    {
        var ui = paint.Ui;
        float s = paint.S;
        bool dim = who.Excluded || who.Away;
        paint.Text(paint.Fit(ref who.FitName, who.Name, 200 * s), x + 24 * s, y, 26 * s, dim ? paint.Dim : paint.Main);
        if (who.Excluded)
        {
            paint.Text("Left out (Work tab)", x + Choice * s, y, 26 * s, paint.Dim, 11);
            return;
        }

        int step = paint.Stepper(who.LessId, who.MoreId, paint.At(x, y, Choice, 3, 240, 20), Label(who.Outfit, squad.Outfit),
            "Their own outfit, or their squad's", _outfits.Count > 0, _outfits.Count > 0);
        if (step != 0)
        {
            int next = Next(who.WantedOutfit.From(who.Outfit), step, 0);
            who.WantedOutfit.Ask(next);
            model.Send(new PersonOutfit(who.Just, next) { Tick = model.Tick });
        }
        if (ui.Button(who.EquipId, paint.At(x, y, Equip, 3, 96, 20), "Equip now", disabled: who.Away, tooltip: "Fetch the outfit now"))
            model.Send(new EquipNow(who.Just) { Tick = model.Tick });

        var note = new UiRect(x + Note * s, y, list.X + list.Width - 18 * s - x - Note * s, 26 * s);
        string said = who.Away ? "Away (player offline)" : who.Note;
        paint.Text(paint.Fit(ref who.FitNote, said, note.Width, 11), note.X, y, note.Height, paint.Bright, 11);
        paint.Tip(note, said);
    }

    #endregion

    #region Outfits

    public void Outfits(UiRect area)
    {
        Read();
        var ui = paint.Ui;
        float s = paint.S, left = 200 * s;

        var list = new UiRect(area.X, area.Y, left, area.Height - 32 * s);
        float height = (8 + Math.Max(1, _outfits.Count) * 28) * s;
        float y = paint.BeginList(OutfitList, list, height);
        try
        {
            if (_outfits.Count == 0) paint.Text("No outfits yet", list.X + 10 * s, y, 26 * s, paint.Dim);
            for (int i = 0; i < _outfits.Count; i++, y += 28 * s)
            {
                int id = _outfits[i];
                var card = CardOf(id);
                if (ui.Button(card.Id, new UiRect(list.X + 4 * s, y, list.Width - 18 * s, 25 * s), paint.Fit(ref card.Fit, card.Name, list.Width - 40 * s, 11), _chosen == id))
                    (_chosen, _picking) = (id, -1);
            }
        }
        finally { paint.EndList(OutfitList, list, height); }

        bool full = _outfits.Count >= Outfit.Most;
        if (ui.Button("outfit-new", new UiRect(area.X, area.Y + area.Height - 28 * s, left, 26 * s), "New outfit", disabled: full,
                tooltip: full ? "That is as many as a clan can have" : "Makes an outfit that leaves every slot alone, to change from there"))
            Make();

        var rest = new UiRect(area.X + left + 12 * s, area.Y, area.Width - left - 12 * s, area.Height);
        if (Chosen() is not { } outfit)
        {
            paint.Text("Make an outfit, then say what it wears in each slot.", rest.X, rest.Y, 26 * s, paint.Dim);
            return;
        }

        var name = new UiRect(rest.X, rest.Y, 300 * s, 28 * s);
        ui.Well(name);
        var inside = new UiRect(name.X + 8 * s, name.Y + 2 * s, name.Width - 16 * s, 24 * s);
        if (Kit.Name(paint.Context, ui, 0x466F72656D616EUL ^ (ulong)outfit.Id, inside, outfit.Name, out var typed))
        {
            paint.Tip(name, "Click to rename. Enter keeps it.");
            if (typed is { Length: > 0 } && typed != outfit.Name)
                Save(Latest(outfit) with { Name = typed.Length > Outfit.MostName ? typed[..Outfit.MostName] : typed });
        }
        else paint.Text(outfit.Name, inside.X, inside.Y, inside.Height, paint.Bright, 15);

        bool sure = _asked > Environment.TickCount64;
        if (ui.Button("outfit-delete", new UiRect(rest.X + rest.Width - 110 * s, rest.Y + 2 * s, 110 * s, 24 * s), sure ? "Sure?" : "Delete", danger: sure,
                tooltip: "Deletes this outfit. Who had it wears their squad's. Click twice."))
        {
            if (sure)
            {
                _asked = 0;
                model.Send(new DeleteOutfit(outfit.Id) { Tick = model.Tick });
            }
            else _asked = Environment.TickCount64 + 4000;
        }

        if (_picking >= 0) Picker(outfit, new UiRect(rest.X, rest.Y + 40 * s, rest.Width, rest.Height - 40 * s));
        else
            for (int k = 0; k < Outfit.SlotCount; k++)
                Slot(outfit, (GearSlot)k, rest.X, rest.Y + (44 + k * 34) * s, rest.Width);
    }

    Outfit? Chosen()
    {
        var outfits = model.Clan.Outfits;
        for (int i = 0; i < outfits.Count; i++)
            if (outfits[i].Id == _chosen) return outfits[i];
        return null;
    }

    void Make()
    {
        int n = 1;
        while (model.Clan.Outfits.Any(o => o.Name == $"Outfit {n}")) n++;
        _known = model.Clan.Outfits.Count == 0 ? 0 : model.Clan.Outfits.Max(o => o.Id);
        _choosingNew = true;
        model.Send(new SaveOutfit(new Outfit(0, $"Outfit {n}", [.. Enumerable.Repeat(SlotRule.Leave, Outfit.SlotCount)])) { Tick = model.Tick });
    }

    void Slot(Outfit outfit, GearSlot slot, float x, float y, float width)
    {
        var ui = paint.Ui;
        float s = paint.S;
        var rule = outfit[slot];
        var ids = _slots[(int)slot];
        paint.Text(Words.Slots[(int)slot], x + 4 * s, y, 26 * s, paint.Head, 13);

        if (ui.Button(ids.Leave, paint.At(x, y, 92, 1, 70, 24), "Leave", rule.Mode == SlotMode.Leave, tooltip: "Whatever they wear there stays")
            && rule.Mode != SlotMode.Leave) Change(outfit, slot, SlotRule.Leave);
        if (ui.Button(ids.Best, paint.At(x, y, 166, 1, 70, 24), "Best", rule.Mode == SlotMode.Best, tooltip: "The best piece in your storages")
            && rule.Mode != SlotMode.Best) Change(outfit, slot, new SlotRule(SlotMode.Best, Usual(slot), ""));
        if (ui.Button(ids.Item, paint.At(x, y, 240, 1, 70, 24), "Item", rule.Mode == SlotMode.Item, tooltip: "One item you name, the best one of it"))
        {
            _picking = (int)slot;
            Fill(slot);
        }

        float from = x + 324 * s, room = x + width - from;
        if (rule.Mode == SlotMode.Leave) paint.Text("Stays as it is", from, y, 26 * s, paint.Dim, 11);
        else if (rule.Mode == SlotMode.Item)
        {
            if (ui.Button(ids.Pick, new UiRect(from, y + 1 * s, MathF.Min(room, 300 * s), 24 * s),
                    paint.Fit(ref ids.Fit, ItemName(rule.Item), MathF.Min(room, 300 * s) - 24 * s, 11), tooltip: "Click to pick another"))
            {
                _picking = (int)slot;
                Fill(slot);
            }
        }
        else if (slot is GearSlot.Crossbow or GearSlot.Bolts) paint.Text("The best one there is", from, y, 26 * s, paint.Dim, 11);
        else
        {
            var fits = Fits(slot);
            int at = Math.Max(0, fits.IndexOf(rule.Focus)), focus = (int)rule.Focus;
            int step = paint.Stepper(ids.Less, ids.More, new UiRect(from, y + 2 * s, MathF.Min(room, 220 * s), 22 * s), Words.Focuses[focus], Words.FocusTips[focus]);
            if (step != 0) Change(outfit, slot, rule with { Focus = fits[(at + step + fits.Length) % fits.Length] });
        }
    }

    static Focus Usual(GearSlot slot) => slot switch
    {
        GearSlot.Weapon or GearSlot.Bolts => Focus.Damage,
        GearSlot.Crossbow => Focus.Crossbow,
        _ => Focus.Protection,
    };

    static readonly Focus[] ForArmour = [Focus.Protection, Focus.Fists, Focus.Crossbow, Focus.Stealth, Focus.Speed];
    static readonly Focus[] ForWeapons = [Focus.Damage, Focus.Protection];
    static ReadOnlySpan<Focus> Fits(GearSlot slot) => slot == GearSlot.Weapon ? ForWeapons : ForArmour;

    void Change(Outfit outfit, GearSlot slot, SlotRule rule)
    {
        var basis = Latest(outfit);
        SlotRule[] slots = [.. basis.Slots];
        slots[(int)slot] = rule;
        Save(basis with { Slots = slots });
    }

    /// <summary>The outfit with what was just asked of it, so that one change does not take back the one before.</summary>
    Outfit Latest(Outfit sent) => _edited.From(sent) is { } asked && asked.Id == sent.Id ? asked : sent;

    void Save(Outfit outfit)
    {
        _edited.Ask(outfit);
        model.Send(new SaveOutfit(outfit) { Tick = model.Tick });
    }

    string ItemName(string record)
    {
        if (_itemNames.TryGetValue(record, out var name)) return name;
        return _itemNames[record] = paint.Context.Data.Find(record)?.Name?.Trim() is { Length: > 0 } found ? found : record;
    }

    void Fill(GearSlot slot)
    {
        _wares.Clear();
        var stock = model.Clan.Stock;
        for (int i = 0; i < stock.Count; i++)
            if (stock[i].Slot == slot)
                _wares.Add(new Ware("ware" + stock[i].Record, stock[i].Record, ItemName(stock[i].Record), $"best quality {stock[i].Best}, {stock[i].Count} in storage"));
        _wares.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
    }

    void Picker(Outfit outfit, UiRect area)
    {
        var ui = paint.Ui;
        float s = paint.S;
        var slot = (GearSlot)_picking;
        paint.Text($"Pick the item for this slot: {Words.Slots[_picking]}", area.X + 4 * s, area.Y, 24 * s, paint.Head, 13);
        if (ui.Button("pick-back", new UiRect(area.X + area.Width - 110 * s, area.Y, 110 * s, 24 * s), "Back", tooltip: "Leave the slot as it was"))
        {
            _picking = -1;
            return;
        }

        var list = new UiRect(area.X, area.Y + 30 * s, area.Width, area.Height - 30 * s);
        float height = (8 + Math.Max(1, _wares.Count) * 28) * s;
        float y = paint.BeginList(PickList, list, height);
        try
        {
            if (_wares.Count == 0) paint.Text("Nothing for this slot lies in your ticked storages.", list.X + 10 * s, y, 26 * s, paint.Dim);
            for (int i = 0; i < _wares.Count; i++, y += 28 * s)
            {
                if (!Paint.Visible(list, y, 28 * s)) continue;
                var ware = _wares[i];
                if (ui.Button(ware.Id, new UiRect(list.X + 4 * s, y, 320 * s, 25 * s), ware.Name, outfit[slot].Item == ware.Record))
                {
                    Change(outfit, slot, new SlotRule(SlotMode.Item, Focus.Protection, ware.Record));
                    _picking = -1;
                }
                paint.Text(ware.Detail, list.X + 336 * s, y, 25 * s, paint.Dim, 11);
            }
        }
        finally { paint.EndList(PickList, list, height); }
    }

    #endregion

    #region Storages

    public void Stores(UiRect area)
    {
        Read();
        var ui = paint.Ui;
        float s = paint.S;
        paint.Text("Gear may be taken from", area.X + 4 * s, area.Y, 20 * s, paint.Head, 11);
        var list = new UiRect(area.X, area.Y + 22 * s, area.Width, area.Height - 22 * s);
        var stores = model.Clan.Stores;
        float height = (8 + Math.Max(1, stores.Count) * Paint.Row) * s;
        float x = list.X + 4 * s, y = paint.BeginList(StoreList, list, height);
        try
        {
            if (stores.Count == 0)
                paint.Text("No storages yet. They show here once a squad is ticked and the base has storage.", x + 4 * s, y, 26 * s, paint.Dim);
            for (int i = 0; i < stores.Count; i++, y += Paint.Row * s)
            {
                if (!Paint.Visible(list, y, Paint.Row * s) || !_stores.TryGetValue(stores[i].Site, out var store)) continue;

                if (ui.Tick(store.Id, paint.At(x, y, 4, 4, 18, 18), store.Used, store.Forbidden ? "Forbidden in the game: see Take priority on its panel"
                        : store.Used ? "Untick to keep what is in here" : "Tick to let outfits take from here") && !store.Forbidden)
                    model.Send(new UseStore(store.Site, !store.Used) { Tick = model.Tick });
                paint.Text(paint.Fit(ref store.Fit, store.Name, 320 * s), x + 32 * s, y, 26 * s, store.Used ? paint.Main : paint.Dim);
                if (!store.Used) paint.Text(store.Forbidden ? "Forbidden" : "Left alone", x + 360 * s, y, 26 * s, paint.Dim, 11);
            }
        }
        finally { paint.EndList(StoreList, list, height); }
    }

    #endregion
}
