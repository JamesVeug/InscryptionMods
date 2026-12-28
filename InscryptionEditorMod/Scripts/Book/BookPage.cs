using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Book
{
    /// <summary>
    /// A section of the book, with a tab at the side.
    /// </summary>
    public abstract class BookPage
    {
        protected EditorBook Book { get; private set; }
        protected EditorDocument Document => Book.Document;

        public abstract string Title { get; }

        /// <summary>The word on the tab.</summary>
        public virtual string Tab => Title;

        /// <summary>Which part of the section is shown, if it does not fit on one page.</summary>
        public int PageIndex { get; set; }

        internal void SetBook(EditorBook book) => Book = book;

        /// <summary>
        /// Called again after every change, so it can read everything from the document.
        /// </summary>
        public abstract void Build(PageContent content);

        /// <summary>
        /// Draws in the space to the left of the book. The table is behind it.
        /// </summary>
        /// <param name="space">How much of it there is.</param>
        public virtual void DrawBoard(PageSurface board, Vector2 space)
        {
        }

        public virtual void OnOpened()
        {
        }

        public virtual void OnClosed()
        {
        }
    }

    /// <summary>
    /// A section about one type of document.
    /// </summary>
    public abstract class BookPage<TDocument> : BookPage where TDocument : EditorDocument
    {
        protected new TDocument Document => (TDocument)base.Document;
    }
}
