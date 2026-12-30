using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.Items;
using InscryptionAPI.Items.Extensions;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using JLPlugin.Data;
using JLPlugin.SigilCode;
using TinyJson;
using UnityEngine;
using ItemData = JLPlugin.Data.ItemData;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Items
{
    /// <summary>
    /// Puts items of files in the game while it runs, as often as they change. JSONLoader only loads them once, when the game starts.
    /// </summary>
    internal static class ItemLoading
    {
        /// <summary>
        /// Adds the item of a file to the game, or changes the one that is there already.
        /// </summary>
        public static void Register(string path)
        {
            // JSONLoader's own reader, so this is the item that players get
            ItemData data = path.FromFilePath<ItemData>();
            bool isBottle = !string.IsNullOrEmpty(data.bottledCardName);
            if (isBottle && CardManager.AllCardsCopy.CardByName(data.bottledCardName) == null)
            {
                throw new InvalidOperationException($"There is no card {data.bottledCardName} to put in the bottle. Is a mod missing?");
            }

            string directory = Path.GetDirectoryName(path);
            data.icon = EditorStorage.FindNextTo(directory, data.icon);
            EffectFiles.FindActionPictures(data.abilityBehaviour, directory);
            ConsumableItemData item = isBottle ? CreateBottle(data) : CreateStone(data);
            ItemData.Process(item, data, true);

            ConsumableItemData old = ConsumableItemManager.allNewItems.Find(a => a.name == item.name && a != item);
            if (old != null)
            {
                // Regions and items on the table have the one that is there already, and its place decides what a seed gives
                Remove(item);
                Copy(item, old);
                Object.Destroy(item);
                item = old;
            }

            SigilDicts.ConsumableItemList.Remove(item.name);
            if (!isBottle)
            {
                SigilDicts.ConsumableItemList[item.name] = data;
            }

            // The API gives every item its model when the game has started. This one is later than that
            if (ConsumableItemManager.defaultItemModel != null)
            {
                ConsumableItemManager.InitializeConsumableItemDataPrefab(item);
            }
        }

        /// <summary>
        /// Takes an item out of the game.
        /// </summary>
        /// <param name="name">Its name in the game, with the GUID in front.</param>
        public static void Unregister(string name)
        {
            SigilDicts.ConsumableItemList.Remove(name);
            ConsumableItemData item = ConsumableItemManager.allNewItems.Find(a => a.name == name);
            if (item != null)
            {
                Remove(item);
            }
        }

        /// <returns>The name of the card that a bottle gives. Null for any other item, and for a bottle of a mod that does something else.</returns>
        public static string GetBottledCard(ConsumableItemData item)
        {
            if (!string.IsNullOrEmpty(item.GetCardWithinBottle()))
            {
                return item.GetCardWithinBottle();
            }
            CardBottleItem bottle = ConsumableItemManager.NewConsumableItemDatas.Contains(item) ? null : ResourceBank.Get<GameObject>("Prefabs/Items/" + item.prefabId)?.GetComponent<CardBottleItem>();
            return bottle == null || bottle.cardInfo == null ? null : bottle.cardInfo.name;
        }

        private static ConsumableItemData CreateBottle(ItemData data)
        {
            return ConsumableItemManager.NewCardInABottle(EffectFiles.ToGuid(data.GUID), data.bottledCardName, LoadIcon(data));
        }

        private static ConsumableItemData CreateStone(ItemData data)
        {
            string name = null;
            string description = null;
            ImportExportUtils.ApplyLocaleField("rulebookName", ref data.rulebookName, ref name, true);
            ImportExportUtils.ApplyLocaleField("rulebookDescription", ref data.rulebookDescription, ref description, true);
            ConsumableItemManager.ModelType model = ConsumableItemManager.ModelType.BasicRuneWithVeins;
            ImportExportUtils.ApplyValue(ref model, ref data.modelType, true, "Items", "modelType");
            return ConsumableItemManager.New(EffectFiles.ToGuid(data.GUID), name, description, LoadIcon(data), typeof(ConfigurableConsumableItem), model);
        }

        private static Texture2D LoadIcon(ItemData data)
        {
            Texture2D icon = null;
            ImportExportUtils.ApplyValue(ref icon, ref data.icon, true, "Items", "icon");
            return icon;
        }

        private static void Remove(ConsumableItemData item)
        {
            ConsumableItemManager.allNewItems.Remove(item);
            ConsumableItemManager.allFullItemDatas.RemoveAll(a => a.itemData == item);
        }

        private static void Copy(ConsumableItemData from, ConsumableItemData to)
        {
            for (Type type = typeof(ConsumableItemData); type != typeof(ScriptableObject); type = type.BaseType)
            {
                foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    field.SetValue(to, field.GetValue(from));
                }
            }
            to.SetComponentType(from.GetComponentType());
            to.SetPrefabModelType(from.GetPrefabModelType());
            to.SetCardWithinBottle(from.GetCardWithinBottle());
        }
    }
}
