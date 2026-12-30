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
        /// <summary>So that all of them fit on the first sheet.</summary>
        private const int MenusPerRow = 2;

        public override string Title => "Editor";
        public override string Tab => "Menu";

        public override void Build(PageContent content)
        {
            content.Note("What do you want to make? Point at one to read what it is for.");
            List<PageButton> menus = EditorSession.Types.Select(CreateButton).ToList();
            for (int i = 0; i < menus.Count; i += MenusPerRow)
            {
                content.Buttons(menus.Skip(i).Take(MenusPerRow).ToArray());
            }

            content.Heading("Your mod");
            content.TextField("Short name", () => Plugin.ModPrefix, SetPrefix, "In front of the names of your cards, so no other mod has the same");
            content.Value("Saved in", Path);
            content.Button("Open the folder", OwnFiles.OpenModFolder);

            content.Space();
            content.Button("Leave the editor", () => AskToLeave(Book));
        }

        /// <summary>
        /// Only the menu that was picked last is marked, not every one with something open.
        /// </summary>
        private static PageButton CreateButton(EditorType type)
        {
            bool started = type.IsOpen && (type != EditorSession.Types[0] || type.Document.HasUnsavedChanges);
            string hint = started ? $"Go on with {type.Document.Name}. {type.Description}" : type.Description;
            return new PageButton(type.Title, () => EditorController.Instance.Select(type), hint) { Active = type == EditorSession.Current };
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
