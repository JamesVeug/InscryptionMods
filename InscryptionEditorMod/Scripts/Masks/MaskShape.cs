using System.Collections.Generic;
using System.Linq;
using InscryptionAPI.Helpers;
using InscryptionAPI.Masks;
using InscryptionEditorMod.Editing;
using JSONLoader.V2Code;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Masks
{
    /// <summary>
    /// How the picture of a mask lies on its model. The sheet to draw on shows the mask from the front, so nobody has to know where on the picture a nose is.
    /// </summary>
    public abstract class MaskShape
    {
        /// <summary>Models never change, and working out where a picture goes takes a moment.</summary>
        private static readonly Dictionary<MaskManager.ModelType, MaskShape> Shapes = new Dictionary<MaskManager.ModelType, MaskShape>();

        /// <summary>The size of the drawing. Its pixels are square on the mask.</summary>
        public abstract Vector2Int SheetSize { get; }

        /// <summary>The picture is the whole mask, and see-through parts of it are holes. Otherwise it is only the paint on a model.</summary>
        public abstract bool IsFlat { get; }

        /// <summary>Why it can't be drawn on, or null.</summary>
        public virtual string Problem => null;

        /// <summary>What is seen where nothing is drawn, as large as the sheet. Null for nothing.</summary>
        public virtual Texture2D Behind => null;

        /// <summary>Parts that the picture is not on, as large as the sheet. Null for none.</summary>
        public virtual Texture2D InFront => null;

        /// <param name="model">A name as in the file. For one that is not installed this is the flat one.</param>
        public static MaskShape Get(string model)
        {
            MaskManager.ModelType type = MaskData.FindModel(model) ?? MaskManager.ModelType.FlatMask;
            if (!Shapes.TryGetValue(type, out MaskShape shape))
            {
                Shapes[type] = shape = type == MaskManager.ModelType.FlatMask ? new FlatShape() : (MaskShape)new ModelShape(GetPrefab(type));
            }
            return shape;
        }

        public static GameObject GetPrefab(MaskManager.ModelType model)
        {
            return MaskManager.TypeToPrefabLookup.TryGetValue(model, out ResourceLookup resource) ? resource.Get<GameObject>() : null;
        }

        /// <summary>
        /// The sheet for a picture, to go on drawing. What looks the same as without the picture is see-through on it.
        /// </summary>
        public abstract Texture2D CreateSheet(Texture2D picture);

        /// <summary>
        /// The picture with what has been drawn. What has not changed on the sheet keeps every detail that the picture has.
        /// </summary>
        /// <param name="picture">Null for the look of the model itself.</param>
        /// <param name="before">The sheet that <see cref="CreateSheet"/> made of the picture. Null if there is no picture.</param>
        /// <param name="sheet">Null for an empty one.</param>
        public abstract Texture2D Apply(Texture2D picture, Texture2D before, Texture2D sheet);

        /// <summary>
        /// Makes what was just drawn the way that it will be seen in the game.
        /// </summary>
        /// <param name="before">The sheet that was drawn on, or null for an empty one.</param>
        /// <returns>The same picture if it already is.</returns>
        public Texture2D Finish(Texture2D sheet, Texture2D before)
        {
            Color32[] pixels = sheet.GetPixels32();
            Color32[] old = before == null ? new Color32[pixels.Length] : before.GetPixels32();
            bool changed = false;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a > 0 && !IsSame(pixels[i], old[i]))
                {
                    Color32 finished = Finish(i, pixels[i], old[i]);
                    changed |= !IsSame(finished, pixels[i]);
                    pixels[i] = finished;
                }
            }
            return changed ? CreateTexture(SheetSize, pixels) : sheet;
        }

        /// <param name="place">Which pixel of the sheet.</param>
        protected abstract Color32 Finish(int place, Color32 drawn, Color32 before);

        protected static bool IsSame(Color32 a, Color32 b) => a.a == 0 && b.a == 0 || a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        protected static Texture2D CreateTexture(Vector2Int size, Color32[] pixels)
        {
            Texture2D texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// The sheet of a mask that is a picture itself.
        /// </summary>
        private class FlatShape : MaskShape
        {
            /// <summary>As wide and high as the mask is in the game: 3.55 by 4.79.</summary>
            private static readonly Vector2Int Size = new Vector2Int(222, 300);

            public override Vector2Int SheetSize => Size;
            public override bool IsFlat => true;

            public override Texture2D CreateSheet(Texture2D picture)
            {
                return picture.width == Size.x && picture.height == Size.y ? Pictures.Copy(picture) : Pictures.Resize(picture, Size.x, Size.y);
            }

            /// <summary>
            /// The game shows a pixel or a hole, nothing in between. So thin paint mixes with what is there.
            /// </summary>
            protected override Color32 Finish(int place, Color32 drawn, Color32 before)
            {
                Color32 color = before.a < 128 ? drawn : Color32.Lerp(before, drawn, drawn.a / 255f);
                color.a = 255;
                return color;
            }

            public override Texture2D Apply(Texture2D picture, Texture2D before, Texture2D sheet)
            {
                if (sheet == null || picture == null || picture.width <= Size.x && picture.height <= Size.y)
                {
                    return CreateTexture(Size, sheet == null ? new Color32[Size.x * Size.y] : sheet.GetPixels32());
                }

                Color32[] pixels = picture.GetPixels32();
                Color32[] old = before.GetPixels32();
                Color32[] drawn = sheet.GetPixels32();
                for (int y = 0; y < picture.height; y++)
                {
                    int row = y * Size.y / picture.height * Size.x;
                    for (int x = 0; x < picture.width; x++)
                    {
                        int place = row + x * Size.x / picture.width;
                        if (!IsSame(drawn[place], old[place]))
                        {
                            pixels[y * picture.width + x] = drawn[place];
                        }
                    }
                }
                return CreateTexture(new Vector2Int(picture.width, picture.height), pixels);
            }
        }
    }

    /// <summary>
    /// The sheet of a mask with a model, like those of the game. Its picture is cut in pieces that lie all over the place, so every pixel of it knows where on the front of the mask it is.
    /// </summary>
    internal class ModelShape : MaskShape
    {
        /// <summary>Of the longest side of the sheet.</summary>
        private const int LongSide = 256;

        /// <summary>The size to work with. Most pictures of the game have it, and those of the Trapper and the Trader have twice as much.</summary>
        private const int MapSize = 1024;

        /// <summary>How far behind the front something still gets the paint, so nothing bare shows in the folds. A mask is about 3.8 high.</summary>
        private const float Depth = 0.25f;

        /// <summary>How far the paint goes past the edge of a piece, so there is no seam.</summary>
        private const int EdgeSteps = 2;

        /// <summary>Two colors that differ less are the same to the eye, and a picture that has been made smaller is never exactly the same.</summary>
        private const int Tolerance = 5;

        private const int Unused = -1;
        private const int Hidden = -2;

        /// <summary>Where on the sheet each pixel of the picture is.</summary>
        private readonly int[] map = Enumerable.Repeat(Unused, MapSize * MapSize).ToArray();

        /// <summary>The picture that the model has itself.</summary>
        private readonly Color32[] original;

        /// <summary>That on the front.</summary>
        private readonly Color32[] bare;

        private readonly float[] front;
        private readonly Rect area;
        private readonly float pixelsPerUnit;

        public override Vector2Int SheetSize { get; } = new Vector2Int(LongSide, LongSide);
        public override bool IsFlat => false;
        public override string Problem { get; }
        public override Texture2D Behind { get; }
        public override Texture2D InFront { get; }

        /// <summary>One material of one part of the model, seen from the front: x to the right, y up and z away.</summary>
        private class Part
        {
            public Material Material;
            public Vector3[] Points;
            public Vector2[] Places;
            public int[] Corners;
        }

        public ModelShape(GameObject prefab)
        {
            List<Part> parts = GetParts(prefab, out Material painted);
            if (parts == null || !(painted.mainTexture is Texture2D texture))
            {
                Problem = "This model can't be drawn on here. Import a picture that was made for it";
                original = new Color32[0];
                return;
            }
            original = Pictures.Resize(texture, MapSize, MapSize).GetPixels32();

            Vector3 lowest = parts.SelectMany(a => a.Points).Aggregate(Vector3.Min);
            Vector3 highest = parts.SelectMany(a => a.Points).Aggregate(Vector3.Max);
            area = Rect.MinMaxRect(lowest.x, lowest.y, highest.x, highest.y);
            pixelsPerUnit = (LongSide - 2) / Mathf.Max(area.width, area.height);
            SheetSize = new Vector2Int(Mathf.CeilToInt(area.width * pixelsPerUnit) + 2, Mathf.CeilToInt(area.height * pixelsPerUnit) + 2);

            front = Enumerable.Repeat(float.PositiveInfinity, SheetSize.x * SheetSize.y).ToArray();
            Color32[] others = new Color32[front.Length];
            foreach (Part part in parts)
            {
                FindFront(part, part.Material == painted ? null : Copy(part.Material.mainTexture), others);
            }
            foreach (Part part in parts.Where(a => a.Material == painted))
            {
                MapPicture(part);
            }
            WidenEdges();

            bare = GetFront(original, MapSize, MapSize);
            Behind = CreateTexture(SheetSize, bare);
            InFront = others.Any(a => a.a > 0) ? CreateTexture(SheetSize, others) : null;
        }

        #region Drawing

        public override Texture2D CreateSheet(Texture2D picture)
        {
            Color32[] seen = GetFront(picture.GetPixels32(), picture.width, picture.height);
            for (int i = 0; i < seen.Length; i++)
            {
                if (IsClose(seen[i], bare[i]))
                {
                    seen[i] = default;
                }
            }
            return CreateTexture(SheetSize, seen);
        }

        public override Texture2D Apply(Texture2D picture, Texture2D before, Texture2D sheet)
        {
            Vector2Int size = picture == null ? new Vector2Int(MapSize, MapSize) : new Vector2Int(picture.width, picture.height);
            Color32[] pixels = picture == null ? (Color32[])original.Clone() : picture.GetPixels32();
            Color32[] old = before == null ? new Color32[front.Length] : before.GetPixels32();
            Color32[] drawn = sheet == null ? new Color32[front.Length] : sheet.GetPixels32();
            for (int y = 0; y < size.y; y++)
            {
                int row = y * MapSize / size.y * MapSize;
                for (int x = 0; x < size.x; x++)
                {
                    int place = row + x * MapSize / size.x;
                    int seen = map[place];
                    if (seen >= 0 && !IsSame(drawn[seen], old[seen]))
                    {
                        Color32 color = Color32.Lerp(original[place], drawn[seen], drawn[seen].a / 255f);
                        color.a = 255;
                        pixels[y * size.x + x] = color;
                    }
                }
            }
            return CreateTexture(size, pixels);
        }

        /// <summary>
        /// How a picture looks on the front of the mask. Every pixel is the average of all that are there, because the picture has more.
        /// </summary>
        private Color32[] GetFront(Color32[] picture, int width, int height)
        {
            int[] red = new int[front.Length];
            int[] green = new int[front.Length];
            int[] blue = new int[front.Length];
            int[] count = new int[front.Length];
            for (int y = 0; y < height; y++)
            {
                int row = y * MapSize / height * MapSize;
                for (int x = 0; x < width; x++)
                {
                    int seen = map[row + x * MapSize / width];
                    if (seen >= 0)
                    {
                        Color32 color = picture[y * width + x];
                        red[seen] += color.r;
                        green[seen] += color.g;
                        blue[seen] += color.b;
                        count[seen]++;
                    }
                }
            }
            return count.Select((a, i) => a == 0 ? default : new Color32((byte)(red[i] / a), (byte)(green[i] / a), (byte)(blue[i] / a), 255)).ToArray();
        }

        private static bool IsClose(Color32 a, Color32 b)
        {
            return Mathf.Abs(a.r - b.r) <= Tolerance && Mathf.Abs(a.g - b.g) <= Tolerance && Mathf.Abs(a.b - b.b) <= Tolerance;
        }

        /// <summary>
        /// Takes off what is next to the mask.
        /// </summary>
        protected override Color32 Finish(int place, Color32 drawn, Color32 before) => bare[place].a == 0 ? default : drawn;

        #endregion

        #region Reading the model

        /// <param name="painted">What the picture goes on: the first material, and all parts that have the same one.</param>
        /// <returns>Null if the model can't be read.</returns>
        private static List<Part> GetParts(GameObject prefab, out Material painted)
        {
            painted = null;
            if (prefab == null)
            {
                return null;
            }

            GameObject model = Object.Instantiate(prefab, new GameObject("Mask Shape").transform);
            model.SetActive(true);
            try
            {
                List<Part> parts = new List<Part>();
                foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>())
                {
                    painted = painted != null ? painted : renderer.sharedMaterial;
                    Mesh mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                    if (!renderer.enabled || mesh == null)
                    {
                        continue;
                    }
                    if (!mesh.isReadable)
                    {
                        return null;
                    }

                    // On Leshy the front of a mask is at -y and its top at z
                    Matrix4x4 matrix = renderer.transform.localToWorldMatrix;
                    Vector3[] points = mesh.vertices.Select(a => matrix.MultiplyPoint3x4(a)).Select(a => new Vector3(-a.x, a.z, a.y)).ToArray();
                    Vector2[] places = mesh.uv;
                    for (int i = 0; i < Mathf.Min(mesh.subMeshCount, renderer.sharedMaterials.Length); i++)
                    {
                        parts.Add(new Part { Material = renderer.sharedMaterials[i], Points = points, Places = places, Corners = mesh.GetTriangles(i) });
                    }
                }
                return painted == null || !parts.Exists(a => a.Places.Length > 0) ? null : parts;
            }
            finally
            {
                Object.DestroyImmediate(model.transform.parent.gameObject);
            }
        }

        private static Texture2D Copy(Texture texture) => texture == null ? null : Pictures.Copy(texture);

        private Vector2 ToSheet(Vector3 point) => new Vector2((point.x - area.x) * pixelsPerUnit + 1f, (point.y - area.y) * pixelsPerUnit + 1f);

        /// <summary>
        /// Finds how near the nearest part is for every pixel of the sheet.
        /// </summary>
        /// <param name="look">The picture of a part that is not painted, or null.</param>
        /// <param name="others">Gets the look of the parts that are not painted, where they are in front.</param>
        private void FindFront(Part part, Texture2D look, Color32[] others)
        {
            for (int i = 0; i < part.Corners.Length; i += 3)
            {
                (int a, int b, int c) = (part.Corners[i], part.Corners[i + 1], part.Corners[i + 2]);
                foreach ((int x, int y, Vector3 share) in GetPixels(ToSheet(part.Points[a]), ToSheet(part.Points[b]), ToSheet(part.Points[c])))
                {
                    int place = y * SheetSize.x + x;
                    float depth = part.Points[a].z * share.x + part.Points[b].z * share.y + part.Points[c].z * share.z;
                    if (x >= 0 && y >= 0 && x < SheetSize.x && y < SheetSize.y && depth < front[place])
                    {
                        front[place] = depth;
                        Vector2 at = look == null ? default : part.Places[a] * share.x + part.Places[b] * share.y + part.Places[c] * share.z;
                        others[place] = look == null ? default : (Color32)look.GetPixelBilinear(Mathf.Repeat(at.x, 1f), Mathf.Repeat(at.y, 1f));
                    }
                }
            }
        }

        /// <summary>
        /// Finds for every pixel of the picture where on the sheet it is, if it can be seen from the front.
        /// </summary>
        private void MapPicture(Part part)
        {
            for (int i = 0; i < part.Corners.Length; i += 3)
            {
                (int a, int b, int c) = (part.Corners[i], part.Corners[i + 1], part.Corners[i + 2]);
                (Vector2 seenA, Vector2 seenB, Vector2 seenC) = (ToSheet(part.Points[a]), ToSheet(part.Points[b]), ToSheet(part.Points[c]));

                // Unity shows the side from which the corners go around with the clock
                bool facesFront = Cross(seenB - seenA, seenC - seenA) < 0f;
                foreach ((int x, int y, Vector3 share) in GetPixels(part.Places[a] * MapSize, part.Places[b] * MapSize, part.Places[c] * MapSize))
                {
                    int place = (int)Mathf.Repeat(y, MapSize) * MapSize + (int)Mathf.Repeat(x, MapSize);
                    if (map[place] >= 0)
                    {
                        continue;
                    }

                    Vector2 seen = seenA * share.x + seenB * share.y + seenC * share.z;
                    int seenPlace = Mathf.Clamp((int)seen.y, 0, SheetSize.y - 1) * SheetSize.x + Mathf.Clamp((int)seen.x, 0, SheetSize.x - 1);
                    float depth = part.Points[a].z * share.x + part.Points[b].z * share.y + part.Points[c].z * share.z;
                    map[place] = facesFront && depth < front[seenPlace] + Depth ? seenPlace : Hidden;
                }
            }
        }

        private void WidenEdges()
        {
            for (int step = 0; step < EdgeSteps; step++)
            {
                int[] old = (int[])map.Clone();
                for (int i = 0; i < old.Length; i++)
                {
                    if (old[i] == Unused)
                    {
                        map[i] = new[] { i - 1, i + 1, i - MapSize, i + MapSize }.Where(a => a >= 0 && a < old.Length).Select(a => old[a]).DefaultIfEmpty(Unused).Max();
                        map[i] = map[i] < 0 ? Unused : map[i];
                    }
                }
            }
        }

        /// <summary>
        /// The pixels in a triangle, with how much each corner counts there.
        /// </summary>
        private static IEnumerable<(int, int, Vector3)> GetPixels(Vector2 a, Vector2 b, Vector2 c)
        {
            float size = Cross(b - a, c - a);
            if (Mathf.Abs(size) < 1e-6f)
            {
                yield break;
            }

            Vector2 lowest = Vector2.Min(a, Vector2.Min(b, c));
            Vector2 highest = Vector2.Max(a, Vector2.Max(b, c));
            for (int y = Mathf.FloorToInt(lowest.y); y <= highest.y; y++)
            {
                for (int x = Mathf.FloorToInt(lowest.x); x <= highest.x; x++)
                {
                    Vector2 point = new Vector2(x + 0.5f, y + 0.5f) - a;
                    float shareB = Cross(point, c - a) / size;
                    float shareC = Cross(b - a, point) / size;
                    if (shareB >= 0f && shareC >= 0f && shareB + shareC <= 1f)
                    {
                        yield return (x, y, new Vector3(1f - shareB - shareC, shareB, shareC));
                    }
                }
            }
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        #endregion
    }
}
