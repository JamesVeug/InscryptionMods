using System;
using System.Collections.Generic;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using UnityEngine;

namespace InscryptionEditorMod.Tribes.Pages
{
    /// <summary>
    /// Draws the icon and the card back.
    /// </summary>
    public class TribeDrawPage : DrawPage
    {
        private readonly TribeTable table;

        private new TribeDocument Document => (TribeDocument)base.Document;

        public DrawSlot Icon { get; }
        public DrawSlot Back { get; }

        public override IReadOnlyList<DrawSlot> Slots { get; }

        protected override string PickHint => "Click on a color in the picture or on a card to draw with it";

        protected override Func<Ray, Color32?> PickFromTable => table.GetColor;

        public TribeDrawPage(TribeTable table)
        {
            this.table = table;
            Icon = new DrawSlot("icon", "Icon", TribeDocument.IconSize, () => Document.Icon, a => Document.SetIcon(a))
            {
                Hint = "Lies on every card of the tribe",
                Folder = () => TribeStorage.Folder,
                Note = GetIconNote,
                DrawBelow = DrawIconArea
            };
            Back = new DrawSlot("back", "Card back", TribeDocument.BackSize, () => Document.Back, a => Document.SetBack(a))
            {
                Hint = "Stands for the tribe in a choice between tribes",
                Folder = () => TribeStorage.Folder,
                Note = () => Document.Back == null ? "Until you draw one, it is made from the icon. \"From the icon\" starts with that one." : null
            };
            Slots = new[] { Icon, Back };
        }

        protected override IEnumerable<PageButton> GetButtons()
        {
            if (Slot == Back)
            {
                yield return new PageButton("From the icon", UseIcon, "Starts again with an empty back that has the icon on it");
            }
        }

        private string GetIconNote()
        {
            return Document.IsIconTooWide
                ? $"Wider than any icon of the game ({TribeDocument.IconArea.width} pixels): the edge of the card cuts it off, and it covers the pattern on the card back."
                : "The frame is where the game has its animals. Large and simple shapes work best: on a card it is small and behind the portrait.";
        }

        private static void DrawIconArea(PageSurface board, Rect canvas)
        {
            RectInt area = TribeDocument.IconArea;
            float pixel = canvas.width / TribeDocument.IconSize.x;
            board.Frame(new Rect(canvas.x + area.x * pixel, canvas.y + area.y * pixel, area.width * pixel, area.height * pixel), PageSurface.Line, pixel);
        }

        private void UseIcon()
        {
            Document.SetBackFromIcon();
            Book.Rebuild();
        }
    }
}
