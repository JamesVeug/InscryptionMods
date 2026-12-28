using System.Linq;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Cards.Talking
{
    /// <summary>
    /// Something that makes a card say its lines.
    /// </summary>
    public class TalkEvent
    {
        public const string Drawn = "OnDrawn";

        /// <summary>
        /// A card of a file never says these lines. But without them, the game leaves out those for <see cref="Drawn"/> half of the time.
        /// </summary>
        public const string DrawnFallback = "OnDrawnFallback";

        public static readonly TalkEvent[] All =
        {
            new TalkEvent(Drawn, "Drawn", "Once in a battle. In a battle with a boss it only says what it has for that boss"),
            new TalkEvent("OnPlayFromHand", "Played", "When you play it from your hand"),
            new TalkEvent("OnAttacked", "Attacked", "When a card attacks it"),
            new TalkEvent("OnSacrificed", "Sacrificed", "When you sacrifice it for another card"),
            new TalkEvent("OnBecomeSelectablePositive", "To pick, for something good", "When you can pick it at the stones, or with a sigil like Hoarder"),
            new TalkEvent("OnBecomeSelectableNegative", "To pick, for something risky", "When you can pick it for the campfire, to be copied, or to be removed"),
            new TalkEvent("OnSelectedForCardMerge", "Gets a sigil", "When you pick it at the stones to get the sigils of another card"),
            new TalkEvent("OnSelectedForCardRemove", "Leaves the deck", "When you pick it to be removed from your deck"),
            new TalkEvent("OnSelectedForDeckTrial", "In a deck trial", "When it is one of the cards of a trial"),
            new TalkEvent("OnDiscoveredInExploration", "Found in the cabin", "Only for cards that a mod puts in the cabin of the story"),
            new TalkEvent("ProspectorBoss", "Drawn against the Prospector", "Instead of the usual lines"),
            new TalkEvent("AnglerBoss", "Drawn against the Angler", "Instead of the usual lines"),
            new TalkEvent("TrapperTraderBoss", "Drawn against the Trapper", "Instead of the usual lines"),
            new TalkEvent("LeshyBoss", "Drawn against Leshy", "Instead of the usual lines"),
            new TalkEvent("RoyalBoss", "Drawn against Royal", "Instead of the usual lines"),
            new TalkEvent("DefaultOpponent", "Drawn against another boss", "One that has no type of its own")
        };

        /// <summary>What the file calls it.</summary>
        public string Id { get; }

        public string Label { get; }

        /// <summary>When the game does it.</summary>
        public string When { get; }

        private TalkEvent(string id, string label, string when)
        {
            Id = id;
            Label = label;
            When = when;
        }

        public static TalkEvent Find(string id) => All.FirstOrDefault(a => a.Id == id);

        public static string GetLabel(string id) => Find(id)?.Label ?? $"{Names.Spaced(id ?? "?")} (unknown)";
    }
}
