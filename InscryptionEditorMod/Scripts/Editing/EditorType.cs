using System;
using System.Collections.Generic;
using DiskCardGame;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Testing;
using UnityEngine;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// A menu of the editor: one kind of thing that can be edited, with its own pages in the book and its own place on the table.
    /// It keeps what is open while another menu is used, and while the table is loaded again after a test.
    /// </summary>
    public abstract class EditorType
    {
        private List<BookPage> pages;

        /// <summary>What agents call one of these, for example "card".</summary>
        public abstract string Id { get; }

        /// <summary>The name of the menu, for example "Cards".</summary>
        public abstract string Title { get; }

        public abstract string Description { get; }

        public abstract EditorDocument Document { get; }

        /// <summary>Whether there is a document already. Asking for <see cref="Document"/> makes one.</summary>
        public abstract bool IsOpen { get; }

        public IReadOnlyList<BookPage> Pages => pages ??= CreatePages();

        /// <summary>The tools for agents that depend on what is edited.</summary>
        public abstract DocumentTools Tools { get; }

        protected abstract List<BookPage> CreatePages();

        #region In the lists of other menus

        /// <summary>The names of the player's own that belong in a list. They are at the top of it.</summary>
        public virtual IEnumerable<string> GetOwnNames(NameList list) => new string[0];

        /// <summary>What is open, as something to pick from a list. Null if it does not belong in that list.</summary>
        public virtual PickerOption GetOption(NameList list) => null;

        #endregion

        #region Opening

        /// <summary>Everything that can be opened, the player's own first.</summary>
        public abstract List<PickerOption> GetNames();

        /// <summary>
        /// Opens one of the player's own to continue with, or a copy of any other.
        /// </summary>
        /// <param name="copyName">The name for a copy. Null picks one.</param>
        public abstract void Open(string name, string copyName = null);

        /// <summary>
        /// Starts a new one.
        /// </summary>
        /// <param name="name">Null picks one.</param>
        public abstract void CreateNew(string name = null);

        #endregion

        #region On the table

        /// <summary>
        /// Puts this on the table. Called when its menu is opened, and again when the table has been loaded after a test.
        /// </summary>
        public abstract void Enter();

        /// <summary>
        /// Clears the table for another menu or for a test.
        /// </summary>
        public abstract void Leave();

        /// <summary>
        /// Called when the editor closes, also for a menu that is not on the table. Takes out of the game what was only there to be edited.
        /// </summary>
        public virtual void Close()
        {
        }

        /// <summary>
        /// Called every frame while this is on the table.
        /// </summary>
        /// <param name="mouseInUse">The mouse is on the book, or the player is typing.</param>
        public abstract void Update(bool mouseInUse);

        /// <returns>Whether a key was used.</returns>
        public virtual bool UpdateKeys(bool control) => false;

        /// <summary>Where the camera is while the book is open, or put away.</summary>
        public abstract void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation);

        #endregion

        #region Testing

        /// <summary>Whether it can be tried in a battle.</summary>
        public virtual bool HasTest => false;

        /// <summary>The decks to play a test battle with.</summary>
        public virtual List<PickerOption> GetTestDecks() => TestDecks.GetOptions();

        /// <summary>
        /// Puts the unsaved version in the game and says what the battle needs for it.
        /// </summary>
        public virtual TestBattle PrepareTest(TestSetup setup) => throw new NotSupportedException($"{Title} can't be tested yet");

        /// <summary>
        /// Puts the saved version back.
        /// </summary>
        public virtual void EndTest()
        {
        }

        #endregion
    }

    public abstract class EditorType<TDocument> : EditorType where TDocument : EditorDocument
    {
        private TDocument document;

        public override EditorDocument Document => Current;

        protected TDocument Current => document ??= Create(null);

        public override bool IsOpen => document != null;

        public override void Open(string name, string copyName = null) => Show(Load(name, copyName));

        public override void CreateNew(string name = null) => Show(Create(name));

        protected abstract TDocument Create(string name);

        protected abstract TDocument Load(string name, string copyName);

        protected virtual void Show(TDocument newDocument)
        {
            document = newDocument;
            document.RefreshAll();
        }
    }
}
