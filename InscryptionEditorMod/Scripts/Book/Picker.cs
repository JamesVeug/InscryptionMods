using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Book
{
    /// <summary>
    /// Something that can be picked from a list.
    /// </summary>
    public class PickerOption
    {
        /// <summary>What is saved in the file.</summary>
        public string Id;
        public string Label;
        public string Hint;

        /// <summary>A longer text that is shown below the picture.</summary>
        public string Details;

        /// <summary>A Texture2D, a Sprite, a prefab or a <see cref="PreviewModel"/> to show while the mouse is on the option.</summary>
        public Func<object> Preview;

        /// <summary>Whether it comes from a mod. Null if the list does not tell them apart.</summary>
        public bool? Modded;

        /// <summary>The player made it. Lists say so behind its name.</summary>
        public bool Own;

        /// <summary>
        /// Saves it, for something that is only open in another menu: files refer to it by its name, so the game has to have it before it is used.
        /// Null if the game has it already.
        /// </summary>
        public Action Save;

        public PickerOption(string id, string label = null, string hint = null, Func<object> preview = null)
        {
            Id = id;
            Label = label ?? id;
            Hint = hint;
            Preview = preview;
        }
    }

    /// <summary>
    /// A list to pick from, which covers the page until it is closed. Typing searches it.
    /// </summary>
    public class Picker
    {
        public string Title;
        public List<PickerOption> Options = new List<PickerOption>();

        /// <summary>Stays open to pick more, and picking again removes.</summary>
        public bool Multiple;
        public Func<string, bool> IsPicked = _ => false;
        public Action<PickerOption> Pick;
        public Action<PickerOption> Hover;
        public Action Closed;
        public string EmptyText = "Nothing found";

        /// <summary>What the button to close it says. Null for the usual text.</summary>
        public string CloseText;

        /// <summary>Which options of lists that tell them apart are shown. The same for all lists, until the game is closed.</summary>
        public static bool ShowVanilla = true;
        public static bool ShowModded = true;

        public string Search = string.Empty;
        public int Page;

        public bool HasPreview => Options.Any(a => a.Preview != null);
        public bool HasDetails => Options.Any(a => a.Details != null);

        public bool HasOrigins => Options.Any(a => a.Modded != null);

        public List<PickerOption> GetVisible()
        {
            string[] words = Search.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return Options.Where(a => a.Modded == null || (a.Modded.Value ? ShowModded : ShowVanilla)).Where(a => words.All(b => Contains(a.Label, b) || Contains(a.Id, b))).ToList();
        }

        /// <summary>
        /// Picks names for a list of the document, one undo step for each.
        /// </summary>
        public static Picker ForList(EditorBook book, string title, IEnumerable<PickerOption> options, Func<List<string>> list, Refresh refresh)
        {
            return new Picker
            {
                Title = title,
                Options = options.ToList(),
                Multiple = true,
                IsPicked = id => list().Contains(id),
                Pick = option => book.Document.Change(refresh, () =>
                {
                    if (!list().Remove(option.Id))
                    {
                        list().Add(option.Id);
                    }
                })
            };
        }

        private static bool Contains(string text, string word) => text != null && text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
