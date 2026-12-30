using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionAPI.Masks;
using InscryptionEditorMod.Editing;
using JSONLoader.V2Code;

namespace InscryptionEditorMod.Masks
{
    /// <summary>
    /// The folder with the player's masks. They are all in one, like the cards.
    /// </summary>
    public static class MaskStorage
    {
        public static string Folder => Path.Combine(Plugin.ModFolder, "Masks");

        public static string GetFilePath(string name) => GetFilePath(Folder, name);

        public static string GetFilePath(string folder, string name) => Path.Combine(folder, name + MaskData.FileSuffix);

        public static bool IsOwnMask(string name) => File.Exists(GetFilePath(name));

        public static List<string> GetOwnNames()
        {
            return Directory.Exists(Folder)
                ? Directory.GetFiles(Folder, "*" + MaskData.FileSuffix).Select(Path.GetFileName).Select(a => a.Substring(0, a.Length - MaskData.FileSuffix.Length)).OrderBy(a => a).ToList()
                : new List<string>();
        }

        /// <returns>What is wrong with the name, or null if a new mask can have it.</returns>
        public static string CheckNewName(string name)
        {
            if (name.Length <= Plugin.ModPrefix.Length + 1)
            {
                return "A mask needs a name with letters or numbers";
            }
            return IsFree(name) ? null : $"There is already a mask called {name}";
        }

        public static string GetFreeName(string wanted)
        {
            string start = Names.WithPrefix(wanted, Plugin.ModPrefix);
            string name = start;
            for (int i = 2; !IsFree(name); i++)
            {
                name = start + i;
            }
            return name;
        }

        private static bool IsFree(string name)
        {
            return !IsOwnMask(name) && !MaskManager.CustomMasks.Exists(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
        }
    }
}
