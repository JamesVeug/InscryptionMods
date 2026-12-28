using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Cards.Pages
{
    /// <summary>
    /// Rows and pickers for the lists of names that a card has.
    /// </summary>
    internal static class CardLists
    {
        /// <summary>
        /// A heading, what is in the list, and a button to pick more.
        /// </summary>
        public static void Add(PageContent content, EditorBook book, CardDocument document, string title, string note, string button,
            Func<List<PickerOption>> options, Func<string[]> get, Action<string[]> set)
        {
            content.Heading(title);
            if (get().Length == 0 && note != null)
            {
                content.Note(note);
            }

            List<PickerOption> known = get().Length == 0 ? new List<PickerOption>() : options();
            bool hasIcons = known.Exists(a => a.Preview != null);
            for (int i = 0; i < get().Length; i++)
            {
                int index = i;
                PickerOption option = known.Find(a => a.Id == get()[index]);
                content.Item(option?.Label ?? $"{get()[index]} (missing)", () =>
                {
                    Change(document, () => set(get().Where((_, a) => a != index).ToArray()));
                    book.Rebuild();
                }, icon: hasIcons ? () => option?.Preview?.Invoke() : (Func<object>)null);
            }
            content.Button(button, () => book.Show(CreatePicker(document, title, options(), get, set)));
        }

        /// <summary>
        /// Stays open to pick more, one undo step for each.
        /// </summary>
        public static Picker CreatePicker(CardDocument document, string title, List<PickerOption> options, Func<string[]> get, Action<string[]> set)
        {
            return new Picker
            {
                Title = title,
                Options = options,
                Multiple = true,
                IsPicked = id => get().Contains(id),
                Pick = option => Change(document, () =>
                    set(get().Contains(option.Id) ? get().Where(a => a != option.Id).ToArray() : get().Append(option.Id).ToArray()))
            };
        }

        private static void Change(CardDocument document, Action change)
        {
            document.Change(Refresh.Contents, () => CardRules.KeepGiantTogether(document.Info, change));
        }
    }
}
