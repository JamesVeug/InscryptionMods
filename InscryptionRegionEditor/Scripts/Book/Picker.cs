using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace InscryptionRegionEditor.Book
{
    /// <summary>
    /// Something that can be picked from a list.
    /// </summary>
    public class PickerOption
    {
        /// <summary>What is saved in the region.</summary>
        public string Id;
        public string Label;
        public string Hint;

        /// <summary>A Texture2D, a Sprite or a prefab to show while the mouse is on the option.</summary>
        public Func<object> Preview;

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

        public string Search = string.Empty;
        public int Page;

        public bool HasPreview => Options.Any(a => a.Preview != null);

        public List<PickerOption> GetVisible()
        {
            string[] words = Search.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return Options.Where(a => words.All(b => Contains(a.Label, b) || Contains(a.Id, b))).ToList();
        }

        /// <summary>
        /// Picks names for a list of the region, one undo step for each.
        /// </summary>
        public static Picker ForList(EditorBook book, string title, IEnumerable<PickerOption> options, Func<List<string>> list, Regions.Refresh refresh)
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
