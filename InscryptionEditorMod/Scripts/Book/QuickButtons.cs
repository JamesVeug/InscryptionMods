using System;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Session;
using TMPro;
using UnityEngine;

namespace InscryptionEditorMod.Book
{
    /// <summary>
    /// Save, undo and redo at the top of every page. This is an experiment: nothing but <see cref="EditorBook"/> knows about it, so it is easy to take out.
    /// </summary>
    internal class QuickButtons
    {
        public const float Width = ButtonWidth * 3f + Gap * 2f;

        private const float Top = 0.4f;
        private const float Height = 0.95f;
        private const float ButtonWidth = 2.2f;
        private const float Gap = 0.25f;
        private const float TextSize = 0.62f;

        private static readonly Color UnsavedColor = new Color(0.86f, 0.55f, 0.27f);

        // What the buttons show now
        private EditorDocument document;
        private bool unsaved;
        private bool canUndo;
        private bool canRedo;

        /// <summary>
        /// Not every change draws the page again, for example paint on the map.
        /// </summary>
        public bool IsOutdated(EditorDocument current)
        {
            return document != current || current != null && (unsaved != current.HasUnsavedChanges || canUndo != current.CanUndo || canRedo != current.CanRedo);
        }

        /// <param name="current">Null on the page with the menus, which has no buttons.</param>
        public void Draw(EditorBook book, EditorDocument current)
        {
            document = current;
            if (current == null)
            {
                return;
            }

            (unsaved, canUndo, canRedo) = (current.HasUnsavedChanges, current.CanUndo, current.CanRedo);
            Draw(book.Page, 0, "Save", unsaved ? "Ctrl + S" : "Everything is saved. Ctrl + S saves it again", () => EditorController.Instance.Save(), unsaved);
            Draw(book.Page, 1, "Undo", canUndo ? "Ctrl + Z" : "Nothing to undo", canUndo ? Then(current.Undo, book) : null);
            Draw(book.Page, 2, "Redo", canRedo ? "Ctrl + Y" : "Nothing to redo", canRedo ? Then(current.Redo, book) : null);
        }

        private static Action Then(Action change, EditorBook book)
        {
            return () =>
            {
                change();
                book.Rebuild();
            };
        }

        /// <param name="click">Null if there is nothing to do.</param>
        private static void Draw(PageSurface page, int index, string label, string hint, Action click, bool marked = false)
        {
            Rect rect = new Rect(PageContent.Right - Width + index * (ButtonWidth + Gap), Top, ButtonWidth, Height);
            Color color = click == null ? PageSurface.Line : PageSurface.Ink;
            if (marked)
            {
                page.Box(rect, UnsavedColor, 0);
            }
            page.Frame(rect, color, 0.07f);
            page.Text(label, rect, TextSize, TextAlignmentOptions.Center, color);
            page.Area(rect, hint, click).Highlight = click != null;
        }
    }
}
