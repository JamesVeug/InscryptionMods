using System.Collections.Generic;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using InscryptionEditorMod.Pages;

namespace InscryptionEditorMod.Items.Pages
{
    /// <summary>
    /// Opening, saving and naming the item, and what the rulebook says about it.
    /// </summary>
    internal class ItemStartPage : DocumentPage<ItemDocument>
    {
        private static readonly string[] KindNames = { "It has an effect", "A card in a bottle" };

        private Dictionary<string, object> Tree => Document.Tree;

        public override string Title => "Item";
        protected override string Noun => "item";
        protected override string NewHint => "Starts without an effect";

        public override void Build(PageContent content)
        {
            AddName(content, "Name", () => Document.EnglishName, Document.BottledCard == null
                ? "In the rulebook. Regions and saved runs know the item by this name, so give it before you use it"
                : "The game calls a bottle after its card");
            if (Document.Missing != null)
            {
                content.Note(Document.Missing);
            }
            if (Document.Problem != null)
            {
                content.Note($"The game can't load it as it is now: {Document.Problem}");
            }
            AddButtons(content);

            content.Heading("What it is");
            content.Choice("Kind", KindNames, Document.BottledCard == null ? 0 : 1, a => Document.SetBottledCard(a == 0 ? null : Document.LastBottledCard), "Click to change it");
            content.Note(Document.BottledCard == null ? "What it does is on the page Effect." : $"It gives you {Names.OfCard(Document.BottledCard)}. The page Effect has another card.");

            content.Heading("What the rulebook says");
            if (Document.BottledCard == null)
            {
                AddText(content, ItemDocument.RulebookText, "Click to type");
                content.Note("[define:Squirrel] at the end adds what that card costs and has.");
            }
            else
            {
                content.Note("The game writes the page of a bottle itself: which card it gives, and what that card costs and has.");
            }

            content.Heading("For your files");
            content.TextField("Mod", () => Document.Guid, SetGuid, "The GUID of your mod. Another mod can have an item with the same name, so files use both");
            content.Note($"In other files this item is called {Document.Name}.");
            content.Button("Open the folder of the mod", OwnFiles.OpenModFolder, "The folder Items in it has the files of your items and their icons");
        }

        private void AddText(PageContent content, string field, string hint)
        {
            content.LongTextField(() => Tree.GetText(field) ?? string.Empty, text =>
            {
                if (text != (Tree.GetText(field) ?? string.Empty))
                {
                    Document.Set(field, text.Length == 0 ? null : text);
                }
            }, null, hint);
        }

        private void SetGuid(string text)
        {
            string problem = Document.SetGuid(text);
            if (problem != null)
            {
                Book.Notify(problem);
            }
        }
    }
}
