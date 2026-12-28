using System;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using InscryptionEditorMod.Regions.Painting;
using UnityEngine;

namespace InscryptionEditorMod.Regions.Pages
{
    /// <summary>
    /// The picture on the scroll, and which parts of it glow.
    /// </summary>
    public class MapPage : BookPage<RegionDocument>
    {
        public override string Title => "Map";

        public override void Build(PageContent content)
        {
            content.Button("Open the import folder", OwnFiles.OpenFolder, "Put your own pictures in there");

            content.Heading("Scroll");
            AddCanvas(content, Document.Map, a => a.mapAlbedo);

            content.Heading("Glow");
            content.Note("Bright parts of this picture glow in the dark. Black does not glow. You can also paint it.");
            AddCanvas(content, Document.Glow, a => a.mapEmission);
            if (!Document.Glow.IsEmpty)
            {
                content.Color("Glow color", () => Document.Info.mapEmissionColor, a => Document.Info.mapEmissionColor = a, Refresh.Textures);
                content.Button("Remove the glow", () =>
                {
                    Document.RememberCanvas(Document.Glow);
                    Document.Glow.ClearPaint();
                    Document.Glow.SetBase(null, "None");
                    Changed();
                });
            }
        }

        private void AddCanvas(PageContent content, PaintCanvas canvas, Func<RegionData, Texture> texture)
        {
            content.Value("Picture", canvas.BaseName, "Pick the map of another region", () => ShowRegionPictures(canvas, texture));
            content.Button("Use my own picture...", () => ShowOwnPictures(canvas), "PNG or JPG, 1024 x 1024 is best");
            if (canvas.BaseFile != null)
            {
                content.Note("Save the picture in your paint program and it changes here as well.");
            }
            if (canvas.HasBase)
            {
                content.Color("Tint", () => canvas.Tint, a =>
                {
                    canvas.Tint = a;
                    Document.Changed(Refresh.None);
                }, () => Document.RememberCanvas(canvas));
                content.Slider("Brightness", () => canvas.Brightness, a =>
                {
                    canvas.Brightness = a;
                    Document.Changed(Refresh.None);
                }, 0f, 2f, 0.02f, () => Document.RememberCanvas(canvas));
            }
        }

        private void ShowRegionPictures(PaintCanvas canvas, Func<RegionData, Texture> texture)
        {
            Book.Show(new Picker
            {
                Title = "Pick a picture",
                Options = GameLists.Regions.Where(a => texture(a) is Texture2D)
                    .GroupBy(a => texture(a)).Select(a => a.First())
                    .Select(a => new PickerOption(a.name, preview: () => texture(a))).ToList(),
                Pick = option =>
                {
                    Document.RememberCanvas(canvas);
                    canvas.SetBase(texture(GameLists.Regions.First(a => a.name == option.Id)), option.Id);
                    Document.ShowGlow();
                    Changed();
                }
            });
        }

        private void ShowOwnPictures(PaintCanvas canvas)
        {
            Book.Show(OwnFiles.CreatePicker("Pick a picture", RegionStorage.GetImages(Document.Info.name), true, path =>
            {
                Document.RememberCanvas(canvas);
                if (canvas.SetBaseFile(path))
                {
                    Document.ShowGlow();
                    Changed();
                }
                else
                {
                    Book.Notify($"{Path.GetFileName(path)} is not a picture");
                }
            }));
        }

        private void Changed()
        {
            Document.Changed(Refresh.Textures);
            Book.Rebuild();
        }
    }
}
