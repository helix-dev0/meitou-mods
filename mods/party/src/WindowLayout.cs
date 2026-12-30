using System.Text;
using Meitou.Data.Ui;

namespace Party;

/// <summary>
/// The window's MyGUI layout, from the game's own skins: a scrolling list holding pools of rows, which <see cref="PartyWindow"/> places and hides. Sizes
/// are layout pixels (UI scale 1).
/// </summary>
static class WindowLayout
{
    public const float Width = 340, MostHeight = 460, Frame = 57, ListWidth = 304;
    public const int People = 32, Squads = 16, Ticks = 24, Mains = 32, Notes = 8;

    const string List = "party-list";
    const string Ink = "0.871345 0.845139 0.810198";

    public static string ListName => List;

    /// <summary>The bar that collapses the window.</summary>
    public const string Mates = "party-mates";

    /// <summary>The bar that opens and closes the player's own squads.</summary>
    public const string Mine = "party-mine";

    public const string Root = "party-root";

    public static MyGuiLayout Build()
    {
        var x = new StringBuilder();
        x.Append("<MyGUI type=\"Layout\" version=\"3.2.0\">");
        // The frame as a share of the screen, as the game's own windows: one in pixels does not grow with the screen, where its placed rows do.
        x.Append(FormattableString.Invariant(
            $"<Widget type=\"Window\" skin=\"Kenshi_WindowCX\" position_real=\"0 0 {Width / 1920} {MostHeight / 1080}\" layer=\"Window\" name=\"{Root}\">"));
        x.Append("<Property key=\"Caption\" value=\"PARTY\"/>");
        Open(x, "ScrollView", "Kenshi_ScrollViewEmpty", List, 0, 0, 10, 10, "", ("CanvasAlign", "Left Top"));
        Leaf(x, "Button", "Kenshi_Button1", Mates, ("TextColour", Ink));
        Leaf(x, "Button", "Kenshi_Button1", Mine, ("TextColour", Ink));
        for (int i = 0; i < Notes; i++) Text(x, $"note{i}", "Left VCenter");
        Pool(x, "p", People, Person);
        Pool(x, "q", Squads, Squad);
        Pool(x, "t", Ticks, Tick);
        Pool(x, "m", Mains, Main);
        x.Append("</Widget></Widget></MyGUI>");
        return MyGuiReader.ParseLayout(x.ToString());
    }

    /// <summary>A character: its plate (the button), portrait, name, status and life bar, the button to follow them, and the arrow that shows the squad.</summary>
    static void Person(StringBuilder x, string row)
    {
        Leaf(x, "Button", "Kenshi_Button1", row + "fold", ("TextColour", Ink));
        Leaf(x, "Button", "Kenshi_Button1", row + "go");
        Leaf(x, "Button", "Kenshi_Button1", row + "after", ("TextColour", Ink));
        Leaf(x, "ImageBox", "ImageBox", row + "face", ("NeedMouse", "false"));
        Text(x, row + "name", "Left VCenter");
        Text(x, row + "state", "Right VCenter");
        Leaf(x, "Widget", "Kenshi_LifeBarHurtSkin", row + "lost", ("NeedMouse", "false"));
        Leaf(x, "Widget", "Kenshi_LifeBarSkin", row + "life", ("NeedMouse", "false"));
    }

    static void Squad(StringBuilder x, string row)
    {
        Leaf(x, "Button", "Kenshi_Button1", row + "fold", ("TextColour", Ink));
        Text(x, row + "name", "Left VCenter");
        Text(x, row + "rule", "Left VCenter");
        Leaf(x, "Button", "Kenshi_TickButton2", row + "private", ("Caption", "Private"), ("TextColour", Ink));
        Leaf(x, "Button", "Kenshi_TickButton2", row + "shared", ("Caption", "Shared"), ("TextColour", Ink));
    }

    static void Tick(StringBuilder x, string row)
    {
        Leaf(x, "Button", "Kenshi_TickBoxSkin", row + "box");
        Text(x, row + "name", "Left VCenter");
    }

    static void Main(StringBuilder x, string row)
    {
        Text(x, row + "name", "Left VCenter");
        Leaf(x, "Button", "Kenshi_TickButton2", row + "set", ("TextColour", Ink));
    }

    static void Pool(StringBuilder x, string kind, int count, Action<StringBuilder, string> row)
    {
        for (int i = 0; i < count; i++)
        {
            Open(x, "Widget", "PanelEmpty", $"{kind}{i}", 0, 0, ListWidth, 20, "");
            row(x, $"{kind}{i}-");
            x.Append("</Widget>");
        }
    }

    static void Text(StringBuilder x, string name, string align) =>
        Leaf(x, "TextBox", "Kenshi_TextboxStandardText", name, ("TextAlign", align), ("TextColour", Ink), ("NeedMouse", "false"));

    static void Leaf(StringBuilder x, string type, string skin, string name, params ReadOnlySpan<(string Key, string Value)> properties)
    {
        Open(x, type, skin, name, 0, 0, 10, 10, "", properties);
        x.Append("</Widget>");
    }

    static void Open(StringBuilder x, string type, string skin, string name, float left, float top, float width, float height, string more,
        params ReadOnlySpan<(string Key, string Value)> properties)
    {
        x.Append($"<Widget type=\"{type}\" skin=\"{skin}\" position=\"{left} {top} {width} {height}\" {more} name=\"{name}\">");
        foreach (var (key, value) in properties) x.Append($"<Property key=\"{key}\" value=\"{value}\"/>");
    }
}
