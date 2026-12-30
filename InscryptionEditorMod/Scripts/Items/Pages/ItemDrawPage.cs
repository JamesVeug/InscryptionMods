using System.Collections.Generic;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using UnityEngine;

namespace InscryptionEditorMod.Items.Pages
{
    /// <summary>
    /// Draws the icon.
    /// </summary>
    internal class ItemDrawPage : DrawPage
    {
        private static readonly Color PaperColor = new Color(0.72f, 0.6f, 0.42f);

        private new ItemDocument Document => (ItemDocument)base.Document;

        public override IReadOnlyList<DrawSlot> Slots { get; }

        public ItemDrawPage()
        {
            Slots = new[]
            {
                new DrawSlot("icon", "Icon", ItemDocument.IconSize, () => Document.Icon, a => Document.SetIcon(a))
                {
                    Hint = "In the rulebook and on the stone",
                    Folder = () => ItemStorage.Folder,
                    DrawBelow = (board, rect) => board.Box(rect, PaperColor, 0),
                    Note = () => Document.BottledCard == null ? "The rulebook and the stone show it." : "Only the rulebook shows it. The bottle has the card in it."
                }
            };
        }
    }
}
