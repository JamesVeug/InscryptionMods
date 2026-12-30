using System;
using System.Linq;
using System.Text.RegularExpressions;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.Guid;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// Turns the names used in files into something to read.
    /// </summary>
    internal static class Names
    {
        /// <summary>
        /// What files call a value of the game or of a mod.
        /// </summary>
        public static string OfEnum<T>(T value) where T : unmanaged, Enum
        {
            return !Enum.IsDefined(typeof(T), value) && GuidManager.TryGetGuidAndKeyEnumValue(value, out string guid, out string name) ? $"{guid}_{name}" : value.ToString();
        }

        /// <summary>
        /// Values that a mod added are saved as the mod's GUID, an underscore and the name.
        /// </summary>
        public static string WithoutGuid(string id)
        {
            int dot = id.LastIndexOf('.');
            int underscore = id.IndexOf('_', dot + 1);
            return dot >= 0 && underscore >= 0 ? id.Substring(underscore + 1) : id;
        }

        /// <summary>
        /// "BirdFlock" and "PineTree_1" become "Bird Flock" and "Pine Tree 1".
        /// </summary>
        public static string Spaced(string id) => Regex.Replace(id.Replace('_', ' '), "(?<=[a-z])(?=[A-Z])", " ");

        /// <summary>
        /// The prefix, and only letters and numbers after it: a name for something that other files and the save refer to.
        /// </summary>
        public static string WithPrefix(string text, string prefix)
        {
            string name = new string(text.Where(a => a < 128 && (char.IsLetterOrDigit(a) || a == '_')).ToArray());
            string start = prefix + "_";
            return name.StartsWith(start, StringComparison.OrdinalIgnoreCase) ? start + name.Substring(start.Length) : start + name;
        }

        public static string OfCard(string id)
        {
            CardInfo card = CardManager.AllCardsCopy.FirstOrDefault(a => a.name == id);
            return card == null ? $"{id} (missing)" : GameLists.GetCardName(card);
        }
    }
}
