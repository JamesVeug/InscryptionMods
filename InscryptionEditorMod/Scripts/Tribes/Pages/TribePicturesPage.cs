using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;

namespace InscryptionEditorMod.Tribes.Pages
{
    /// <summary>
    /// The icon and the card back.
    /// </summary>
    public class TribePicturesPage : BookPage<TribeDocument>
    {
        private readonly TribeTable table;
        private readonly TribeDrawPage drawPage;

        public override string Title => "Pictures";

        public TribePicturesPage(TribeTable table, TribeDrawPage drawPage)
        {
            this.table = table;
            this.drawPage = drawPage;
        }

        public override void Build(PageContent content)
        {
            content.Heading("Icon");
            content.Value("Picture", EditorPicture.Describe(Document.Icon, Document.Info.tribeIcon), "Pick a picture", () => ShowFiles(drawPage.Icon));
            content.Button("Draw it here...", () => drawPage.Open(drawPage.Icon.Id), "Pixel by pixel, or go on with an image of your own");
            content.Note($"Lies on every card of the tribe, behind the name and the portrait. PNG with a transparent background, {TribeDocument.IconSize.x} x {TribeDocument.IconSize.y} pixels.");

            if (Document.IsIconTooWide)
            {
                content.Note($"This one is wider than any icon of the game ({TribeDocument.IconArea.width} pixels), so the edge of the card cuts it off.");
            }

            content.Heading("Card back");
            content.Value("Picture", Document.Back == null && string.IsNullOrEmpty(Document.Info.choiceCardBackTexture) ? "Made from the icon" : EditorPicture.Describe(Document.Back, Document.Info.choiceCardBackTexture),
                "Pick a picture", () => ShowFiles(drawPage.Back));
            content.Button("Draw it here...", () => drawPage.Open(drawPage.Back.Id), "Starts empty, or with the one that is made from the icon");
            content.Note($"Stands for the tribe in a choice between tribes. {TribeDocument.BackSize.x} x {TribeDocument.BackSize.y} pixels.");

            content.Heading("Your own images");
            content.Note("Larger ones are made to fit. Save a picture again in your paint program and it changes here too.");
            content.Button("Open the import folder", OwnFiles.OpenFolder, "Put your own pictures in there");

            content.Heading("On the table");
            content.Value("Card", Names.OfCard(table.GetShownCard(Document)), "Show the icon on another card. This is not saved", ShowCards);
        }

        private void ShowFiles(DrawSlot slot) => PictureFiles.Show(Book, slot.Label, slot.Folder(), path => EditorPicture.Load(path, slot.Size), slot.Picture, slot.SetPicture);

        private void ShowCards()
        {
            Book.Show(new Picker
            {
                Title = "Show the icon on",
                Options = GameLists.GetCards(),
                IsPicked = a => a == table.GetShownCard(Document),
                Pick = option =>
                {
                    table.PickedCard = option.Id;
                    Document.RefreshAll();
                }
            });
        }
    }
}
