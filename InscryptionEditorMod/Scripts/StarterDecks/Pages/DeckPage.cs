using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;

namespace InscryptionEditorMod.StarterDecks.Pages
{
    /// <summary>
    /// Opening, saving and naming the deck, and when it is unlocked.
    /// </summary>
    public class DeckPage : DocumentPage<StarterDeckDocument>
    {
        public override string Title => "Deck";
        protected override string Noun => "deck";
        protected override string NewHint => "Starts without cards";

        /// <summary>The first challenge level at which a new run asks for a deck. The game only counts its own decks for that.</summary>
        private static int FirstChoice => Enumerable.Range(1, AscensionUnlockSchedule.MAX_CHALLENGE_LEVEL).First(a => AscensionUnlockSchedule.NumStarterDecksUnlocked(a) > 1);

        public override void Build(PageContent content)
        {
            AddName(content, "Name", () => Document.Name, "Saves know the deck by this, so keep it once others play with it. The short name of your mod is always in front");
            AddButtons(content);

            content.Heading("In the game");
            content.WholeSlider("Unlock level", () => Document.Info.unlockLevel, a => Document.Info.unlockLevel = a, 0, AscensionUnlockSchedule.MAX_CHALLENGE_LEVEL, Refresh.None,
                "The challenge level of Kaycee's Mod that a player needs for it");
            content.Note(Document.Info.unlockLevel <= FirstChoice
                ? $"Players can pick it from challenge level {FirstChoice}. Before that the game does not let them pick any deck."
                : $"Players can pick it from challenge level {Document.Info.unlockLevel}. Until then it is a lock on the start screen.");
            content.Value("Cards", Document.Info.cards.Length.ToString(), "Change them on the page Cards", () => Book.Turn(Book.Pages.First(a => a is DeckCardsPage)));
            if (Document.Icon == null)
            {
                content.Note("It has no icon yet, so its place on the start screen is empty. Draw or pick one on the page Icon.");
            }
        }
    }
}
