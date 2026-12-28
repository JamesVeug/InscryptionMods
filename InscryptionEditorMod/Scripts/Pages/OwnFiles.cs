using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Pages
{
    /// <summary>
    /// Picking from the files the player has put in the import folder.
    /// </summary>
    internal static class OwnFiles
    {
        public static Picker CreatePicker(string title, List<string> files, bool images, Action<string> pick)
        {
            // Only the pictures the mouse has been on are loaded, and they go when the list closes
            Dictionary<string, Texture2D> previews = new Dictionary<string, Texture2D>();
            object Preview(string path)
            {
                if (!previews.TryGetValue(path, out Texture2D texture))
                {
                    previews[path] = texture = Pictures.Load(path);
                }
                return texture;
            }

            return new Picker
            {
                Title = title,
                EmptyText = "There are no files yet. Put them in the import folder, there is a button for it on this page.",
                Options = files.Select(a => new PickerOption(a, Path.GetFileName(a), Path.GetFileName(Path.GetDirectoryName(a)),
                    images ? () => Preview(a) : (Func<object>)null)).ToList(),
                Pick = option => pick(option.Id),
                Closed = () =>
                {
                    foreach (Texture2D texture in previews.Values)
                    {
                        UnityEngine.Object.Destroy(texture);
                    }
                }
            };
        }

        public static void OpenFolder() => Open(EditorStorage.ImportFolder);

        public static void OpenModFolder()
        {
            Directory.CreateDirectory(Plugin.ModFolder);
            Open(Plugin.ModFolder);
        }

        private static void Open(string folder) => Application.OpenURL(new Uri(folder).AbsoluteUri);
    }
}
