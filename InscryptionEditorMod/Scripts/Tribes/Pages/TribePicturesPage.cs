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
            content.Note($"Lies on every card of the tribe, behind the name and the portrait. Up to {TribeIcon.Size.x} x {TribeIcon.Size.y} pixels, with a transparent background.");

            if (Document.IsIconCutOff)
            {
                content.Note("This one is too large or too close to the edge for a card to show all of it. Pick its file again or draw on it, and it is made to fit.");
            }

            content.Heading("Card back");
            content.Value("Picture", Document.Back == null && string.IsNullOrEmpty(Document.Info.choiceCardBackTexture) ? "Made from the icon" : EditorPicture.Describe(Document.Back, Document.Info.choiceCardBackTexture),
                "Pick a picture", () => ShowFiles(drawPage.Back));
            content.Button("Draw it here...", () => drawPage.Open(drawPage.Back.Id), "The middle or the whole card. It starts with the one that is made from the icon");
            content.Note($"Stands for the tribe in a choice between tribes. A picture of {TribeBack.Size.x} x {TribeBack.Size.y} pixels is the whole back. Any other goes in its middle, like the icon.");

            content.Heading("Your own images");
            content.Note("Larger ones are made to fit. Save a picture again in your paint program and it changes here too.");
            content.Button("Open the import folder", OwnFiles.OpenFolder, "Put your own pictures in there");

            content.Heading("On the table");
            content.Value("Card", Names.OfCard(table.GetShownCard(Document)), "Show the icon on another card. This is not saved", ShowCards);
        }

        private void ShowFiles(DrawSlot slot) => PictureFiles.Show(Book, slot.Label, slot.Folder(), slot.LoadFile, slot.Picture, slot.SetPicture);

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
