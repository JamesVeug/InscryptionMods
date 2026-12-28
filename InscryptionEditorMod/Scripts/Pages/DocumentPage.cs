using System;
using System.Collections.Generic;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Session;

namespace InscryptionEditorMod.Pages
{
    /// <summary>
    /// The first page of every menu: opening, saving and naming.
    /// </summary>
    public abstract class DocumentPage<TDocument> : BookPage<TDocument> where TDocument : EditorDocument
    {
        /// <summary>What one of these is called in a sentence, for example "region".</summary>
        protected abstract string Noun { get; }

        /// <summary>What a new one starts as.</summary>
        protected abstract string NewHint { get; }

        protected void AddName(PageContent content, string label, Func<string> get, string hint)
        {
            content.TextField(label, get, Rename, hint);
            if (Document.Source != null)
            {
                content.Note($"A copy of {Document.Source}. The original stays as it is.");
            }
        }

        protected void AddButtons(PageContent content)
        {
            content.Space();
            content.Buttons(
                new PageButton("Save", () => EditorController.Instance.Save(), "Ctrl + S"),
                new PageButton("Undo", Undo, "Ctrl + Z"));
            content.Buttons(
                new PageButton("Open...", () => KeepChanges(ShowNames), $"Any {Noun} of the game, a mod or your own"),
                new PageButton("New", () => KeepChanges(New), NewHint));
            content.Button("Leave the editor", () => ContentsPage.AskToLeave(Book));
        }

        private void Undo()
        {
            if (!Document.CanUndo)
            {
                Book.Notify("Nothing to undo");
                return;
            }
            Document.Undo();
            Book.Rebuild();
        }

        private void Rename(string text)
        {
            string problem = Document.Rename(text);
            if (problem != null)
            {
                Book.Notify(problem);
            }
        }

        private void New()
        {
            EditorSession.Current.CreateNew();
            Book.Rebuild();
        }

        private void ShowNames()
        {
            Book.Show(new Picker
            {
                Title = $"Open a {Noun}",
                Options = EditorSession.Current.GetNames(),
                Pick = option => Open(option.Id)
            });
        }

        private void Open(string name)
        {
            try
            {
                EditorSession.Current.Open(name);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                Book.Notify($"Could not open {name}: {e.Message}");
            }
            Book.Rebuild();
        }

        private void KeepChanges(Action next)
        {
            List<string> unsaved = new List<string>();
            if (Document.HasUnsavedChanges)
            {
                unsaved.Add(Document.Name);
            }
            ContentsPage.KeepChanges(Book, unsaved, next);
        }
    }
}
