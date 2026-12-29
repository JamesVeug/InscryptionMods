using System;
using System.IO;
using System.Linq;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// The folder with the player's bosses. Their pictures and sounds are next to them.
    /// </summary>
    public static class BossStorage
    {
        public static string Folder => Path.Combine(Plugin.ModFolder, "Bosses");

        /// <summary>For a boss that is tried without saving it.</summary>
        public static string TestFolder => Path.Combine(UnityEngine.Application.temporaryCachePath, "EditorTest");

        public static string GetFilePath(string bossName) => GetFilePath(Folder, bossName);

        public static string GetFilePath(string folder, string bossName) => Path.Combine(folder, bossName + BossData.FileSuffix);

        public static bool IsOwnBoss(string bossName) => File.Exists(GetFilePath(bossName));

        public static string ToValidName(string text) => Names.WithPrefix(text, Plugin.ModPrefix);

        /// <returns>What is wrong with the name, or null if a new boss can have it.</returns>
        public static string CheckNewName(string bossName)
        {
            if (bossName.Length <= Plugin.ModPrefix.Length + 1)
            {
                return "A boss needs a name with letters or numbers";
            }
            return IsFree(bossName) ? null : $"There is already a boss called {bossName}";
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

        private static bool IsFree(string bossName)
        {
            return !IsOwnBoss(bossName) && !BossCatalog.GetLoaded().Any(a => string.Equals(a.name, bossName, StringComparison.OrdinalIgnoreCase));
        }
    }
}
