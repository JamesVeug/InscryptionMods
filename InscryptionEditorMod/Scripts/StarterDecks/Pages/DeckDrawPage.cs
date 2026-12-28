using System.Collections.Generic;
using InscryptionEditorMod.Drawing;
using UnityEngine;

namespace InscryptionEditorMod.StarterDecks.Pages
{
    /// <summary>
    /// Draws the icon.
    /// </summary>
    public class DeckDrawPage : DrawPage
    {
        private new StarterDeckDocument Document => (StarterDeckDocument)base.Document;

        public override IReadOnlyList<DrawSlot> Slots { get; }

        public DeckDrawPage()
        {
            Slots = new[]
            {
                new DrawSlot("icon", "Icon", StarterDeckDocument.IconSize, () => Document.Icon, picture => Document.SetIcon(picture))
                {
                    InkOnly = true,
                    Folder = () => StarterDeckStorage.Folder,
                    Note = () => $"The start screen cuts the icon out of one color. A pixel is there or not: with less than {Mathf.RoundToInt(StartScreenView.SmallestOpacity * 100f)}% opacity it is not."
                }
            };
        }
    }
}
