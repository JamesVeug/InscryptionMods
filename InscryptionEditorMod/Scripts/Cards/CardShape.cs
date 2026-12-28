using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Cards.Drawing;
using JLPlugin.V2.Data;
using UnityEngine;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// How large a card and the place for its portrait are, in pixels of a portrait. Those have the same size on both kinds of cards.
    /// </summary>
    public class CardShape
    {
        // A portrait over the whole card lies a part of a pixel to the side, so without an edge a strip of the card stays bare
        private const int Edge = 1;

        public static readonly CardShape Usual = new CardShape { Width = 125, Height = 190, PortraitWidth = 114, PortraitHeight = 94, PortraitUp = 14 };

        /// <summary>Over the whole side of Leshy's board, like The Moon.</summary>
        public static readonly CardShape Giant = new CardShape { Width = 275, Height = 190, PortraitWidth = 256, PortraitHeight = 100, PortraitUp = 8 };

        public int Width { get; private set; }
        public int Height { get; private set; }
        public int PortraitWidth { get; private set; }
        public int PortraitHeight { get; private set; }

        /// <summary>How much higher the middle of a portrait is than that of the card.</summary>
        public int PortraitUp { get; private set; }

        // The middle of a portrait is above the middle of the card, so a portrait over the whole card needs lines at the top that are never seen
        private int Above => PortraitUp * 2;

        /// <summary>The style draws it, whatever else the card has.</summary>
        public static CardShape Of(CardSerializeInfo info) => info.appearanceBehaviour.Contains(nameof(CardAppearanceBehaviour.Appearance.GiantAnimatedPortrait)) ? Giant : Usual;

        /// <summary>A portrait that is larger than the place for it.</summary>
        public bool IsWhole(Texture2D portrait) => portrait.width > PortraitWidth || portrait.height > PortraitHeight;

        /// <summary>A portrait as <see cref="CopyWhole"/> makes it.</summary>
        public bool IsCopyOfWhole(Texture2D portrait) => portrait.width == Width + Edge * 2 && portrait.height == Height + Above + Edge * 2;

        /// <summary>
        /// A portrait that shows the canvas over the whole card.
        /// </summary>
        /// <param name="canvas">It has the size of the card.</param>
        public Texture2D CopyWhole(PixelCanvas canvas, string name) => canvas.Copy(name, Edge, Above);
    }
}
