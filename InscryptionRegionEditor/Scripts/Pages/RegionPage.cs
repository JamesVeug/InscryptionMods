using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionRegionEditor.Book;
using InscryptionRegionEditor.Regions;
using InscryptionRegionEditor.Session;
using UnityEngine;

namespace InscryptionRegionEditor.Pages
{
    /// <summary>
    /// Opening, saving and naming the region.
    /// </summary>
    public class RegionPage : BookPage
    {
        public override string Title => "Region";

        public override void Build(PageContent content)
        {
            content.TextField("Name", () => Document.Info.name, Rename, "Its folder and files get this name");
            if (Document.Source != null)
            {
                content.Note($"A copy of {Document.Source}. The original stays as it is.");
            }
            content.Space();
            content.Buttons(
                new PageButton("Save", () => EditorController.Instance.Save(), "Ctrl + S"),
                new PageButton("Undo", Undo, "Ctrl + Z"));
            content.Buttons(
                new PageButton("Open...", () => KeepChanges(ShowRegions), "Any region of the game, a mod or your own"),
                new PageButton("New", () => KeepChanges(() => EditorController.Instance.Show(RegionDocument.CreateBlank())), "Starts from the Forest"));
            content.Button("Leave the editor", () => KeepChanges(EditorSession.Close));

            content.Heading("The map on the table");
            content.Slider("Look further", () => MapPreview.Progress, MapPreview.SetProgress, 0f, MapPreview.MaxProgress, 0.02f, null,
                "Or turn the mouse wheel over the map");
            content.TextField("Seed", () => MapPreview.Seed.ToString(), SetSeed, "Type a number to see the same map again");
            content.Button("Random seed", () =>
            {
                MapPreview.Shuffle();
                Book.Rebuild();
            }, "Another path and other places for the props, like the next run");
            content.Note("The seed is only for this preview. Every run makes its own map.");

            content.Heading("Keys");
            content.Note("R: random seed, on any page");
            content.Note("Tab: put the book away, or take it out again");
            content.Note("Mouse wheel: turn the pages, or move the map");
            content.Note("Shift + arrow: change a number in larger steps");
        }

        private void SetSeed(string text)
        {
            if (int.TryParse(text, out int seed))
            {
                MapPreview.SetSeed(seed);
            }
            else
            {
                Book.Notify($"The seed has to be a number up to {MapPreview.MaxSeed}");
            }
        }

        private void Undo()
        {
            if (!Document.CanUndo)
            {
                Book.Notify("Nothing to undo");
                return;
            }
            Document.Undo();
            Book.Rebuild();
        }

        private void Rename(string text)
        {
            string problem = Document.Rename(text);
            if (problem != null)
            {
                Book.Notify(problem);
            }
        }

        private void ShowRegions()
        {
            List<PickerOption> options = RegionStorage.AllRegions
                .Select(a => new PickerOption(a.name, RegionStorage.IsOwnRegion(a.name) ? a.name + " (yours)" : a.name,
                    RegionStorage.IsOwnRegion(a.name) ? "Continue with this region" : "Make a copy of this region", () => a.mapAlbedo))
                .OrderByDescending(a => RegionStorage.IsOwnRegion(a.Id)).ToList();

            Book.Show(new Picker
            {
                Title = "Open a region",
                Options = options,
                Pick = option => Open(option.Id)
            });
        }

        private void Open(string name)
        {
            try
            {
                EditorController.Instance.Show(RegionDocument.Open(name));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                Book.Notify($"Could not open {name}: {e.Message}");
            }
        }

        private void KeepChanges(Action next)
        {
            if (!Document.HasUnsavedChanges)
            {
                next();
                return;
            }
            Book.Ask("Lose your changes?", $"Yes, forget the changes to {Document.Info.name}", "No, go back", next);
        }
    }
}
