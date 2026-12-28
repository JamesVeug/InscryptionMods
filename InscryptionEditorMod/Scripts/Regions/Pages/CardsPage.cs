using System;
using System.Collections.Generic;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Regions.Pages
{
    /// <summary>
    /// The cards, tribes and items that belong to the region.
    /// </summary>
    public class CardsPage : BookPage<RegionDocument>
    {
        public override string Title => "Cards";

        public override void Build(PageContent content)
        {
            AddList(content, "Tribes", "Cards of these tribes are offered more often.", () => Document.Info.dominantTribes, Names.WithoutGuid, GameLists.GetTribes, GameLists.GetTribeIcon);
            AddList(content, "Likely cards", "These cards are offered more often.", () => Document.Info.likelyCards, Names.OfCard, GameLists.GetDeckCards);
            AddList(content, "Terrain", "Boulders and the like on the board in battles.", () => Document.Info.terrainCards, Names.OfCard, GameLists.GetTerrainCards);
            AddList(content, "Items", "These items are found in this region.", () => Document.Info.consumableItems, GameLists.GetItemName, GameLists.GetItems);
        }

        private void AddList(PageContent content, string title, string note, Func<List<string>> list, Func<string, string> getName, Func<List<PickerOption>> getOptions,
            Func<string, object> getIcon = null)
        {
            content.Heading(title);
            content.Note(note);
            foreach (string id in list())
            {
                content.Item(getName(id), () =>
                {
                    Document.Change(Refresh.Contents, () => list().Remove(id));
                    Book.Rebuild();
                }, icon: getIcon == null ? (Func<object>)null : () => getIcon(id));
            }
            content.Button("Add or remove...", () => Book.Show(Picker.ForList(Book, title, getOptions(), list, Refresh.Contents)));
        }
    }
}
