using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using InscryptionEditorMod.Pages;

namespace InscryptionEditorMod.Sigils.Pages
{
    /// <summary>
    /// Opening, saving and naming the sigil, and what the rulebook says about it.
    /// </summary>
    internal class SigilPage : DocumentPage<SigilDocument>
    {
        private static readonly string[] KindNames = { "A sigil on the card", "Hidden, no icon", "A number as a symbol" };

        private static readonly string[] KindTexts =
        {
            "The card shows its icon, and a click on it opens the rulebook.",
            "It works the same, but the card does not show it. Cards have it under Hidden abilities.",
            "The symbol is in the place of the power or the health, and says what that is. On the page Effect, the only trigger for it is: its number is shown."
        };

        public override string Title => "Sigil";
        protected override string Noun => "sigil";
        protected override string NewHint => "Starts without an effect";

        public override void Build(PageContent content)
        {
            AddName(content, "Name", () => Document.EnglishName, "In the rulebook. Cards know the sigil by this name, so give it before you put it on cards");
            if (Document.Missing != null)
            {
                content.Note(Document.Missing);
            }
            if (Document.Problem != null)
            {
                content.Note($"The game can't load it as it is now: {Document.Problem}");
            }
            AddButtons(content);

            content.Heading("What the rulebook says");
            content.LongTextField(() => Document.Tree.GetText("description") ?? string.Empty, SetDescription, null, "Click to type. The game puts the name of the card in the place of [creature]");
            content.Note("Write [creature] where the name of the card goes, like the game does: \"When [creature] is struck, ...\"");

            content.Heading("What it is");
            content.Choice("Kind", KindNames, (int)Document.Kind, a => Document.SetKind((SigilKind)a));
            content.Note(KindTexts[(int)Document.Kind]);
            if (Document.Kind == SigilKind.Number)
            {
                AddFlag(content, "For the power", "appliesToAttack", false, "The symbol is where the power is");
                AddFlag(content, "For the health", "appliesToHealth", false, "The symbol is where the health is");
            }

            content.Heading("For your files");
            content.TextField("Mod", () => Document.Guid, SetGuid, "The GUID of your mod. Another mod can have a sigil with the same name, so cards use both");
            content.Note($"In the file of a card this sigil is called {Document.Name}. The page Sigils in the menu Cards has it too, after you have saved it.");
            content.Button("Open the folder of the mod", OwnFiles.OpenModFolder, "The folder Sigils in it has the files of your sigils and their icons");
        }

        private void AddFlag(PageContent content, string label, string field, bool usual, string hint) => UsePage.AddFlag(content, Document, label, field, usual, hint);

        private void SetDescription(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                Book.Notify("The rulebook can't show a sigil without a text.");
            }
            else if (text != Document.Tree.GetText("description"))
            {
                Document.Set("description", text);
            }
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
