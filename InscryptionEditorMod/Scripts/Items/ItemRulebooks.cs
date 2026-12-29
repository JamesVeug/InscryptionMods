using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;

namespace InscryptionEditorMod.Items
{
    /// <summary>
    /// The rulebooks that can have a page about an item. It is in one of them.
    /// </summary>
    internal static class ItemRulebooks
    {
        private static readonly Dictionary<string, string> Labels = new Dictionary<string, string>
        {
            [nameof(AbilityMetaCategory.Part1Rulebook)] = "Leshy",
            [nameof(AbilityMetaCategory.Part3Rulebook)] = "P03",
            [nameof(AbilityMetaCategory.GrimoraRulebook)] = "Grimora",
            [nameof(AbilityMetaCategory.MagnificusRulebook)] = "Magnificus"
        };

        /// <summary>What they are called in the file. The first one is what an item without one gets.</summary>
        public static List<string> Ids => Labels.Keys.ToList();

        public static List<string> Names => Labels.Values.ToList();

        /// <param name="id">What the file has. Null for the usual one.</param>
        /// <returns>-1 for something else.</returns>
        public static int GetIndex(string id) => string.IsNullOrEmpty(id) ? 0 : Ids.FindIndex(a => string.Equals(a, id, StringComparison.OrdinalIgnoreCase));
    }
}
