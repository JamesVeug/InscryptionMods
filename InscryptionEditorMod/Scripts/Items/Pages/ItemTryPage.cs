using System;
using System.Collections.Generic;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using InscryptionEditorMod.Session;
using InscryptionEditorMod.Testing;

namespace InscryptionEditorMod.Items.Pages
{
    /// <summary>
    /// A battle with the item in the pack, and what it did the last time.
    /// </summary>
    internal class ItemTryPage : TryPage
    {
        private const int ShownLines = 40;

        private readonly ItemEditor editor;

        private new ItemDocument Document => (ItemDocument)base.Document;

        public ItemTryPage(ItemEditor editor)
        {
            this.editor = editor;
        }

        public override void Build(PageContent content)
        {
            content.Note("A battle with the item in your pack. You get it back each time you have used it, and nobody wins or loses. Next to it stands what the item did, step by step, and why something did not happen.");

            content.Heading("The table");
            content.Value("On your side", Names.OfCard(Document.YourCard), "A card to use it on", () => ShowCards("On your side", Document.YourCard, a => Document.YourCard = a));
            content.Value("On Leshy's side", Names.OfCard(Document.LeshysCard), "For the button that puts a card there", () => ShowCards("On Leshy's side", Document.LeshysCard, a => Document.LeshysCard = a));
            AddOpponent(content);

            content.Heading("Your deck");
            content.Value("Deck", Setup.Deck, "What you draw from", () => ShowDecks(EditorSession.Current.GetTestDecks()));
            AddStage(content);
            AddStart(content);

            IReadOnlyList<string> lines = editor.LastLog;
            if (lines.Count > 0)
            {
                content.Heading("The last time");
                for (int i = Math.Max(0, lines.Count - ShownLines); i < lines.Count; i++)
                {
                    content.Note(lines[i]);
                }
            }
        }

        private void ShowCards(string title, string current, Action<string> set)
        {
            Book.Show(new Picker
            {
                Title = title,
                Options = GameLists.GetCards(),
                IsPicked = a => a == current,
                Pick = option => set(option.Id)
            });
        }
    }
}
