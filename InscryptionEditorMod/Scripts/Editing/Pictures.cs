using System.IO;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// Reading pictures from files and from the game.
    /// </summary>
    public static class Pictures
    {
        private static readonly byte[] PngStart = { 0x89, 0x50, 0x4E, 0x47 };
        private static readonly byte[] JpgStart = { 0xFF, 0xD8, 0xFF };

        /// <returns>Null if the file is not an image.</returns>
        public static Texture2D Load(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (!StartsWith(bytes, PngStart) && !StartsWith(bytes, JpgStart))
            {
                // Unity does not say so, but makes a picture of a question mark
                return null;
            }

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = Path.GetFileNameWithoutExtension(path) };
            texture.LoadImage(bytes);
            return texture;
        }

        public static Texture2D Copy(Sprite sprite) => Copy(sprite.texture, sprite.rect, sprite.name);

        public static Texture2D Copy(Texture texture) => Copy(texture, new Rect(0f, 0f, texture.width, texture.height), texture.name);

        /// <param name="part">From the lower left corner.</param>
        public static Texture2D Crop(Texture2D texture, RectInt part) => Copy(texture, new Rect(part.x, part.y, part.width, part.height), texture.name);

        public static Texture2D Resize(Texture2D texture, int width, int height)
        {
            // Halved until it is close, because one large step would skip most of the pixels
            Texture2D current = texture;
            while (current.width >= width * 2 && current.height >= height * 2)
            {
                Texture2D half = Draw(current, current.width / 2, current.height / 2, new Rect(0f, 0f, current.width / 2, current.height / 2), texture.name);
                half.filterMode = FilterMode.Bilinear;
                if (current != texture)
                {
                    Object.Destroy(current);
                }
                current = half;
            }

            Texture2D resized = Draw(current, width, height, new Rect(0f, 0f, width, height), texture.name);
            if (current != texture)
            {
                Object.Destroy(current);
            }
            return resized;
        }

        private static bool StartsWith(byte[] bytes, byte[] start) => bytes.Length > start.Length && bytes.Take(start.Length).SequenceEqual(start);

        private static Texture2D Copy(Texture texture, Rect rect, string name) => Draw(texture, texture.width, texture.height, rect, name);

        /// <summary>
        /// Textures of the game can't be read directly, so they are drawn first.
        /// </summary>
        private static Texture2D Draw(Texture texture, int width, int height, Rect rect, string name)
        {
            // Only the wanted part is drawn, because reading a part of what is drawn takes it from the wrong end
            RenderTexture target = RenderTexture.GetTemporary((int)rect.width, (int)rect.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(texture, target, new Vector2(rect.width / width, rect.height / height), new Vector2(rect.x / width, rect.y / height));
            RenderTexture.active = target;

            Texture2D copy = new Texture2D((int)rect.width, (int)rect.height, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point };
            copy.ReadPixels(new Rect(0f, 0f, copy.width, copy.height), 0, 0);
            copy.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            return copy;
        }
    }
}
