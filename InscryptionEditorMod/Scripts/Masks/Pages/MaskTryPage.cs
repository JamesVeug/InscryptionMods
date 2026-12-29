using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Pages;
using InscryptionEditorMod.Testing;

namespace InscryptionEditorMod.Masks.Pages
{
    /// <summary>
    /// Leshy with the mask on, and the parts of the game where he wears it.
    /// </summary>
    public class MaskTryPage : TryPage
    {
        private readonly MaskTable table;

        private new MaskDocument Document => (MaskDocument)base.Document;

        public MaskTryPage(MaskTable table)
        {
            this.table = table;
        }

        public override void Build(PageContent content)
        {
            if (TestBench.Result?.Event == null)
            {
                // The cards of an event say nothing about the mask
                AddResult(content);
            }

            content.Heading("On Leshy");
            content.Button(table.Worn ? "Take it off" : "Leshy puts it on", Switch, "Right here, across the table");
            content.Note("He always takes this one here, also a mask that he only wears sometimes.");

            IReadOnlyList<MaskScene> scenes = MaskScene.Get(Document.Worn);
            content.Heading("In the game");
            if (scenes.Count == 0)
            {
                content.Note(Document.IsNew ? "The game itself never puts this mask on, so there is nothing more to try." : "Only the mod that it belongs to puts this mask on.");
                return;
            }
            foreach (MaskScene scene in scenes)
            {
                content.Button(scene.Label, () => Start(scene), scene.Hint);
            }
            AddStopNote(content);

            if (scenes.Any(a => a.Id == null))
            {
                AddDeck(content, "For the fight");
            }
            AddLuck(content);
        }

        private void Switch()
        {
            if (table.Worn)
            {
                table.TakeOff();
            }
            else
            {
                table.PutOn();
            }
            Book.Rebuild();
        }

        private void Start(MaskScene scene)
        {
            Setup.Event = scene.Id;
            Play();
        }
    }
}
