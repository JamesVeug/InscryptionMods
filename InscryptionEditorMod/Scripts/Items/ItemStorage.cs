using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;

namespace InscryptionEditorMod.Items
{
    /// <summary>
    /// The folder with the player's items, and the files with those of other mods.
    /// </summary>
    internal static class ItemStorage
    {
        private const string FileSuffix = "_item.jldr2";

        public static string Folder => Path.Combine(Plugin.ModFolder, "Items");

        /// <summary>For the item on the table, which is in the game without being saved.</summary>
        public static string TestFolder => Path.Combine(UnityEngine.Application.temporaryCachePath, "EditorItem");

        public static string GetFilePath(string folder, string id) => Path.Combine(folder, EditorStorage.ToFileName(id) + FileSuffix);

        public static EffectFile FindOwn(string id) => EffectFiles.GetOwn(FileSuffix, Folder, GetNames).Find(a => a.Id == id);

        /// <summary>
        /// Every file with an item that JSONLoader can load, the player's own first.
        /// </summary>
        public static List<EffectFile> GetFiles() => EffectFiles.GetAll(FileSuffix, Folder, GetNames);

        private static (string Id, string Name) GetNames(Dictionary<string, object> tree)
        {
            string name = GetName(tree);
            return (ToId(tree.GetText("GUID"), name), name);
        }

        /// <summary>
        /// The name in the rulebook. A bottle without one is called after its card.
        /// </summary>
        public static string GetName(Dictionary<string, object> tree)
        {
            string name = tree.GetText("rulebookName");
            string card = tree.GetText("bottledCardName");
            return string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(card) ? $"{Names.OfCard(card)} Bottle" : name ?? string.Empty;
        }

        /// <summary>What regions and saved runs call it: the GUID, an underscore and the English name.</summary>
        public static string ToId(string guid, string name) => $"{EffectFiles.ToGuid(guid)}_{name}";

        /// <param name="text">The name, or the whole id.</param>
        public static string ToValidName(string text, string guid)
        {
            string start = guid + "_";
            string name = text.StartsWith(start, StringComparison.OrdinalIgnoreCase) ? text.Substring(start.Length) : text;
            return string.Join(" ", name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }

        /// <returns>What is wrong with the name, or null if a new item can have it.</returns>
        public static string CheckNewName(string name, string guid)
        {
            if (EditorStorage.ToFileName(name).Length == 0)
            {
                return "An item needs a name with letters or numbers";
            }
            return IsFree(name, guid) ? null : $"There is already an item called {name}";
        }

        public static string GetFreeName(string wanted, string guid)
        {
            string start = ToValidName(wanted, guid);
            string name = start;
            for (int i = 2; !IsFree(name, guid); i++)
            {
                name = $"{start} {i}";
            }
            return name;
        }

        /// <summary>
        /// Two items of different mods can share a name, but nobody could tell them apart in the rulebook.
        /// </summary>
        private static bool IsFree(string name, string guid)
        {
            return !File.Exists(GetFilePath(Folder, ToId(guid, name))) && FindOwn(ToId(guid, name)) == null
                && !ItemsUtil.AllConsumables.Exists(a => string.Equals(a.rulebookName, name, StringComparison.OrdinalIgnoreCase) && !ItemDocument.IsPreview(a.name));
        }

        /// <summary>
        /// Puts a saved item in the game.
        /// </summary>
        public static void Register(string path)
        {
            JLPlugin.Data.ItemData data = JLPlugin.Data.ItemData.FromFile(path);
            if (JLPlugin.Data.ItemData.Register(data, Path.GetDirectoryName(path)) == null)
            {
                throw new InvalidOperationException($"There is no card {data.bottledCardName} to put in the bottle. Is a mod missing?");
            }
        }
    }
}
