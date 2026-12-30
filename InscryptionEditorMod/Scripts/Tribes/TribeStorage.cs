using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionAPI.Card;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Tribes
{
    /// <summary>
    /// The folder with the player's tribes. They are all in one, like the cards.
    /// </summary>
    public static class TribeStorage
    {
        private const string FileSuffix = "_tribe.jldr2";

        public static string Folder => Path.Combine(Plugin.ModFolder, "Tribes");

        /// <summary>What cards and other files call a tribe.</summary>
        public static string GetId(string guid, string name) => $"{guid}_{name}";

        public static string GetFilePath(string id) => GetFilePath(Folder, id);

        public static string GetFilePath(string folder, string id) => Path.Combine(folder, id + FileSuffix);

        public static bool IsOwnTribe(string id) => File.Exists(GetFilePath(id));

        public static IEnumerable<string> GetOwnIds() => EditorStorage.GetNames(Folder, FileSuffix);

        /// <summary>
        /// The mod's prefix, and only letters and numbers after it: JSONLoader takes everything after the last underscore or dot for the name.
        /// </summary>
        public static string ToValidId(string text, string prefix)
        {
            string start = prefix + "_";
            string name = text.StartsWith(start, StringComparison.OrdinalIgnoreCase) ? text.Substring(start.Length) : text;
            return start + new string(name.Where(a => a < 128 && char.IsLetterOrDigit(a)).ToArray());
        }

        /// <returns>What is wrong with the id, or null if a new tribe can have it.</returns>
        public static string CheckNewId(string id, string prefix)
        {
            if (id.Length <= prefix.Length + 1)
            {
                return "A tribe needs a name with letters or numbers";
            }
            return IsFree(id) ? null : $"There is already a tribe called {id}";
        }

        public static string GetFreeId(string wanted, string prefix)
        {
            string start = ToValidId(wanted, prefix);
            string id = start;
            for (int i = 2; !IsFree(id); i++)
            {
                id = start + i;
            }
            return id;
        }

        private static bool IsFree(string id)
        {
            return !IsOwnTribe(id) && !TribeManager.NewTribes.Any(a => string.Equals(GetId(a.guid, a.name), id, StringComparison.OrdinalIgnoreCase));
        }
    }
}
