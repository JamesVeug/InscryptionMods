using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using InscryptionEditorMod.Pages;
using UnityEngine;

namespace InscryptionEditorMod.Sigils.Pages
{
    /// <summary>
    /// The icon and its small version for Act 2.
    /// </summary>
    internal class IconsPage : BookPage<SigilDocument>
    {
        private const float PreviewSize = 4.5f;

        public override string Title => "Icons";

        public override void Build(PageContent content)
        {
            content.Heading("Icon");
            if (Document.Kind == SigilKind.Hidden)
            {
                content.Note("A hidden sigil has no icon in the game.");
            }
            AddPicture(content, Document.Icon, "On the card and in the rulebook. A PNG with a transparent background, 49 x 49 pixels", "texture", SigilDocument.IconSize, Document.SetIcon, "icon");
            content.Note("The card shows an icon in black, whatever its colors are. Without one it has an empty square.");

            content.Heading("Small icon, for Act 2");
            Vector2Int size = Document.PixelSize;
            AddPicture(content, Document.PixelIcon, $"Only for cards in Act 2. {size.x} x {size.y} pixels", "pixelTexture", size, Document.SetPixelIcon, "pixel");
            content.Note(Document.IsButton ? "It is wider than others, because Act 2 shows a sigil that you click as a button." : "You can leave it out if your cards are not for Act 2. The card on the table next to the others shows how it looks there.");

            content.Space();
            content.Button("Open the import folder", OwnFiles.OpenFolder, "Put your own pictures in there");
            content.Note("Save a picture again in your paint program and it changes here too.");
        }

        private void AddPicture(PageContent content, EditorPicture picture, string hint, string field, Vector2Int size, System.Action<EditorPicture> set, string slot)
        {
            if (picture != null)
            {
                content.Add(PreviewSize + 0.3f, (page, y) => page.Picture(picture.Texture, new Rect(PageContent.Left + (PageContent.Width - PreviewSize) / 2f, y, PreviewSize, PreviewSize)));
            }
            content.Value("Picture", EditorPicture.Describe(picture, Document.Tree.GetText(field)), hint);
            content.Buttons(
                new PageButton("Draw it...", () => Draw(slot), "Pixel by pixel, on the page Draw"),
                new PageButton("Import...", () => PictureFiles.Show(Book, "Picture", SigilStorage.Folder, a => EditorPicture.Load(a, size), picture, set), "A PNG or JPG from the import folder"));
        }

        private void Draw(string slot) => Book.Pages.OfType<SigilDrawPage>().First().Open(slot);
    }
}
