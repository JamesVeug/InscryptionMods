using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using JLPlugin.V2.Data;

namespace InscryptionEditorMod.Cards.Pages
{
    /// <summary>
    /// Opening, saving and naming the card, and where it is found.
    /// </summary>
    public class CardPage : DocumentPage<CardDocument>
    {
        private CardSerializeInfo Info => Document.Info;

        public override string Title => "Card";
        protected override string Noun => "card";
        protected override string NewHint => "Starts with 1 power and 1 health";

        public override void Build(PageContent content)
        {
            content.TextField("Name", () => CardDocument.GetText(Info.displayedName), a => SetText(Info.displayedName, a), "What is written on the card");
            AddName(content, "Id", () => Document.Name, "Other cards and files know it by this. The short name of your mod is always in front");
            if (Document.Missing != null)
            {
                content.Note(Document.Missing);
            }
            AddButtons(content);

            content.Heading("What Leshy says about it");
            content.LongTextField(() => CardDocument.GetText(Info.description), a => SetText(Info.description, a), null, "When it is offered for the first time. Click to type");

            content.Heading("Where it is found");
            content.Choice("Offered in", CardRules.PlaceNames, CardRules.GetPlace(Info), a => Document.Change(Refresh.Everything, () => CardRules.SetPlace(Info, a)));
            foreach (string category in Info.metaCategories)
            {
                content.Item(Names.Spaced(Names.WithoutGuid(category)), () => Remove(category));
            }
            content.Button("Another place...", ShowPlaces, "For other acts and other mods");
        }

        private void SetText(TinyJson.LocalizableField field, string text)
        {
            if (text != CardDocument.GetText(field))
            {
                Document.Change(Refresh.Contents, () => CardDocument.SetText(field, text));
            }
        }

        private void Remove(string category)
        {
            Document.Change(Refresh.Contents, () => Info.metaCategories = Info.metaCategories.Where(a => a != category).ToArray());
            Book.Rebuild();
        }

        private void ShowPlaces()
        {
            Book.Show(CardLists.CreatePicker(Document, "Where it is found", GameLists.GetMetaCategories(), () => Info.metaCategories, a => Info.metaCategories = a));
        }
    }
}
