using Meitou.Modding;
using Stockroom.Core;

namespace Stockroom.Window;

enum Page { Items, Storages, Production }

/// <summary>
/// What the window shows: the player's place in it, and the outpost's lists, worked out again only when a new view arrives or a choice changes.
/// </summary>
sealed class Screen(ModContext context, Func<StockroomView> view, Choices choices)
{
    public ModContext Context => context;
    public readonly GameFacts Facts = new(context);
    public readonly Paint Paint = new();
    public readonly Choices Choices = choices;

    public Page Page;
    /// <summary>The item tab: -1 for All, else an <see cref="ItemKind"/>.</summary>
    public int Category = -1;
    public bool Rates;
    public string Search = "";
    /// <summary>The outpost on show.</summary>
    public int Town = int.MinValue;
    public string Item = "", Site = "", Node = "";
    /// <summary>The storage groups unfolded.</summary>
    public readonly HashSet<string> Unfolded = new(StringComparer.Ordinal);
    /// <summary>Something that changes a list was chosen.</summary>
    public bool Dirty = true;
    /// <summary>A number that grows whenever the lists were made again.</summary>
    public int Version;

    StockroomView? _view;
    int _faction = int.MinValue;

    public ClanStock? Clan { get; private set; }
    /// <summary>The server has sent something.</summary>
    public bool Heard { get; private set; }
    public Outpost? Outpost { get; private set; }
    public Stockpile? Pile { get; private set; }
    public Plant? Plant { get; private set; }

    public void Refresh(int faction)
    {
        var now = view();
        if (!Dirty && ReferenceEquals(now, _view) && faction == _faction) return;

        (_view, _faction, Dirty) = (now, faction, false);
        Version++;
        (Heard, Clan, Outpost) = Viewer.Of(now, faction, Town);
        if (Outpost is null)
        {
            (Pile, Plant) = (null, null);
            return;
        }
        Town = Outpost.Town;
        Pile = Stockpile.Of(Outpost, Facts, Choices.CountCarried, Choices.Sort);
        Plant = Plant.Of(Outpost, Facts);
    }

    public bool Matches(string name) => Search.Length == 0 || name.Contains(Search, StringComparison.CurrentCultureIgnoreCase);
}
