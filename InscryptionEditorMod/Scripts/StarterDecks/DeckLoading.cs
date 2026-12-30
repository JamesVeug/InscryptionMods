using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Ascension;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;
using TinyJson;
using StarterDeckData = JLPlugin.Data.StarterDeckList.StarterDeckInfo;

namespace InscryptionEditorMod.StarterDecks
{
    /// <summary>
    /// Puts starter decks of files in the game while it runs, as often as they change. JSONLoader only loads them once, when the game starts.
    /// </summary>
    internal static class DeckLoading
    {
        /// <summary>
        /// The name of a deck in the game and in the save.
        /// </summary>
        public static string GetFullName(string name) => $"{JLPlugin.Plugin.PluginGuid}_{name}";

        /// <summary>
        /// The decks in a file. JSONLoader exports a single deck without the list around it: that becomes a list with one deck.
        /// </summary>
        public static StarterDeckData[] FromFile(string path)
        {
            StarterDeckData[] decks = JsonFile.Read<StarterDeckList>(path).decks;
            if (decks != null)
            {
                return decks;
            }
            StarterDeckData deck = JsonFile.Read<StarterDeckData>(path);
            return string.IsNullOrEmpty(deck.name) ? new StarterDeckData[0] : new[] { deck };
        }

        /// <summary>
        /// A deck as it would be in a file. Its icon is left out, because that is a file of its own.
        /// </summary>
        /// <param name="name">Its title goes for its name, because players see nothing else.</param>
        public static StarterDeckData FromDeck(StarterDeckManager.FullStarterDeck deck, string name)
        {
            return new StarterDeckData { name = name, cards = deck.CardNames.ToArray(), unlockLevel = GetUnlockLevel(deck) };
        }

        /// <summary>
        /// The game keeps the levels of its own decks in another list. The API has -1 for those.
        /// </summary>
        private static int GetUnlockLevel(StarterDeckManager.FullStarterDeck deck)
        {
            return deck.UnlockLevel >= 0
                ? deck.UnlockLevel
                : Math.Max(0, Enumerable.Range(0, AscensionUnlockSchedule.MAX_CHALLENGE_LEVEL + 1).ToList().FindIndex(a => AscensionUnlockSchedule.StarterDeckIsUnlockedForLevel(deck.Info.name, a)));
        }

        /// <summary>
        /// Adds the decks of a file to the game, or replaces those that are there already.
        /// </summary>
        public static void Register(string path)
        {
            string directory = Path.GetDirectoryName(path);

            // JSONLoader's own reader, so these are the decks that players get
            foreach (StarterDeckData data in path.FromFilePath<StarterDeckList>().decks)
            {
                List<StarterDeckManager.FullStarterDeck> known = StarterDeckManager.NewDecks.ToList();
                int index = known.FindIndex(a => a.Info.name == GetFullName(data.name));
                StarterDeckManager.FullStarterDeck deck = StarterDeckManager.New(JLPlugin.Plugin.PluginGuid, data.name, EditorStorage.FindNextTo(directory, data.iconTexture), data.cards, data.unlockLevel);
                if (index >= 0)
                {
                    StarterDeckManager.NewDecks.Remove(deck);
                    StarterDeckManager.NewDecks[index] = deck;
                }
            }
        }
    }
}
