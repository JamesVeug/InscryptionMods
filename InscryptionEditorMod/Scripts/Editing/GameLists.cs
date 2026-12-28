using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.Encounters;
using InscryptionAPI.Regions;
using InscryptionEditorMod.Book;
using UnityEngine;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// What the game and the installed mods have to pick from. The ids are the names that JSONLoader's files use.
    /// </summary>
    public static class GameLists
    {
        // Part of the game's files, but not a region a run can go to
        private const string TestRegion = "!TEST_PART3";

        private static List<PickerOption> sigils;
        private static List<PickerOption> specialAbilities;
        private static List<PickerOption> statIcons;
        private static List<PickerOption> appearances;

        /// <summary>Every region of the game and of mods.</summary>
        public static List<RegionData> Regions => RegionManager.AllRegionsCopy.FindAll(a => a.name != TestRegion);

        #region Cards

        public static List<PickerOption> GetCards() => GetCards(_ => true);

        /// <summary>Cards that a player can have in the deck.</summary>
        public static List<PickerOption> GetDeckCards() => GetCards(a => !a.HasTrait(Trait.Terrain));

        public static List<PickerOption> GetTerrainCards() => GetCards(a => a.HasTrait(Trait.Terrain));

        private static List<PickerOption> GetCards(Predicate<CardInfo> filter)
        {
            // Cards can share a name, so those also show what tells them apart
            return CardManager.AllCardsCopy.FindAll(filter).GroupBy(GetCardName).OrderBy(a => a.Key)
                .SelectMany(a => a.Select(b => new PickerOption(b.name, a.Count() == 1 ? a.Key : $"{a.Key} ({b.name})", b.name, () => b.portraitTex))).ToList();
        }

        public static string GetCardName(CardInfo card) => string.IsNullOrEmpty(card.DisplayedNameEnglish) ? card.name : card.DisplayedNameEnglish;

        #endregion

        #region On cards

        public static List<PickerOption> GetSigils()
        {
            return sigils ??= AbilityManager.AllAbilities.Where(a => a.Info != null && a.Id != Ability.None && a.Id != Ability.NUM_ABILITIES)
                .Select(a => new PickerOption(Id(a.Id), GetSigilName(a.Info), $"Power {a.Info.powerLevel}", () => AbilitiesUtil.LoadAbilityIcon(a.Id.ToString()))
                {
                    Details = GetSigilDescription(a.Info),
                    Modded = IsModded(a.Id)
                })
                .GroupBy(a => a.Id).Select(a => a.First()).OrderBy(a => a.Label).ToList();
        }

        private static string GetSigilName(AbilityInfo sigil) => string.IsNullOrEmpty(sigil.rulebookName) ? Names.Spaced(sigil.name) : sigil.rulebookName;

        private static string GetSigilDescription(AbilityInfo sigil)
        {
            return string.IsNullOrEmpty(sigil.rulebookDescription) ? "The rulebook says nothing about it." : WithoutCreature(sigil.rulebookDescription);
        }

        /// <summary>The game puts the name of a card in this place.</summary>
        private static string WithoutCreature(string text)
        {
            text = text.Replace("[creature]", "this card");
            return text.Length == 0 ? text : char.ToUpper(text[0]) + text.Substring(1);
        }

        /// <summary>
        /// Makes these lists again, after a sigil has been added or changed.
        /// </summary>
        public static void ForgetSigils() => sigils = specialAbilities = statIcons = null;

        /// <summary>What a card does without showing a sigil for it.</summary>
        public static List<PickerOption> GetSpecialAbilities()
        {
            return specialAbilities ??= SpecialTriggeredAbilityManager.AllSpecialTriggers.Where(a => a.AbilityBehaviour != null && a.Id != SpecialTriggeredAbility.None)
                .Select(a => a.Id).Distinct().Select(a => new PickerOption(Id(a), Names.Spaced(Names.WithoutGuid(Id(a))), Id(a)) { Modded = IsModded(a) }).OrderBy(a => a.Label).ToList();
        }

        public static List<PickerOption> GetStatIcons()
        {
            return statIcons ??= StatIconManager.AllStatIcons.Where(a => a.Info != null && a.Id != SpecialStatIcon.None)
                .Select(a => new PickerOption(Id(a.Id), string.IsNullOrEmpty(a.Info.rulebookName) ? Names.Spaced(Names.WithoutGuid(Id(a.Id))) : a.Info.rulebookName, null, () => a.Info.iconGraphic)
                {
                    Details = WithoutCreature(a.Info.rulebookDescription ?? string.Empty)
                }).OrderBy(a => a.Label).ToList();
        }

        /// <summary>The special ability that gives the number for a stat icon, or null.</summary>
        public static string GetAbilityOfStatIcon(string statIcon)
        {
            StatIconManager.FullStatIcon found = StatIconManager.AllStatIcons.Find(a => a.Id != SpecialStatIcon.None && Id(a.Id) == statIcon);
            return found == null || found.AbilityId == SpecialTriggeredAbility.None ? null : Id(found.AbilityId);
        }

        public static List<PickerOption> GetAppearances()
        {
            return appearances ??= CardAppearanceBehaviourManager.AllAppearances.Where(a => a.AppearanceBehaviour != null)
                .Select(a => Id(a.Id)).Distinct().Select(a => new PickerOption(a, Names.Spaced(Names.WithoutGuid(a)), a)).OrderBy(a => a.Label).ToList();
        }

        public static List<PickerOption> GetTribes()
        {
            return ((Tribe[])Enum.GetValues(typeof(Tribe))).Where(a => a != Tribe.None && a != Tribe.NUM_TRIBES)
                .Concat(TribeManager.NewTribesTypes)
                .Distinct()
                .Select(a => new PickerOption(Id(a), KindTexts.GetName(a, IsModded(a)), Id(a), () => KindTexts.GetIcon(a, IsModded(a))) { Details = KindTexts.Describe(a, IsModded(a)) }).ToList();
        }

        /// <returns>Null if it is not known or has no icon.</returns>
        public static object GetTribeIcon(string id) => GetTribes().Find(a => a.Id == id)?.Preview();

        /// <summary>Traits have no list of their own, so those of mods are the ones that a card has.</summary>
        public static List<PickerOption> GetTraits()
        {
            return GetUsed(a => a.traits, Trait.None, Trait.NUM_TRAITS)
                .Select(a => new PickerOption(Id(a), Names.Spaced(Names.WithoutGuid(Id(a))), Id(a)) { Details = KindTexts.Describe(a, IsModded(a)) }).ToList();
        }

        public static List<PickerOption> GetMetaCategories()
        {
            return GetUsed(a => a.metaCategories, CardMetaCategory.NUM_CATEGORIES)
                .Select(a => new PickerOption(Id(a), Names.Spaced(Names.WithoutGuid(Id(a))), Id(a))).ToList();
        }

        /// <summary>The values of the game, and those of mods that a card has.</summary>
        private static IEnumerable<T> GetUsed<T>(Func<CardInfo, List<T>> list, params T[] without) where T : unmanaged, Enum
        {
            return ((T[])Enum.GetValues(typeof(T))).Concat(CardManager.AllCardsCopy.SelectMany(list)).Distinct().Except(without);
        }

        /// <summary>The API gives what mods add a number that has no name in the game.</summary>
        private static bool IsModded<T>(T value) where T : unmanaged, Enum => !Enum.IsDefined(typeof(T), value);

        private static string Id<T>(T value) where T : unmanaged, Enum => RegionSerializeInfo.EnumToString(value);

        #endregion

        #region Items

        public static List<PickerOption> GetItems()
        {
            return ItemsUtil.AllConsumables.GroupBy(a => a.name).Select(a => a.First()).OrderBy(GetItemName)
                .Select(a => new PickerOption(a.name, GetItemName(a), a.name, () => a.rulebookSprite)).ToList();
        }

        public static string GetItemName(string id)
        {
            ConsumableItemData item = ItemsUtil.AllConsumables.Find(a => a.name == id);
            return item == null ? $"{id} (missing)" : GetItemName(item);
        }

        private static string GetItemName(ConsumableItemData item) => string.IsNullOrEmpty(item.rulebookName) ? item.name : item.rulebookName;

        #endregion

        public static List<PickerOption> GetEncounters()
        {
            List<RegionData> regions = Regions;
            return EncounterManager.AllEncountersCopy.GroupBy(a => a.name).Select(a => a.Key)
                .Select(a => new
                {
                    Name = a,
                    Regions = regions.Where(b => b.encounters.Exists(c => c != null && c.name == a)).Select(b => b.name).ToList()
                })
                .OrderByDescending(a => a.Regions.Count > 0).ThenBy(a => a.Name)
                .Select(a => new PickerOption(a.Name, Names.Spaced(a.Name), a.Regions.Count > 0 ? "Used in " + string.Join(", ", a.Regions) : "No region uses this")).ToList();
        }
    }
}
