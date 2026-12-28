using System;
using System.IO;
using System.Linq;
using InscryptionAPI.Encounters;

namespace InscryptionEditorMod.Encounters
{
    /// <summary>
    /// The folder with the player's encounters.
    /// </summary>
    public static class EncounterStorage
    {
        private const string FileSuffix = "_encounter.jldr2";

        public static string Folder => Path.Combine(Plugin.ModFolder, "Encounters");

        /// <summary>For an encounter that is tried without saving it.</summary>
        public static string TestFolder => Path.Combine(UnityEngine.Application.temporaryCachePath, "EditorTest");

        public static string GetFilePath(string encounterName) => GetFilePath(Folder, encounterName);

        public static string GetFilePath(string folder, string encounterName) => Path.Combine(folder, encounterName + FileSuffix);

        public static bool IsOwnEncounter(string encounterName) => File.Exists(GetFilePath(encounterName));

        /// <summary>
        /// The mod's prefix, and only letters and numbers after it: regions refer to an encounter by this name.
        /// </summary>
        public static string ToValidName(string text)
        {
            string name = new string(text.Where(a => a < 128 && (char.IsLetterOrDigit(a) || a == '_')).ToArray());
            string start = Plugin.ModPrefix + "_";
            return name.StartsWith(start, StringComparison.OrdinalIgnoreCase) ? start + name.Substring(start.Length) : start + name;
        }

        /// <returns>What is wrong with the name, or null if a new encounter can have it.</returns>
        public static string CheckNewName(string encounterName)
        {
            if (encounterName.Length <= Plugin.ModPrefix.Length + 1)
            {
                return "An encounter needs a name with letters or numbers";
            }
            return IsFree(encounterName) ? null : $"There is already an encounter called {encounterName}";
        }

        public static string GetFreeName(string wanted)
        {
            string start = ToValidName(wanted);
            string name = start;
            for (int i = 2; !IsFree(name); i++)
            {
                name = start + i;
            }
            return name;
        }

        private static bool IsFree(string encounterName)
        {
            return !IsOwnEncounter(encounterName) && !EncounterManager.AllEncountersCopy.Exists(a => string.Equals(a.name, encounterName, StringComparison.OrdinalIgnoreCase));
        }
    }
}
