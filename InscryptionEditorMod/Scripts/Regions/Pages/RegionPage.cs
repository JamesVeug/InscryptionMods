using InscryptionEditorMod.Book;
using InscryptionEditorMod.Pages;

namespace InscryptionEditorMod.Regions.Pages
{
    /// <summary>
    /// Opening, saving and naming the region, and which part of the map is on the table.
    /// </summary>
    public class RegionPage : DocumentPage<RegionDocument>
    {
        public override string Title => "Region";
        protected override string Noun => "region";
        protected override string NewHint => "Starts from the Forest";

        public override void Build(PageContent content)
        {
            AddName(content, "Name", () => Document.Name, "Its folder and files get this name");
            AddButtons(content);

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
    }
}
