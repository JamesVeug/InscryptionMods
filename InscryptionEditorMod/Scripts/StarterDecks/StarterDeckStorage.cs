using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionAPI.Ascension;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;

namespace InscryptionEditorMod.StarterDecks
{
    /// <summary>
    /// The folder with the player's starter decks, one file for each, and the decks that the game has.
    /// </summary>
    public static class StarterDeckStorage
    {
        private const string FileSuffix = "_deck.jldr2";

        public static string Folder => Path.Combine(Plugin.ModFolder, "StarterDecks");

        public static string GetFilePath(string deckName) => Path.Combine(Folder, deckName + FileSuffix);

        public static bool IsOwnDeck(string deckName) => File.Exists(GetFilePath(deckName));

        /// <summary>
        /// Every deck on the start screen, the player's own first. Those go by the name in their file, the others by their name in the game.
        /// </summary>
        public static List<PickerOption> GetOptions()
        {
            List<string> own = Directory.Exists(Folder)
                ? Directory.GetFiles(Folder, "*" + FileSuffix).Select(Path.GetFileName).Select(a => a.Substring(0, a.Length - FileSuffix.Length)).OrderBy(a => a).ToList()
                : new List<string>();
            IEnumerable<PickerOption> others = StarterDeckManager.AllStarterDecks.Where(a => !own.Contains(ToFileName(a.Info.name)))
                .Select(a => new PickerOption(a.Info.name, GetTitle(a), "Make a copy of this deck", () => a.Info.iconSprite));
            return own.Select(a =>
            {
                StarterDeckManager.FullStarterDeck deck = Find(a);
                return new PickerOption(a, (deck == null ? a : GetTitle(deck)) + " (yours)", a, () => deck?.Info.iconSprite);
            }).Concat(others).ToList();
        }

        /// <param name="name">In the game, or in a file of the player's.</param>
        /// <returns>Null if the game does not have it.</returns>
        public static StarterDeckManager.FullStarterDeck Find(string name)
        {
            return StarterDeckManager.AllStarterDecks.Find(a => a.Info.name == StarterDeckList.GetFullName(name)) ?? StarterDeckManager.AllStarterDecks.Find(a => a.Info.name == name);
        }

        /// <summary>
        /// The decks of the game have no title, only a name like "FreeReptiles".
        /// </summary>
        public static string GetTitle(StarterDeckManager.FullStarterDeck deck) => string.IsNullOrEmpty(deck.Info.title) ? Names.Spaced(ToFileName(deck.Info.name)) : deck.Info.title;

        /// <summary>
        /// The name of a deck without what JSONLoader puts in front of it.
        /// </summary>
        private static string ToFileName(string fullName)
        {
            string start = StarterDeckList.GetFullName(string.Empty);
            return fullName.StartsWith(start) ? fullName.Substring(start.Length) : fullName;
        }

        /// <returns>What is wrong with the name, or null if a new deck can have it.</returns>
        public static string CheckNewName(string deckName)
        {
            if (deckName.Length <= Plugin.ModPrefix.Length + 1)
            {
                return "A deck needs a name with letters or numbers";
            }
            return IsFree(deckName) ? null : $"There is already a deck called {deckName}";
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

        private static bool IsFree(string deckName)
        {
            return !IsOwnDeck(deckName) && !StarterDeckManager.AllStarterDecks.Exists(a => string.Equals(a.Info.name, StarterDeckList.GetFullName(deckName), StringComparison.OrdinalIgnoreCase));
        }
    }
}
