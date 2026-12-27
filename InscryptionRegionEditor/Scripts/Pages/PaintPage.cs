using InscryptionRegionEditor.Book;
using InscryptionRegionEditor.Painting;
using InscryptionRegionEditor.Regions;
using InscryptionRegionEditor.Session;
using UnityEngine;

namespace InscryptionRegionEditor.Pages
{
    /// <summary>
    /// The brush. While this page is open, the mouse paints on the map.
    /// </summary>
    public class PaintPage : BookPage
    {
        public const float MinRadius = 0.05f;
        public const float MaxRadius = 2f;

        public override string Title => "Paint";

        private MapBrush MapBrush => EditorController.Instance.Brush;
        private Brush Brush => MapBrush.Brush;
        private PaintCanvas Canvas => MapBrush.PaintGlow ? Document.Glow : Document.Map;

        public override void OnOpened() => MapBrush.Active = true;

        public override void OnClosed()
        {
            MapBrush.Active = false;
            MapBrush.PickColor(null);
        }

        public override void Build(PageContent content)
        {
            content.Note("Paint on the map with the left mouse button. The mouse wheel changes the size. Tab puts the book away.");

            content.Heading("Brush");
            content.Value("Paint on", MapBrush.PaintGlow ? "The glow" : "The map", "The map itself, or what glows in the dark", () =>
            {
                MapBrush.PaintGlow = !MapBrush.PaintGlow;
                Book.Rebuild();
            });
            content.ToolToggle("Eraser", Brush.Mode == BrushMode.Erase, a => Brush.Mode = a ? BrushMode.Erase : BrushMode.Paint,
                "Takes paint away. The picture below it stays");
            content.Color("Color", () => Brush.Color, a => Brush.Color = a, null);
            content.Button(MapBrush.PickingColor ? "Now click on the map" : "Take a color from the map", () =>
            {
                MapBrush.PickColor(color =>
                {
                    Brush.Color = color;
                    Brush.Mode = BrushMode.Paint;
                    Book.Rebuild();
                });
                Book.Rebuild();
            });
            content.Slider("Size", () => Brush.Radius, a => Brush.Radius = a, MinRadius, MaxRadius, 0.05f, null);
            content.Slider("Sharp edge", () => Brush.Hardness, a => Brush.Hardness = a, 0f, 1f, 0.05f, null);
            content.Slider("Strength", () => Brush.Opacity, a => Brush.Opacity = a, 0.05f, 1f, 0.05f, null);

            content.Space();
            content.ToolToggle("Hide the props", EditorController.Instance.HideProps, a => EditorController.Instance.HideProps = a, "Only here, to see all of the map");
            if (Canvas.HasPaint)
            {
                content.Button("Remove all paint", () =>
                {
                    PaintCanvas canvas = Canvas;
                    Color32[] before = canvas.CopyPaint();
                    Document.RememberUndo(() => canvas.RestorePaint(before));
                    canvas.ClearPaint();
                    Document.Changed(Refresh.Textures);
                    Book.Rebuild();
                });
            }
            content.Note("Paint becomes part of the picture when you save.");
        }
    }
}
