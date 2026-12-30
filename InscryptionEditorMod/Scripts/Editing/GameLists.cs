using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.Encounters;
using InscryptionAPI.Regions;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Session;
using UnityEngine;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// The lists of things that the player can make in a menu, so there is more in them than what the game and mods have.
    /// </summary>
    public enum NameList
    {
        Cards,
        DeckCards,
        TerrainCards,
        Sigils,
        SpecialAbilities,
        StatIcons,
        Tribes
    }

    /// <summary>
    /// What the game and the installed mods have to pick from. The ids are the names that JSONLoader's files use.
    /// </summary>
    public static class GameLists
    {
        // Part of the game's files, but not a region a run can go to
        private const string TestRegion = "!TEST_PART3";

        private static HashSet<string> vanillaCards;
        private static List<PickerOption> sigils;
        private static List<PickerOption> specialAbilities;
        private static List<PickerOption> statIcons;
        private static List<PickerOption> appearances;

        /// <summary>Every region of the game and of mods.</summary>
        public static List<RegionData> Regions => RegionManager.AllRegionsCopy.FindAll(a => a.name != TestRegion);

        /// <summary>
        /// Marks the player's own.
        /// </summary>
        private static List<PickerOption> MarkOwn(NameList list, List<PickerOption> options)
        {
            HashSet<string> own = new HashSet<string>(EditorSession.Types.SelectMany(a => a.GetOwnNames(list)), StringComparer.OrdinalIgnoreCase);
            options.ForEach(a => a.Own = own.Contains(a.Id));
            return options.OrderByDescending(a => a.Own).ToList();
        }

        /// <summary>
        /// Adds what is open in another menu but not in the game yet, because it was never saved. Without this the player looks in vain for what they have just made.
        /// </summary>
        private static List<PickerOption> AddUnsaved(NameList list, List<PickerOption> options)
        {
            List<PickerOption> unsaved = new List<PickerOption>();
            foreach (EditorType type in EditorSession.Types.Where(a => a != EditorSession.Current && a.IsOpen && a.Document.HasUnsavedChanges))
            {
                EditorDocument document = type.Document;
                PickerOption option = options.Exists(a => a.Id == document.Name) ? null : type.GetOption(list);
                if (option != null)
                {
                    option.Own = true;
                    option.Modded = options.Exists(a => a.Modded != null) ? true : (bool?)null;
                    option.Hint = $"{document.Name} is not saved yet. Picking it saves it";
                    option.Save = document.Save;
                    unsaved.Add(option);
                }
            }
            return unsaved.Concat(options).ToList();
        }

        #region Cards

        public static List<PickerOption> GetCards() => GetCards(NameList.Cards);

        /// <summary>Cards that a player can have in the deck.</summary>
        public static List<PickerOption> GetDeckCards() => GetCards(NameList.DeckCards);

        public static List<PickerOption> GetTerrainCards() => GetCards(NameList.TerrainCards);

        /// <returns>Whether a card belongs in this list of cards.</returns>
        public static bool Has(NameList list, CardInfo card) => list == NameList.Cards || card.HasTrait(Trait.Terrain) == (list == NameList.TerrainCards);

        private static List<PickerOption> GetCards(NameList list)
        {
            vanillaCards ??= new HashSet<string>(CardManager.BaseGameCards.Select(a => a.name));

            // Cards can share a name, so those also show what tells them apart
            List<PickerOption> options = CardManager.AllCardsCopy.FindAll(a => Has(list, a)).GroupBy(GetCardName).OrderBy(a => a.Key)
                .SelectMany(a => a.Select(b => new PickerOption(b.name, a.Count() == 1 ? a.Key : $"{a.Key} ({b.name})", b.name, () => b.portraitTex)
                {
                    Modded = !vanillaCards.Contains(b.name)
                })).ToList();
            return AddUnsaved(list, MarkOwn(list, options));
        }

        public static string GetCardName(CardInfo card) => string.IsNullOrEmpty(card.DisplayedNameEnglish) ? card.name : card.DisplayedNameEnglish;

        #endregion

        #region On cards

        public static List<PickerOption> GetSigils()
        {
            sigils ??= MarkOwn(NameList.Sigils, AbilityManager.AllAbilities.Where(a => a.Info != null && a.Id != Ability.None && a.Id != Ability.NUM_ABILITIES)
                .Select(a => new PickerOption(Id(a.Id), GetSigilName(a.Info), $"Power {a.Info.powerLevel}", () => AbilitiesUtil.LoadAbilityIcon(a.Id.ToString()))
                {
                    Details = GetSigilDescription(a.Info),
                    Modded = IsModded(a.Id)
                })
                .GroupBy(a => a.Id).Select(a => a.First()).OrderBy(a => a.Label).ToList());
            return AddUnsaved(NameList.Sigils, sigils);
        }

        private static string GetSigilName(AbilityInfo sigil) => string.IsNullOrEmpty(sigil.rulebookName) ? Names.Spaced(sigil.name) : sigil.rulebookName;

        private static string GetSigilDescription(AbilityInfo sigil)
        {
            return string.IsNullOrEmpty(sigil.rulebookDescription) ? "The rulebook says nothing about it." : WithoutCreature(sigil.rulebookDescription);
        }

        /// <summary>The game puts the name of a card in this place.</summary>
        public static string WithoutCreature(string text)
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
            specialAbilities ??= MarkOwn(NameList.SpecialAbilities, SpecialTriggeredAbilityManager.AllSpecialTriggers.Where(a => a.AbilityBehaviour != null && a.Id != SpecialTriggeredAbility.None)
                .Select(a => a.Id).Distinct().Select(a => new PickerOption(Id(a), Names.Spaced(Names.WithoutGuid(Id(a))), Id(a)) { Modded = IsModded(a) }).OrderBy(a => a.Label).ToList());
            return AddUnsaved(NameList.SpecialAbilities, specialAbilities);
        }

        public static List<PickerOption> GetStatIcons()
        {
            statIcons ??= MarkOwn(NameList.StatIcons, StatIconManager.AllStatIcons.Where(a => a.Info != null && a.Id != SpecialStatIcon.None)
                .Select(a => new PickerOption(Id(a.Id), string.IsNullOrEmpty(a.Info.rulebookName) ? Names.Spaced(Names.WithoutGuid(Id(a.Id))) : a.Info.rulebookName, null, () => a.Info.iconGraphic)
                {
                    Details = WithoutCreature(a.Info.rulebookDescription ?? string.Empty)
                }).OrderBy(a => a.Label).ToList());
            return AddUnsaved(NameList.StatIcons, statIcons);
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
            List<PickerOption> options = ((Tribe[])Enum.GetValues(typeof(Tribe))).Where(a => a != Tribe.None && a != Tribe.NUM_TRIBES)
                .Concat(TribeManager.NewTribesTypes)
                .Distinct()
                .Select(a => new PickerOption(Id(a), KindTexts.GetName(a, IsModded(a)), Id(a), () => KindTexts.GetIcon(a, IsModded(a))) { Details = KindTexts.Describe(a, IsModded(a)) }).ToList();
            return AddUnsaved(NameList.Tribes, MarkOwn(NameList.Tribes, options));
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

        private static string Id<T>(T value) where T : unmanaged, Enum => Names.OfEnum(value);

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
