using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Helpers;
using InscryptionEditorMod.Cards.Drawing;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// Splits a card in what the game draws below a portrait and what it draws over it, to show a picture in between that is
    /// still being drawn. The game only makes pictures of whole cards, so this compares one without a portrait with one that is all ink.
    /// </summary>
    public class CardLayers
    {
        // The pictures of the game are not exact to the last bit
        private const int Tolerance = 12;

        // A giant card is drawn by a camera of its own, from the frame after it is shown
        private const int LiveDelay = 3;

        private static Sprite noPortrait;

        // A style that puts something else in the place of the portrait makes nearly everything differ from the ink
        private const float MaxPartOver = 0.6f;

        private readonly CardView empty;
        private readonly CardView covered;
        private readonly Dictionary<CardShape, Sprite> inks = new Dictionary<CardShape, Sprite>();

        private Texture shownEmpty;
        private Texture shownCovered;

        /// <summary>Frames until a picture that the game draws all the time is there.</summary>
        private int liveDelay;

        /// <summary>Hides the portrait in every style. Some of them show it again when it is only switched off.</summary>
        public static Sprite NoPortrait => noPortrait != null ? noPortrait : noPortrait = CreatePicture(CardShape.Usual, default);

        /// <summary>The paper and what is printed on it. Null before the card is shown.</summary>
        public Texture2D Below { get; private set; }

        /// <summary>The cost, the numbers and whatever else the portrait never covers.</summary>
        public Texture2D Above { get; private set; }

        /// <param name="place">Where the camera does not see it, because only the pictures are used.</param>
        public CardLayers(Transform root, Vector3 place)
        {
            empty = new CardView(root, null);
            empty.Place(place, 1f, 1f);
            covered = new CardView(root, null);
            covered.Place(place, 1f, 1f);
        }

        public void Show(CardInfo card, CardShape shape)
        {
            if (!inks.TryGetValue(shape, out Sprite ink))
            {
                inks[shape] = ink = CreatePicture(shape, Color.black);
            }
            empty.Show(card, null, a => a.portraitOverride = NoPortrait);
            covered.Show(card, null, a => a.portraitOverride = ink);
            liveDelay = LiveDelay;
        }

        private static Sprite CreatePicture(CardShape shape, Color32 color)
        {
            PixelCanvas canvas = new PixelCanvas();
            canvas.Load(null, shape.Width, shape.Height);
            canvas.Fill(Vector2Int.zero, color);
            Sprite picture = shape.CopyWhole(canvas, "Card").ConvertTexture();
            Object.Destroy(canvas.Texture);
            return picture;
        }

        /// <summary>
        /// Called every frame, because the game takes a few frames to draw a card.
        /// </summary>
        public void Update()
        {
            // A new card has a picture of the game that can't be read, until the game has drawn it
            if (empty.Picture is Texture2D newEmpty && covered.Picture is Texture2D newCovered && newEmpty.isReadable && newCovered.isReadable
                && (newEmpty != shownEmpty || newCovered != shownCovered))
            {
                shownEmpty = newEmpty;
                shownCovered = newCovered;
                Split(newEmpty, newCovered);
            }
            else if (empty.Picture is RenderTexture liveEmpty && covered.Picture is RenderTexture liveCovered && liveDelay > 0 && --liveDelay == 0)
            {
                newEmpty = RenderTextureSnapshotter.CopyRenderTexture(liveEmpty, FilterMode.Point);
                newCovered = RenderTextureSnapshotter.CopyRenderTexture(liveCovered, FilterMode.Point);
                Split(newEmpty, newCovered);
                Object.Destroy(newEmpty);
                Object.Destroy(newCovered);
            }
        }

        public void Clear()
        {
            Object.Destroy(Below);
            Object.Destroy(Above);
            foreach (Sprite ink in inks.Values)
            {
                Object.Destroy(ink.texture);
                Object.Destroy(ink);
            }
        }

        private void Split(Texture2D emptyPicture, Texture2D coveredPicture)
        {
            Color32[] below = emptyPicture.GetPixels32();
            Color32[] above = coveredPicture.GetPixels32();
            Color32 inkColor = FindInk(above);
            bool black = GetLight(inkColor) <= Tolerance;

            int over = 0;
            for (int i = 0; i < above.Length; i++)
            {
                if (IsClose(above[i], inkColor))
                {
                    above[i] = default;
                    continue;
                }

                over++;
                // Black ink adds nothing, so what is left there is the color of what lies over it. How much of that the card
                // without a portrait has tells how see-through it is
                float opacity = black ? Mathf.Clamp01(GetLight(above[i]) / (float)Math.Max(1, GetLight(below[i]))) : 1f;
                if (opacity < 1f)
                {
                    below[i] = Combine(below[i], above[i], (a, b) => (a - b) / (1f - opacity));
                    above[i] = Combine(above[i], above[i], (a, _) => a / opacity);
                }
                above[i].a = (byte)Mathf.RoundToInt(opacity * 255f);
            }

            if (over > above.Length * MaxPartOver)
            {
                below = emptyPicture.GetPixels32();
                above = new Color32[above.Length];
            }
            Below = Write(Below, emptyPicture, below);
            Above = Write(Above, emptyPicture, above);
        }

        /// <summary>
        /// The color of most of a card that is all ink. That is black, unless a style colors it.
        /// </summary>
        private static Color32 FindInk(Color32[] pixels)
        {
            const int Step = 37;
            return pixels.Where((_, i) => i % Step == 0).GroupBy(a => a.r << 16 | a.g << 8 | a.b).OrderByDescending(a => a.Count()).First().First();
        }

        private static Texture2D Write(Texture2D texture, Texture2D like, Color32[] pixels)
        {
            if (texture == null || texture.width != like.width || texture.height != like.height)
            {
                Object.Destroy(texture);
                texture = new Texture2D(like.width, like.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static int GetLight(Color32 color) => Math.Max(color.r, Math.Max(color.g, color.b));

        private static bool IsClose(Color32 a, Color32 b) => Math.Abs(a.r - b.r) <= Tolerance && Math.Abs(a.g - b.g) <= Tolerance && Math.Abs(a.b - b.b) <= Tolerance;

        private static Color32 Combine(Color32 a, Color32 b, Func<float, float, float> combine)
        {
            byte Channel(byte x, byte y) => (byte)Mathf.Clamp(combine(x, y), 0f, 255f);
            return new Color32(Channel(a.r, b.r), Channel(a.g, b.g), Channel(a.b, b.b), 255);
        }
    }
}
