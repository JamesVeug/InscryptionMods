using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Encounters.Pages
{
    /// <summary>
    /// What Leshy's totem is when the encounter comes with one.
    /// </summary>
    public class TotemPage : BookPage<EncounterDocument>
    {
        public override string Title => "Totem";

        public override void Build(PageContent content)
        {
            content.Heading("Tribes");
            content.Note("On some places of the map Leshy has a totem. It is for the first tribe of this list. With birds in the list, the player gets obstacles that block fliers.");
            EncounterLists.Add(content, Book, "Tribes", "None yet. Then it is the tribe that most of its cards have.", "Add or remove tribes...", GameLists.GetTribes, () => Document.Info.dominantTribes);

            content.Heading("Not on the totem");
            content.Note("Sigils that would do nothing for these cards, or too much.");
            EncounterLists.Add(content, Book, "Not on the totem", "None yet, so the totem can have any sigil that Leshy may use.", "Add or remove sigils...", GameLists.GetSigils, () => Document.Info.redundantAbilities);
        }
    }
}
