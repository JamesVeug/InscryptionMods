using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionAPI.Items;

namespace InscryptionEditorMod.Items
{
    /// <summary>
    /// The models that an item with an effect can have. All of them are stones with the icon on them.
    /// </summary>
    internal static class ItemModels
    {
        private static readonly Dictionary<ConsumableItemManager.ModelType, string> Labels = new Dictionary<ConsumableItemManager.ModelType, string>
        {
            [ConsumableItemManager.ModelType.BasicRuneWithVeins] = "Stone with veins",
            [ConsumableItemManager.ModelType.BasicRune] = "Smooth stone",
            [ConsumableItemManager.ModelType.HoveringRune] = "Floating stone"
        };

        /// <summary>In the order of <see cref="GetIndex"/>. The first one is what an item without a model in its file gets.</summary>
        public static List<string> Names => Labels.Values.ToList();

        /// <summary>What it is called in the file.</summary>
        public static string GetId(int index) => Labels.Keys.ElementAt(index).ToString();

        /// <param name="id">What the file has. Null for the usual one.</param>
        /// <returns>-1 for one that a mod has added.</returns>
        public static int GetIndex(string id)
        {
            return string.IsNullOrEmpty(id) ? 0 : Labels.Keys.ToList().FindIndex(a => string.Equals(a.ToString(), id, StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsForEffect(ConsumableItemManager.ModelType model) => Labels.ContainsKey(model);
    }
}
