using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Tribes
{
    /// <summary>
    /// The size of a tribe icon. A card cuts off the outer edge of the file, so the player only gets the part in the middle to draw on, and all of that can be seen.
    /// </summary>
    public static class TribeIcon
    {
        /// <summary>Of the file, as the game has it. The top of a totem is stretched when it is another size.</summary>
        public static readonly Vector2Int FileSize = new Vector2Int(109, 149);

        /// <summary>The part in the middle of the file that is drawn on. The largest animals of the game just fit in it.</summary>
        public static readonly Vector2Int Size = new Vector2Int(88, 142);

        // Rounded like the middle of a PixelCanvas
        private static readonly RectInt Area = new RectInt((FileSize.x - Size.x) / 2, (FileSize.y - Size.y) / 2, Size.x, Size.y);

        private static readonly PixelCanvas file = new PixelCanvas();

        /// <summary>
        /// A picture that the player picked, moved and made smaller as far as needed to be seen whole.
        /// </summary>
        /// <returns>Null if the file is not an image.</returns>
        public static EditorPicture Load(string path)
        {
            Texture2D texture = Pictures.Load(path);
            if (texture == null)
            {
                return null;
            }
            EditorPicture picture = new EditorPicture(Fit(texture), path);
            Object.Destroy(texture);
            return picture;
        }

        /// <param name="picture">Null for an empty canvas.</param>
        public static void LoadInto(PixelCanvas canvas, Texture2D picture)
        {
            Texture2D fitted = picture == null ? null : Fit(picture);
            canvas.Load(fitted, Size.x, Size.y);
            Object.Destroy(fitted);
        }

        /// <summary>
        /// What has been drawn, with the empty edge that the file needs.
        /// </summary>
        public static Texture2D CopyFrom(PixelCanvas canvas)
        {
            file.Load(canvas.Texture, FileSize.x, FileSize.y);
            return file.Copy("icon");
        }

        /// <summary>
        /// Whether it has the right size and nothing on the edge that a card can cut off. Icons of other mods and older ones may not.
        /// </summary>
        public static bool IsWhole(Texture2D picture)
        {
            RectInt ink = GetInk(picture);
            return picture.width == FileSize.x && picture.height == FileSize.y
                && ink.xMin >= Area.xMin && ink.yMin >= Area.yMin && ink.xMax <= Area.xMax && ink.yMax <= Area.yMax;
        }

        /// <summary>
        /// The part of a picture that has something on it, from the lower left corner. Empty for a picture with nothing on it.
        /// </summary>
        public static RectInt GetInk(Texture2D picture)
        {
            Color32[] pixels = picture.GetPixels32();
            List<int> drawn = Enumerable.Range(0, pixels.Length).Where(a => pixels[a].a > 0).ToList();
            if (drawn.Count == 0)
            {
                return new RectInt();
            }

            int left = drawn.Min(a => a % picture.width);
            int bottom = drawn[0] / picture.width;
            return new RectInt(left, bottom, drawn.Max(a => a % picture.width) - left + 1, drawn[drawn.Count - 1] / picture.width - bottom + 1);
        }

        /// <returns>Another picture, of the size of the file. What is on it stays where it is if it can be seen whole there.</returns>
        public static Texture2D Fit(Texture2D picture)
        {
            RectInt ink = GetInk(picture);
            if (ink.width <= Size.x && ink.height <= Size.y)
            {
                return Place(picture, ink);
            }

            // Without its empty edge, so that does not make it smaller than needed
            Texture2D cropped = Pictures.Crop(picture, ink);
            Texture2D smaller = EditorPicture.Fit(cropped, Size.x, Size.y);
            Texture2D placed = Place(smaller, new RectInt(0, 0, smaller.width, smaller.height));
            Object.Destroy(cropped);
            Object.Destroy(smaller);
            return placed;
        }

        private static Texture2D Place(Texture2D picture, RectInt ink)
        {
            // A picture of another size lies in the middle, as on a card
            int left = Mathf.Clamp((FileSize.x - picture.width) / 2 + ink.x, Area.xMin, Area.xMax - ink.width);
            int bottom = Mathf.Clamp((FileSize.y - picture.height) / 2 + ink.y, Area.yMin, Area.yMax - ink.height);

            Color32[] source = picture.GetPixels32();
            Color32[] pixels = new Color32[FileSize.x * FileSize.y];
            for (int y = 0; y < ink.height; y++)
            {
                for (int x = 0; x < ink.width; x++)
                {
                    pixels[(bottom + y) * FileSize.x + left + x] = source[(ink.y + y) * picture.width + ink.x + x];
                }
            }

            Texture2D placed = new Texture2D(FileSize.x, FileSize.y, TextureFormat.RGBA32, false) { name = picture.name };
            placed.SetPixels32(pixels);
            placed.Apply();
            return placed;
        }
    }
}
