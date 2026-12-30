using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using TMPro;
using UnityEngine;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// Shows the icon of a boss on a page: as it moves on the map, and its pictures one by one.
    /// </summary>
    internal static class IconPreview
    {
        /// <summary>Like the paper of the maps.</summary>
        private static readonly Color Paper = new Color(0.72f, 0.6f, 0.42f);

        private static readonly Color OpenColor = new Color(0.86f, 0.55f, 0.27f);

        /// <summary>For the mouse on a picture.</summary>
        private static readonly Color PointedColor = new Color(1f, 0.75f, 0.4f, 0.45f);

        /// <summary>The space for the text below a picture.</summary>
        public const float LabelHeight = 0.9f;

        private const float Margin = 0.08f;
        private const float LabelSize = 0.62f;

        /// <summary>
        /// The icon at the speed of the game. Without own pictures it is the one that the game uses then.
        /// </summary>
        /// <param name="rect">With space for a text below it.</param>
        public static void DrawMoving(PageSurface surface, Rect rect, BossDocument document)
        {
            Label(surface, rect, "On the map");
            rect.height -= LabelHeight;
            List<Texture2D> own = GetTextures(document).Where(a => a != null).ToList();
            IReadOnlyList<Texture2D> shown = own.Count > 0 && document.HasIcon() ? own : BossIcon.Usual;
            surface.Box(rect, Paper, 0);
            surface.Frame(rect, PageSurface.Ink);
            surface.Live(() => shown[BossIcon.GetFrame(shown.Count)], Shrink(rect), 2, BossIcon.Ink);
        }

        /// <param name="rect">They become as large as fits in here.</param>
        /// <param name="open">The one that is being drawn. -1 for none.</param>
        /// <param name="click">What a click on one does.</param>
        /// <param name="add">Draws one more place, which does this. Null for none.</param>
        public static void DrawPictures(PageSurface surface, Rect rect, BossDocument document, int open, Action<int> click, Action add = null)
        {
            const float Gap = 0.3f;
            List<Texture2D> textures = GetTextures(document);
            int count = textures.Count + (add == null ? 0 : 1);
            int rows = 1;
            while ((GetSize(rows) + LabelHeight) * rows + Gap * (rows - 1) < rect.height && GetSize(rows + 1) > GetSize(rows))
            {
                rows++;
            }

            float size = GetSize(rows);
            int perRow = Mathf.CeilToInt(count / (float)rows);
            for (int i = 0; i < textures.Count; i++)
            {
                int index = i;
                Rect place = GetPlace(i);
                surface.Box(place, i == open ? OpenColor : Paper, 0);
                surface.Frame(place, PageSurface.Ink, 0.07f);
                if (textures[i] != null)
                {
                    surface.Sprite(PageSurface.ToSprite(textures[i]), Shrink(place), BossIcon.Ink, 2);
                }
                AddButton(surface, place, (i + 1).ToString(), textures[i] == null ? $"{document.Info.mapIcon[i]} is missing" : $"Picture {i + 1}. Click to draw on it", () => click(index));
            }
            if (add != null)
            {
                Rect place = GetPlace(textures.Count);
                surface.Box(place, Color.Lerp(Paper, PageSurface.Ink, 0.45f), 0);
                surface.Frame(place, PageSurface.Ink, 0.07f);
                surface.Text("+", place, 2f, TextAlignmentOptions.Center);
                AddButton(surface, place, "New", "Adds an empty picture", add);
            }

            float GetSize(int inColumn)
            {
                int inRow = Mathf.CeilToInt(count / (float)inColumn);
                return Mathf.Min((rect.height - Gap * (inColumn - 1)) / inColumn - LabelHeight, (rect.width - Gap * (inRow - 1)) / inRow);
            }

            Rect GetPlace(int i) => new Rect(rect.x + i % perRow * (size + Gap), rect.y + i / perRow * (size + LabelHeight + Gap), size, size);
        }

        /// <summary>
        /// Makes a picture light up below the mouse, so it is clear that it can be clicked on.
        /// </summary>
        private static void AddButton(PageSurface surface, Rect place, string label, string hint, Action click)
        {
            Label(surface, new Rect(place.x, place.y, place.width, place.height + LabelHeight), label);
            SpriteRenderer light = surface.Box(place, PointedColor, 1);
            light.enabled = false;
            HotArea area = surface.Area(place, hint, click);
            area.Highlight = false;
            area.Enter = () => light.enabled = true;
            area.Exit = () =>
            {
                // The page may have been drawn again since
                if (light != null)
                {
                    light.enabled = false;
                }
            };
        }

        /// <param name="rect">The text comes at its lower end.</param>
        private static void Label(PageSurface surface, Rect rect, string text)
        {
            Rect place = new Rect(rect.x, rect.yMax - LabelHeight, rect.width, LabelHeight);
            surface.Box(place, Paper, 0);
            surface.Text(text, place, LabelSize, TextAlignmentOptions.Center);
        }

        private static List<Texture2D> GetTextures(BossDocument document) => document.Info.mapIcon.Select(a => document.GetPicture(a)?.Texture).ToList();

        private static Rect Shrink(Rect rect) => new Rect(rect.x + rect.width * Margin, rect.y + rect.height * Margin, rect.width * (1f - Margin * 2f), rect.height * (1f - Margin * 2f));
    }
}
