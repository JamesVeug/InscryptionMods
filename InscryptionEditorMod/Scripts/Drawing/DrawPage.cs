using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using UnityEngine;

namespace InscryptionEditorMod.Drawing
{
    /// <summary>
    /// Draws the pictures of what is being edited. The picture is next to the book, large enough to hit single pixels.
    /// A menu gives it its pictures as <see cref="DrawSlot"/>s.
    /// </summary>
    public abstract class DrawPage : BookPage
    {
        /// <summary>In front of what <see cref="DrawSlot.DrawBelow"/> draws.</summary>
        public const int PictureOrder = 4;

        /// <summary>For what <see cref="DrawSlot.DrawAbove"/> draws.</summary>
        public const int AboveOrder = 5;

        protected const float BoardMargin = 0.8f;

        private const int BrushOrder = 6;
        private const int MaxSize = 20;
        private const int ShownColors = 12;
        private const int ButtonsPerRow = 3;

        // With more pictures than this the page has a list instead of buttons
        private const int MaxButtons = 6;

        /// <summary>The part of the height next to the book for the picture. What is on the table can be seen below it.</summary>
        private const float CanvasPart = 0.72f;

        /// <summary>How see-through the colors to choose from are. The game draws ink in black and what glows in white.</summary>
        private static readonly float[] Strengths = { 1f, 0.75f, 0.5f, 0.25f };

        private static readonly Color Paper = new Color(0.72f, 0.6f, 0.46f);
        private static readonly Color BrushColor = new Color(1f, 0.55f, 0.15f, 0.55f);

        private static readonly string[] MirrorNames = { "Off", "X", "Y", "XY" };

        private readonly PixelCanvas canvas = new PixelCanvas();
        private readonly PixelCanvas brush = new PixelCanvas();
        private Vector2Int brushPosition;
        private SpriteRenderer brushRenderer;

        private string slotId;
        private EditorPicture shown;
        private bool loaded;

        /// <summary>What was on this page last, and the pictures of it that have been here.</summary>
        private EditorDocument document;
        private readonly HashSet<EditorPicture> known = new HashSet<EditorPicture>();
        private DrawTool tool;
        private int size = 1;
        private Color color = Color.black;
        private float opacity = 1f;

        /// <summary>Of the eraser. It has its own, so the one of the pencil is still there after it.</summary>
        private float eraserOpacity = 1f;
        private Rect canvasRect;

        /// <summary>What the mouse is doing while its button is held, whatever is picked on the page.</summary>
        private DrawTool? stroke;
        private Vector2Int last;

        public override string Title => "Draw";

        /// <summary>The pictures that can be drawn. There is always at least one. Which one is open is kept by its id, so they can be made again.</summary>
        public abstract IReadOnlyList<DrawSlot> Slots { get; }

        /// <summary>The picture that is being drawn.</summary>
        public DrawSlot Slot => Slots.FirstOrDefault(a => a.Id == slotId) ?? GetOther(slotId);

        /// <summary>How the labels of the black and white colors to pick from read.</summary>
        protected virtual (string Black, string White) PaletteLabels => ("Black", "White");

        protected virtual string PickHint => "Click on a color in the picture to draw with it";

        /// <summary>Gives the color of what a ray from the camera hits on the table, to pick that too. Null if nothing there has colors to pick.</summary>
        protected virtual Func<Ray, Color32?> PickFromTable => null;

        /// <summary>That of the eraser while it is picked, and otherwise that of the color.</summary>
        private float ToolOpacity
        {
            get => tool == DrawTool.Eraser ? eraserOpacity : opacity;
            set
            {
                if (tool == DrawTool.Eraser)
                {
                    eraserOpacity = value;
                }
                else
                {
                    opacity = value;
                }
            }
        }

        private Color32 DrawnColor => new Color(color.r, color.g, color.b, opacity);

        public override void OnOpened() => loaded = false;

        #region For a menu

        /// <summary>
        /// More buttons next to those of the pictures.
        /// </summary>
        protected virtual IEnumerable<PageButton> GetButtons() => Enumerable.Empty<PageButton>();

        /// <summary>
        /// What is open instead of a picture that is not there anymore, for example after undo.
        /// </summary>
        /// <param name="id">Null if nothing was open yet.</param>
        protected virtual DrawSlot GetOther(string id) => Slots[0];

        /// <summary>
        /// Called before another picture comes on the canvas, for a menu where that decides how much can be drawn on.
        /// </summary>
        /// <param name="picture">Null for none.</param>
        /// <param name="newDocument">Something else is being edited since the last time.</param>
        /// <param name="isNew">False for a picture that undo brings back while the page is open.</param>
        protected virtual void OnLoading(EditorPicture picture, bool newDocument, bool isNew)
        {
        }

        /// <summary>
        /// Allows drawing on more than the usual part of the picture. Only cards and the backs of tribes have that.
        /// </summary>
        public virtual void SetWhole(bool value) => throw new InvalidOperationException("Only a card and the back of a tribe can be drawn on as a whole");

        /// <summary>
        /// The space for the picture, from the upper left corner of the screen. It becomes as large as fits in there.
        /// </summary>
        /// <param name="space">All there is next to the book.</param>
        protected virtual Vector2 GetCanvasSpace(Vector2 space) => new Vector2(space.x - BoardMargin * 2f, space.y * CanvasPart - BoardMargin);

        /// <summary>
        /// The color that is seen at a pixel, or null.
        /// </summary>
        /// <param name="drawn">What is on the canvas there.</param>
        protected virtual Color32? GetVisibleColor(Vector2Int position, Color32 drawn) => drawn.a > 0 ? drawn : (Color32?)null;

        /// <summary>
        /// Puts the picture on the canvas again, after the size of it has changed.
        /// </summary>
        protected void LoadPicture() => Slot.LoadInto(canvas);

        /// <summary>
        /// Goes to this page with one of its pictures.
        /// </summary>
        /// <returns>Why it can't be drawn now, or null.</returns>
        public string Open(string id)
        {
            DrawSlot slot = Slots.First(a => a.Id == id);
            string problem = slot.GetProblem();
            if (problem == null)
            {
                Select(slot);
                Book.Turn(this);
                LoadCanvas();
                Book.Rebuild();
            }
            return problem;
        }

        #endregion

        public override void Build(PageContent content)
        {
            LoadCanvas();

            AddSlots(content);
            string note = Slot.Note?.Invoke();
            if (!string.IsNullOrEmpty(note))
            {
                content.Note(note);
            }

            content.Buttons(((DrawTool[])Enum.GetValues(typeof(DrawTool))).Select(a => new PageButton(a.ToString(), () => Use(a), GetHint(a)) { Active = tool == a }).ToArray());
            content.Slider("Size", () => size, a => size = Mathf.RoundToInt(a), 1, MaxSize, 1f, null, "In pixels. The mouse wheel over the picture changes it too");
            content.Choice("Mirror", MirrorNames, (int)canvas.Mirror, a => canvas.Mirror = (CanvasMirror)a, "Pencil, Eraser and Fill do the same on the other side. X is left and right, Y is top and bottom, XY is both");

            content.Color("Color", () => color, a =>
            {
                color = a;
                UseColor();
            }, null, "Click for sliders to make any color");
            bool erasing = tool == DrawTool.Eraser;
            content.Slider(erasing ? "Eraser opacity" : "Opacity", () => Mathf.Round(ToolOpacity * 100f) / 100f, a =>
            {
                ToolOpacity = a;
                if (!erasing)
                {
                    UseColor();
                }
            }, 0.05f, 1f, 0.05f, null, erasing ? "Less only takes a part away. Every stroke takes away more" : "Less lets more of the paper through. The game's portraits use it for grey");

            content.Heading("Colors");
            AddColors(content, PaletteLabels.Black, Strengths.Select(a => (Color32)new Color(0f, 0f, 0f, a)));
            AddColors(content, PaletteLabels.White, Strengths.Select(a => (Color32)new Color(1f, 1f, 1f, a)));
            AddColors(content, "In this picture", canvas.GetColors(ShownColors).InOrder(a => (Color)a));

            content.Heading("Picture");
            content.Button("Import an image...", Import, $"A PNG or JPG from the import folder, to go on drawing in it. Larger ones are made to fit {canvas.Width} x {canvas.Height}");
            content.Button("Open the import folder", OwnFiles.OpenFolder, "Put your own pictures in there");
            if (Slot.InkOnly)
            {
                if (canvas.IsOpaque)
                {
                    content.Note("This picture has no see-through part, so the game shows a black box. The next button helps.");
                }
                content.Button("Turn into ink", () => Change(canvas.MakeInk), "Dark parts stay and light parts become see-through, like the pictures of the game");
            }
            content.Buttons(
                new PageButton("Undo", Undo, "Also with Ctrl+Z"),
                new PageButton("Remove picture", Clear, "Start again with an empty one"));
        }

        /// <summary>
        /// The buttons or the list to pick a picture.
        /// </summary>
        protected virtual void AddSlots(PageContent content)
        {
            List<PageButton> buttons = GetButtons().ToList();
            if (Slots.Count > MaxButtons)
            {
                content.Value("Picture", Slot.Label, Slot.Hint ?? "Pick the picture to draw", ShowSlots);
            }
            else if (Slots.Count > 1 || buttons.Count > 0)
            {
                buttons.InsertRange(0, Slots.Select(a => new PageButton(a.Label, () => TrySelect(a.Id), a.Hint) { Active = a.Id == Slot.Id }));
            }
            for (int i = 0; i < buttons.Count; i += ButtonsPerRow)
            {
                content.Buttons(buttons.Skip(i).Take(ButtonsPerRow).ToArray());
            }
        }

        private void ShowSlots()
        {
            Book.Show(new Picker
            {
                Title = "Picture to draw",
                Options = Slots.Select(a => new PickerOption(a.Id, a.Label, a.Hint, () => a.Picture?.Texture)).ToList(),
                Pick = option => TrySelect(option.Id)
            });
        }

        private void AddColors(PageContent content, string label, IEnumerable<Color32> colors)
        {
            content.Swatches(label, colors.Select(a => new Swatch(a, Describe(a), () => TakeColor(a))).ToList());
        }

        private static string Describe(Color32 color)
        {
            string code = "#" + ColorUtility.ToHtmlStringRGB(color);
            return color.a == 255 ? code : $"{code}, {Mathf.RoundToInt(color.a / 2.55f)}% opacity";
        }

        #region Tools

        private string GetHint(DrawTool hinted)
        {
            switch (hinted)
            {
                case DrawTool.Pencil:
                    return "Draws with the color below";
                case DrawTool.Eraser:
                    return "Makes pixels see-through. The opacity below is then that of the eraser";
                case DrawTool.Fill:
                    return "Click on an area to give it the color below";
                case DrawTool.Replace:
                    return "Click on a color to change it everywhere in the picture into the color below";
                default:
                    return PickHint;
            }
        }

        private void TrySelect(string id)
        {
            DrawSlot slot = Slots.First(a => a.Id == id);
            string problem = slot.GetProblem();
            if (problem != null)
            {
                Book.Notify(problem);
                return;
            }
            Select(slot);
            Book.Rebuild();
        }

        private void Select(DrawSlot slot)
        {
            if (slot.Id != slotId)
            {
                slotId = slot.Id;
                loaded = false;

                // What nearly every picture of the game of this kind uses
                color = slot.FirstColor;
                opacity = 1f;
                eraserOpacity = 1f;
            }
        }

        private void Use(DrawTool newTool)
        {
            tool = newTool;
            Book.Rebuild();
        }

        /// <summary>
        /// Someone who picks a color wants to draw with it.
        /// </summary>
        private void UseColor()
        {
            if (tool == DrawTool.Eraser || tool == DrawTool.Pick)
            {
                tool = DrawTool.Pencil;
            }
        }

        private void TakeColor(Color32 taken)
        {
            Color opaque = taken;
            opacity = opaque.a;
            opaque.a = 1f;
            color = opaque;
            UseColor();
            Book.Rebuild();
        }

        private void Import()
        {
            DrawSlot slot = Slot;
            if (slot.Import != null)
            {
                slot.Import();
                return;
            }
            PictureFiles.Show(Book, slot.Label, slot.Folder?.Invoke(), slot.LoadFile, slot.Picture, slot.SetPicture);
        }

        private void Undo()
        {
            Document.Undo();
            Book.Rebuild();
        }

        /// <summary>
        /// Takes the picture away, to start again with an empty one.
        /// </summary>
        public void Clear()
        {
            Slot.Clear();
            if (Slot.Picture != null)
            {
                // Made here, so how much can be drawn on stays the same
                known.Add(Slot.Picture);
            }
            Book.Rebuild();
        }

        private void Change(Action change)
        {
            change();
            Commit();
        }

        /// <summary>
        /// Puts what has been drawn in the document, as one step to undo.
        /// </summary>
        private void Commit()
        {
            shown = new EditorPicture(Slot.CopyFrom(canvas)) { Drawn = true };
            known.Add(shown);
            Slot.SetPicture(shown);
            Book.Rebuild();
        }

        #endregion

        #region The picture

        /// <summary>
        /// Takes the picture of the document, unless it is the one that is being drawn already. Undo and other pages can change it.
        /// </summary>
        private void LoadCanvas()
        {
            if (slotId == null || Slot.GetProblem() != null)
            {
                Select(Slots[0]);
            }

            bool newDocument = document != Document;
            if (loaded && !newDocument && shown == Slot.Picture && Slot.Size == new Vector2Int(canvas.Width, canvas.Height))
            {
                return;
            }

            EditorPicture picture = Slot.Picture;
            if (newDocument)
            {
                document = Document;
                known.Clear();
            }

            // Undo brings back a picture that was here before
            bool isNew = picture != null && known.Add(picture);
            OnLoading(picture, newDocument, isNew || !loaded);

            loaded = true;
            shown = picture;
            LoadPicture();
        }

        public override void DrawBoard(PageSurface board, Vector2 space)
        {
            LoadCanvas();
            Vector2 available = GetCanvasSpace(space);
            float pixel = Mathf.Min(available.x / canvas.Width, available.y / canvas.Height);
            canvasRect = new Rect(BoardMargin, BoardMargin, canvas.Width * pixel, canvas.Height * pixel);

            Func<Ray, Color32?> pickFromTable = PickFromTable;
            if (tool == DrawTool.Pick && pickFromTable != null)
            {
                board.Area(new Rect(Vector2.zero, space), PickHint, () => Pick(pickFromTable(Camera.main.ScreenPointToRay(Input.mousePosition)))).Highlight = false;
            }

            board.Box(canvasRect, Paper, 0);
            Slot.DrawBelow?.Invoke(board, canvasRect);
            board.Sprite(PageSurface.ToSprite(canvas.Texture), canvasRect, Color.white, PictureOrder);
            Slot.DrawAbove?.Invoke(board, canvasRect);
            board.Frame(new Rect(canvasRect.x - 0.1f, canvasRect.y - 0.1f, canvasRect.width + 0.2f, canvasRect.height + 0.2f), PageSurface.Ink);

            brush.Load(null, canvas.Width, canvas.Height);
            brushRenderer = board.Sprite(PageSurface.ToSprite(brush.Texture), canvasRect, BrushColor, BrushOrder);
            brushRenderer.enabled = false;

            HotArea area = board.Area(canvasRect, "Hold the left button to draw. The mouse wheel changes the size");
            area.Highlight = false;
            area.Drag = position => Draw(ToPixel(position));
            area.Release = EndStroke;
            area.Hover = position => ShowBrush(ToPixel(position));
            area.Exit = HideBrush;
            area.Wheel = amount =>
            {
                size = Mathf.Clamp(size + (amount > 0f ? 1 : -1), 1, MaxSize);
                Book.Rebuild();
            };
        }

        private Vector2Int ToPixel(Vector2 position)
        {
            Vector2 part = (position - canvasRect.position) / canvasRect.size;
            return new Vector2Int(Mathf.FloorToInt(part.x * canvas.Width), Mathf.FloorToInt((1f - part.y) * canvas.Height));
        }

        private void ShowBrush(Vector2Int position)
        {
            if (!brushRenderer.enabled || position != brushPosition)
            {
                brushRenderer.enabled = true;
                brushPosition = position;
                brush.Load(null, canvas.Width, canvas.Height);
                brush.Mirror = tool == DrawTool.Replace || tool == DrawTool.Pick ? CanvasMirror.Off : canvas.Mirror;
                brush.DrawLine(position, position, tool == DrawTool.Pencil || tool == DrawTool.Eraser ? size : 1, Color.white);
            }
        }

        private void HideBrush()
        {
            // The page may have been drawn again since
            if (brushRenderer != null)
            {
                brushRenderer.enabled = false;
            }
        }

        /// <summary>
        /// Called when the button goes down on the picture, and for as long as it is held.
        /// </summary>
        private void Draw(Vector2Int position)
        {
            bool first = stroke == null;
            if (first)
            {
                stroke = tool;
                canvas.BeginStroke();
            }
            Vector2Int from = first ? position : last;
            last = position;
            switch (stroke)
            {
                case DrawTool.Pencil:
                    canvas.DrawLine(from, position, size, DrawnColor);
                    break;
                case DrawTool.Eraser:
                    canvas.EraseLine(from, position, size, eraserOpacity);
                    break;
                case DrawTool.Fill when first && canvas.Contains(position):
                    canvas.Fill(position, DrawnColor);
                    break;
                case DrawTool.Replace when first && canvas.Contains(position):
                    canvas.Replace(canvas.GetColor(position), DrawnColor);
                    break;
                case DrawTool.Pick when first && canvas.Contains(position):
                    Pick(GetVisibleColor(position, canvas.GetColor(position)));
                    break;
            }
        }

        private void Pick(Color32? picked)
        {
            if (picked == null)
            {
                Book.Notify("There is nothing to pick here");
                return;
            }
            TakeColor(picked.Value);
        }

        private void EndStroke()
        {
            bool drawn = stroke != DrawTool.Pick;
            stroke = null;
            if (drawn)
            {
                Commit();
            }
        }

        #endregion

        #region For agents

        /// <summary>
        /// Draws like the mouse does, each stroke as one step to undo. The page has to be open.
        /// </summary>
        /// <param name="seconds">How long it takes in all, for someone who watches. 0 draws everything at once.</param>
        public IEnumerator Draw(IReadOnlyList<DrawStroke> strokes, float seconds)
        {
            LoadCanvas();
            List<List<Vector2Int>> paths = strokes.Select(a => a.GetPath()).ToList();
            float pixelsPerSecond = seconds > 0f ? paths.Sum(a => a.Count) / seconds : float.PositiveInfinity;
            float ready = 0f;
            for (int i = 0; i < strokes.Count; i++)
            {
                Take(strokes[i]);
                foreach (Vector2Int position in paths[i])
                {
                    while (ready < 1f && seconds > 0f)
                    {
                        yield return null;
                        ready += Time.unscaledDeltaTime * pixelsPerSecond;
                    }
                    ready--;
                    Draw(position);
                    if (seconds > 0f)
                    {
                        ShowBrush(position);
                    }
                }
                EndStroke();
            }
            HideBrush();
        }

        private void Take(DrawStroke next)
        {
            tool = next.Tool;
            size = Mathf.Clamp(next.Size ?? size, 1, MaxSize);
            color = next.Color ?? color;
            ToolOpacity = next.Opacity ?? ToolOpacity;
            canvas.Mirror = next.Mirror ?? canvas.Mirror;
            Book.Rebuild();
        }

        #endregion
    }
}
