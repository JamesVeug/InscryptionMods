using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace InscryptionEditorMod.Drawing
{
    /// <summary>
    /// Where everything that is drawn is repeated.
    /// </summary>
    [Flags]
    public enum CanvasMirror
    {
        Off = 0,

        /// <summary>Left and right.</summary>
        X = 1,

        /// <summary>Top and bottom.</summary>
        Y = 2,

        /// <summary>In all four quarters.</summary>
        XY = X | Y
    }

    /// <summary>
    /// A picture that is drawn pixel by pixel. A pixel gets exactly the color it is drawn with, also if that is see-through.
    /// The first pixel is at the bottom left.
    /// </summary>
    public class PixelCanvas
    {
        // Pictures from a camera or a JPG are never of one exact color
        private const int Tolerance = 16;

        private static readonly Color32 Empty = new Color32(0, 0, 0, 0);

        private Color32[] pixels = new Color32[0];

        /// <summary>The pixels as they were when the stroke began.</summary>
        private Color32[] before = new Color32[0];

        /// <summary>What to show. It follows every change.</summary>
        public Texture2D Texture { get; private set; }

        public int Width { get; private set; }
        public int Height { get; private set; }

        /// <summary>Lines, erasing and filling are repeated on the other side of the middle.</summary>
        public CanvasMirror Mirror { get; set; }

        /// <summary>It has no see-through part.</summary>
        public bool IsOpaque => pixels.All(a => a.a == 255);

        /// <param name="picture">Null for an empty picture. It comes in the middle: a smaller one gets an empty border, a larger one is cut off.</param>
        /// <param name="up">How much higher than the middle.</param>
        public void Load(Texture2D picture, int width, int height, int up = 0)
        {
            if (Texture == null || width != Width || height != Height)
            {
                UnityEngine.Object.Destroy(Texture);
                Width = width;
                Height = height;
                Texture = CreateTexture(Width, Height);
            }

            pixels = new Color32[Width * Height];
            if (picture != null)
            {
                Color32[] source = picture.GetPixels32();
                int left = (Width - picture.width) / 2;
                int bottom = (Height - picture.height) / 2 + up;
                for (int y = Mathf.Max(0, -bottom); y < picture.height && y + bottom < Height; y++)
                {
                    for (int x = Mathf.Max(0, -left); x < picture.width && x + left < Width; x++)
                    {
                        pixels[(y + bottom) * Width + x + left] = source[y * picture.width + x];
                    }
                }
            }
            Show();
        }

        /// <summary>
        /// The picture as it is now, which later changes leave alone.
        /// </summary>
        /// <param name="edge">Repeats the outer pixels this many times on every side.</param>
        /// <param name="above">Empty lines to add at the top.</param>
        public Texture2D Copy(string name, int edge = 0, int above = 0)
        {
            Texture2D copy = CreateTexture(Width + edge * 2, Height + edge * 2 + above);
            copy.name = name;
            Color32[] copied = new Color32[copy.width * copy.height];
            for (int y = 0; y < Height + edge * 2; y++)
            {
                for (int x = 0; x < copy.width; x++)
                {
                    copied[y * copy.width + x] = pixels[Mathf.Clamp(y - edge, 0, Height - 1) * Width + Mathf.Clamp(x - edge, 0, Width - 1)];
                }
            }
            copy.SetPixels32(copied);
            copy.Apply();
            return copy;
        }

        public bool Contains(Vector2Int position) => position.x >= 0 && position.y >= 0 && position.x < Width && position.y < Height;

        public Color32 GetColor(Vector2Int position) => pixels[position.y * Width + position.x];

        /// <summary>
        /// The colors that are used most.
        /// </summary>
        public List<Color32> GetColors(int count)
        {
            return pixels.Where(a => a.a > 0).GroupBy(a => a).OrderByDescending(a => a.Count()).Take(count).Select(a => a.Key).ToList();
        }

        #region Drawing

        /// <summary>
        /// Draws a line without gaps, however fast the mouse moved.
        /// </summary>
        public void DrawLine(Vector2Int from, Vector2Int to, int size, Color32 color) => ChangeLine(from, to, size, _ => color);

        private void ChangeLine(Vector2Int from, Vector2Int to, int size, Func<int, Color32> getColor)
        {
            List<Vector2Int> brush = GetBrush(size);
            int steps = CountSteps(from, to);
            for (int i = 0; i <= steps; i++)
            {
                Vector2Int center = Vector2Int.RoundToInt(Vector2.Lerp(from, to, i / (float)steps));
                foreach (Vector2Int position in brush.Select(a => a + center).Where(Contains))
                {
                    foreach (Vector2Int other in GetMirrored(position).Prepend(position))
                    {
                        int index = other.y * Width + other.x;
                        pixels[index] = getColor(index);
                    }
                }
            }
            Show();
        }

        /// <summary>How many pixels a line is long, at least 1.</summary>
        public static int CountSteps(Vector2Int from, Vector2Int to) => Mathf.Max(1, Mathf.Max(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y)));

        /// <summary>
        /// Called before the first line of a stroke, for what may only happen once to a pixel however often the stroke comes past.
        /// </summary>
        public void BeginStroke() => before = (Color32[])pixels.Clone();

        /// <param name="strength">1 takes everything away, less leaves a part of what was there when the stroke began.</param>
        public void EraseLine(Vector2Int from, Vector2Int to, int size, float strength)
        {
            ChangeLine(from, to, size, index =>
            {
                Color32 color = before[index];
                color.a = (byte)(color.a * (1f - strength));
                return color.a == 0 ? Empty : color;
            });
        }

        /// <summary>
        /// Gives an area of one color another color.
        /// </summary>
        public void Fill(Vector2Int start, Color32 color)
        {
            List<Vector2Int> starts = GetMirrored(start).Prepend(start).ToList();
            List<Color32> old = starts.Select(GetColor).ToList();
            for (int i = 0; i < starts.Count; i++)
            {
                // Not if it is in the area of an earlier one, which has the new color by now
                if (GetColor(starts[i]).Equals(old[i]))
                {
                    FillArea(starts[i], old[i], color);
                }
            }
            Show();
        }

        private void FillArea(Vector2Int start, Color32 old, Color32 color)
        {
            bool[] seen = new bool[pixels.Length];
            Stack<Vector2Int> open = new Stack<Vector2Int>();
            open.Push(start);
            while (open.Count > 0)
            {
                Vector2Int position = open.Pop();
                if (!Contains(position))
                {
                    continue;
                }

                int index = position.y * Width + position.x;
                if (seen[index] || !IsSame(pixels[index], old))
                {
                    continue;
                }
                seen[index] = true;
                pixels[index] = color;
                open.Push(position + Vector2Int.up);
                open.Push(position + Vector2Int.down);
                open.Push(position + Vector2Int.left);
                open.Push(position + Vector2Int.right);
            }
        }

        /// <summary>
        /// Where the mirror repeats a pixel.
        /// </summary>
        private IEnumerable<Vector2Int> GetMirrored(Vector2Int position)
        {
            Vector2Int opposite = new Vector2Int(Width - 1 - position.x, Height - 1 - position.y);
            if ((Mirror & CanvasMirror.X) != 0)
            {
                yield return new Vector2Int(opposite.x, position.y);
            }
            if ((Mirror & CanvasMirror.Y) != 0)
            {
                yield return new Vector2Int(position.x, opposite.y);
            }
            if (Mirror == CanvasMirror.XY)
            {
                yield return opposite;
            }
        }

        /// <summary>
        /// Gives a color another color in the whole picture.
        /// </summary>
        public void Replace(Color32 old, Color32 color)
        {
            Change(a => IsSame(a, old) ? color : a);
        }

        /// <summary>
        /// Makes ink of a normal picture: the darker a part is, the less can be seen through it.
        /// </summary>
        public void MakeInk()
        {
            Change(a => new Color32(0, 0, 0, (byte)Mathf.RoundToInt(a.a * (1f - (a.r * 0.299f + a.g * 0.587f + a.b * 0.114f) / 255f))));
        }

        private void Change(Func<Color32, Color32> change)
        {
            pixels = pixels.Select(change).ToArray();
            Show();
        }

        #endregion

        /// <summary>
        /// The pixels around the middle that a brush covers. Small ones are square, larger ones round.
        /// </summary>
        public static List<Vector2Int> GetBrush(int size)
        {
            List<Vector2Int> brush = new List<Vector2Int>();
            float middle = (size - 1) * 0.5f;
            int first = -(size - 1) / 2;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (size < 4 || new Vector2(x - middle, y - middle).magnitude <= size * 0.5f)
                    {
                        brush.Add(new Vector2Int(x + first, y + first));
                    }
                }
            }
            return brush;
        }

        private static bool IsSame(Color32 a, Color32 b)
        {
            // The color of a pixel that can't be seen does not matter
            return a.a == 0 && b.a == 0 || Mathf.Abs(a.r - b.r) <= Tolerance && Mathf.Abs(a.g - b.g) <= Tolerance
                && Mathf.Abs(a.b - b.b) <= Tolerance && Mathf.Abs(a.a - b.a) <= Tolerance;
        }

        private Texture2D CreateTexture(int width, int height)
        {
            return new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        }

        private void Show()
        {
            Texture.SetPixels32(pixels);
            Texture.Apply();
        }
    }
}
