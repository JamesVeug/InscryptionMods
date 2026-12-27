using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionRegionEditor.Regions;
using InscryptionRegionEditor.Session;
using TMPro;
using UnityEngine;

namespace InscryptionRegionEditor.Book
{
    /// <summary>
    /// The book next to the map. Like the rulebook it is held in front of the table by a camera of its own.
    /// </summary>
    public class EditorBook : MonoBehaviour
    {
        public const float PageWidth = 17f;
        public const float PageHeight = 25f;

        private const string LayerName = "RuleBook";
        private const string FontName = "LiberationSans SDF";

        private const float ContentTop = 2.9f;
        private const float ContentBottom = 22.7f;
        private const float FooterTop = 23.1f;
        private const float TabWidth = 3.6f;
        private const float TabHeight = 1.7f;
        private const float TabGap = 0.35f;

        private const float FieldOfView = 30f;
        private const float Distance = 50f;
        private const float RightMargin = 1.5f;
        private const float HiddenOffset = -32f;
        private const float MoveSpeed = 8f;

        private static readonly Color HighlightColor = new Color(0.55f, 0.12f, 0.02f, 0.22f);
        private static readonly Color TabColor = new Color(0.23f, 0.12f, 0.06f);
        private static readonly Color OpenTabColor = new Color(0.86f, 0.55f, 0.27f);
        private static readonly Color TabTextColor = new Color(0.9f, 0.68f, 0.42f);

        // Far from the table, so nothing of the scene is in the way
        private static readonly Vector3 Position = new Vector3(0f, -500f, 0f);

        private readonly HashSet<string> expanded = new HashSet<string>();
        private readonly Dictionary<string, Vector3> hsvValues = new Dictionary<string, Vector3>();

        private Camera bookCamera;
        private Transform holder;
        private PageSurface page;
        private PageSurface tabs;
        private Transform highlight;
        private SpriteRenderer highlightRenderer;
        private TextMeshPro hintText;
        private TextMeshPro ruler;
        private PickerPreview preview;

        private List<BookPage> pages;
        private Picker picker;
        private TextEntry search;
        private TextEntry typing;
        private HotArea hovered;
        private HotArea pressed;
        private bool needsRebuild;
        private string notice;
        private float noticeEnd;

        public RegionDocument Document => EditorSession.Document;
        public IReadOnlyList<BookPage> Pages => pages;
        public BookPage CurrentPage { get; private set; }
        public Picker CurrentPicker => picker;
        public PageSurface Page => page;
        public bool Open { get; set; } = true;
        public bool IsTyping => typing != null || picker != null;

        /// <summary>The mouse is on the book, so it is not meant for the map.</summary>
        public bool HasMouse { get; private set; }

        public static EditorBook Create(List<BookPage> pages)
        {
            GameObject gameObject = new GameObject("Region Editor Book");
            gameObject.transform.position = Position;

            EditorBook book = gameObject.AddComponent<EditorBook>();
            book.pages = pages;
            pages.ForEach(a => a.SetBook(book));
            book.Build();
            book.Turn(pages[0]);
            return book;
        }

        private void Build()
        {
            int layer = LayerMask.NameToLayer(LayerName);
            Transform rulebook = Singleton<RuleBookController>.Instance.rigParent.transform;
            Camera rulebookCamera = rulebook.GetComponentInChildren<Camera>(true);

            bookCamera = new GameObject("Camera").AddComponent<Camera>();
            bookCamera.transform.SetParent(transform, false);
            bookCamera.clearFlags = CameraClearFlags.Depth;
            bookCamera.cullingMask = 1 << layer;
            bookCamera.fieldOfView = FieldOfView;
            bookCamera.nearClipPlane = 1f;
            bookCamera.farClipPlane = Distance * 2f;
            bookCamera.depth = rulebookCamera.depth;

            Light light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.type = LightType.Directional;
            light.transform.localEulerAngles = new Vector3(25f, 20f, 0f);
            light.color = new Color(1f, 0.87f, 0.7f);
            light.intensity = 1.15f;
            light.cullingMask = 1 << layer;

            holder = new GameObject("Holder").transform;
            holder.SetParent(transform, false);
            holder.localEulerAngles = new Vector3(3f, 4f, 0f);
            holder.localPosition = new Vector3(0f, HiddenOffset, Distance);

            BookModel.Build(holder, rulebook, layer);

            Transform corner = new GameObject("Page Corner").transform;
            corner.SetParent(holder, false);
            corner.localPosition = new Vector3(-PageWidth * 0.5f, PageHeight * 0.5f, 0f);

            // Not one of the game's own fonts, because those are hard to read in small sizes
            TMP_FontAsset font = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().First(a => a.name == FontName);
            tabs = new PageSurface(corner, "Tabs", font, layer);
            page = new PageSurface(corner, "Page", font, layer);

            PageSurface overlay = new PageSurface(corner, "Overlay", font, layer);
            highlightRenderer = overlay.Box(new Rect(0f, 0f, 1f, 1f), HighlightColor, 0);
            highlight = highlightRenderer.transform;
            hintText = overlay.Text(string.Empty, new Rect(PageContent.Left, FooterTop + 0.95f, PageContent.Width, 0.8f), 0.6f, TextAlignmentOptions.Center, PageSurface.FadedInk);

            ruler = overlay.Text(string.Empty, new Rect(0f, 0f, 1f, 1f), wrap: true);
            ruler.enabled = false;

            preview = new GameObject("Preview").AddComponent<PickerPreview>();
            preview.transform.SetParent(corner, false);
        }

        #region For pages

        /// <summary>
        /// Draws the page again at the end of this frame. Needed after a change that the row itself does not show.
        /// </summary>
        public void Rebuild() => needsRebuild = true;

        public void Turn(BookPage newPage)
        {
            if (CurrentPage == newPage && picker == null)
            {
                return;
            }

            ClosePicker();
            CurrentPage?.OnClosed();
            CurrentPage = newPage;
            newPage.OnOpened();
            PlayPageSound();
            Rebuild();
        }

        public void Show(Picker newPicker)
        {
            ClosePicker();
            picker = newPicker;
            search = null;
            PlayPageSound();
            Rebuild();
        }

        public void ClosePicker()
        {
            if (picker == null)
            {
                return;
            }

            Picker closed = picker;
            picker = null;
            search = null;
            preview.Clear();
            closed.Closed?.Invoke();
            Rebuild();
        }

        /// <summary>
        /// Asks before something that can't be undone.
        /// </summary>
        public void Ask(string question, string yes, string no, Action confirmed)
        {
            Show(new Picker
            {
                Title = question,
                Options = { new PickerOption(string.Empty, yes) },
                CloseText = no,
                Pick = _ => confirmed()
            });
        }

        /// <summary>
        /// Lets the player type into a text on the page.
        /// </summary>
        public void Type(TextMeshPro text, string value, Action<string> commit)
        {
            typing = new TextEntry(text, value, commit);
        }

        /// <summary>
        /// Shows a message at the bottom of the page for a moment.
        /// </summary>
        public void Notify(string message)
        {
            notice = message;
            noticeEnd = Time.unscaledTime + 6f;
            Plugin.Log.LogInfo(message);
        }

        /// <summary>
        /// How high a text becomes when it is wrapped to the width.
        /// </summary>
        public float MeasureHeight(string text, float width, float size)
        {
            PageSurface.SetTextSize(ruler, size);
            return ruler.GetPreferredValues(text, width, float.PositiveInfinity).y;
        }

        public bool IsExpanded(string key) => expanded.Contains(key);

        public void ToggleExpanded(string key)
        {
            if (!expanded.Remove(key))
            {
                expanded.Add(key);
            }
            Rebuild();
        }

        internal Vector3 GetHsv(string key, Color color)
        {
            Color opaque = new Color(color.r, color.g, color.b);
            if (hsvValues.TryGetValue(key, out Vector3 hsv) && IsSameColor(Color.HSVToRGB(hsv.x, hsv.y, hsv.z), opaque))
            {
                return hsv;
            }
            Color.RGBToHSV(opaque, out hsv.x, out hsv.y, out hsv.z);
            return hsv;
        }

        internal void SetHsv(string key, Vector3 hsv) => hsvValues[key] = hsv;

        private static bool IsSameColor(Color a, Color b)
        {
            const float Tolerance = 0.006f;
            return Mathf.Abs(a.r - b.r) < Tolerance && Mathf.Abs(a.g - b.g) < Tolerance && Mathf.Abs(a.b - b.b) < Tolerance;
        }

        #endregion

        #region Drawing

        private void LateUpdate()
        {
            Move();
            if (needsRebuild && typing == null)
            {
                RebuildNow();
            }
        }

        private void Move()
        {
            float edge = Distance * Mathf.Tan(FieldOfView * 0.5f * Mathf.Deg2Rad) * bookCamera.aspect;
            Vector3 target = new Vector3(edge - PageWidth * 0.5f - RightMargin, Open ? 0f : HiddenOffset, Distance);
            Vector3 current = holder.localPosition;
            current.x = target.x;
            holder.localPosition = Vector3.Lerp(current, target, 1f - Mathf.Exp(-MoveSpeed * Time.unscaledDeltaTime));
        }

        public void RebuildNow()
        {
            needsRebuild = false;
            SetHovered(null, null);
            pressed = null;

            page.Clear();
            tabs.Clear();
            DrawTabs();
            if (picker != null)
            {
                DrawPicker();
            }
            else
            {
                DrawPage();
            }
        }

        private void DrawTabs()
        {
            for (int i = 0; i < pages.Count; i++)
            {
                BookPage tabPage = pages[i];
                bool open = tabPage == CurrentPage;
                float width = open ? TabWidth + 0.5f : TabWidth;
                Rect rect = new Rect(-width - 1.3f, 0.6f + i * (TabHeight + TabGap), width, TabHeight);
                tabs.Box(new Rect(rect.x, rect.y, rect.width + 0.4f, rect.height), open ? OpenTabColor : TabColor);
                tabs.Text(tabPage.Tab, new Rect(rect.x + 0.3f, rect.y, rect.width - 0.4f, rect.height), 0.78f, color: open ? PageSurface.Ink : TabTextColor);
                tabs.Area(rect, null, () => Turn(tabPage));
            }
        }

        private void DrawHeader(string title, string side)
        {
            page.Text(title, new Rect(PageContent.Left, 0.7f, PageContent.Width - (side.Length > 0 ? 6f : 0f), 1.7f), 1.3f);
            page.Text(side, new Rect(PageContent.Right - 6f, 1.2f, 6f, 1f), 0.6f, TextAlignmentOptions.Right, PageSurface.FadedInk);
            page.Box(new Rect(PageContent.Left, 2.45f, PageContent.Width, 0.12f), PageSurface.Ink);
        }

        private void DrawFooter(int index, int count, Action<int> turn)
        {
            if (count < 2)
            {
                return;
            }

            page.Text($"{index + 1} / {count}", new Rect(PageWidth * 0.5f - 2f, FooterTop, 4f, 1f), alignment: TextAlignmentOptions.Center);
            if (index > 0)
            {
                Rect back = new Rect(PageWidth * 0.5f - 3.6f, FooterTop, 1.6f, 1f);
                page.Text("<", back, alignment: TextAlignmentOptions.Center);
                page.Area(back, "Previous page", () => turn(index - 1));
            }
            if (index < count - 1)
            {
                Rect next = new Rect(PageWidth * 0.5f + 2f, FooterTop, 1.6f, 1f);
                page.Text(">", next, alignment: TextAlignmentOptions.Center);
                page.Area(next, "Next page", () => turn(index + 1));
            }
        }

        private void DrawPage()
        {
            DrawHeader(CurrentPage.Title, Document.Info.name + (Document.HasUnsavedChanges ? " (not saved)" : string.Empty));

            PageContent content = new PageContent(this);
            CurrentPage.Build(content);

            List<List<Row>> split = Split(content.Rows);
            CurrentPage.PageIndex = Mathf.Clamp(CurrentPage.PageIndex, 0, split.Count - 1);

            float y = ContentTop;
            foreach (Row row in split[CurrentPage.PageIndex])
            {
                row.Draw(page, y);
                y += row.Height;
            }
            DrawFooter(CurrentPage.PageIndex, split.Count, TurnTo);
        }

        private static List<List<Row>> Split(List<Row> rows)
        {
            List<List<Row>> split = new List<List<Row>> { new List<Row>() };
            float y = ContentTop;
            for (int i = 0; i < rows.Count; i++)
            {
                // A heading goes along with what is below it
                float needed = rows[i].Height;
                for (int j = i; rows[j].KeepWithNext && j + 1 < rows.Count; j++)
                {
                    needed += rows[j + 1].Height;
                }

                List<Row> current = split[split.Count - 1];
                if (y + needed > ContentBottom && current.Count > 0)
                {
                    current = new List<Row>();
                    split.Add(current);
                    y = ContentTop;
                }
                current.Add(rows[i]);
                y += rows[i].Height;
            }
            return split;
        }

        private void DrawPicker()
        {
            Picker current = picker;
            List<PickerOption> options = current.GetVisible();
            bool canSearch = current.Options.Count > 8;
            DrawHeader(current.Title, string.Empty);

            float y = ContentTop;
            if (canSearch)
            {
                page.Text("Search", new Rect(PageContent.Left, y, 3f, 1f), color: PageSurface.FadedInk);
                Rect rect = new Rect(PageContent.Left + 3f, y, PageContent.Width - 3f, 1f);
                TextMeshPro text = page.Text(current.Search, rect);
                page.Box(new Rect(rect.x, y + 1f, rect.width, 0.06f), PageSurface.Line);
                search = new TextEntry(text, current.Search, _ => { }, typed =>
                {
                    current.Search = typed;
                    current.Page = 0;
                    Rebuild();
                });
                y += 1.6f;
            }

            const float OptionHeight = 1.05f;
            float listWidth = current.HasPreview ? PageContent.Width - PickerPreview.Size - 0.5f : PageContent.Width;
            if (current.HasPreview)
            {
                Rect box = new Rect(PageContent.Right - PickerPreview.Size, y, PickerPreview.Size, PickerPreview.Size);
                page.Box(box, new Color(0f, 0f, 0f, 0.12f));
                page.Frame(box, PageSurface.Ink);
                preview.SetPosition(box.center);
            }

            float bottom = ContentBottom - 1.4f;
            int perPage = Mathf.FloorToInt((bottom - y) / OptionHeight);
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(options.Count / (float)perPage));
            current.Page = Mathf.Clamp(current.Page, 0, pageCount - 1);

            foreach (PickerOption option in options.Skip(current.Page * perPage).Take(perPage))
            {
                Rect rect = new Rect(PageContent.Left, y, listWidth, 1f);
                if (current.IsPicked(option.Id))
                {
                    page.Box(new Rect(rect.x, y + 0.3f, 0.4f, 0.4f), PageSurface.Ink);
                }
                page.Text(option.Label, new Rect(rect.x + 0.7f, y, rect.width - 0.7f, 1f));

                HotArea area = page.Area(rect, option.Hint, () => Pick(option));
                area.Enter = () =>
                {
                    preview.Show(option.Preview?.Invoke());
                    current.Hover?.Invoke(option);
                };
                y += OptionHeight;
            }
            if (options.Count == 0)
            {
                page.Text(current.EmptyText, new Rect(PageContent.Left, y, listWidth, 3f), alignment: TextAlignmentOptions.TopLeft, color: PageSurface.FadedInk, wrap: true);
            }

            float closeWidth = current.CloseText != null ? PageContent.Width : 4f;
            Rect close = new Rect(PageContent.Right - closeWidth, current.CloseText != null ? y + 0.5f : bottom + 0.2f, closeWidth, 1.2f);
            page.Frame(close, PageSurface.Ink);
            page.Text(current.CloseText ?? (current.Multiple ? "Done" : "Cancel"), close, alignment: TextAlignmentOptions.Center);
            page.Area(close, null, ClosePicker);

            DrawFooter(current.Page, pageCount, TurnTo);
        }

        private void Pick(PickerOption option)
        {
            Picker current = picker;
            if (!current.Multiple)
            {
                // Closed first, because picking may open the next list
                ClosePicker();
            }
            current.Pick(option);
            Rebuild();
        }

        private void TurnTo(int index)
        {
            if (picker != null)
            {
                picker.Page = index;
            }
            else
            {
                CurrentPage.PageIndex = index;
            }
            PlayPageSound();
            Rebuild();
        }

        private static void PlayPageSound()
        {
            AudioController.Instance.PlaySound2D("card", MixerGroup.RulebookSFX, 0.8f, 0f, new AudioParams.Pitch(AudioParams.Pitch.Variation.Medium));
        }

        #endregion

        #region Input

        private void Update()
        {
            hintText.text = Time.unscaledTime < noticeEnd ? notice : hovered?.Hint ?? string.Empty;

            if (typing != null && !typing.Update())
            {
                typing = null;
                Rebuild();
            }
            else if (picker != null && typing == null)
            {
                UpdateSearch();
            }

            UpdateMouse();
        }

        private void UpdateSearch()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ClosePicker();
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                PickerOption first = picker.Search.Length > 0 ? picker.GetVisible().FirstOrDefault() : null;
                if (first != null)
                {
                    Pick(first);
                }
            }
            else
            {
                search?.Update();
            }
        }

        private void UpdateMouse()
        {
            Vector2 position = GetPagePosition();
            bool onPage = Open && new Rect(-1.2f, -1f, PageWidth + 2.4f, PageHeight + 2f).Contains(position);
            HotArea area = Open ? page.FindArea(position) ?? tabs.FindArea(position) : null;
            HasMouse = onPage || area != null || pressed != null;

            if (pressed != null)
            {
                HotArea held = pressed;
                if (Input.GetMouseButton(0))
                {
                    held.Drag?.Invoke(position);
                }
                else
                {
                    pressed = null;
                    held.Release?.Invoke();
                }
                return;
            }

            if (Input.GetMouseButtonDown(0))
            {
                if (typing != null)
                {
                    // What was typed can move things on the page, so look again at what is under the mouse
                    typing.Commit();
                    typing = null;
                    RebuildNow();
                    area = Open ? page.FindArea(position) ?? tabs.FindArea(position) : null;
                }
                if (area != null)
                {
                    Press(area, position);
                }
            }

            if (area != hovered)
            {
                SetHovered(area, page.Areas.Contains(area) ? page : tabs);
            }

            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f && onPage && typing == null)
            {
                int index = picker?.Page ?? CurrentPage.PageIndex;
                TurnPageBy(wheel > 0f ? index - 1 : index + 1);
            }
        }

        public void Press(HotArea area, Vector2 position)
        {
            if (area.Click != null)
            {
                AudioController.Instance.PlaySound2D("card", MixerGroup.RulebookSFX, 0.4f, 0f, new AudioParams.Pitch(AudioParams.Pitch.Variation.Small));
                area.Click();
            }
            if (area.Drag != null)
            {
                pressed = area;
                area.Drag(position);
            }
        }

        private void TurnPageBy(int index)
        {
            // Only pages that have an arrow in the footer exist
            if (page.Areas.Exists(a => a.Hint == (index < (picker?.Page ?? CurrentPage.PageIndex) ? "Previous page" : "Next page")))
            {
                TurnTo(index);
            }
        }

        private void SetHovered(HotArea area, PageSurface surface)
        {
            hovered?.Exit?.Invoke();
            hovered = area;
            highlightRenderer.enabled = area != null && area.Highlight && surface == page;
            if (area == null)
            {
                return;
            }

            highlight.localPosition = PageSurface.ToLocal(area.Rect.position, 0.015f);
            PageSurface.SetSize(highlightRenderer, area.Rect.size);
            area.Enter?.Invoke();
        }

        private Vector2 GetPagePosition()
        {
            Ray ray = bookCamera.ScreenPointToRay(Input.mousePosition);
            new Plane(page.Root.forward, page.Root.position).Raycast(ray, out float distance);
            Vector3 local = page.Root.InverseTransformPoint(ray.GetPoint(distance));
            return new Vector2(local.x, -local.y);
        }

        #endregion
    }
}
