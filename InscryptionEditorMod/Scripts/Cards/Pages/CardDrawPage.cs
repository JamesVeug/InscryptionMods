using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using UnityEngine;

namespace InscryptionEditorMod.Cards.Pages
{
    /// <summary>
    /// Draws the portrait and its emission, in their usual place or over the whole card.
    /// </summary>
    public class CardDrawPage : DrawPage
    {
        private const string FullCardStyle = nameof(CardAppearanceBehaviour.Appearance.FullCardPortrait);

        /// <summary>The space for the cards next to a picture over the whole card.</summary>
        private const float CardsWidth = 6.9f;

        // Wide cards need two rows below the picture
        private const float WideCardsCanvasPart = 0.5f;

        // What is less visible than this does not hide what is below it
        private const int MinPickedAlpha = 128;

        private readonly CardTable table;
        private readonly DrawSlot emission;
        private readonly PixelCanvas portraitBelow = new PixelCanvas();
        private readonly DrawSlot[] portraits;

        /// <summary>The whole card can be drawn on, not just the place for the portrait.</summary>
        private bool whole;

        private new CardDocument Document => (CardDocument)base.Document;

        private CardShape Shape => Document.Shape;

        public override IReadOnlyList<DrawSlot> Slots => portraits;

        // A wide picture leaves more room below it than beside it, and so do wide cards
        public CardTableLayout TableLayout => whole && Shape == CardShape.Usual && !HasWideCards ? CardTableLayout.Beside : CardTableLayout.Below;

        /// <summary>The whole card is drawn on, so what is printed on it is needed too.</summary>
        public bool ShowsLayers => whole;

        /// <summary>The trait alone makes the cards on the table wide, also when the rest of a giant card is missing and its picture is not.</summary>
        private bool HasWideCards => Document.Info.traits.Contains(nameof(Trait.Giant));

        private bool DrawsEmission => Slot == emission;

        protected override (string Black, string White) PaletteLabels => ("In portraits", "In emissions");

        protected override string PickHint => "Click on a color in the picture or on any of the cards to draw with it";

        protected override Func<Ray, Color32?> PickFromTable => table.GetColor;

        public CardDrawPage(CardTable table)
        {
            this.table = table;

            DrawSlot portrait = CreateSlot(CardPictureSlot.Portrait);
            portrait.Hint = "The picture on the card";
            portrait.InkOnly = true;
            portrait.Note = () => GetWholeNote() ?? "The card shows a portrait as black ink, whatever its colors are. Only the opacity makes it lighter. Colors do show in the emission.";
            portrait.DrawBelow = (board, rect) => DrawLayer(board, rect, () => table.Layers?.Below, 0);

            // A portrait lies under the cost and the numbers
            portrait.DrawAbove = (board, rect) => DrawLayer(board, rect, () => table.Layers?.Above, AboveOrder);

            emission = CreateSlot(CardPictureSlot.Emission);
            emission.Hint = CardPictureSlot.Emission.Hint;
            emission.FirstColor = Color.white;
            emission.Problem = () => Document.Pictures[CardPictureSlot.Portrait] == null ? "Draw or import a portrait first. The emission lies over it." : null;
            emission.Note = () => GetWholeNote() ?? "The emission glows over the portrait, white a little green and dark colors hardly at all. Most cards of the game use white, on the eyes or an edge.";
            emission.DrawBelow = DrawBelowEmission;

            portraits = new[] { portrait, emission };
        }

        private DrawSlot CreateSlot(CardPictureSlot slot)
        {
            return new DrawSlot(slot.Id, slot.Label, () => whole ? new Vector2Int(Shape.Width, Shape.Height) : slot.GetSize(Shape),
                () => Document.Pictures[slot], picture => Document.SetPicture(slot, picture))
            {
                Load = Load,
                Copy = canvas => whole ? Shape.CopyWhole(canvas, slot.Label) : canvas.Copy(slot.Label),
                Import = () => PicturesPage.ShowFiles(Book, Document, slot, whole)
            };
        }

        #region The whole card

        protected override IEnumerable<PageButton> GetButtons()
        {
            yield return new PageButton("Whole card", () => SetWhole(!whole), GetWholeHint()) { Active = whole };
        }

        private string GetWholeHint()
        {
            if (!whole)
            {
                return $"Draw on the whole card, {Shape.Width} x {Shape.Height} pixels, under the name and the numbers";
            }
            return $"On. Click for the usual {Shape.PortraitWidth} x {Shape.PortraitHeight} pixels below the name.{(IsWhole(Slot.Picture) ? " Drawing there cuts off what lies outside" : string.Empty)}";
        }

        private string GetWholeNote()
        {
            return whole && Document.Info.appearanceBehaviour.Contains(FullCardStyle)
                ? "The style Full Card Portrait stretches the picture. Take it off on the Pictures page: this does not need it."
                : null;
        }

        /// <summary>
        /// Only changes how much can be drawn on. The card changes with the next thing that is drawn.
        /// </summary>
        public override void SetWhole(bool value)
        {
            whole = value;
            LoadPicture();
            Book.Rebuild();
        }

        protected override void OnLoading(EditorPicture picture, bool newDocument, bool isNew)
        {
            // For a picture that undo brings back, what can be drawn on stays as the player left it
            whole &= !newDocument;
            whole |= isNew && IsWhole(picture);
        }

        private bool IsWhole(EditorPicture picture) => picture != null && Shape.IsWhole(picture.Texture);

        #endregion

        private void Load(PixelCanvas canvas, Texture2D picture)
        {
            if (whole)
            {
                canvas.Load(picture, Shape.Width, Shape.Height, Shape.PortraitUp);
            }
            else
            {
                canvas.Load(picture, Shape.PortraitWidth, Shape.PortraitHeight);
            }
        }

        protected override Vector2 GetCanvasSpace(Vector2 space)
        {
            if (TableLayout == CardTableLayout.Beside)
            {
                return new Vector2(space.x - BoardMargin - CardsWidth, space.y - BoardMargin * 2f);
            }
            return HasWideCards ? new Vector2(space.x - BoardMargin * 2f, space.y * WideCardsCanvasPart - BoardMargin) : base.GetCanvasSpace(space);
        }

        private void DrawLayer(PageSurface board, Rect rect, Func<Texture> getLayer, int order)
        {
            if (whole)
            {
                board.Live(getLayer, rect, order);
            }
        }

        private void DrawBelowEmission(PageSurface board, Rect rect)
        {
            DrawLayer(board, rect, () => table.Layers?.Below, 0);

            // In the same place on the card, and only the part that is on the canvas
            Load(portraitBelow, Document.Pictures[CardPictureSlot.Portrait].Texture);
            board.Sprite(PageSurface.ToSprite(portraitBelow.Texture), rect, Color.black, 1);

            // A glow lies over everything
            DrawLayer(board, rect, () => table.Layers?.Above, 3);
        }

        /// <summary>
        /// The color on top, in the same order as they are drawn.
        /// </summary>
        protected override Color32? GetVisibleColor(Vector2Int position, Color32 drawn)
        {
            if (DrawsEmission && drawn.a > 0)
            {
                return drawn;
            }

            Color32? above = GetLayerColor(table.Layers?.Above, position);
            if (above?.a >= MinPickedAlpha)
            {
                return new Color32(above.Value.r, above.Value.g, above.Value.b, 255);
            }

            // The portrait below an emission is shown as ink
            Color32 ink = DrawsEmission ? new Color32(0, 0, 0, portraitBelow.GetColor(position).a) : drawn;
            return ink.a > 0 ? ink : GetLayerColor(table.Layers?.Below, position);
        }

        private Color32? GetLayerColor(Texture2D layer, Vector2Int position)
        {
            if (!whole || layer == null)
            {
                return null;
            }
            return layer.GetPixel((int)((position.x + 0.5f) / Shape.Width * layer.width), (int)((position.y + 0.5f) / Shape.Height * layer.height));
        }
    }
}
