using InscryptionEditorMod.Drawing;
using UnityEngine;

namespace InscryptionEditorMod.Masks
{
    /// <summary>
    /// The plain face that a new flat mask starts with, so it can be seen and the holes are where Leshy's eyes are.
    /// </summary>
    internal static class MaskStart
    {
        private static readonly Color32 Wood = new Color32(150, 114, 90, 255);
        private static readonly Color32 Rim = new Color32(92, 64, 50, 255);

        private const int RimWidth = 5;

        // Measured on Leshy, from the upper left corner of the picture
        private static readonly Vector2 Middle = new Vector2(110f, 121f);
        private static readonly Vector2 Half = new Vector2(82f, 108f);
        private static readonly Vector2 LeftEye = new Vector2(82.5f, 101f);
        private static readonly Vector2 RightEye = new Vector2(137.5f, 101f);
        private static readonly Vector2 HalfEye = new Vector2(15f, 10f);

        public static EditorPicture Create()
        {
            Vector2Int size = MaskShape.Get(MaskDocument.FlatModel).SheetSize;
            Color32[] pixels = new Color32[size.x * size.y];
            for (int y = 0; y < size.y; y++)
            {
                for (int x = 0; x < size.x; x++)
                {
                    Vector2 place = new Vector2(x + 0.5f, size.y - y - 0.5f);
                    if (!IsIn(place, Middle, Half) || IsIn(place, LeftEye, HalfEye) || IsIn(place, RightEye, HalfEye))
                    {
                        continue;
                    }
                    bool edge = !IsIn(place, Middle, Half - Vector2.one * RimWidth) || IsIn(place, LeftEye, HalfEye + Vector2.one * RimWidth) || IsIn(place, RightEye, HalfEye + Vector2.one * RimWidth);
                    pixels[y * size.x + x] = edge ? Rim : Wood;
                }
            }

            Texture2D texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            return new EditorPicture(texture) { Drawn = true };
        }

        private static bool IsIn(Vector2 place, Vector2 middle, Vector2 half) => ((place - middle) / half).sqrMagnitude <= 1f;
    }
}
