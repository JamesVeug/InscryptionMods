using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionRegionEditor.Book;
using InscryptionRegionEditor.Painting;
using InscryptionRegionEditor.Regions;
using UnityEngine;

namespace InscryptionRegionEditor.Pages
{
    /// <summary>
    /// Picking from the files the player has put in the import folder.
    /// </summary>
    internal static class OwnFiles
    {
        public static Picker CreatePicker(RegionDocument document, string title, List<string> files, bool images, Action<string> pick)
        {
            // Only the pictures the mouse has been on are loaded, and they go when the list closes
            Dictionary<string, Texture2D> previews = new Dictionary<string, Texture2D>();
            object Preview(string path)
            {
                if (!previews.TryGetValue(path, out Texture2D texture))
                {
                    previews[path] = texture = PaintCanvas.LoadImage(path);
                }
                return texture;
            }

            return new Picker
            {
                Title = title,
                EmptyText = "There are no files yet. Put them in the import folder, there is a button for it on the Import page.",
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

        public static void OpenFolder() => Application.OpenURL(new Uri(RegionStorage.ImportFolder).AbsoluteUri);
    }
}
