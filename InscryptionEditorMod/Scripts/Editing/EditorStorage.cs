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
        /// The names of all files in a folder that end like this, without that end. Asking for every name of the game whether it has a file would take long.
        /// </summary>
        public static IEnumerable<string> GetNames(string folder, string suffix)
        {
            string[] files = Directory.Exists(folder) ? Directory.GetFiles(folder, "*" + suffix) : new string[0];
            return files.Select(a => Path.GetFileName(a)).Select(a => a.Substring(0, a.Length - suffix.Length));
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
        /// The path of a file that a mod has next to its .jldr2 file. JSONLoader looks up any other by its name in the folders of all mods.
        /// </summary>
        public static string FindNextTo(string directory, string file)
        {
            // A mistake in a file can leave line breaks or quotes in the name, and Path.Combine stops at those
            if (string.IsNullOrEmpty(file) || file.StartsWith("base64:") || file.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                return file;
            }
            string path = Path.Combine(directory, file);
            return File.Exists(path) ? path : file;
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
