using System;
using System.Collections.Generic;
using System.Globalization;
using InscryptionEditorMod.Editing;
using TMPro;
using UnityEngine;

namespace InscryptionEditorMod.Book
{
    /// <summary>
    /// One line of a page. Lines that do not fit move to the next page, so a line only knows how to draw itself.
    /// </summary>
    public class Row
    {
        public float Height;
        public Action<PageSurface, float> Draw;

        /// <summary>Stays on the same page as the row after it.</summary>
        public bool KeepWithNext;
    }

    /// <summary>
    /// Collects the rows of a section of the book.
    /// </summary>
    public class PageContent
    {
        public const float Left = 1f;
        public const float Right = EditorBook.PageWidth - 1f;
        public const float Width = Right - Left;

        private const float ControlLeft = 7.6f;
        private const float ValueLeft = Right - 2.2f;
        private const float ArrowWidth = 0.9f;
        private const float SwatchWidth = 3.2f;
        private const float RowHeight = 1.15f;
        private const float NoteSize = 0.62f;
        private const float LongTextSize = 0.68f;
        private const float IconSize = 1.25f;

        private static readonly Color ActiveColor = new Color(0.86f, 0.55f, 0.27f);

        private static Sprite hueBar;

        private readonly EditorBook book;

        public List<Row> Rows { get; } = new List<Row>();

        /// <summary>The book turns to the sheet that has this row. Null to stay where it is.</summary>
        public Row Shown { get; private set; }

        private EditorDocument Document => book.Document;

        public PageContent(EditorBook book)
        {
            this.book = book;
        }

        public void Add(float height, Action<PageSurface, float> draw, bool keepWithNext = false)
        {
            Rows.Add(new Row { Height = height, Draw = draw, KeepWithNext = keepWithNext });
        }

        /// <summary>
        /// Puts rows on one sheet, for something in a list that is folded out.
        /// </summary>
        /// <param name="first">The number of the first one. The last one that was added is the end.</param>
        /// <param name="show">Turns to that sheet, because folding something out can move it to another.</param>
        public void KeepTogether(int first, bool show)
        {
            for (int i = first; i < Rows.Count - 1; i++)
            {
                Rows[i].KeepWithNext = true;
            }
            if (show)
            {
                Shown = Rows[first];
            }
        }

        public void Space(float height = 0.5f) => Add(height, (_, __) => { });

        public void Heading(string text)
        {
            if (Rows.Count > 0)
            {
                Space(0.45f);
            }
            Add(1.45f, (page, y) =>
            {
                page.Text(text, new Rect(Left, y, Width, 1.3f), 0.95f);
                page.Box(new Rect(Left, y + 1.3f, Width, 0.07f), PageSurface.Ink);
            }, true);
        }

        /// <summary>
        /// Small text that explains something.
        /// </summary>
        public void Note(string text)
        {
            float height = book.MeasureHeight(text, Width, NoteSize);
            Add(height + 0.3f, (page, y) => page.Text(text, new Rect(Left, y, Width, height + 0.1f), NoteSize, TextAlignmentOptions.TopLeft, PageSurface.FadedInk, true));
        }

        public void Value(string label, string value, string hint = null, Action click = null)
        {
            Add(RowHeight, (page, y) =>
            {
                Label(page, y, label);
                page.Text(value, new Rect(ControlLeft, y, Right - ControlLeft, 1f), alignment: TextAlignmentOptions.Right);
                if (hint != null || click != null)
                {
                    page.Area(RowRect(y), hint, click).Highlight = click != null;
                }
            });
        }

        public void Toggle(string label, Func<bool> get, Action<bool> set, Refresh refresh, string hint = null)
        {
            Value(label, get() ? "Yes" : "No", hint, () =>
            {
                Document.Change(refresh, () => set(!get()));
                book.Rebuild();
            });
        }

        /// <summary>
        /// A toggle for something that is not saved.
        /// </summary>
        public void ToolToggle(string label, bool value, Action<bool> set, string hint = null)
        {
            Value(label, value ? "Yes" : "No", hint, () =>
            {
                set(!value);
                book.Rebuild();
            });
        }

        /// <summary>
        /// A number of the document.
        /// </summary>
        public void Slider(string label, Func<float> get, Action<float> set, float min, float max, float step, Refresh refresh, string hint = null, float? typedMax = null)
        {
            Slider(label, get, value =>
            {
                set(value);
                Document.Changed(refresh);
            }, min, max, step, Document.RememberInfo, hint, typedMax);
        }

        /// <param name="remember">Called before a change that should be one step to undo, or null if it can't be undone.</param>
        /// <param name="typedMax">Allows larger numbers than the slider does when they are typed.</param>
        public void Slider(string label, Func<float> get, Action<float> set, float min, float max, float step, Action remember,
            string hint = null, float? typedMax = null, Sprite bar = null)
        {
            Add(RowHeight, (page, y) =>
            {
                Label(page, y, label, hint);

                Rect track = new Rect(ControlLeft + ArrowWidth, y, ValueLeft - ControlLeft - ArrowWidth * 2f, 1f);
                Rect line = bar == null ? new Rect(track.x, y + 0.47f, track.width, 0.09f) : new Rect(track.x, y + 0.2f, track.width, 0.6f);
                if (bar == null)
                {
                    page.Box(line, PageSurface.Line);
                }
                else
                {
                    page.Sprite(bar, line, UnityEngine.Color.white);
                }

                SpriteRenderer handle = page.Box(new Rect(0f, y + 0.15f, 0.3f, 0.7f), PageSurface.Ink, 3);
                TextMeshPro text = page.Text(string.Empty, new Rect(ValueLeft, y, Right - ValueLeft, 1f), alignment: TextAlignmentOptions.Right);

                void ShowValue()
                {
                    float position = track.x + Mathf.InverseLerp(min, max, get()) * track.width;
                    handle.transform.localPosition = PageSurface.ToLocal(new Vector2(position - 0.15f, y + 0.15f), 0.04f);
                    text.text = Format(get());
                }

                void Step(float direction)
                {
                    float amount = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 10f : 1f;
                    remember?.Invoke();
                    set(Mathf.Clamp(Snap(get() + step * amount * direction, step), min, Mathf.Max(max, typedMax ?? max)));
                    ShowValue();
                }

                bool dragging = false;
                HotArea area = page.Area(track, hint);
                area.Highlight = false;
                area.Drag = position =>
                {
                    if (!dragging)
                    {
                        dragging = true;
                        remember?.Invoke();
                    }

                    float value = Snap(Mathf.Lerp(min, max, (position.x - track.x) / track.width), step);
                    if (!Mathf.Approximately(value, get()))
                    {
                        set(value);
                        ShowValue();
                    }
                };
                area.Release = () =>
                {
                    dragging = false;
                    book.Rebuild();
                };

                Arrow(page, new Rect(ControlLeft, y, ArrowWidth, 1f), "<", () => Step(-1f));
                Arrow(page, new Rect(track.xMax, y, ArrowWidth, 1f), ">", () => Step(1f));

                page.Area(new Rect(ValueLeft, y, Right - ValueLeft, 1f), "Click to type a number", () => book.Type(text, Format(get()), typed =>
                {
                    if (float.TryParse(typed.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
                    {
                        remember?.Invoke();
                        set(Mathf.Clamp(value, min, Mathf.Max(max, typedMax ?? max)));
                    }
                }));

                ShowValue();
            });
        }

        public void WholeSlider(string label, Func<int> get, Action<int> set, int min, int max, Refresh refresh, string hint = null, int? typedMax = null)
        {
            Slider(label, () => get(), value => set(Mathf.RoundToInt(value)), min, max, 1f, refresh, hint, typedMax);
        }

        /// <summary>
        /// One of a few choices. A click goes to the next one.
        /// </summary>
        public void Choice(string label, IReadOnlyList<string> choices, int current, Action<int> set, string hint = null)
        {
            Value(label, current >= 0 && current < choices.Count ? choices[current] : "Other", hint ?? "Click for the next one", () =>
            {
                set((current + 1) % choices.Count);
                book.Rebuild();
            });
        }

        /// <summary>
        /// A color of the document, saved as text.
        /// </summary>
        public void Color(string label, Func<string> get, Action<string> set, Refresh refresh, string hint = null)
        {
            Color(label, () => ColorText.ToColor(get()), value =>
            {
                set(ColorText.ToText(value));
                Document.Changed(refresh);
            }, Document.RememberInfo, hint);
        }

        /// <summary>
        /// Shows the color. A click opens sliders for it below.
        /// </summary>
        public void Color(string label, Func<Color> get, Action<Color> set, Action remember, string hint = null)
        {
            string key = book.CurrentPage.Title + label;
            Add(RowHeight, (page, y) =>
            {
                Label(page, y, label);

                Rect swatch = new Rect(ControlLeft, y + 0.12f, SwatchWidth, 0.76f);
                page.Box(swatch, Opaque(get()));
                page.Frame(swatch, PageSurface.Ink);
                page.Area(new Rect(Left, y, ControlLeft + SwatchWidth - Left, 1f), hint ?? "Click to change the color", () => book.ToggleExpanded(key));

                Rect codeRect = new Rect(ControlLeft + SwatchWidth + 0.4f, y, Right - ControlLeft - SwatchWidth - 0.4f, 1f);
                TextMeshPro code = page.Text(ToCode(get()), codeRect, alignment: TextAlignmentOptions.Right);
                page.Area(codeRect, "Click to type a color code", () => book.Type(code, ToCode(get()), typed =>
                {
                    if (ColorUtility.TryParseHtmlString(typed.StartsWith("#") ? typed : "#" + typed, out Color value))
                    {
                        remember?.Invoke();
                        set(value);
                    }
                }));
            });

            if (!book.IsExpanded(key))
            {
                return;
            }

            // Kept apart from the color itself, because black has no hue and grey has no saturation to read back
            Vector3 hsv = book.GetHsv(key, get());
            void Set(int index, float value)
            {
                hsv[index] = value;
                book.SetHsv(key, hsv);
                set(UnityEngine.Color.HSVToRGB(hsv.x, hsv.y, hsv.z));
            }
            Slider("   Hue", () => hsv.x, a => Set(0, a), 0f, 1f, 0.01f, remember, bar: GetHueBar());
            Slider("   Saturation", () => hsv.y, a => Set(1, a), 0f, 1f, 0.01f, remember);
            Slider("   Brightness", () => hsv.z, a => Set(2, a), 0f, 1f, 0.01f, remember);
        }

        /// <summary>
        /// One line of text that can be typed.
        /// </summary>
        public void TextField(string label, Func<string> get, Action<string> commit, string hint = null)
        {
            Add(RowHeight, (page, y) =>
            {
                Label(page, y, label);
                Rect rect = new Rect(ControlLeft, y, Right - ControlLeft, 1f);
                TextMeshPro text = page.Text(get(), rect);
                page.Box(new Rect(rect.x, y + 0.98f, rect.width, 0.05f), PageSurface.Line);
                page.Area(RowRect(y), hint, () => book.Type(text, get(), commit));
            });
        }

        /// <summary>
        /// A longer text over the whole width, with a cross to remove it if it can be removed.
        /// </summary>
        public void LongTextField(Func<string> get, Action<string> commit, Action remove, string hint = null)
        {
            // With space for one more line than there is now
            float width = Width - 1.2f;
            float height = book.MeasureHeight(get() + "\n ", width - 0.4f, LongTextSize) + 0.3f;
            Add(height + 0.2f, (page, y) =>
            {
                Rect rect = new Rect(Left, y, width, height);
                page.Box(rect, new Color(1f, 0.95f, 0.8f, 0.16f));
                Rect inside = new Rect(rect.x + 0.2f, rect.y + 0.1f, rect.width - 0.4f, rect.height - 0.2f);
                TextMeshPro text = page.Text(get(), inside, LongTextSize, TextAlignmentOptions.TopLeft, wrap: true);
                page.Area(rect, hint, () => book.Type(text, get(), commit));
                if (remove != null)
                {
                    Arrow(page, new Rect(Right - 1f, y, 1f, 1f), "X", remove, "Remove");
                }
            });
        }

        /// <summary>
        /// Something in a list, with a cross to remove it.
        /// </summary>
        /// <param name="icon">A Texture2D or a Sprite to show in front of it.</param>
        /// <param name="keepWithNext">For the title of the rows below it, which is not left alone at the end of a sheet.</param>
        public void Item(string label, Action remove, string hint = null, Action click = null, Func<object> icon = null, bool keepWithNext = false, float indent = 0.4f)
        {
            float height = icon == null ? 1f : IconSize + 0.05f;
            Add(height, (page, y) =>
            {
                Rect rect = new Rect(Left + indent, y, Width - 1.2f - indent, height);
                float iconWidth = 0f;
                if (icon != null)
                {
                    iconWidth = IconSize + 0.3f;
                    page.Icon(icon(), new Rect(rect.x, y, IconSize, IconSize));
                }
                page.Text(label, new Rect(rect.x + iconWidth, y, rect.width - iconWidth, height));
                if (hint != null || click != null)
                {
                    page.Area(rect, hint, click).Highlight = click != null;
                }
                if (remove != null)
                {
                    Arrow(page, new Rect(Right - 1f, y, 1f, height), "X", remove, "Remove");
                }
            }, keepWithNext);
        }

        public void Button(string label, Action click, string hint = null) => Buttons(new PageButton(label, click, hint));

        public void Buttons(params PageButton[] buttons)
        {
            Add(1.45f, (page, y) =>
            {
                const float Gap = 0.4f;
                float width = (Width - Gap * (buttons.Length - 1)) / buttons.Length;
                for (int i = 0; i < buttons.Length; i++)
                {
                    Rect rect = new Rect(Left + i * (width + Gap), y + 0.1f, width, 1.2f);
                    if (buttons[i].Active)
                    {
                        page.Box(rect, ActiveColor, 0);
                    }
                    page.Frame(rect, PageSurface.Ink);
                    page.Text(buttons[i].Label, rect, alignment: TextAlignmentOptions.Center);
                    page.Area(rect, buttons[i].Hint, buttons[i].Click);
                }
            });
        }

        /// <summary>
        /// Small boxes of colors to click on. Nothing if there are none.
        /// </summary>
        public void Swatches(string label, IReadOnlyList<Swatch> swatches)
        {
            const int PerLine = 12;
            const float Size = 0.62f;
            float gap = (Right - ControlLeft - Size * PerLine) / (PerLine - 1);
            int lines = Mathf.CeilToInt(swatches.Count / (float)PerLine);
            if (lines == 0)
            {
                return;
            }

            Add(lines * 0.95f + 0.1f, (page, y) =>
            {
                Label(page, y, label);
                for (int i = 0; i < swatches.Count; i++)
                {
                    Rect rect = new Rect(ControlLeft + i % PerLine * (Size + gap), y + i / PerLine * 0.95f + 0.15f, Size, 0.7f);
                    page.Box(rect, swatches[i].Color);
                    page.Frame(rect, PageSurface.Ink, 0.07f);
                    page.Area(rect, swatches[i].Hint, swatches[i].Click);
                }
            });
        }

        private void Label(PageSurface page, float y, string label, string hint = null)
        {
            Rect rect = new Rect(Left, y, ControlLeft - Left - 0.2f, 1f);
            page.Text(label, rect);
            if (hint != null)
            {
                page.Area(rect, hint).Highlight = false;
            }
        }

        private static void Arrow(PageSurface page, Rect rect, string text, Action click, string hint = null)
        {
            page.Text(text, rect, alignment: TextAlignmentOptions.Center);
            page.Area(rect, hint, click);
        }

        private static Rect RowRect(float y) => new Rect(Left, y, Width, 1f);

        private static string Format(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        private static float Snap(float value, float step) => Mathf.Round(value / step) * step;

        private static string ToCode(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);

        private static Color Opaque(Color color) => new Color(color.r, color.g, color.b);

        private static Sprite GetHueBar()
        {
            if (hueBar == null)
            {
                const int Steps = 64;
                Texture2D texture = new Texture2D(Steps, 1) { wrapMode = TextureWrapMode.Clamp };
                for (int i = 0; i < Steps; i++)
                {
                    texture.SetPixel(i, 0, UnityEngine.Color.HSVToRGB(i / (Steps - 1f), 1f, 1f));
                }
                texture.Apply();
                hueBar = PageSurface.ToSprite(texture);
            }
            return hueBar;
        }
    }

    public class PageButton
    {
        public string Label { get; }
        public Action Click { get; }
        public string Hint { get; }

        /// <summary>It is the one of several that is picked.</summary>
        public bool Active { get; set; }

        public PageButton(string label, Action click, string hint = null)
        {
            Label = label;
            Click = click;
            Hint = hint;
        }
    }

    public class Swatch
    {
        public Color Color { get; }
        public string Hint { get; }
        public Action Click { get; }

        public Swatch(Color color, string hint, Action click)
        {
            Color = color;
            Hint = hint;
            Click = click;
        }
    }
}
