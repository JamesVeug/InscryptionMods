using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionRegionEditor.Painting
{
    public enum BrushMode
    {
        Paint,
        Erase
    }

    public class Brush
    {
        public BrushMode Mode = BrushMode.Paint;
        public Color Color = new Color(0.35f, 0.08f, 0.06f);

        /// <summary>In world units, the same as the map on the table.</summary>
        public float Radius = 0.45f;

        /// <summary>0 fades out from the middle, 1 has a sharp edge.</summary>
        public float Hardness = 0.35f;

        public float Opacity = 0.7f;
    }

    /// <summary>
    /// A picture made of three things that can be changed separately: a base picture, a tint over it, and the paint on top.
    /// </summary>
    public class PaintCanvas
    {
        public const int Size = 1024;

        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        private readonly Color32[] basePixels = new Color32[Size * Size];
        private readonly Color32[] resultPixels = new Color32[Size * Size];
        private Color32[] paint = new Color32[Size * Size];

        // The stroke being painted. Its coverage is kept apart so going over the same spot twice does not make it darker
        private Color32[] paintBeforeStroke;
        private float[] strokeCoverage;

        private Color tint = Color.white;
        private float brightness = 1f;
        private DateTime fileTime;
        private bool resultChanged;

        /// <summary>What the map shows. Always the same object, so the map does not need to be told about changes.</summary>
        public Texture2D Texture { get; }

        /// <summary>Where the base picture comes from, for people to read.</summary>
        public string BaseName { get; private set; }

        /// <summary>The image file of the base picture, or null if it comes from the game or a mod.</summary>
        public string BaseFile { get; private set; }

        public bool HasBase { get; private set; }
        public bool HasPaint { get; private set; }
        public bool IsEmpty => !HasBase && !HasPaint;
        public bool Painting => paintBeforeStroke != null;

        public Color Tint
        {
            get => tint;
            set
            {
                tint = value;
                Compose();
            }
        }

        public float Brightness
        {
            get => brightness;
            set
            {
                brightness = value;
                Compose();
            }
        }

        public PaintCanvas(string name)
        {
            Texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = name };
            SetBase(null, "None");
        }

        public void SetBase(Texture texture, string name)
        {
            BaseFile = null;
            BaseName = name;
            HasBase = texture != null;

            if (texture == null)
            {
                Color32 black = new Color32(0, 0, 0, 255);
                for (int i = 0; i < basePixels.Length; i++)
                {
                    basePixels[i] = black;
                }
            }
            else
            {
                ReadPixels(texture).CopyTo(basePixels, 0);
            }
            Compose();
        }

        /// <returns>False if the file is not an image.</returns>
        public bool SetBaseFile(string path)
        {
            Texture2D texture = LoadImage(path);
            if (texture == null)
            {
                return false;
            }

            DateTime time = File.GetLastWriteTimeUtc(path);
            SetBase(texture, Path.GetFileName(path));
            Object.Destroy(texture);

            BaseFile = path;
            fileTime = time;
            return true;
        }

        /// <summary>
        /// Loads the base picture again if another program has saved it.
        /// </summary>
        public bool ReloadIfChanged()
        {
            if (BaseFile == null || !File.Exists(BaseFile) || File.GetLastWriteTimeUtc(BaseFile) == fileTime)
            {
                return false;
            }

            try
            {
                return SetBaseFile(BaseFile);
            }
            catch (IOException)
            {
                // The other program is still writing, so try again at the next check
                return false;
            }
        }

        /// <summary>
        /// The picture has been saved to this file with everything in it, so from now on that is the base.
        /// </summary>
        public void Flatten(string path)
        {
            resultPixels.CopyTo(basePixels, 0);
            paint = new Color32[Size * Size];
            tint = Color.white;
            brightness = 1f;
            HasBase = true;
            HasPaint = false;
            BaseFile = path;
            BaseName = Path.GetFileName(path);
            fileTime = File.GetLastWriteTimeUtc(path);
        }

        public Color GetColor(Vector2 uv)
        {
            return resultPixels[Mathf.Clamp((int)(uv.y * Size), 0, Size - 1) * Size + Mathf.Clamp((int)(uv.x * Size), 0, Size - 1)];
        }

        public Color32[] CopyBase() => (Color32[])basePixels.Clone();

        /// <param name="pixels">Null for no picture.</param>
        public void RestoreBase(Color32[] pixels, string name, string file, Color newTint, float newBrightness)
        {
            tint = newTint;
            brightness = newBrightness;
            if (pixels == null)
            {
                SetBase(null, name);
                return;
            }

            pixels.CopyTo(basePixels, 0);
            HasBase = true;
            BaseName = name;
            BaseFile = file;
            fileTime = file != null && File.Exists(file) ? File.GetLastWriteTimeUtc(file) : default;
            Compose();
        }

        public Color32[] CopyPaint() => (Color32[])paint.Clone();

        public void RestorePaint(Color32[] pixels)
        {
            paint = (Color32[])pixels.Clone();
            HasPaint = Array.Exists(paint, a => a.a > 0);
            Compose();
        }

        public void ClearPaint()
        {
            paint = new Color32[Size * Size];
            HasPaint = false;
            Compose();
        }

        public void BeginStroke()
        {
            paintBeforeStroke = CopyPaint();
            strokeCoverage ??= new float[Size * Size];
            Array.Clear(strokeCoverage, 0, strokeCoverage.Length);
        }

        /// <param name="from">Where the brush was, in the coordinates of the texture.</param>
        /// <param name="to">Where the brush is now.</param>
        /// <param name="worldSize">How large the whole texture is on the table, to keep the brush round.</param>
        public void Stroke(Vector2 from, Vector2 to, Vector2 worldSize, Brush brush)
        {
            Vector2 start = Vector2.Scale(from, worldSize);
            Vector2 end = Vector2.Scale(to, worldSize);
            Vector2 line = end - start;
            float lineLength = line.sqrMagnitude;
            Vector2 pixel = worldSize / Size;

            RectInt area = PixelsAround(start, end, brush.Radius, pixel);
            float solid = brush.Hardness * brush.Radius;
            float soft = Mathf.Max(brush.Radius - solid, 0.0001f);
            Color32 color = brush.Color;

            for (int y = area.yMin; y < area.yMax; y++)
            {
                for (int x = area.xMin; x < area.xMax; x++)
                {
                    Vector2 point = new Vector2((x + 0.5f) * pixel.x, (y + 0.5f) * pixel.y);
                    float along = lineLength < 0.000001f ? 0f : Mathf.Clamp01(Vector2.Dot(point - start, line) / lineLength);
                    float distance = Vector2.Distance(point, start + line * along);
                    if (distance >= brush.Radius)
                    {
                        continue;
                    }

                    float coverage = distance <= solid ? 1f : Mathf.SmoothStep(1f, 0f, (distance - solid) / soft);
                    int index = y * Size + x;
                    if (coverage <= strokeCoverage[index])
                    {
                        continue;
                    }

                    strokeCoverage[index] = coverage;
                    paint[index] = brush.Mode == BrushMode.Erase
                        ? Erase(paintBeforeStroke[index], coverage * brush.Opacity)
                        : Cover(paintBeforeStroke[index], color, coverage * brush.Opacity);
                }
            }

            if (brush.Mode == BrushMode.Paint)
            {
                HasPaint = true;
            }
            Compose(area);
        }

        /// <returns>The paint as it was before the stroke, for undoing it.</returns>
        public Color32[] EndStroke()
        {
            Color32[] before = paintBeforeStroke;
            paintBeforeStroke = null;
            Texture.Apply(true);
            return before;
        }

        /// <summary>
        /// Sends the changes of this frame to the graphics card, all at once.
        /// </summary>
        public void Upload()
        {
            if (!resultChanged)
            {
                return;
            }
            resultChanged = false;
            Texture.Apply(!Painting);
        }

        private void Compose() => Compose(new RectInt(0, 0, Size, Size));

        private void Compose(RectInt area)
        {
            if (area.width <= 0 || area.height <= 0)
            {
                return;
            }

            // Whole numbers of 1/256, because this goes over a million pixels while a slider is dragged
            int red = Mathf.RoundToInt(tint.r * brightness * 256f);
            int green = Mathf.RoundToInt(tint.g * brightness * 256f);
            int blue = Mathf.RoundToInt(tint.b * brightness * 256f);

            Color32[] block = new Color32[area.width * area.height];
            int target = 0;
            for (int y = area.yMin; y < area.yMax; y++)
            {
                int index = y * Size + area.xMin;
                for (int x = 0; x < area.width; x++, index++, target++)
                {
                    Color32 color = basePixels[index];
                    int r = Math.Min(255, (color.r * red) >> 8);
                    int g = Math.Min(255, (color.g * green) >> 8);
                    int b = Math.Min(255, (color.b * blue) >> 8);

                    Color32 over = paint[index];
                    if (over.a > 0)
                    {
                        r += (over.r - r) * over.a / 255;
                        g += (over.g - g) * over.a / 255;
                        b += (over.b - b) * over.a / 255;
                    }

                    Color32 result = new Color32((byte)r, (byte)g, (byte)b, 255);
                    resultPixels[index] = result;
                    block[target] = result;
                }
            }

            Texture.SetPixels32(area.x, area.y, area.width, area.height, block);
            resultChanged = true;
        }

        private static RectInt PixelsAround(Vector2 start, Vector2 end, float radius, Vector2 pixel)
        {
            int xMin = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(start.x, end.x) - radius) / pixel.x), 0, Size);
            int yMin = Mathf.Clamp(Mathf.FloorToInt((Mathf.Min(start.y, end.y) - radius) / pixel.y), 0, Size);
            int xMax = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(start.x, end.x) + radius) / pixel.x), 0, Size);
            int yMax = Mathf.Clamp(Mathf.CeilToInt((Mathf.Max(start.y, end.y) + radius) / pixel.y), 0, Size);
            return new RectInt(xMin, yMin, xMax - xMin, yMax - yMin);
        }

        private static Color32 Cover(Color32 under, Color32 color, float amount)
        {
            float underAlpha = under.a / 255f * (1f - amount);
            float alpha = amount + underAlpha;
            if (alpha <= 0f)
            {
                return Clear;
            }
            return new Color32(
                (byte)((color.r * amount + under.r * underAlpha) / alpha),
                (byte)((color.g * amount + under.g * underAlpha) / alpha),
                (byte)((color.b * amount + under.b * underAlpha) / alpha),
                (byte)(alpha * 255f));
        }

        private static Color32 Erase(Color32 under, float amount)
        {
            under.a = (byte)(under.a * (1f - amount));
            return under;
        }

        /// <summary>
        /// The pixels of any texture at the size of the canvas. Textures of the game can't be read directly, so they are drawn first.
        /// </summary>
        private static Color32[] ReadPixels(Texture texture)
        {
            RenderTexture target = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(texture, target);
            RenderTexture.active = target;

            Texture2D copy = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);

            Color32[] pixels = copy.GetPixels32();
            Object.Destroy(copy);
            return pixels;
        }

        /// <returns>Null if the file is not an image.</returns>
        public static Texture2D LoadImage(string path)
        {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = Path.GetFileNameWithoutExtension(path) };
            if (texture.LoadImage(File.ReadAllBytes(path)))
            {
                return texture;
            }
            Object.Destroy(texture);
            return null;
        }
    }
}
