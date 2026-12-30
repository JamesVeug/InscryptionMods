using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;

namespace InscryptionEditorMod.Encounters.Pages
{
    /// <summary>
    /// Opening, saving and naming the encounter, and the regions that have it.
    /// </summary>
    public class EncounterPage : DocumentPage<EncounterDocument>
    {
        public override string Title => "Encounter";
        protected override string Noun => "encounter";
        protected override string NewHint => "Starts with an empty turn";

        public override void Build(PageContent content)
        {
            AddName(content, "Name", () => Document.Name, "Regions know it by this. The short name of your mod is always in front. Saved with another name, it becomes a second encounter");
            AddButtons(content);

            content.Heading("Regions");
            content.Note("Where Leshy can use it. He picks one of the region's encounters for each battle, all with the same chance. With a region of a mod it depends on what is loaded first, so only those of the game are sure to get it.");
            EncounterLists.Add(content, Book, "Regions", "None yet, so it is never met in a run.", "Add or remove regions...", GetRegions, () => Document.Info.regions);

            List<string> others = GetOtherRegions();
            if (others.Count > 0)
            {
                content.Note($"Also in the list of {string.Join(", ", others)}. That comes from another file or mod.");
            }
        }

        private static List<PickerOption> GetRegions()
        {
            return GameLists.Regions.Select(a => new PickerOption(a.name, Names.Spaced(a.name), $"Has {a.encounters.Count} encounters")).ToList();
        }

        /// <summary>
        /// Regions that have it in their own file, or in the game.
        /// </summary>
        private List<string> GetOtherRegions()
        {
            return GameLists.Regions.FindAll(a => a.encounters.Exists(b => b != null && b.name == Document.Name) && !WasAddedByFile(a)).Select(a => Names.Spaced(a.name)).ToList();
        }

        private bool WasAddedByFile(RegionData region) => Document.Info.regions.Contains(region.name);
    }
}
