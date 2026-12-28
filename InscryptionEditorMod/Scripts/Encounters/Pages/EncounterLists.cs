using System;
using System.Collections.Generic;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Encounters.Pages
{
    /// <summary>
    /// Rows for the lists of names that an encounter has.
    /// </summary>
    internal static class EncounterLists
    {
        /// <summary>
        /// What is in the list, and a button to pick more.
        /// </summary>
        /// <param name="empty">What it means when nothing is in it.</param>
        public static void Add(PageContent content, EditorBook book, string title, string empty, string button, Func<List<PickerOption>> options, Func<List<string>> list)
        {
            if (list().Count == 0)
            {
                content.Note(empty);
            }

            List<PickerOption> known = list().Count == 0 ? new List<PickerOption>() : options();
            bool hasIcons = known.Exists(a => a.Preview != null);
            for (int i = 0; i < list().Count; i++)
            {
                int index = i;
                PickerOption option = known.Find(a => a.Id == list()[index]);
                content.Item(option?.Label ?? $"{list()[index]} (missing)", () =>
                {
                    book.Document.Change(Refresh.Contents, () => list().RemoveAt(index));
                    book.Rebuild();
                }, icon: hasIcons ? () => option?.Preview?.Invoke() : (Func<object>)null);
            }
            content.Button(button, () => book.Show(Picker.ForList(book, title, options(), list, Refresh.Contents)));
        }
    }
}
