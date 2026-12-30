using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Book
{
    /// <summary>
    /// A part of a page that reacts to the mouse.
    /// </summary>
    public class HotArea
    {
        public Rect Rect;
        public string Hint;
        public Action Click;

        /// <summary>Called when the mouse goes down and for as long as it is held, with the position on the page.</summary>
        public Action<Vector2> Drag;
        public Action Release;
        public Action Enter;
        public Action Exit;

        /// <summary>Called every frame while the mouse is on it, with the position on the page.</summary>
        public Action<Vector2> Hover;

        /// <summary>The mouse wheel was turned over it. Without this the wheel turns the page.</summary>
        public Action<float> Wheel;
        public bool Highlight = true;
    }

    /// <summary>
    /// Draws on a piece of paper. Positions are in page units from the top left corner, with y going down. A line of text is one unit high.
    /// </summary>
    public class PageSurface
    {
        public static readonly Color Ink = new Color(0.1f, 0.05f, 0.03f);
        public static readonly Color FadedInk = new Color(0.1f, 0.05f, 0.03f, 0.85f);
        public static readonly Color Line = new Color(0.1f, 0.05f, 0.03f, 0.35f);

        public const float TextSize = 0.72f;

        /// <summary>A line that is too long gets smaller letters, down to this part of its size. After that it is cut off.</summary>
        private const float SmallestText = 0.75f;

        /// <summary>Font sizes of TextMeshPro in the world are a tenth of a unit.</summary>
        private const float FontScale = 10f;

        private const int BoxOrder = 1;
        private const int TextOrder = 5;

        private static Sprite white;
        private static Material boldMaterial;

        private readonly Transform root;
        private readonly TMP_FontAsset font;
        private readonly int layer;
        private readonly List<GameObject> objects = new List<GameObject>();
        private readonly List<TextMeshPro> texts = new List<TextMeshPro>();

        public List<HotArea> Areas { get; } = new List<HotArea>();
        public Transform Root => root;

        public PageSurface(Transform parent, string name, TMP_FontAsset font, int layer)
        {
            root = new GameObject(name).transform;
            root.SetParent(parent, false);
            this.font = font;
            this.layer = layer;
        }

        public void Clear()
        {
            foreach (GameObject gameObject in objects)
            {
                Object.Destroy(gameObject);
            }
            objects.Clear();
            texts.Clear();
            Areas.Clear();
        }

        public TextMeshPro Text(string text, Rect rect, float size = TextSize, TextAlignmentOptions alignment = TextAlignmentOptions.Left,
            Color? color = null, bool wrap = false)
        {
            GameObject gameObject = Add("Text", rect.position, TextOrder);
            TextMeshPro mesh = gameObject.AddComponent<TextMeshPro>();
            mesh.font = font;
            mesh.fontSharedMaterial = GetBoldMaterial(font);
            mesh.richText = false;
            mesh.rectTransform.pivot = new Vector2(0f, 1f);
            mesh.rectTransform.sizeDelta = rect.size;
            SetTextSize(mesh, size);
            mesh.alignment = alignment;
            mesh.enableWordWrapping = wrap;
            mesh.overflowMode = wrap ? TextOverflowModes.Truncate : TextOverflowModes.Ellipsis;
            mesh.color = color ?? Ink;
            mesh.text = text;
            mesh.sortingOrder = TextOrder;
            if (!wrap)
            {
                FitText(mesh, size, SmallestText);
            }
            texts.Add(mesh);
            return mesh;
        }

        /// <summary>
        /// Makes the letters smaller when the text does not fit.
        /// </summary>
        public static void FitText(TextMeshPro text, float size, float smallest)
        {
            text.fontSizeMax = size * FontScale;
            text.fontSizeMin = size * smallest * FontScale;
            text.enableAutoSizing = true;
        }

        /// <summary>
        /// The lines in a part of the page that end in "...", in full.
        /// </summary>
        public IEnumerable<string> GetCutTexts(Rect rect)
        {
            return texts.Where(a => a != null && a.overflowMode == TextOverflowModes.Ellipsis && a.text.Length > 0 && rect.Contains(GetCenter(a)) && IsCut(a)).Select(a => a.text);
        }

        private static Vector2 GetCenter(TextMeshPro text)
        {
            Vector3 corner = text.transform.localPosition;
            return new Vector2(corner.x, -corner.y) + text.rectTransform.sizeDelta * 0.5f;
        }

        private static bool IsCut(TextMeshPro text)
        {
            float width = text.GetPreferredValues(text.text, float.PositiveInfinity, float.PositiveInfinity).x;
            return width / text.fontSize * text.fontSizeMin > text.rectTransform.sizeDelta.x;
        }

        /// <summary>
        /// Slightly thicker letters, because thin ones fade into the paper.
        /// </summary>
        private static Material GetBoldMaterial(TMP_FontAsset font)
        {
            if (boldMaterial == null)
            {
                boldMaterial = new Material(font.material);
                boldMaterial.SetFloat("_FaceDilate", 0.18f);
            }
            return boldMaterial;
        }

        public SpriteRenderer Box(Rect rect, Color color, int order = BoxOrder)
        {
            if (white == null)
            {
                Texture2D texture = new Texture2D(1, 1) { filterMode = FilterMode.Point };
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                white = ToSprite(texture);
            }
            return Sprite(white, rect, color, order);
        }

        public void Frame(Rect rect, Color color, float thickness = 0.1f)
        {
            Box(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Box(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            Box(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Box(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        /// <param name="sprite">Stretched to the size of the rect.</param>
        public SpriteRenderer Sprite(Sprite sprite, Rect rect, Color color, int order = BoxOrder)
        {
            SpriteRenderer renderer = Add("Sprite", rect.position, order).AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            SetSize(renderer, rect.size);
            return renderer;
        }

        /// <summary>
        /// Shows a picture as large as it fits, without stretching it.
        /// </summary>
        public SpriteRenderer Picture(Texture2D texture, Rect rect) => Picture(ToSprite(texture), rect);

        /// <param name="sprite">Made by ToSprite, because others do not start at the top left corner.</param>
        private SpriteRenderer Picture(Sprite sprite, Rect rect)
        {
            Vector2 size = sprite.rect.size * Mathf.Min(rect.width / sprite.rect.width, rect.height / sprite.rect.height);
            return Sprite(sprite, new Rect(rect.center - size * 0.5f, size), Color.white, BoxOrder + 1);
        }

        /// <summary>
        /// Shows a small picture in front of a text.
        /// </summary>
        /// <param name="icon">A Texture2D or a Sprite. Nothing is shown for anything else.</param>
        public void Icon(object icon, Rect rect)
        {
            switch (icon)
            {
                case Texture2D texture when texture != null:
                    Picture(texture, rect);
                    break;
                case Sprite sprite when sprite != null:
                    Picture(ToSprite(sprite.texture, sprite.rect), rect);
                    break;
            }
        }

        /// <summary>
        /// Shows a picture that can change at any time, stretched to the size of the rect.
        /// </summary>
        /// <param name="color">What its colors are multiplied with.</param>
        public void Live(Func<Texture> source, Rect rect, int order = BoxOrder, Color? color = null)
        {
            GameObject quad = LivePicture.Create(source, color ?? Color.white).gameObject;
            Attach(quad);
            quad.transform.localPosition = ToLocal(rect.center, 0.02f + order * 0.005f);
            quad.transform.localScale = new Vector3(rect.width, rect.height, 1f);
            quad.GetComponent<Renderer>().sortingOrder = order;
        }

        public static void SetTextSize(TextMeshPro text, float size) => text.fontSize = size * FontScale;

        public static void SetSize(SpriteRenderer renderer, Vector2 size)
        {
            Vector2 unscaled = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(size.x / unscaled.x, size.y / unscaled.y, 1f);
        }

        public static Sprite ToSprite(Texture2D texture) => ToSprite(texture, new Rect(0, 0, texture.width, texture.height));

        private static Sprite ToSprite(Texture2D texture, Rect part)
        {
            return UnityEngine.Sprite.Create(texture, part, new Vector2(0f, 1f), 100f, 0, SpriteMeshType.FullRect);
        }

        public HotArea Area(Rect rect, string hint = null, Action click = null)
        {
            HotArea area = new HotArea { Rect = rect, Hint = hint, Click = click };
            Areas.Add(area);
            return area;
        }

        public HotArea FindArea(Vector2 position)
        {
            // The last one is on top
            return Areas.FindLast(a => a.Rect.Contains(position));
        }

        /// <summary>
        /// Puts an object made elsewhere on the page. It is removed with the rest of the page.
        /// </summary>
        public void Attach(GameObject gameObject)
        {
            gameObject.transform.SetParent(root, false);
            SetLayer(gameObject.transform);
            objects.Add(gameObject);
        }

        public static Vector3 ToLocal(Vector2 position, float height = 0f) => new Vector3(position.x, -position.y, -height);

        private GameObject Add(string name, Vector2 position, int order)
        {
            GameObject gameObject = new GameObject(name) { layer = layer };
            gameObject.transform.SetParent(root, false);
            gameObject.transform.localPosition = ToLocal(position, 0.02f + order * 0.005f);
            objects.Add(gameObject);
            return gameObject;
        }

        private void SetLayer(Transform transform)
        {
            transform.gameObject.layer = layer;
            foreach (Transform child in transform)
            {
                SetLayer(child);
            }
        }
    }
}
