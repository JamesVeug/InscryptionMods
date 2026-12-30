using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using InscryptionEditorMod.Items;
using InscryptionEditorMod.Sigils;
using InscryptionEditorMod.StarterDecks;
using InscryptionEditorMod.Testing;

namespace InscryptionEditorMod.Agents
{
    /// <summary>
    /// The lists of names that agents can look in.
    /// </summary>
    internal static class AgentCatalogs
    {
        private static readonly Dictionary<string, Func<List<PickerOption>>> Catalogs = new Dictionary<string, Func<List<PickerOption>>>
        {
            ["regions"] = () => GameLists.Regions.Select(a => new PickerOption(a.name)).ToList(),
            ["cards"] = GameLists.GetCards,
            ["deckCards"] = GameLists.GetDeckCards,
            ["terrain"] = GameLists.GetTerrainCards,
            ["sigils"] = GameLists.GetSigils,
            ["specialAbilities"] = GameLists.GetSpecialAbilities,
            ["statIcons"] = GameLists.GetStatIcons,
            ["appearances"] = GameLists.GetAppearances,
            ["tribes"] = GameLists.GetTribes,
            ["traits"] = GameLists.GetTraits,
            ["metaCategories"] = GameLists.GetMetaCategories,
            ["items"] = GameLists.GetItems,
            ["encounters"] = GameLists.GetEncounters,
            ["starterDecks"] = StarterDeckStorage.GetOptions,
            ["sigilTriggers"] = () => EffectCatalogs.GetTriggers(EffectOwner.Sigil),
            ["sigilActions"] = () => EffectCatalogs.GetActions(EffectOwner.Sigil),
            ["sigilValues"] = () => EffectCatalogs.GetValues(EffectOwner.Sigil),
            ["sigilExpressions"] = () => EffectExpressions.GetOptions(EffectOwner.Sigil),
            ["itemTriggers"] = () => EffectCatalogs.GetTriggers(EffectOwner.Item),
            ["itemActions"] = () => EffectCatalogs.GetActions(EffectOwner.Item),
            ["itemValues"] = () => EffectCatalogs.GetValues(EffectOwner.Item),
            ["itemExpressions"] = () => EffectExpressions.GetOptions(EffectOwner.Item),
            ["itemSounds"] = ItemSounds.GetOptions,
            ["testDecks"] = TestDecks.GetOptions,
            ["testOpponents"] = TestOpponents.GetOptions
        };

        public static IEnumerable<string> Names => Catalogs.Keys;

        public static List<PickerOption> Get(string name)
        {
            return Catalogs.TryGetValue(name, out Func<List<PickerOption>> getOptions)
                ? getOptions().FindAll(a => a.Save == null)
                : throw new ArgumentException($"There is no list {name}. The lists are {string.Join(", ", Catalogs.Keys)}");
        }

        /// <summary>
        /// The names that are not in the list, because of a typing error or a mod that is not installed.
        /// </summary>
        public static List<string> FindUnknown(string catalog, IEnumerable<string> names)
        {
            return names.Where(a => !string.IsNullOrEmpty(a)).Except(Get(catalog).Select(a => a.Id)).ToList();
        }
    }
}
