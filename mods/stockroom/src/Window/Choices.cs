using Meitou.Modding;

namespace Stockroom.Window;

enum Layout { Tiles, List }

enum SortBy { Most, Name, Fullest }

/// <summary>
/// What the cog holds. The player's own, kept in their <c>meitou.user.json</c> and never sent to a server (docs/modding.md "Settings"); also on the
/// Settings screen's Mods page.
/// </summary>
sealed class Choices
{
    [Setting("Layout", Hint = "Stockroom's item page: tiles or a list.")]
    public Layout Layout { get; set; } = Layout.Tiles;

    [Setting("Sort by", Hint = "The order of items on Stockroom's item page.")]
    public SortBy Sort { get; set; } = SortBy.Most;

    [Setting("Count what people carry", Hint = "Adds what your people at an outpost carry to its totals.")]
    public bool CountCarried { get; set; }
}
