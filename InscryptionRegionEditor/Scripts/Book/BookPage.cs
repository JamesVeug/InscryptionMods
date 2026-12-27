namespace InscryptionRegionEditor.Book
{
    /// <summary>
    /// A section of the book, with a tab at the side.
    /// </summary>
    public abstract class BookPage
    {
        protected EditorBook Book { get; private set; }
        protected Regions.RegionDocument Document => Book.Document;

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

        public virtual void OnOpened()
        {
        }

        public virtual void OnClosed()
        {
        }
    }
}
