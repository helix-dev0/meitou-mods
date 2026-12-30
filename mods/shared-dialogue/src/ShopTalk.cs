using System.Reflection;
using System.Runtime.CompilerServices;
using Meitou.Data.Gameplay.Dialogue;
using Meitou.Simulation.Dialogue;

namespace SharedDialogue;

/// <summary>
/// Tells the conversations about shopping, which stay the talker's own, a plastic surgeon's among them. As the game's own test for a trader
/// (DialogueSystem.LeadsToTrade): the line on screen, or one below it whatever its conditions, opens a trade or the surgeon's editor. World's thread
/// only.
/// </summary>
sealed class ShopTalk
{
    static readonly Type s_conversation = typeof(DialogueSystem).GetNestedType("Conversation", BindingFlags.NonPublic)
        ?? throw new MissingMemberException(nameof(DialogueSystem), "Conversation");
    static readonly FieldInfo s_line = Field("Line"), s_root = Field("Root");

    /// <summary>What was found below each line: asked every tick while a shop's window is open.</summary>
    readonly Dictionary<DialogueNode, (bool Sells, bool WindsUp)> _known = [];

    /// <summary>The conversations that could end in a sale, by the game's own object.</summary>
    readonly ConditionalWeakTable<object, object> _shops = [];

    public void Clear() => _known.Clear();

    /// <summary>
    /// Whether <paramref name="conversation"/> can still end in a sale, or could and only winds up: the talker has nothing more to say ("Lie on the
    /// repair bed").
    /// </summary>
    public bool IsShopping(object conversation)
    {
        // No line yet: the player's side speaks first, and the replies are the root's.
        if ((s_line.GetValue(conversation) ?? s_root.GetValue(conversation)) is not DialogueNode line) return false;

        if (!_known.TryGetValue(line, out var known))
        {
            _known[line] = known = (Leads(line, Sells, []), line.Children.All(n => n.Children.Count == 0 && !IsReply(n)));
        }
        if (known.Sells) _shops.TryAdd(conversation, conversation);
        return known.Sells || (known.WindsUp && _shops.TryGetValue(conversation, out _));
    }

    /// <summary>Whether the line or one below it has such an effect. A line can lead back up, so each is asked once.</summary>
    static bool Leads(DialogueNode node, Func<DialogueEffect, bool> effect, HashSet<DialogueNode> seen) =>
        seen.Add(node) && (node.Effects.Any(effect) || node.Children.Any(n => Leads(n, effect, seen)));

    static bool Sells(DialogueEffect e) => e.Action is DialogueActions.Trade or DialogueActions.CharacterEditor
        or DialogueActions.ChooseSlavesSelling or DialogueActions.ChooseSlavesBuying or DialogueActions.ChooseAnimalsBuying;

    static bool IsReply(DialogueNode n) => n.Speaker is Talker.Target or Talker.TargetIfPlayer or Talker.TargetWithRace;

    static FieldInfo Field(string name) => s_conversation.GetField(name) ?? throw new MissingFieldException("Conversation", name);
}
