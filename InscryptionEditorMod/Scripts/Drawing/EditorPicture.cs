using System;
using System.Collections.Generic;
using System.IO;
using InscryptionAPI.Helpers;
using InscryptionEditorMod.Editing;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Drawing
{
    /// <summary>
    /// One picture of what is being edited. It never changes: another picture is another object, so undo can go back to it.
    /// </summary>
    public class EditorPicture
    {
        /// <summary>When the editor itself last wrote a file. That is not a change from outside, also not for an older picture of that file that undo brings back.</summary>
        private static readonly Dictionary<string, DateTime> ownWrites = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        private Sprite sprite;

        public Texture2D Texture { get; }

        /// <summary>The file it came from, or null for a picture of the game.</summary>
        public string File { get; }

        public DateTime FileTime { get; }

        /// <summary>It was drawn or changed in the editor.</summary>
        public bool Drawn { get; set; }

        /// <summary>Made the same way as JSONLoader does.</summary>
        public Sprite Sprite => sprite != null ? sprite : sprite = Texture.ConvertTexture();

        public EditorPicture(Texture2D texture, string file = null)
        {
            Texture = texture;
            Texture.filterMode = FilterMode.Point;
            Texture.wrapMode = TextureWrapMode.Clamp;
            File = file;
            FileTime = file == null ? default : System.IO.File.GetLastWriteTimeUtc(file);
        }

        /// <returns>Null if the file is not an image.</returns>
        public static EditorPicture Load(string path)
        {
            Texture2D texture = Pictures.Load(path);
            return texture == null ? null : new EditorPicture(texture, path);
        }

        /// <summary>
        /// A transparent one. JSONLoader needs a picture for some files, also when the player has none yet.
        /// </summary>
        public static EditorPicture CreateBlank(Vector2Int size)
        {
            Texture2D texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
            texture.SetPixels32(new Color32[size.x * size.y]);
            texture.Apply();
            return new EditorPicture(texture);
        }

        public bool IsBlank => System.Array.TrueForAll(Texture.GetPixels32(), a => a.a == 0);

        /// <summary>
        /// A picture that the player picked, in exactly this size. A larger one is made to fit.
        /// </summary>
        /// <returns>Null if the file is not an image.</returns>
        public static EditorPicture Load(string path, Vector2Int size)
        {
            Texture2D texture = Pictures.Load(path);
            return texture == null ? null : new EditorPicture(Pad(Fit(texture, size.x, size.y), size), path);
        }

        /// <summary>
        /// The game cuts exactly the size of an icon out of a picture, so a smaller one gets an empty border.
        /// </summary>
        public static Texture2D Pad(Texture2D texture, Vector2Int size)
        {
            if (texture.width == size.x && texture.height == size.y)
            {
                return texture;
            }
            PixelCanvas canvas = new PixelCanvas();
            canvas.Load(texture, size.x, size.y);
            Texture2D padded = canvas.Copy(texture.name);
            Object.Destroy(canvas.Texture);
            return padded;
        }

        /// <summary>
        /// Makes a larger picture smaller, without stretching it.
        /// </summary>
        public static Texture2D Fit(Texture2D texture, int width, int height)
        {
            float scale = Mathf.Min(width / (float)texture.width, height / (float)texture.height);
            return scale >= 1f ? texture : Pictures.Resize(texture, Mathf.Max(1, Mathf.RoundToInt(texture.width * scale)), Mathf.Max(1, Mathf.RoundToInt(texture.height * scale)));
        }

        /// <summary>
        /// Where a picture comes from, for a page of the book.
        /// </summary>
        /// <param name="file">The name in the file of the document, which stays there if the picture is missing.</param>
        public static string Describe(EditorPicture picture, string file = null)
        {
            if (picture == null)
            {
                return string.IsNullOrEmpty(file) ? "None" : "Missing";
            }
            return picture.Drawn ? "Drawn here" : picture.File == null ? "From the game" : Path.GetFileName(picture.File);
        }

        public void Save(string path)
        {
            System.IO.File.WriteAllBytes(path, Texture.EncodeToPNG());
            ownWrites[Path.GetFullPath(path)] = System.IO.File.GetLastWriteTimeUtc(path);
        }

        /// <summary>
        /// Whether another program has saved the file since this picture was loaded.
        /// </summary>
        public bool HasChanged()
        {
            if (File == null || !System.IO.File.Exists(File))
            {
                return false;
            }
            DateTime time = System.IO.File.GetLastWriteTimeUtc(File);
            return time != FileTime && !(ownWrites.TryGetValue(Path.GetFullPath(File), out DateTime own) && own == time);
        }

        /// <summary>
        /// Loads the picture again if it was saved in a paint program.
        /// </summary>
        /// <param name="load">Loads it the way it was loaded before.</param>
        /// <returns>This picture if there is nothing new.</returns>
        public EditorPicture Reload(Func<string, EditorPicture> load)
        {
            if (!HasChanged())
            {
                return this;
            }
            try
            {
                return load(File) ?? this;
            }
            catch (IOException)
            {
                // Still being written. The next check tries it again
                return this;
            }
        }
    }
}
