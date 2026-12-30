using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using InscryptionEditorMod.Pages;
using UnityEngine;

namespace InscryptionEditorMod.Items.Pages
{
    /// <summary>
    /// The model of the item and its icon.
    /// </summary>
    internal class ItemLookPage : BookPage<ItemDocument>
    {
        private const float PreviewHeight = 6f;

        public override string Title => "Look";

        public override void Build(PageContent content)
        {
            bool isBottle = Document.BottledCard != null;
            content.Heading("Model");
            if (isBottle)
            {
                content.Value("Model", "Bottle", "It shows the card that is in it");
            }
            else
            {
                AddModel(content);
            }

            content.Heading("Icon");
            EditorPicture picture = Document.Icon;
            if (picture != null)
            {
                float width = PreviewHeight * ItemDocument.IconSize.x / ItemDocument.IconSize.y;
                content.Add(PreviewHeight + 0.3f, (page, y) => page.Picture(picture.Texture, new Rect(PageContent.Left + (PageContent.Width - width) / 2f, y, width, PreviewHeight)));
            }
            content.Value("Picture", EditorPicture.Describe(picture, Document.Tree.GetText(ItemDocument.IconField)), $"A PNG with a transparent background, {ItemDocument.IconSize.x} x {ItemDocument.IconSize.y} pixels");
            content.Buttons(
                new PageButton("Draw it...", Draw, "Pixel by pixel, on the page Draw"),
                new PageButton("Import...", () => PictureFiles.Show(Book, "Icon", ItemStorage.Folder, a => EditorPicture.Load(a, ItemDocument.IconSize), picture, Document.SetIcon), "A PNG or JPG from the import folder"));
            content.Note(isBottle ? "Only for the rulebook. Without one it shows a bottle there." : "It is in the rulebook and on the stone. Without one the stone is empty.");

            content.Space();
            content.Button("Open the import folder", OwnFiles.OpenFolder, "Put your own pictures in there");
            content.Note("Save a picture again in your paint program and it changes here too.");
        }

        private void AddModel(PageContent content)
        {
            string model = Document.Tree.GetText(ItemDocument.ModelField);
            int index = ItemModels.GetIndex(model);
            if (index >= 0)
            {
                content.Choice("Model", ItemModels.Names, index, SetModel, "Click for the next one");
            }
            else
            {
                content.Value("Model", Names.Spaced(Names.WithoutGuid(model)), "From a mod. Click for a stone", () =>
                {
                    SetModel(0);
                    Book.Rebuild();
                });
            }
        }

        private void SetModel(int index) => Document.Set(ItemDocument.ModelField, ItemModels.GetId(index));

        private void Draw() => Book.Pages.OfType<ItemDrawPage>().First().Open("icon");
    }
}
