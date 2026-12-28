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

        public override void Build(PageContent content)
        {
            content.TextField("Name", () => Document.Info.displayedName, SetTitle, "The game itself does not show it, other mods can");
            AddName(content, "Id", () => Document.Name, "Saves know the deck by this, so keep it once others play with it. The short name of your mod is always in front");
            AddButtons(content);

            content.Heading("In the game");
            content.WholeSlider("Unlock level", () => Document.Info.unlockLevel, a => Document.Info.unlockLevel = a, 0, AscensionUnlockSchedule.MAX_CHALLENGE_LEVEL, Refresh.None,
                "The challenge level of Kaycee's Mod that a player needs for it");
            content.Note(Document.Info.unlockLevel <= 1 ? "Everyone can pick it from the start." : $"Players can pick it from challenge level {Document.Info.unlockLevel}. Until then it is a lock on the start screen.");
            content.Value("Cards", Document.Info.cards.Length.ToString(), "Change them on the page Cards", () => Book.Turn(Book.Pages.First(a => a is DeckCardsPage)));
            if (Document.Icon == null)
            {
                content.Note("It has no icon yet, so its place on the start screen is empty. Draw or pick one on the page Icon.");
            }
        }

        private void SetTitle(string text)
        {
            string title = text.Trim();
            if (title.Length > 0 && title != Document.Info.displayedName)
            {
                Document.Change(Refresh.None, () => Document.Info.displayedName = title);
            }
        }
    }
}
