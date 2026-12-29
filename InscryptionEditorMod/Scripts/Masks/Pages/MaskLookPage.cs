using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;

namespace InscryptionEditorMod.Masks.Pages
{
    /// <summary>
    /// The model and its picture.
    /// </summary>
    public class MaskLookPage : BookPage<MaskDocument>
    {
        private readonly MaskDrawPage drawPage;

        public override string Title => "Look";

        public MaskLookPage(MaskDrawPage drawPage)
        {
            this.drawPage = drawPage;
        }

        public override void Build(PageContent content)
        {
            bool flat = Document.Shape.IsFlat;
            content.Heading("Shape");
            content.Value("Model", MaskCatalog.GetModelTitle(Document.Model), "A flat one, or one that is carved like those of the game", ShowModels);
            content.Note(flat
                ? "Your picture is the whole mask. What is see-through in it is a hole, also around the face."
                : "Your picture is only the paint. The shape stays as it is.");
            content.Note("Hold the mouse button next to the book to turn the mask. The mouse wheel makes it larger.");

            content.Heading("Picture");
            content.Button("Draw it here...", Draw, flat ? "Pixel by pixel, or go on with an image of your own" : "You see the mask from the front, and paint it");
            content.Value("Picture", Document.Paint != null ? "Drawn here" : Document.Picture == null && string.IsNullOrEmpty(Document.Info.texturePath) ? flat ? "None" : "The one of the model"
                : EditorPicture.Describe(Document.Picture, Document.Info.texturePath), "Pick an image file", ShowFiles);
            content.Note(flat
                ? "PNG with a see-through background. 1000 x 1350 pixels has the shape of the mask, and another shape is stretched to it."
                : "An image file for this has to be cut up like the picture of the model, for those who paint in another program. To put a normal picture on the front, import it on the Draw page.");

            content.Heading("Your own images");
            content.Note("Save a picture again in your paint program and it changes here too.");
            content.Button("Open the import folder", OwnFiles.OpenFolder, "Put your own pictures in there");
        }

        private void Draw()
        {
            string problem = drawPage.Open(drawPage.Slot.Id);
            if (problem != null)
            {
                Book.Notify(problem);
            }
        }

        private void ShowFiles()
        {
            PictureFiles.Show(Book, "Picture", MaskStorage.Folder, path => EditorPicture.Load(path, MaskDocument.MaxSize), Document.Picture ?? Document.Paint, Document.SetPicture);
        }

        private void ShowModels()
        {
            Book.Show(new Picker
            {
                Title = "Model",
                Options = MaskCatalog.GetModels(),
                IsPicked = a => a == Document.Model,
                Pick = option => Document.SetModel(option.Id)
            });
        }
    }
}
