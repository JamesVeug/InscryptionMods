using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Encounters;
using InscryptionAPI.Masks;
using InscryptionAPI.Sound;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;
using JSONLoader.V2Code;
using UnityEngine;
using Mask = DiskCardGame.LeshyAnimationController.Mask;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// What a boss can be made of, and the bosses there are.
    /// </summary>
    internal static class BossCatalog
    {
        private const string SceneryFolder = "Prefabs/Environment/TableEffects";
        private const string BossSounds = "boss_";

        private static readonly Dictionary<Opponent.Type, string> OfGame = new Dictionary<Opponent.Type, string>
        {
            [Opponent.Type.ProspectorBoss] = "The Prospector",
            [Opponent.Type.AnglerBoss] = "The Angler",
            [Opponent.Type.TrapperTraderBoss] = "The Trapper and the Trader"
        };

        private static readonly Dictionary<Mask, string> MasksOfGame = new Dictionary<Mask, string>
        {
            [Mask.Prospector] = "The Prospector",
            [Mask.Angler] = "The Angler",
            [Mask.Trapper] = "The Trapper",
            [Mask.Trader] = "The Trader",
            [Mask.Woodcarver] = "The Woodcarver",
            [Mask.Doctor] = "The Mycologists"
        };

        private static readonly Dictionary<string, (string Title, string Hint)> SceneryOfGame = new Dictionary<string, (string, string)>
        {
            ["ForestTableEffects"] = ("Trees", "Around the Prospector"),
            ["HookedFishTableEffects"] = ("Fish on hooks", "Around the Angler"),
            ["KnivesTableEffects"] = ("Knives", "Around the Trapper"),
            ["CratesTableEffects"] = ("Crates", "Around the Trader"),
            ["MoonTableEffects"] = ("The moon", "In the fight against Leshy"),
            ["CannonTableEffects_Ascension"] = ("Cannons", "Around Royal"),
            ["TotemsTableEffects"] = ("Totems", "In the fight against Leshy")
        };

        private static List<string> scenery;

        #region Bosses

        /// <summary>Every boss that comes from a file, of the player or of a mod.</summary>
        public static List<BossData> GetLoaded() => OpponentManager.AllOpponents.Select(a => BossData.Get(a.Id)).Where(a => a != null).ToList();

        /// <summary>The boss of a file as the game knows it, or null.</summary>
        public static Opponent.Type? FindType(string bossName)
        {
            return OpponentManager.AllOpponents.FirstOrDefault(a => BossData.Get(a.Id)?.name == bossName)?.Id;
        }

        /// <summary>Everything that can be opened, the player's own first.</summary>
        public static List<PickerOption> GetBosses()
        {
            List<BossData> loaded = GetLoaded();
            IEnumerable<PickerOption> own = loaded.Where(a => BossStorage.IsOwnBoss(a.name)).Select(a => new PickerOption(a.name, $"{a.name} (yours)"));
            IEnumerable<PickerOption> game = OfGame.Select(a => new PickerOption(a.Key.ToString(), a.Value, BossTemplates.GetMissing(a.Key.ToString())) { Modded = false });
            IEnumerable<PickerOption> mods = loaded.Where(a => !BossStorage.IsOwnBoss(a.name)).Select(a => new PickerOption(a.name, Names.Spaced(a.name), "Make a copy of this boss") { Modded = true });
            return own.Concat(game).Concat(mods).ToList();
        }

        public static string GetName(string id) => Enum.TryParse(id, out Opponent.Type type) && OfGame.TryGetValue(type, out string name) ? name : id;

        /// <summary>The regions that have the boss at their end.</summary>
        public static List<string> GetRegions(string bossName)
        {
            Opponent.Type? type = FindType(bossName);
            return type == null ? new List<string>() : GameLists.Regions.FindAll(a => a.bosses != null && a.bosses.Contains(type.Value)).Select(a => Names.Spaced(a.name)).ToList();
        }

        #endregion

        #region Masks

        /// <summary>Those of the game, and new ones of mods.</summary>
        public static List<PickerOption> GetMasks()
        {
            IEnumerable<PickerOption> game = MasksOfGame.Select(a => new PickerOption(a.Key.ToString(), a.Value) { Modded = false });
            IEnumerable<PickerOption> mods = MaskManager.CustomMasks.Where(a => !a.Override).GroupBy(a => a.ToString()).Select(a => new PickerOption(a.Key, Names.Spaced(a.First().Name)) { Modded = true });
            return game.Concat(mods).ToList();
        }

        public static string GetMaskName(string id)
        {
            if (Enum.TryParse(id, out Mask mask) && MasksOfGame.TryGetValue(mask, out string title))
            {
                return title;
            }
            return Names.Spaced(Names.WithoutGuid(id)) + (MaskData.FindMask(id) == null ? " (missing)" : "");
        }

        #endregion

        #region Scenery

        public static List<PickerOption> GetScenery()
        {
            scenery ??= Resources.LoadAll<GameObject>(SceneryFolder).Select(a => a.name).Distinct().ToList();
            return scenery.OrderBy(a => !SceneryOfGame.ContainsKey(a)).Select(a => new PickerOption(a, GetSceneryName(a), SceneryOfGame.TryGetValue(a, out (string, string Hint) found) ? found.Hint : null)).ToList();
        }

        public static string GetSceneryName(string id)
        {
            return SceneryOfGame.TryGetValue(id, out (string Title, string) found) ? found.Title : Names.Spaced(id.Replace("TableEffects", "")) + (BossLook.HasScenery(id) ? "" : " (missing)");
        }

        #endregion

        #region Sounds

        /// <summary>The loops of the game, those of bosses first.</summary>
        public static List<PickerOption> GetSounds()
        {
            return AudioController.Instance.Loops.Where(a => a != null && !a.name.StartsWith(JLPlugin.Plugin.PluginGuid)).Select(a => a.name).Distinct()
                .OrderByDescending(a => a.StartsWith(BossSounds)).ThenBy(a => a).Select(a => new PickerOption(a, GetSoundName(a), a)).ToList();
        }

        /// <summary>The player's own, by their full path.</summary>
        public static List<PickerOption> GetOwnSounds()
        {
            return EditorStorage.GetFiles(BossStorage.Folder).Where(IsSound).Select(a => new PickerOption(a, $"{Path.GetFileName(a)} (yours)")).ToList();
        }

        public static bool IsSound(string path) => SoundManager.AudioTypes.ContainsKey(Path.GetExtension(path).ToLowerInvariant());

        public static string GetSoundName(string sound) => IsSound(sound) ? sound : Names.Spaced(sound);

        #endregion
    }
}
