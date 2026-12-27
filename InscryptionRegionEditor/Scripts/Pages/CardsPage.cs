using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionRegionEditor.Book;
using InscryptionRegionEditor.Regions;

namespace InscryptionRegionEditor.Pages
{
    /// <summary>
    /// The cards, tribes and items that belong to the region.
    /// </summary>
    public class CardsPage : BookPage
    {
        public override string Title => "Cards";

        public override void Build(PageContent content)
        {
            AddList(content, "Tribes", "Cards of these tribes are offered more often.", () => Document.Info.dominantTribes, Names.WithoutGuid, GetTribes);
            AddList(content, "Likely cards", "These cards are offered more often.", () => Document.Info.likelyCards, Names.OfCard, GetLikelyCards);
            AddList(content, "Terrain", "Boulders and the like on the board in battles.", () => Document.Info.terrainCards, Names.OfCard, GetTerrainCards);
            AddList(content, "Items", "These items are found in this region.", () => Document.Info.consumableItems, GetItemName, GetItems);
        }

        private void AddList(PageContent content, string title, string note, Func<List<string>> list, Func<string, string> getName, Func<List<PickerOption>> getOptions)
        {
            content.Heading(title);
            content.Note(note);
            foreach (string id in list())
            {
                content.Item(getName(id), () =>
                {
                    Document.Change(Refresh.Contents, () => list().Remove(id));
                    Book.Rebuild();
                });
            }
            content.Button("Add or remove...", () => Book.Show(Picker.ForList(Book, title, getOptions(), list, Refresh.Contents)));
        }

        internal static List<PickerOption> GetTribes()
        {
            return ((Tribe[])Enum.GetValues(typeof(Tribe))).Where(a => a != Tribe.None && a != Tribe.NUM_TRIBES)
                .Concat(TribeManager.NewTribesTypes)
                .Select(a => RegionSerializeInfo.EnumToString(a)).Distinct()
                .Select(a => new PickerOption(a, Names.WithoutGuid(a), a)).ToList();
        }

        internal static List<PickerOption> GetLikelyCards() => GetCards(a => !a.HasTrait(Trait.Terrain));

        internal static List<PickerOption> GetTerrainCards() => GetCards(a => a.HasTrait(Trait.Terrain));

        private static List<PickerOption> GetCards(Predicate<CardInfo> filter)
        {
            return CardManager.AllCardsCopy.FindAll(filter).OrderBy(a => a.DisplayedNameEnglish)
                .Select(a => new PickerOption(a.name, string.IsNullOrEmpty(a.DisplayedNameEnglish) ? a.name : a.DisplayedNameEnglish, a.name, () => a.portraitTex)).ToList();
        }

        private static string GetItemName(string id)
        {
            ConsumableItemData item = ItemsUtil.AllConsumables.Find(a => a.name == id);
            return item == null ? $"{id} (missing)" : GetItemName(item);
        }

        private static string GetItemName(ConsumableItemData item) => string.IsNullOrEmpty(item.rulebookName) ? item.name : item.rulebookName;

        internal static List<PickerOption> GetItems()
        {
            return ItemsUtil.AllConsumables.GroupBy(a => a.name).Select(a => a.First()).OrderBy(GetItemName)
                .Select(a => new PickerOption(a.name, GetItemName(a), a.name, () => a.rulebookSprite)).ToList();
        }
    }
}
