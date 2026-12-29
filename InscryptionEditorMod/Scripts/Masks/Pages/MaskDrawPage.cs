using System.Collections.Generic;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using UnityEngine;

namespace InscryptionEditorMod.Masks.Pages
{
    /// <summary>
    /// Draws on the front of the mask.
    /// </summary>
    public class MaskDrawPage : DrawPage
    {
        /// <summary>Behind the picture and in front of the paper.</summary>
        private const int BehindOrder = 2;

        private static readonly Color FirstColor = new Color(0.75f, 0.16f, 0.12f);

        private new MaskDocument Document => (MaskDocument)base.Document;

        public override IReadOnlyList<DrawSlot> Slots { get; }

        public MaskDrawPage()
        {
            DrawSlot front = new DrawSlot("front", "Mask", () => Document.Shape.SheetSize, () => Document.Sheet, a => Document.SetPaint(a))
            {
                FirstColor = FirstColor,
                Note = () => Document.Shape.Problem ?? (Document.Shape.IsFlat
                    ? "What you erase is a hole in the mask."
                    : "The mask from the front. The eraser brings back the wood. The back stays as it is."),
                DrawBelow = (board, canvas) => DrawPart(board, canvas, Document.Shape.Behind, BehindOrder),
                DrawAbove = (board, canvas) => DrawPart(board, canvas, Document.Shape.InFront, AboveOrder),
                Import = Import
            };
            Slots = new[] { front };
        }

        private static void DrawPart(PageSurface board, Rect canvas, Texture2D part, int order)
        {
            if (part != null)
            {
                board.Sprite(PageSurface.ToSprite(part), canvas, Color.white, order);
            }
        }

        /// <summary>
        /// A flat mask takes the whole image as it is. On a model it goes on the front.
        /// </summary>
        private void Import()
        {
            bool flat = Document.Shape.IsFlat;
            Vector2Int size = flat ? MaskDocument.MaxSize : Document.Shape.SheetSize;
            PictureFiles.Show(Book, "Picture", MaskStorage.Folder, path => EditorPicture.Load(path, size), Document.Sheet, a =>
            {
                if (flat)
                {
                    Document.SetPicture(a);
                }
                else
                {
                    Document.SetPaint(a);
                }
            });
        }
    }
}
