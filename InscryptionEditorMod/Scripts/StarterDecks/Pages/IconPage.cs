using System.Linq;
using InscryptionAPI.Ascension;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;

namespace InscryptionEditorMod.StarterDecks.Pages
{
    /// <summary>
    /// The picture that the player picks the deck by.
    /// </summary>
    public class IconPage : BookPage<StarterDeckDocument>
    {
        public override string Title => "Icon";

        public override void Build(PageContent content)
        {
            content.Value("Icon", EditorPicture.Describe(Document.Icon, Document.Info.iconTexture), "Pick a picture from the import folder", ShowFiles);
            content.Button("Draw it here...", () => Book.Turn(Book.Pages.First(a => a is DeckDrawPage)), "Draw it pixel by pixel, or go on with what is there");
            content.Button("From the game...", ShowIcons, "The icon of another starter deck, to use or to draw in");
            content.Note($"{StarterDeckDocument.IconSize.x} x {StarterDeckDocument.IconSize.y} pixels with a transparent background. Larger ones are made to fit. The start screen has one color for all icons, so only the shape counts.");
            content.Note("Save the picture again in your paint program and the icon changes too.");
            content.Button("Open the import folder", OwnFiles.OpenFolder, "Put your own pictures in there");
        }

        private void ShowFiles()
        {
            PictureFiles.Show(Book, "Icon", StarterDeckStorage.Folder, StarterDeckDocument.LoadIcon, Document.Icon, Document.SetIcon);
        }

        private void ShowIcons()
        {
            Book.Show(new Picker
            {
                Title = "Icon of a deck",
                Options = StarterDeckManager.AllStarterDecks.Where(a => a.Info.iconSprite != null)
                    .Select(a => new PickerOption(a.Info.name, StarterDeckStorage.GetTitle(a), null, () => a.Info.iconSprite)).ToList(),
                Pick = option =>
                {
                    Document.CopyIcon(StarterDeckManager.AllStarterDecks.Find(a => a.Info.name == option.Id));
                    Book.Rebuild();
                }
            });
        }
    }
}
