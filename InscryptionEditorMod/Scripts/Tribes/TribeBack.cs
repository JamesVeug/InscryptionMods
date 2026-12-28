using System.Collections.Generic;
using System.Linq;
using JLPlugin.Data;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Tribes
{
    /// <summary>
    /// Makes the card back of a tribe from its icon, with the icon where the game has it on its own backs.
    /// It is saved with the tribe: the one that JSONLoader makes for a tribe without a back has the icon lower and to the right.
    /// </summary>
    public static class TribeBack
    {
        /// <summary>From the lower edge of the back to that of the icon. The backs of the game have 26 to 29.</summary>
        private const int IconBottom = 28;

        /// <summary>
        /// The part of an icon that has something on it, from the lower left corner. Empty for a picture with nothing on it.
        /// </summary>
        public static RectInt GetInk(Texture2D icon)
        {
            Color32[] pixels = icon.GetPixels32();
            List<int> drawn = Enumerable.Range(0, pixels.Length).Where(a => pixels[a].a > 0).ToList();
            if (drawn.Count == 0)
            {
                return new RectInt();
            }

            int left = drawn.Min(a => a % icon.width);
            int bottom = drawn[0] / icon.width;
            return new RectInt(left, bottom, drawn.Max(a => a % icon.width) - left + 1, drawn[drawn.Count - 1] / icon.width - bottom + 1);
        }

        /// <param name="icon">Null for an empty back.</param>
        public static Texture2D Create(Texture2D icon)
        {
            Texture2D empty = TribeList.CreateCardBack(null);
            Texture2D back = new Texture2D(empty.width, empty.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color32[] pixels = empty.GetPixels32();
            Object.Destroy(empty);
            if (icon != null)
            {
                Draw(icon, pixels, back.width, back.height);
            }
            back.SetPixels32(pixels);
            back.Apply();
            return back;
        }

        /// <summary>
        /// Whether two pictures look the same.
        /// </summary>
        public static bool IsSame(Texture2D a, Texture2D b)
        {
            return a.width == b.width && a.height == b.height
                && a.GetPixels32().Zip(b.GetPixels32(), (c, d) => c.a == d.a && (c.a == 0 || (c.r == d.r && c.g == d.g && c.b == d.b))).All(c => c);
        }

        private static void Draw(Texture2D icon, Color32[] back, int width, int height)
        {
            // An animal is rarely in the middle of its icon, but it is on the back. A smaller icon lies in the middle of the space for one, as on a card
            RectInt ink = GetInk(icon);
            int left = Mathf.RoundToInt((width - ink.width) / 2f) - ink.x;
            int bottom = IconBottom + (TribeDocument.IconSize.y - icon.height) / 2;

            Color32[] pixels = icon.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                int x = left + i % icon.width;
                int y = bottom + i / icon.width;
                if (pixels[i].a > 0 && x >= 0 && x < width && y >= 0 && y < height)
                {
                    Color32 below = back[y * width + x];
                    Color32 mixed = Color32.Lerp(below, pixels[i], pixels[i].a / 255f);
                    mixed.a = below.a;
                    back[y * width + x] = mixed;
                }
            }
        }
    }
}
