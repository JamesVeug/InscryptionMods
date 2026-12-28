using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.Regions;
using InscryptionEditorMod.Testing;
using UnityEngine;

namespace InscryptionEditorMod.StarterDecks
{
    /// <summary>
    /// What a player has at the start of a run with a starter deck. The game's own code makes it, so what mods change about it counts too.
    /// </summary>
    public class NewRun
    {
        /// <summary>What the game adds to a deck, by the number of runs that were given up in the first region.</summary>
        public static readonly string[] AddedNames = { "Two hare pelts", "Opossum, hare pelt", "Opossum, Ring Worm" };

        public const string AddedHint = "Pelts for a run after one that got past the first region. The others after one or more that were given up in it";

        private const int RegionsBeforeTheLast = 3;

        public DeckInfo Deck { get; private set; }
        public List<string> Items { get; private set; }

        /// <summary>
        /// Only for the throwaway run of the editor: the run that is on the table stays as it is.
        /// </summary>
        public static NewRun Create(IEnumerable<string> cards, int runsGivenUp)
        {
            AscensionSaveData data = AscensionSaveData.Data;
            RunState table = data.currentRun;
            int given = data.numRunsSinceReachedFirstBoss;
            try
            {
                data.numRunsSinceReachedFirstBoss = runsGivenUp;
                data.NewRun(cards.Where(a => CardManager.AllCardsCopy.Exists(b => b.name == a)).Select(CardLoader.GetCardByName).ToList());
                return new NewRun { Deck = data.currentRun.playerDeck, Items = data.currentRun.consumables.ToList() };
            }
            finally
            {
                data.numRunsSinceReachedFirstBoss = given;
                data.currentRun = table;
            }
        }

        /// <summary>
        /// An encounter that a run can have in its first region, the same one for the same seed.
        /// </summary>
        public static string GetRandomFight(TestSetup setup)
        {
            List<RegionData> regions = RegionManager.AllRegionsCopy;
            List<string> fights = RunState.Run.regionOrder.Take(RegionsBeforeTheLast).Where(a => a >= 0 && a < regions.Count).Distinct().OrderBy(a => a)
                .SelectMany(a => regions[a].encounters).Where(a => a != null && a.minDifficulty <= setup.Difficulty && a.maxDifficulty >= setup.Difficulty)
                .Select(a => a.name).Distinct().ToList();
            return fights.Count == 0 ? TestOpponents.Wall : fights[new System.Random(setup.Seed).Next(fights.Count)];
        }
    }
}
