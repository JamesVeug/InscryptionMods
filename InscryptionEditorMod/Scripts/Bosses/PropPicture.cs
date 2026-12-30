using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// The picture of a prop. Its sheet has the shape of the prop, and the lower edge of it stands on the table.
    /// </summary>
    public static class PropPicture
    {
        /// <summary>The sheets to draw on. A picture from a file has a sheet of its own size.</summary>
        public static readonly IReadOnlyList<Vector2Int> Sheets = new[]
        {
            new Vector2Int(96, 96),
            new Vector2Int(64, 128),
            new Vector2Int(192, 96),
            new Vector2Int(480, 120)
        };

        /// <summary>For a large image. More can't be seen on the screen.</summary>
        private static readonly Vector2Int MaxSize = new Vector2Int(960, 480);

        /// <summary>From here on a pixel is solid. Below it the game shows nothing.</summary>
        private const byte SolidAlpha = 128;

        /// <param name="picture">Null for a prop that is not there yet.</param>
        public static Vector2Int GetSheetSize(Texture2D picture)
        {
            return picture == null ? Sheets[0] : new Vector2Int(Mathf.Min(picture.width, MaxSize.x), Mathf.Min(picture.height, MaxSize.y));
        }

        public static EditorPicture CreateEmpty(Vector2Int size)
        {
            PixelCanvas canvas = new PixelCanvas();
            canvas.Load(null, size.x, size.y);
            return new EditorPicture(canvas.Copy("prop")) { Drawn = true };
        }

        /// <summary>
        /// Puts a picture on a sheet where it stays at the same place on the table: at the bottom, in the middle.
        /// </summary>
        public static void LoadInto(PixelCanvas canvas, Texture2D picture, Vector2Int size)
        {
            Texture2D fitting = picture == null ? null : EditorPicture.Fit(picture, size.x, size.y);
            canvas.Load(fitting, size.x, size.y, fitting == null ? 0 : -((size.y - fitting.height) / 2));
        }

        /// <summary>
        /// The same picture on another sheet. It gets smaller if it does not fit.
        /// </summary>
        /// <param name="scale">How large the pixels of the new one are, next to those of the old one.</param>
        public static EditorPicture PutOnSheet(EditorPicture picture, Vector2Int size, out float scale)
        {
            Texture2D old = picture.Texture;
            scale = Mathf.Max(1f, old.width / (float)size.x, old.height / (float)size.y);
            PixelCanvas canvas = new PixelCanvas();
            LoadInto(canvas, old, size);
            return MakeSolid(new EditorPicture(canvas.Copy(old.name)) { Drawn = true });
        }

        /// <summary>
        /// An image that the player picked. A larger one is made to fit.
        /// </summary>
        /// <returns>Null if the file is not an image.</returns>
        public static EditorPicture Load(string path)
        {
            EditorPicture picture = EditorPicture.Load(path, MaxSize);
            return picture == null ? null : MakeSolid(picture);
        }

        /// <summary>
        /// The game cuts the props out, so nothing of them can be half see-through.
        /// </summary>
        /// <returns>The same picture if it is that way already.</returns>
        public static EditorPicture MakeSolid(EditorPicture picture)
        {
            Color32[] pixels = picture.Texture.GetPixels32();
            if (!pixels.Any(a => a.a > 0 && a.a < 255))
            {
                return picture;
            }
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = pixels[i].a < SolidAlpha ? default : new Color32(pixels[i].r, pixels[i].g, pixels[i].b, 255);
            }
            Texture2D solid = new Texture2D(picture.Texture.width, picture.Texture.height, TextureFormat.RGBA32, false) { name = picture.Texture.name };
            solid.SetPixels32(pixels);
            solid.Apply();
            return new EditorPicture(solid, picture.File) { Drawn = picture.Drawn };
        }
    }
}
