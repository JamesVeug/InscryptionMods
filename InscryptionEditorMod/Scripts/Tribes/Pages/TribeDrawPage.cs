using System;
using System.Collections.Generic;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using UnityEngine;

namespace InscryptionEditorMod.Tribes.Pages
{
    /// <summary>
    /// Draws the icon and the card back: only the middle of the back, inside its frame, or the whole card.
    /// </summary>
    public class TribeDrawPage : DrawPage
    {
        private readonly TribeTable table;
        private readonly PixelCanvas backPaper = new PixelCanvas();

        /// <summary>The whole card back can be drawn on, not just the middle.</summary>
        private bool whole;

        private new TribeDocument Document => (TribeDocument)base.Document;

        public DrawSlot Icon { get; }
        public DrawSlot Back { get; }

        public override IReadOnlyList<DrawSlot> Slots { get; }

        private bool DrawsMiddle => Slot == Back && !whole;

        protected override string PickHint => "Click on a color in the picture or on a card to draw with it";

        protected override Func<Ray, Color32?> PickFromTable => table.GetColor;

        public TribeDrawPage(TribeTable table)
        {
            this.table = table;
            Icon = new DrawSlot("icon", "Icon", TribeIcon.Size, () => Document.Icon, a => Document.SetIcon(a))
            {
                Hint = "Lies on every card of the tribe",
                Folder = () => TribeStorage.Folder,
                Note = GetIconNote,
                Load = TribeIcon.LoadInto,
                Copy = TribeIcon.CopyFrom,
                Read = TribeIcon.Load
            };
            Back = new DrawSlot("back", "Card back", () => whole ? TribeBack.Size : TribeIcon.Size, () => Document.ShownBack, a => Document.SetBack(a))
            {
                Hint = "Stands for the tribe in a choice between tribes",
                Folder = () => TribeStorage.Folder,
                Note = GetBackNote,
                Load = LoadBack,
                Copy = canvas => whole ? canvas.Copy("back") : TribeBack.CopyMiddle(canvas, Document.ShownBack.Texture),
                Read = TribeBack.Load,
                Empty = () => new EditorPicture(whole ? TribeBack.Create(null) : TribeBack.ClearMiddle(Document.ShownBack.Texture)) { Drawn = true },
                DrawBelow = DrawBackPaper
            };
            Slots = new[] { Icon, Back };
        }

        protected override IEnumerable<PageButton> GetButtons()
        {
            if (Slot == Back)
            {
                yield return new PageButton("Whole card", () => SetWhole(!whole), GetWholeHint()) { Active = whole };
                yield return new PageButton("From the icon", UseIcon, "The back is made from the icon and changes along with it, until you draw on it") { Active = Document.Back == null };
            }
        }

        private string GetIconNote()
        {
            return Document.IsIconCutOff
                ? "The card still cuts off its edge. When you draw something, it moves to where you see it here."
                : "Use the whole sheet: it is exactly what fits on a card. Large and simple shapes work best, because it is small there and behind the portrait.";
        }

        #region The card back

        private string GetWholeHint()
        {
            return whole
                ? $"On. Click for only the middle, {TribeIcon.Size.x} x {TribeIcon.Size.y} pixels. What is around it stays"
                : $"Draw on the whole card back with its frame, {TribeBack.Size.x} x {TribeBack.Size.y} pixels";
        }

        private string GetBackNote()
        {
            string part = whole ? "The whole card back, with its frame." : "The middle of the card back. The frame around it stays as it is.";
            return Document.Back == null ? $"{part} Until you draw on it, it is made from the icon." : part;
        }

        /// <summary>
        /// Only changes how much can be drawn on. The back stays as it is.
        /// </summary>
        public override void SetWhole(bool value)
        {
            if (value && Slot != Back)
            {
                throw new InvalidOperationException("Only the card back can be drawn on as a whole");
            }
            whole = value;
            LoadPicture();
            Book.Rebuild();
        }

        protected override void OnLoading(EditorPicture picture, bool newDocument, bool isNew)
        {
            // For a picture that undo brings back, what can be drawn on stays as the player left it
            whole &= !newDocument;
            whole |= isNew && Slot == Back && TribeBack.IsWhole(picture.Texture);
        }

        private void LoadBack(PixelCanvas canvas, Texture2D picture)
        {
            if (whole)
            {
                TribeBack.LoadWhole(canvas, picture);
            }
            else
            {
                TribeBack.LoadMiddle(canvas, picture);
            }
        }

        private void DrawBackPaper(PageSurface board, Rect rect)
        {
            if (!whole)
            {
                TribeBack.LoadPaper(backPaper);
                board.Sprite(PageSurface.ToSprite(backPaper.Texture), rect, Color.white, 1);
            }
        }

        protected override Color32? GetVisibleColor(Vector2Int position, Color32 drawn)
        {
            return DrawsMiddle && drawn.a == 0 ? backPaper.GetColor(position) : base.GetVisibleColor(position, drawn);
        }

        private void UseIcon()
        {
            if (Document.Back != null)
            {
                Document.SetBack(null);
                Book.Rebuild();
            }
        }

        #endregion
    }
}
