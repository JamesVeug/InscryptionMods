using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Cards.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using UnityEngine;

namespace InscryptionEditorMod.Cards.Pages
{
    /// <summary>
    /// Draws the portrait and its emission. The picture is next to the book, large enough to hit single pixels.
    /// </summary>
    public class DrawPage : BookPage<CardDocument>
    {
        private enum Tool
        {
            Pencil,
            Eraser,
            Fill,
            Replace,
            Pick
        }

        private const string FullCardStyle = nameof(CardAppearanceBehaviour.Appearance.FullCardPortrait);
        private const int MaxSize = 20;
        private const int ShownColors = 12;
        private const float BoardMargin = 0.8f;

        /// <summary>The space for the cards next to a picture over the whole card.</summary>
        private const float CardsWidth = 6.9f;

        /// <summary>The part of the height next to the book for the picture. The cards are below it.</summary>
        private const float CanvasPart = 0.72f;

        // Wide cards need two rows below the picture
        private const float WideCardsCanvasPart = 0.5f;

        // What is less visible than this does not hide what is below it
        private const int MinPickedAlpha = 128;

        /// <summary>How see-through the colors to choose from are. The game draws portraits in black and emissions in white.</summary>
        private static readonly float[] Strengths = { 1f, 0.75f, 0.5f, 0.25f };

        private static readonly Color Paper = new Color(0.72f, 0.6f, 0.46f);
        private static readonly Color BrushColor = new Color(1f, 0.55f, 0.15f, 0.55f);

        private static readonly string[] MirrorNames = { "Off", "X", "Y", "XY" };

        private static readonly Dictionary<Tool, string> ToolHints = new Dictionary<Tool, string>
        {
            [Tool.Pencil] = "Draws with the color below",
            [Tool.Eraser] = "Makes pixels see-through",
            [Tool.Fill] = "Click on an area to give it the color below",
            [Tool.Replace] = "Click on a color to change it everywhere in the picture into the color below",
            [Tool.Pick] = "Click on a color in the picture or on any of the cards to draw with it"
        };

        private readonly PixelCanvas canvas = new PixelCanvas();
        private readonly PixelCanvas portrait = new PixelCanvas();
        private readonly PixelCanvas brush = new PixelCanvas();
        private Vector2Int brushPosition;

        private CardPictureSlot slot = CardPictureSlot.Portrait;
        private CardPicture shown;
        private bool loaded;

        /// <summary>The card on this page, and the pictures of it that have been here.</summary>
        private CardDocument card;
        private CardShape shape;
        private readonly HashSet<CardPicture> known = new HashSet<CardPicture>();
        private bool whole;
        private Tool tool;
        private int size = 1;
        private Color color = Color.black;
        private float opacity = 1f;
        private Rect canvasRect;

        /// <summary>What the mouse is doing while its button is held, whatever is picked on the page.</summary>
        private Tool? stroke;
        private Vector2Int last;

        private readonly CardTable table;

        public override string Title => "Draw";

        // A wide picture leaves more room below it than beside it, and so do wide cards
        public CardTableLayout TableLayout => whole && Document.Shape == CardShape.Usual && !HasWideCards ? CardTableLayout.Beside : CardTableLayout.Below;

        /// <summary>The whole card is drawn on, so what is printed on it is needed too.</summary>
        public bool ShowsLayers => whole;

        /// <summary>The trait alone makes the cards on the table wide, also when the rest of a giant card is missing and its picture is not.</summary>
        private bool HasWideCards => Document.Info.traits.Contains(nameof(Trait.Giant));

        private Color32 DrawnColor => new Color(color.r, color.g, color.b, opacity);

        private bool DrawsEmission => slot == CardPictureSlot.Emission;

        public DrawPage(CardTable table)
        {
            this.table = table;
        }

        public override void OnOpened() => loaded = false;

        public override void Build(PageContent content)
        {
            LoadCanvas();

            content.Buttons(
                new PageButton("Portrait", () => Select(CardPictureSlot.Portrait), "The picture on the card") { Active = !DrawsEmission },
                new PageButton("Emission", () => Select(CardPictureSlot.Emission), "What glows over the portrait when the card has got a sigil") { Active = DrawsEmission },
                new PageButton("Whole card", () => SetWhole(!whole), GetWholeHint()) { Active = whole });
            content.Note(whole && Document.Info.appearanceBehaviour.Contains(FullCardStyle)
                ? "The style Full Card Portrait stretches the picture. Take it off on the Pictures page: this does not need it."
                : DrawsEmission
                ? "The emission glows over the portrait, white a little green and dark colors hardly at all. Most cards of the game use white, on the eyes or an edge."
                : "The card shows a portrait as black ink, whatever its colors are. Only the opacity makes it lighter. Colors do show in the emission.");

            content.Buttons(((Tool[])Enum.GetValues(typeof(Tool))).Select(a => new PageButton(a.ToString(), () => Use(a), ToolHints[a]) { Active = tool == a }).ToArray());
            content.Slider("Size", () => size, a => size = Mathf.RoundToInt(a), 1, MaxSize, 1f, null, "In pixels. The mouse wheel over the picture changes it too");
            content.Choice("Mirror", MirrorNames, (int)canvas.Mirror, a => canvas.Mirror = (CanvasMirror)a, "Pencil, Eraser and Fill do the same on the other side. X is left and right, Y is top and bottom, XY is both");

            content.Color("Color", () => color, a =>
            {
                color = a;
                UseColor();
            }, null, "Click for sliders to make any color");
            content.Slider("Opacity", () => Mathf.Round(opacity * 100f) / 100f, a =>
            {
                opacity = a;
                UseColor();
            }, 0.05f, 1f, 0.05f, null, "Less lets more of the paper through. The game's portraits use it for grey");

            content.Heading("Colors");
            AddColors(content, "In portraits", Strengths.Select(a => (Color32)new Color(0f, 0f, 0f, a)));
            AddColors(content, "In emissions", Strengths.Select(a => (Color32)new Color(1f, 1f, 1f, a)));
            AddColors(content, "In this picture", canvas.GetColors(ShownColors).InOrder(a => (Color)a));

            content.Heading("Picture");
            content.Button("Import an image...", () => PicturesPage.ShowFiles(Book, Document, slot, whole), $"A PNG or JPG from the import folder, to go on drawing in it. Larger ones are made to fit {canvas.Width} x {canvas.Height}");
            content.Button("Open the import folder", OwnFiles.OpenFolder, "Put your own pictures in there");
            if (!DrawsEmission)
            {
                if (canvas.IsOpaque)
                {
                    content.Note("This picture has no see-through part, so the card shows a black box. The next button helps.");
                }
                content.Button("Turn into ink", () => Change(canvas.MakeInk), "Dark parts stay and light parts become see-through, like the portraits of the game");
            }
            content.Buttons(
                new PageButton("Undo", Undo, "Also with Ctrl+Z"),
                new PageButton("Remove picture", Clear, "Start again with an empty one"));
        }

        private void AddColors(PageContent content, string label, IEnumerable<Color32> colors)
        {
            content.Swatches(label, colors.Select(a => new Swatch(a, Describe(a), () => TakeColor(a))).ToList());
        }

        private string GetWholeHint()
        {
            if (!whole)
            {
                return $"Draw on the whole card, {Document.Shape.Width} x {Document.Shape.Height} pixels, under the name and the numbers";
            }
            return $"On. Click for the usual {Document.Shape.PortraitWidth} x {Document.Shape.PortraitHeight} pixels below the name.{(IsWhole(shown) ? " Drawing there cuts off what lies outside" : string.Empty)}";
        }

        private static string Describe(Color32 color)
        {
            string code = "#" + ColorUtility.ToHtmlStringRGB(color);
            return color.a == 255 ? code : $"{code}, {Mathf.RoundToInt(color.a / 2.55f)}% opacity";
        }

        #region Tools

        private void Select(CardPictureSlot newSlot)
        {
            if (newSlot.Needs != null && Document.Pictures[newSlot.Needs] == null)
            {
                Book.Notify("Draw or import a portrait first. The emission lies over it.");
                return;
            }
            if (slot != newSlot)
            {
                SetSlot(newSlot);
            }
            Book.Rebuild();
        }

        private void SetSlot(CardPictureSlot newSlot)
        {
            slot = newSlot;
            loaded = false;

            // What nearly every card of the game uses
            color = DrawsEmission ? Color.white : Color.black;
            opacity = 1f;
        }

        /// <summary>
        /// Only changes how much can be drawn on. The card changes with the next thing that is drawn.
        /// </summary>
        private void SetWhole(bool value)
        {
            whole = value;
            LoadPicture();
            Book.Rebuild();
        }

        private void Use(Tool newTool)
        {
            tool = newTool;
            Book.Rebuild();
        }

        /// <summary>
        /// Someone who picks a color wants to draw with it.
        /// </summary>
        private void UseColor()
        {
            if (tool == Tool.Eraser || tool == Tool.Pick)
            {
                tool = Tool.Pencil;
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

        private void Undo()
        {
            Document.Undo();
            Book.Rebuild();
        }

        private void Clear()
        {
            Document.SetPicture(slot, null);
            Book.Rebuild();
        }

        private void Change(Action change)
        {
            change();
            Commit();
        }

        /// <summary>
        /// Puts what has been drawn on the card, as one step to undo.
        /// </summary>
        private void Commit()
        {
            shown = new CardPicture(whole ? Document.Shape.CopyWhole(canvas, slot.Label) : canvas.Copy(slot.Label)) { Drawn = true };
            known.Add(shown);
            Document.SetPicture(slot, shown);
            Book.Rebuild();
        }

        #endregion

        #region The picture

        /// <summary>
        /// Takes the picture of the card, unless it is the one that is being drawn already. Undo and other pages can change it.
        /// </summary>
        private void LoadCanvas()
        {
            if (DrawsEmission && Document.Pictures[CardPictureSlot.Portrait] == null)
            {
                SetSlot(CardPictureSlot.Portrait);
            }
            if (!loaded || shown != Document.Pictures[slot] || shape != Document.Shape)
            {
                CardPicture picture = Document.Pictures[slot];
                if (card != Document)
                {
                    card = Document;
                    known.Clear();
                    whole = false;
                }

                // Undo brings back a picture that was here before, and then what can be drawn on stays as the player left it
                bool isNew = picture != null && known.Add(picture);
                shape = Document.Shape;
                whole |= IsWhole(picture) && (isNew || !loaded);

                loaded = true;
                shown = picture;
                LoadPicture();
            }
        }

        private bool IsWhole(CardPicture picture) => picture != null && Document.Shape.IsWhole(picture.Texture);

        private void LoadPicture()
        {
            if (whole)
            {
                canvas.Load(shown?.Texture, shape.Width, shape.Height, shape.PortraitUp);
            }
            else
            {
                canvas.Load(shown?.Texture, shape.PortraitWidth, shape.PortraitHeight);
            }
        }

        public override void DrawBoard(PageSurface board, Vector2 space)
        {
            LoadCanvas();
            bool beside = TableLayout == CardTableLayout.Beside;
            float width = space.x - (beside ? BoardMargin + CardsWidth : BoardMargin * 2f);
            float height = beside ? space.y - BoardMargin * 2f : space.y * (HasWideCards ? WideCardsCanvasPart : CanvasPart) - BoardMargin;
            float pixel = Mathf.Min(width / canvas.Width, height / canvas.Height);
            canvasRect = new Rect(BoardMargin, BoardMargin, canvas.Width * pixel, canvas.Height * pixel);

            if (tool == Tool.Pick)
            {
                board.Area(new Rect(Vector2.zero, space), ToolHints[Tool.Pick], () => Pick(table.GetColor(Camera.main.ScreenPointToRay(Input.mousePosition)))).Highlight = false;
            }

            board.Box(canvasRect, Paper, 0);
            if (whole)
            {
                board.Live(() => table.Layers?.Below, canvasRect, 0);
                board.Live(() => table.Layers?.Above, canvasRect, 3);
            }
            if (DrawsEmission)
            {
                // In the same place on the card, and only the part that is on the canvas
                portrait.Load(Document.Pictures[CardPictureSlot.Portrait].Texture, canvas.Width, canvas.Height, whole ? shape.PortraitUp : 0);
                board.Sprite(PageSurface.ToSprite(portrait.Texture), canvasRect, Color.black, 1);
            }
            // A glow lies over everything, but a portrait under the cost and the numbers
            board.Sprite(PageSurface.ToSprite(canvas.Texture), canvasRect, Color.white, DrawsEmission ? 4 : 2);
            board.Frame(new Rect(canvasRect.x - 0.1f, canvasRect.y - 0.1f, canvasRect.width + 0.2f, canvasRect.height + 0.2f), PageSurface.Ink);

            brush.Load(null, canvas.Width, canvas.Height);
            SpriteRenderer brushRenderer = board.Sprite(PageSurface.ToSprite(brush.Texture), canvasRect, BrushColor, 5);
            brushRenderer.enabled = false;

            HotArea area = board.Area(canvasRect, "Hold the left button to draw. The mouse wheel changes the size");
            area.Highlight = false;
            area.Drag = position => Draw(ToPixel(position));
            area.Release = EndStroke;
            area.Hover = position => ShowBrush(brushRenderer, ToPixel(position));
            area.Exit = () => brushRenderer.enabled = false;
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

        private void ShowBrush(SpriteRenderer renderer, Vector2Int position)
        {
            if (!renderer.enabled || position != brushPosition)
            {
                renderer.enabled = true;
                brushPosition = position;
                brush.Load(null, canvas.Width, canvas.Height);
                brush.Mirror = tool == Tool.Replace || tool == Tool.Pick ? CanvasMirror.Off : canvas.Mirror;
                brush.DrawLine(position, position, tool == Tool.Pencil || tool == Tool.Eraser ? size : 1, Color.white);
            }
        }

        /// <summary>
        /// Called when the button goes down on the picture, and for as long as it is held.
        /// </summary>
        private void Draw(Vector2Int position)
        {
            bool first = stroke == null;
            stroke ??= tool;
            Vector2Int from = first ? position : last;
            last = position;
            switch (stroke)
            {
                case Tool.Pencil:
                    canvas.DrawLine(from, position, size, DrawnColor);
                    break;
                case Tool.Eraser:
                    canvas.EraseLine(from, position, size);
                    break;
                case Tool.Fill when first && canvas.Contains(position):
                    canvas.Fill(position, DrawnColor);
                    break;
                case Tool.Replace when first && canvas.Contains(position):
                    canvas.Replace(canvas.GetColor(position), DrawnColor);
                    break;
                case Tool.Pick when first && canvas.Contains(position):
                    Pick(GetVisibleColor(position));
                    break;
            }
        }

        /// <summary>
        /// The color on top, in the same order as they are drawn.
        /// </summary>
        private Color32? GetVisibleColor(Vector2Int position)
        {
            Color32 drawn = canvas.GetColor(position);
            if (DrawsEmission && drawn.a > 0)
            {
                return drawn;
            }

            Color32? above = GetLayerColor(table.Layers?.Above, position);
            if (above?.a >= MinPickedAlpha)
            {
                return new Color32(above.Value.r, above.Value.g, above.Value.b, 255);
            }

            // The portrait below an emission is shown as ink
            Color32 ink = DrawsEmission ? new Color32(0, 0, 0, portrait.GetColor(position).a) : drawn;
            return ink.a > 0 ? ink : GetLayerColor(table.Layers?.Below, position);
        }

        private Color32? GetLayerColor(Texture2D layer, Vector2Int position)
        {
            if (!whole || layer == null)
            {
                return null;
            }
            return layer.GetPixel((int)((position.x + 0.5f) / canvas.Width * layer.width), (int)((position.y + 0.5f) / canvas.Height * layer.height));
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
            bool drawn = stroke != Tool.Pick;
            stroke = null;
            if (drawn)
            {
                Commit();
            }
        }

        #endregion
    }
}
