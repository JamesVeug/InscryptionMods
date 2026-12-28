using System.Collections.Generic;
using UnityEngine;

namespace InscryptionEditorMod.Drawing
{
    /// <summary>
    /// What the mouse does from pressing its button until letting go, for <see cref="DrawPage.Draw"/>. What is null stays as it is on the page.
    /// </summary>
    public class DrawStroke
    {
        public DrawTool Tool;
        public Color? Color;
        public float? Opacity;
        public int? Size;
        public CanvasMirror? Mirror;

        /// <summary>The corners of the line, from the bottom left like the canvas. Only the first one counts for tools that need a click.</summary>
        public List<Vector2Int> Points;

        /// <summary>
        /// Every pixel that the middle of the brush comes past.
        /// </summary>
        public List<Vector2Int> GetPath()
        {
            List<Vector2Int> path = new List<Vector2Int> { Points[0] };
            for (int i = 1; i < Points.Count; i++)
            {
                Vector2Int from = Points[i - 1];
                Vector2Int to = Points[i];
                int steps = PixelCanvas.CountSteps(from, to);
                for (int step = 1; step <= steps; step++)
                {
                    path.Add(Vector2Int.RoundToInt(Vector2.Lerp(from, to, step / (float)steps)));
                }
            }
            return path;
        }
    }
}
