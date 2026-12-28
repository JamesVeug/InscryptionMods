using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Session;

namespace InscryptionEditorMod.Pages
{
    /// <summary>
    /// The first page: what can be edited.
    /// </summary>
    public class ContentsPage : BookPage
    {
        public override string Title => "Editor";
        public override string Tab => "Menu";

        public override void Build(PageContent content)
        {
            content.Note("What do you want to make?");
            foreach (EditorType type in EditorSession.Types)
            {
                content.Heading(type.Title);
                content.Note(type.Description);
                content.Button(type.IsOpen && type != EditorSession.Types[0] || type.IsOpen && type.Document.HasUnsavedChanges
                    ? $"Continue with {type.Document.Name}" : $"Open {type.Title.ToLowerInvariant()}", () => EditorController.Instance.Select(type));
            }

            content.Heading("Your mod");
            content.TextField("Short name", () => Plugin.ModPrefix, SetPrefix, "In front of the names of your cards, so no other mod has the same");
            content.Value("Saved in", Path);
            content.Button("Open the folder", OwnFiles.OpenModFolder);

            content.Space();
            content.Button("Leave the editor", () => AskToLeave(Book));
        }

        private static string Path => "BepInEx/plugins/" + System.IO.Path.GetFileName(Plugin.ModFolder);

        private void SetPrefix(string text)
        {
            string prefix = new string(text.Where(a => a < 128 && char.IsLetterOrDigit(a)).ToArray());
            if (prefix.Length == 0)
            {
                Book.Notify("The short name needs a letter or a number");
                return;
            }
            Plugin.ModPrefix = prefix;
        }

        /// <summary>
        /// Leaves the editor, but asks first if something would be lost.
        /// </summary>
        public static void AskToLeave(EditorBook book) => KeepChanges(book, EditorSession.GetUnsaved(), EditorSession.Close);

        /// <summary>
        /// Asks before losing changes.
        /// </summary>
        /// <param name="unsaved">The names of what would be lost.</param>
        public static void KeepChanges(EditorBook book, List<string> unsaved, Action next)
        {
            if (unsaved.Count == 0)
            {
                next();
                return;
            }
            book.Ask("Lose your changes?", $"Yes, forget the changes to {string.Join(" and ", unsaved)}", "No, go back", next);
        }
    }
}
