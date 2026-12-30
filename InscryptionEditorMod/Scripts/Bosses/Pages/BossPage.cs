using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Drawing;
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
        private const string IconHint = "49 x 49 like the icons of the game, which only looks at the shape. More pictures follow each other, and the game has four that each differ a little";

        private const float PreviewHeight = 4.6f;

        private readonly BossDrawPage drawPage;

        public override string Title => "Boss";
        protected override string Noun => "boss";
        protected override string NewHint => "Starts with two candles";

        public BossPage(BossDrawPage drawPage)
        {
            this.drawPage = drawPage;
        }

        public override void Build(PageContent content)
        {
            AddName(content, "Name", () => Document.Name, "Regions know it by this. The short name of your mod is always in front. Saved with another name, it becomes a second boss");
            AddButtons(content);

            content.Heading("On the map");
            List<string> regions = BossCatalog.GetRegions(Document.Name);
            content.Value("Regions", regions.Count == 0 ? "None yet" : string.Join(", ", regions), "Save the boss, then add it on the page Fights of the menu Regions. A new run can have it at the end of that region");
            content.Add(PreviewHeight + IconPreview.LabelHeight + 0.3f, DrawIcon);
            content.Buttons(
                new PageButton("Draw it here...", () => drawPage.OpenIcon(0), "Pixel by pixel, or go on with an image of your own"),
                new PageButton("Add an image...", ShowIcons, IconHint),
                new PageButton("Import folder", OwnFiles.OpenFolder, "Pictures and sounds that you put in here can be used"));
        }

        /// <summary>
        /// The icon as it moves on the map. Its pictures are next to it if there are more: a single one would look like a second icon that is the same.
        /// </summary>
        private void DrawIcon(PageSurface page, float y)
        {
            const float Gap = 0.7f;
            Rect moving = new Rect(PageContent.Left, y + 0.1f, PreviewHeight, PreviewHeight);
            IconPreview.DrawMoving(page, new Rect(moving.x, moving.y, moving.width, moving.height + IconPreview.LabelHeight), Document);
            page.Area(moving, Document.HasIcon() ? "This is how it moves on the map. Click to draw it" : "The usual icon of a boss. Click to draw your own", () => drawPage.OpenIcon(0));

            if (Document.Info.mapIcon.Count > 1)
            {
                float left = moving.xMax + Gap;
                Rect film = new Rect(left, moving.y, PageContent.Right - left, PreviewHeight + IconPreview.LabelHeight);
                IconPreview.DrawPictures(page, film, Document, -1, drawPage.OpenIcon);
            }
        }

        private void ShowIcons()
        {
            Book.Show(OwnFiles.CreatePicker("Icon on the map", EditorStorage.GetImages(BossStorage.Folder).ToList(), true, path =>
            {
                EditorPicture picture = BossIcon.Load(path);
                if (picture == null)
                {
                    Book.Notify($"{Path.GetFileName(path)} is not a picture");
                    return;
                }
                Document.AddIcon(picture);
            }));
        }
    }
}
