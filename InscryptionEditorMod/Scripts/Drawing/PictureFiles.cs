using System;
using System.IO;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;

namespace InscryptionEditorMod.Drawing
{
    /// <summary>
    /// The list to pick a picture from that the player has put in the import folder.
    /// </summary>
    public static class PictureFiles
    {
        /// <param name="folder">The one with the document's own pictures.</param>
        /// <param name="load">Loads the picked file, or gives null if it is not an image.</param>
        /// <param name="current">The picture there is now, which can be taken away again. Null if there is none.</param>
        /// <param name="set">Gets null for none.</param>
        public static void Show(EditorBook book, string title, string folder, Func<string, EditorPicture> load, EditorPicture current, Action<EditorPicture> set)
        {
            Picker picker = OwnFiles.CreatePicker(title, EditorStorage.GetImages(folder), true, path =>
            {
                EditorPicture picture = load(path);
                if (picture == null)
                {
                    book.Notify($"{Path.GetFileName(path)} is not a picture");
                    return;
                }
                set(picture);
                book.Rebuild();
            });

            if (current != null)
            {
                Action<PickerOption> pick = picker.Pick;
                picker.Options.Insert(0, new PickerOption(string.Empty, "None"));
                picker.Pick = option =>
                {
                    if (option.Id.Length > 0)
                    {
                        pick(option);
                        return;
                    }
                    set(null);
                    book.Rebuild();
                };
            }
            book.Show(picker);
        }
    }
}
