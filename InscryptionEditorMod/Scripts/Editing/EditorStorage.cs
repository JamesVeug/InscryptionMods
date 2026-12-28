using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// The player's own mod folder, and the one in it for the images and AssetBundles they want to use.
    /// </summary>
    public static class EditorStorage
    {
        private static readonly string[] ImageExtensions = { ".png", ".jpg", ".jpeg" };

        public static string ImportFolder
        {
            get
            {
                string path = Path.Combine(Plugin.ModFolder, "Import");
                Directory.CreateDirectory(path);
                return path;
            }
        }

        /// <summary>
        /// Without the characters that a file or folder can't have in its name.
        /// </summary>
        public static string ToFileName(string text)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            return new string(text.Where(a => !invalid.Contains(a)).ToArray()).Trim().TrimEnd('.');
        }

        public static bool IsImage(string path) => ImageExtensions.Contains(Path.GetExtension(path).ToLowerInvariant());

        public static bool IsSameFile(string a, string b)
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Everything in the import folder, and what is in the folder of the document itself.
        /// </summary>
        public static IEnumerable<string> GetFiles(string ownFolder)
        {
            IEnumerable<string> files = Directory.GetFiles(ImportFolder, "*", SearchOption.AllDirectories);
            return Directory.Exists(ownFolder) ? files.Concat(Directory.GetFiles(ownFolder)) : files;
        }

        public static List<string> GetImages(string ownFolder) => GetFiles(ownFolder).Where(IsImage).ToList();
    }
}
