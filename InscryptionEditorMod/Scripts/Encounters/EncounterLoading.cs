using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Encounters;
using InscryptionAPI.Regions;
using InscryptionEditorMod.Editing;
using TinyJson;
using UnityEngine;
using EncounterData = JLPlugin.Data.EncounterData;

namespace InscryptionEditorMod.Encounters
{
    /// <summary>
    /// Puts encounters of files in the game while it runs, as often as they change. JSONLoader only loads them once, when the game starts.
    /// </summary>
    internal static class EncounterLoading
    {
        /// <summary>
        /// An encounter as it would be in a file.
        /// </summary>
        public static EncounterData.EncounterInfo FromEncounter(EncounterBlueprintData encounter)
        {
            EncounterData.EncounterInfo data = new EncounterData.EncounterInfo();
            EncounterData.Process(encounter, data, false, GetLogPath(encounter.name));

            // Some of the game's own are also in a region that is only there to test, which no run goes to
            data.regions?.RemoveAll(a => !GameLists.Regions.Exists(b => b.name == a));

            List<EncounterBlueprintData.CardBlueprint> cards = encounter.turns.Where(a => a != null).SelectMany(a => a).ToList();
            foreach ((EncounterData.TurnCardInfo card, EncounterBlueprintData.CardBlueprint original) in data.turns.SelectMany(a => a.cardInfo).Zip(cards, (a, b) => (a, b)))
            {
                if (!original.difficultyReplace)
                {
                    card.difficultyReplacement = null;
                    card.difficultyReq = 0;
                    LimitDifficulty(card, original.DifficultyRange);
                }
            }
            return data;
        }

        /// <summary>
        /// A file can't say from and up to which difficulty a card comes. A replacement can do one of the two: nothing that becomes the card, or a card that becomes nothing.
        /// </summary>
        private static void LimitDifficulty(EncounterData.TurnCardInfo card, Vector2 range)
        {
            if (range.x > EncounterDocument.MinDifficulty)
            {
                card.difficultyReplacement = card.card;
                card.card = null;
                card.difficultyReq = (int)range.x;
            }
            else if (range.y < EncounterDocument.MaxDifficulty)
            {
                card.difficultyReq = (int)range.y + 1;
            }
        }

        /// <summary>
        /// Leaves out the replacement that a card does not have. JSONLoader takes any text there for one, also an empty text: then the card is left out from that difficulty on.
        /// </summary>
        public static EncounterData.EncounterInfo ToFile(EncounterData.EncounterInfo data)
        {
            EncounterData.EncounterInfo file = JsonFile.Copy(data);
            foreach (EncounterData.TurnCardInfo card in file.turns.SelectMany(a => a.cardInfo).Where(a => string.IsNullOrEmpty(a.difficultyReplacement)))
            {
                card.difficultyReplacement = card.difficultyReq > 0 ? string.Empty : null;
            }
            return file;
        }

        /// <summary>
        /// Makes the encounter without adding it to the game or to a region.
        /// </summary>
        /// <param name="data">As it is in a file.</param>
        public static EncounterBlueprintData Create(EncounterData.EncounterInfo data)
        {
            EncounterBlueprintData encounter = EncounterManager.New(data.name, false);
            List<string> regions = data.regions;
            data.regions = null;
            EncounterData.Process(encounter, data, true, GetLogPath(data.name));
            data.regions = regions;

            // JSONLoader leaves an empty place for a card of a mod that is not installed, and the game stops at that
            encounter.randomReplacementCards.RemoveAll(a => a == null);
            return encounter;
        }

        /// <summary>
        /// Adds the encounter of a file to the game and to its regions, or replaces it if it is there already.
        /// </summary>
        public static EncounterBlueprintData Register(string path)
        {
            // JSONLoader's own reader, so this is the encounter that players get
            EncounterData.EncounterInfo data = path.FromFilePath<EncounterData.EncounterInfo>();
            EncounterBlueprintData encounter = Create(data);
            int index = EncounterManager.NewEncounters.ToList().FindIndex(a => a.name == data.name);
            if (index < 0)
            {
                EncounterManager.Add(encounter);
            }
            else
            {
                EncounterManager.NewEncounters[index] = encounter;
            }
            encounter = EncounterManager.AllEncountersCopy.Find(a => a.name == data.name);
            SetRegions(encounter, data.regions ?? new List<string>());
            return encounter;
        }

        /// <summary>
        /// Takes an encounter out of the game and its regions. One of the game itself stays.
        /// </summary>
        public static void Unregister(string name)
        {
            EncounterBlueprintData encounter = EncounterManager.NewEncounters.FirstOrDefault(a => a.name == name);
            if (encounter != null)
            {
                SetRegions(encounter, new List<string>());
                EncounterManager.NewEncounters.Remove(encounter);
            }
        }

        /// <summary>
        /// JSONLoader changes the regions before the API makes its copies of them. By now there are both, and the API can always make new copies.
        /// </summary>
        private static void SetRegions(EncounterBlueprintData encounter, List<string> names)
        {
            foreach (RegionData region in RegionManager.BaseGameRegions.Concat(RegionManager.NewRegions.Select(a => a.Region)).Concat(RegionManager.AllRegionsCopy).Distinct())
            {
                region.encounters ??= new List<EncounterBlueprintData>();
                region.encounters.RemoveAll(a => a != null && a.name == encounter.name);
                if (names.Contains(region.name))
                {
                    region.encounters.Add(encounter);
                }
            }
        }

        /// <summary>JSONLoader cuts its own folder off the path that it names in the log, so it has to start with that.</summary>
        private static string GetLogPath(string name) => Path.Combine(JLPlugin.Plugin.BepInExDirectory, name);
    }
}
