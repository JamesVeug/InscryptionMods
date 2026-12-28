using System.IO;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using JLPlugin.V2.Data;

namespace InscryptionEditorMod.Cards.Pages
{
    /// <summary>
    /// The portrait and everything else that is drawn on the card.
    /// </summary>
    public class PicturesPage : BookPage<CardDocument>
    {
        private CardSerializeInfo Info => Document.Info;

        public override string Title => "Pictures";

        public override void Build(PageContent content)
        {
            content.Heading("Portrait");
            AddSlot(content, CardPictureSlot.Portrait);
            AddSlot(content, CardPictureSlot.Emission);
            content.Button("Draw them here...", () => Book.Turn(Book.Pages.First(a => a is CardDrawPage)), "Draw the portrait and the emission pixel by pixel, or go on with an image of your own");
            content.Note($"PNG with a transparent background, {Document.Shape.PortraitWidth} x {Document.Shape.PortraitHeight} pixels, or {Document.Shape.Width} x {Document.Shape.Height} to cover the whole card. Others are made to fit. The emission has the same size: only the parts that shine, in white.");
            content.Note("Save a picture again in your paint program and the card changes too.");
            content.Button("Open the import folder", OwnFiles.OpenFolder, "Put your own pictures in there");

            content.Heading("On the card");
            for (int i = 0; i < Document.Pictures.Decals.Count; i++)
            {
                int index = i;
                content.Item($"Decal: {Document.Pictures.Decals[i].Texture.name}", () => RemoveDecal(index));
            }
            content.Button("Add a decal...", ShowDecals, "A picture over the whole card, like blood or a frame. 125 x 190 pixels");
            AddSlot(content, CardPictureSlot.Title);
            content.Toggle("Turn when it moves", () => Info.flipPortraitForStrafe == true, a => Info.flipPortraitForStrafe = a, Refresh.Contents, "Looks to where it goes, for sigils that move the card");

            CardLists.Add(content, Book, Document, "Style", "The usual card.", "Change the style...", GameLists.GetAppearances, () => Info.appearanceBehaviour, a => Info.appearanceBehaviour = a);

            content.Heading("Only for some cards");
            AddSlot(content, CardPictureSlot.Alt);
            AddSlot(content, CardPictureSlot.AltEmission);
            AddSlot(content, CardPictureSlot.Pixel);
        }

        private void AddSlot(PageContent content, CardPictureSlot slot) => AddSlot(content, Book, Document, slot);

        internal static void AddSlot(PageContent content, EditorBook book, CardDocument document, CardPictureSlot slot)
        {
            if (slot.Needs != null && document.Pictures[slot.Needs] == null)
            {
                return;
            }

            EditorPicture picture = document.Pictures[slot];
            content.Value(slot.Label, slot == CardPictureSlot.Portrait && !string.IsNullOrEmpty(document.Info.animatedPortrait) ? "Moves, from the game" : EditorPicture.Describe(picture, slot.GetFile(document.Info)), slot.Hint ?? "Pick a picture", () => ShowFiles(book, document, slot));
        }

        internal static void ShowFiles(EditorBook book, CardDocument document, CardPictureSlot slot, bool whole = false)
        {
            PictureFiles.Show(book, slot.Label, CardStorage.Folder, path => slot.Load(path, document.Shape, whole), document.Pictures[slot], picture => document.SetPicture(slot, picture));
        }

        private void ShowDecals()
        {
            Book.Show(OwnFiles.CreatePicker("Decal", EditorStorage.GetImages(CardStorage.Folder), true, path =>
            {
                EditorPicture decal = EditorPicture.Load(path);
                if (decal == null)
                {
                    Book.Notify($"{Path.GetFileName(path)} is not a picture");
                    return;
                }
                Document.Change(Refresh.Everything, () => Document.Pictures.Decals.Add(decal));
                Book.Rebuild();
            }));
        }

        private void RemoveDecal(int index)
        {
            Document.Change(Refresh.Everything, () => Document.Pictures.Decals.RemoveAt(index));
            Book.Rebuild();
        }
    }
}
