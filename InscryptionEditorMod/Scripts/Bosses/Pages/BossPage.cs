using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using UnityEngine;

namespace InscryptionEditorMod.Bosses.Pages
{
    /// <summary>
    /// Opening, saving and naming the boss, and how it is found on the map.
    /// </summary>
    public class BossPage : DocumentPage<BossDocument>
    {
        private const string IconHint = "49 x 49 like the icons of the game. More pictures follow each other, and the game has four that each differ a little. Without any it is the usual icon of a boss";

        // By file, because a page is made again after every change
        private readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();

        public override string Title => "Boss";
        protected override string Noun => "boss";
        protected override string NewHint => "Starts with two candles";

        public override void Build(PageContent content)
        {
            AddName(content, "Name", () => Document.Name, "Regions know it by this. The short name of your mod is always in front. Saved with another name, it becomes a second boss");
            AddButtons(content);

            content.Heading("On the map");
            List<string> regions = BossCatalog.GetRegions(Document.Name);
            content.Value("Regions", regions.Count == 0 ? "None yet" : string.Join(", ", regions), "Save the boss, then add it on the page Fights of the menu Regions. A new run can have it at the end of that region");
            for (int i = 0; i < Document.Info.mapIcon.Count; i++)
            {
                int index = i;
                string file = Document.Info.mapIcon[i];
                content.Item(file, () =>
                {
                    Document.Change(Refresh.Contents, () => Document.Info.mapIcon.RemoveAt(index));
                    Book.Rebuild();
                }, IconHint, icon: () => GetIcon(file));
            }
            content.Buttons(new PageButton("Add an icon...", ShowIcons, IconHint), new PageButton("Import folder", OwnFiles.OpenFolder, "Pictures and sounds that you put in here can be used"));
        }

        private Texture2D GetIcon(string file)
        {
            string path = Document.GetPath(file);
            if (!icons.TryGetValue(path, out Texture2D icon))
            {
                icons[path] = icon = File.Exists(path) ? Pictures.Load(path) : null;
            }
            return icon;
        }

        private void ShowIcons()
        {
            Book.Show(OwnFiles.CreatePicker("Icon on the map", EditorStorage.GetImages(BossStorage.Folder).ToList(), true,
                path => Document.Change(Refresh.Contents, () => Document.Info.mapIcon.Add(Document.AddFile(path)))));
        }
    }
}
