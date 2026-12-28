using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;

namespace InscryptionEditorMod.Regions.Pages
{
    /// <summary>
    /// The player's own images and AssetBundles, as props of this region.
    /// </summary>
    public class ImportPage : BookPage<RegionDocument>
    {
        public override string Title => "Import";

        public override void Build(PageContent content)
        {
            content.Note("Put your pictures and AssetBundles in the import folder. What you add here is saved with the region and can be picked on the Props page.");
            content.Button("Open the import folder", OwnFiles.OpenFolder);

            content.Heading("Pictures that stand up");
            foreach (FlatPropInfo prop in Document.Info.flatProps)
            {
                content.Item(prop.name, () => Remove(prop.texture), prop.texture);
            }
            content.Button("Add a picture...", () => Show("Add a picture", RegionStorage.GetImages(Document.Info.name), true, AddPicture),
                "A PNG with a see-through background works best");

            content.Heading("Models and particles");
            foreach (string bundle in Document.Info.assetBundles)
            {
                content.Item(bundle, () => Remove(bundle), "An AssetBundle made with Unity 2019.4");
            }
            content.Button("Add an AssetBundle...", () => Show("Add an AssetBundle", RegionStorage.GetAssetBundles(Document.Info.name), false, AddBundle),
                "Made with Unity 2019.4");
        }

        private void Show(string title, List<string> files, bool images, Action<string> add)
        {
            Book.Show(OwnFiles.CreatePicker(title, files, images, path =>
            {
                Document.Change(Refresh.None, () => add(path));
                Book.Rebuild();
            }));
        }

        private void AddPicture(string path)
        {
            string prop = Document.AddFlatProp(path);
            Book.Notify(prop == null ? $"{Path.GetFileName(path)} is not a picture" : $"You can now pick {prop} on the Props page");
        }

        private void AddBundle(string path)
        {
            List<string> props = Document.AddAssetBundle(path);
            string file = Path.GetFileName(path);
            if (props == null)
            {
                // Unity does not load a bundle twice
                Book.Notify($"Could not load {file}. Does a mod use it already?");
                return;
            }
            Book.Notify(Document.Info.assetBundles.Contains(file)
                ? $"{file} has {props.Count} {(props.Count == 1 ? "prop" : "props")}"
                : $"There are no props or particles in {file}");
        }

        private void Remove(string file)
        {
            Document.Change(Refresh.Scenery, () => Document.RemoveOwnFile(file));
            Book.Rebuild();
        }
    }
}
