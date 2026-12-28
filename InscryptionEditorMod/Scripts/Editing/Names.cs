using System.Linq;
using System.Text.RegularExpressions;
using DiskCardGame;
using InscryptionAPI.Card;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// Turns the names used in files into something to read.
    /// </summary>
    internal static class Names
    {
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

        public static string OfProp(string prop) => Spaced(prop.Substring(prop.LastIndexOf('/') + 1));

        public static string OfCard(string id)
        {
            CardInfo card = CardManager.AllCardsCopy.FirstOrDefault(a => a.name == id);
            return card == null ? $"{id} (missing)" : GameLists.GetCardName(card);
        }
    }
}
