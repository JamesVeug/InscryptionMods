using System.Collections.Generic;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
using UnityEngine;

namespace InscryptionEditorMod.Sigils.Pages
{
    /// <summary>
    /// Draws the icon and the one for Act 2.
    /// </summary>
    internal class SigilDrawPage : DrawPage
    {
        private static readonly Color CardColor = new Color(0.72f, 0.6f, 0.42f);

        private new SigilDocument Document => (SigilDocument)base.Document;

        public override IReadOnlyList<DrawSlot> Slots { get; }

        public SigilDrawPage()
        {
            Slots = new[]
            {
                new DrawSlot("icon", "Icon", SigilDocument.IconSize, () => Document.Icon, a => Document.SetIcon(a))
                {
                    Hint = "On the card and in the rulebook",
                    InkOnly = true,
                    Folder = () => SigilStorage.Folder,
                    DrawBelow = DrawPaper,
                    Note = () => "The card shows an icon in black, whatever its colors are. Lines of 2 or 3 pixels can be seen well, and an edge of a few pixels keeps it apart from the next one."
                },
                new DrawSlot("pixel", "Act 2", () => Document.PixelSize, () => Document.PixelIcon, a => Document.SetPixelIcon(a))
                {
                    Hint = "The small one, for cards in Act 2",
                    Folder = () => SigilStorage.Folder,
                    DrawBelow = DrawPaper,
                    Note = () => Document.IsButton ? "Act 2 shows a sigil that you click as a wide button, with its cost in it." : "Only for cards in Act 2, where everything is made of large pixels. Black is what the game uses."
                }
            };
        }

        private static void DrawPaper(PageSurface board, Rect rect) => board.Box(rect, CardColor, 0);
    }
}
