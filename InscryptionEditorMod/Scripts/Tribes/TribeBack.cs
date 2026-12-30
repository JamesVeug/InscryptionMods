using System.Linq;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionAPI.Helpers;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Tribes
{
    /// <summary>
    /// The card back of a tribe. It is made from the icon, which lies where the game has it on its own backs, until the player draws one.
    /// It is saved with the tribe: the one that JSONLoader makes for a tribe without a back has the icon lower and to the right.
    /// </summary>
    public static class TribeBack
    {
        /// <summary>The size that the game's own backs have.</summary>
        public static readonly Vector2Int Size = new Vector2Int(125, 190);

        // As on the back of the birds. The others of the game are at most 4 pixels off
        private const int IconMiddle = 64;

        /// <summary>From the lower edge of the back to that of the icon's file.</summary>
        private const int IconBottom = 29;

        /// <summary>How far the shape of an image can be from that of a card to be a whole back.</summary>
        private const float ShapeTolerance = 0.01f;

        /// <summary>Where an icon can be, from the lower left corner. This part can be drawn on without the frame around it.</summary>
        private static readonly RectInt Middle = new RectInt(IconMiddle - TribeIcon.Size.x / 2, IconBottom + (TribeIcon.FileSize.y - TribeIcon.Size.y) / 2,
            TribeIcon.Size.x, TribeIcon.Size.y);

        private static Color32[] empty;

        /// <summary>The back of the game with nothing in its frame. JSONLoader has it with its examples.</summary>
        private static Color32[] Empty
        {
            get
            {
                if (empty == null)
                {
                    Texture2D texture = TextureHelper.GetImageAsTexture("default_card_rewardback_blank.png");
                    empty = GetPixels(texture);
                    Object.Destroy(texture);
                }
                return empty;
            }
        }

        /// <param name="icon">Null for an empty back. One that is too large is made to fit.</param>
        public static Texture2D Create(Texture2D icon)
        {
            Color32[] back = Empty.ToArray();
            if (icon != null)
            {
                // An animal is rarely in the middle of its icon, but it is on the back
                Texture2D fitted = TribeIcon.Fit(icon);
                RectInt ink = TribeIcon.GetInk(fitted);
                Draw(fitted, back, new Vector2Int(IconMiddle - ink.width / 2 - ink.x, IconBottom));
                Object.Destroy(fitted);
            }
            return ToTexture(back, Size);
        }

        /// <summary>
        /// A picture that the player picked. One in the shape of a card is the whole back, any other goes in the middle of an empty one, like an icon.
        /// </summary>
        /// <returns>Null if the file is not an image.</returns>
        public static EditorPicture Load(string path)
        {
            Texture2D texture = Pictures.Load(path);
            if (texture == null)
            {
                return null;
            }
            EditorPicture picture = new EditorPicture(IsCardShaped(texture) ? ToTexture(GetPixels(texture), Size) : Create(texture), path);
            Object.Destroy(texture);
            return picture;
        }

        private static bool IsCardShaped(Texture2D texture)
        {
            return texture.width >= Size.x && texture.height >= Size.y
                && Mathf.Abs(texture.width / (float)texture.height - Size.x / (float)Size.y) < ShapeTolerance;
        }

        /// <summary>
        /// Whether two pictures look the same.
        /// </summary>
        public static bool IsSame(Texture2D a, Texture2D b)
        {
            return a.width == b.width && a.height == b.height && a.GetPixels32().Zip(b.GetPixels32(), IsSame).All(c => c);
        }

        private static bool IsSame(Color32 a, Color32 b) => a.a == b.a && (a.a == 0 || a.r == b.r && a.g == b.g && a.b == b.b);

        #region Drawing

        /// <summary>
        /// Whether it has something else than the frame of the game around its middle.
        /// </summary>
        public static bool IsWhole(Texture2D back)
        {
            Color32[] pixels = GetPixels(back);
            return Enumerable.Range(0, pixels.Length).Any(a => !Middle.Contains(new Vector2Int(a % Size.x, a / Size.x)) && !IsSame(pixels[a], Empty[a]));
        }

        public static void LoadWhole(PixelCanvas canvas, Texture2D back) => Load(canvas, GetPixels(back), Size);

        /// <summary>
        /// Only what is drawn in the middle, without the paper below it.
        /// </summary>
        public static void LoadMiddle(PixelCanvas canvas, Texture2D back)
        {
            Color32[] drawn = GetPixels(back).Select((a, i) => IsSame(a, Empty[i]) ? new Color32(0, 0, 0, 0) : a).ToArray();
            Load(canvas, GetMiddle(drawn), Middle.size);
        }

        /// <summary>
        /// The paper that lies below <see cref="LoadMiddle"/>.
        /// </summary>
        public static void LoadPaper(PixelCanvas canvas) => Load(canvas, GetMiddle(Empty), Middle.size);

        /// <summary>
        /// Puts what was drawn in the middle on the back. The rest of it stays as it is.
        /// </summary>
        public static Texture2D CopyMiddle(PixelCanvas canvas, Texture2D back)
        {
            Color32[] pixels = GetWithoutMiddle(back);
            Draw(canvas.Texture, pixels, Middle.position);
            return ToTexture(pixels, Size);
        }

        /// <summary>
        /// Takes away what is drawn in the middle. The rest of it stays as it is.
        /// </summary>
        public static Texture2D ClearMiddle(Texture2D back) => ToTexture(GetWithoutMiddle(back), Size);

        private static Color32[] GetWithoutMiddle(Texture2D back)
        {
            Color32[] pixels = GetPixels(back);
            foreach (Vector2Int position in Middle.allPositionsWithin)
            {
                int index = position.y * Size.x + position.x;
                pixels[index] = Empty[index];
            }
            return pixels;
        }

        private static Color32[] GetMiddle(Color32[] back)
        {
            return Enumerable.Range(0, Middle.width * Middle.height).Select(a => back[(Middle.y + a / Middle.width) * Size.x + Middle.x + a % Middle.width]).ToArray();
        }

        private static void Load(PixelCanvas canvas, Color32[] pixels, Vector2Int size)
        {
            Texture2D texture = ToTexture(pixels, size);
            canvas.Load(texture, size.x, size.y);
            Object.Destroy(texture);
        }

        #endregion

        /// <summary>
        /// The game stretches a back of another size over the card, so it is made to fit in the same way.
        /// </summary>
        private static Color32[] GetPixels(Texture2D back)
        {
            if (back.width == Size.x && back.height == Size.y)
            {
                return back.GetPixels32();
            }
            Texture2D resized = Pictures.Resize(back, Size.x, Size.y);
            Color32[] pixels = resized.GetPixels32();
            Object.Destroy(resized);
            return pixels;
        }

        private static Texture2D ToTexture(Color32[] pixels, Vector2Int size)
        {
            Texture2D texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <param name="corner">Where the lower left corner of the picture comes.</param>
        private static void Draw(Texture2D picture, Color32[] back, Vector2Int corner)
        {
            Color32[] pixels = picture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                int x = corner.x + i % picture.width;
                int y = corner.y + i / picture.width;
                if (pixels[i].a > 0 && x >= 0 && x < Size.x && y >= 0 && y < Size.y)
                {
                    Color32 below = back[y * Size.x + x];
                    Color32 mixed = Color32.Lerp(below, pixels[i], pixels[i].a / 255f);
                    mixed.a = below.a;
                    back[y * Size.x + x] = mixed;
                }
            }
        }
    }
}
