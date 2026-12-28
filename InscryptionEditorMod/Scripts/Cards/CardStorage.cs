using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionAPI.Card;
using InscryptionEditorMod.Editing;
using JSONLoader.Data.TalkingCards;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// The folder with the player's cards. They are all in one, because a mod can have many.
    /// </summary>
    public static class CardStorage
    {
        // JSONLoader takes a file for something else if it ends in words like "_deck" or "_item", which a card can have in its name
        private const string FileSuffix = "_card.jldr2";
        private const string TalkSuffix = "_talk.jldr2";

        public static string Folder => Path.Combine(Plugin.ModFolder, "Cards");

        /// <summary>For a card that is tried without saving it.</summary>
        public static string TestFolder => Path.Combine(UnityEngine.Application.temporaryCachePath, "EditorTest");

        public static string GetFilePath(string cardName) => GetFilePath(Folder, cardName);

        public static string GetFilePath(string folder, string cardName) => Path.Combine(folder, cardName + FileSuffix);

        #region Talking cards

        public static string GetTalkFilePath(string folder, string cardName) => Path.Combine(folder, cardName + TalkSuffix);

        /// <summary>
        /// The files that make a card talk. They can have any name, but the usual one comes first.
        /// </summary>
        public static List<string> FindTalkFiles(string folder, string cardName)
        {
            if (!Directory.Exists(folder))
            {
                return new List<string>();
            }
            return Directory.GetFiles(folder, "*" + TalkSuffix).Where(a => GetTalkingCard(a) == cardName)
                .OrderByDescending(a => EditorStorage.IsSameFile(a, GetTalkFilePath(folder, cardName))).ToList();
        }

        /// <summary>
        /// For a card without such a file. One of another card can have its usual name.
        /// </summary>
        public static string GetFreeTalkFilePath(string cardName)
        {
            string path = GetTalkFilePath(Folder, cardName);
            for (int i = 2; File.Exists(path); i++)
            {
                path = GetTalkFilePath(Folder, cardName + i);
            }
            return path;
        }

        private static string GetTalkingCard(string path)
        {
            try
            {
                return TalkingJSONData.FromFile(path)?.cardName;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not read {Path.GetFileName(path)}: {e.Message}");
                return null;
            }
        }

        #endregion

        public static bool IsOwnCard(string cardName) => File.Exists(GetFilePath(cardName));

        /// <summary>
        /// The mod's prefix, and only letters and numbers after it: other cards and files refer to a card by this name.
        /// </summary>
        public static string ToValidName(string text, string prefix)
        {
            string name = new string(text.Where(a => a < 128 && (char.IsLetterOrDigit(a) || a == '_')).ToArray());
            string start = prefix + "_";
            return name.StartsWith(start, StringComparison.OrdinalIgnoreCase) ? start + name.Substring(start.Length) : start + name;
        }

        /// <returns>What is wrong with the name, or null if a new card can have it.</returns>
        public static string CheckNewName(string cardName, string prefix)
        {
            if (cardName.Length <= prefix.Length + 1)
            {
                return "A card needs a name with letters or numbers";
            }
            return IsFree(cardName) ? null : $"There is already a card called {cardName}";
        }

        public static string GetFreeName(string wanted, string prefix)
        {
            string start = ToValidName(wanted, prefix);
            string name = start;
            for (int i = 2; !IsFree(name); i++)
            {
                name = start + i;
            }
            return name;
        }

        private static bool IsFree(string cardName)
        {
            return !IsOwnCard(cardName) && !CardManager.AllCardsCopy.Exists(a => string.Equals(a.name, cardName, StringComparison.OrdinalIgnoreCase));
        }
    }
}
