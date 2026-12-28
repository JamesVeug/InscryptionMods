using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using InscryptionEditorMod.Testing;
using UnityEngine;

namespace InscryptionEditorMod.Encounters.Pages
{
    /// <summary>
    /// Playing a battle against the encounter.
    /// </summary>
    public class EncounterTryPage : TryPage
    {
        private new EncounterDocument Document => (EncounterDocument)base.Document;

        public override void Build(PageContent content)
        {
            AddResult(content);

            content.Heading("The battle");
            content.Value("Against", Names.Spaced(Document.Name), "As it is now, also if it is not saved");
            content.Slider("Difficulty", () => Document.Difficulty, a => Document.Difficulty = Mathf.RoundToInt(a), EncounterDocument.MinDifficulty, EncounterDocument.MaxDifficulty, 1f, null,
                "The stage below sets it to what the game has there. The page Preview shows the cards");
            content.ToolToggle("With a totem", Setup.LeshysTotem, a => Setup.LeshysTotem = a, "As on the places of the map where Leshy has one");

            AddDeck(content, "To play against it");
            AddLuck(content);
            AddStart(content);
        }
    }
}
