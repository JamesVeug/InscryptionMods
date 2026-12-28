using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Encounters.Pages
{
    /// <summary>
    /// The cards that can come in the place of others.
    /// </summary>
    public class RandomPage : BookPage<EncounterDocument>
    {
        public override string Title => "Random cards";
        public override string Tab => "Random";

        public override void Build(PageContent content)
        {
            content.Heading("Random cards");
            content.Note("Every card of the plan has its own chance to become one of these. Set that chance on the page Turns.");
            EncounterLists.Add(content, Book, "Random cards", "None yet, so nothing is replaced by chance.", "Add or remove cards...", GameLists.GetCards, () => Document.Info.randomReplacementCards);
            content.Note("Cards that the player has not unlocked yet are left out.");
        }
    }
}
