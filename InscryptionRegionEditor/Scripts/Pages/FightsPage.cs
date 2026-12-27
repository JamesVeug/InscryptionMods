using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Encounters;
using InscryptionRegionEditor.Book;
using InscryptionRegionEditor.Regions;

namespace InscryptionRegionEditor.Pages
{
    /// <summary>
    /// The bosses and encounters of the region.
    /// </summary>
    public class FightsPage : BookPage
    {
        // The bosses of Leshy's cabin. The others only work at the tables of the other scrybes
        private static readonly Dictionary<Opponent.Type, string> GameBosses = new Dictionary<Opponent.Type, string>
        {
            { Opponent.Type.ProspectorBoss, "Prospector" },
            { Opponent.Type.AnglerBoss, "Angler" },
            { Opponent.Type.TrapperTraderBoss, "Trapper and Trader" },
            { Opponent.Type.PirateSkullBoss, "Royal" },
            { Opponent.Type.LeshyBoss, "Leshy" }
        };

        public override string Title => "Fights";

        public override void Build(PageContent content)
        {
            content.Heading("Bosses");
            content.Note("One of these waits at the end of the region.");
            AddList(content, Document.Info.bosses, GetBossName);
            content.Button("Add or remove bosses...", () => Show("Bosses", GetBosses(), () => Document.Info.bosses));

            content.Heading("Encounters");
            AddList(content, Document.Info.encounters, Names.Spaced);
            content.Button("Add or remove encounters...", () => Show("Encounters", GetEncounters(), () => Document.Info.encounters));

            content.Heading("Before the boss");
            content.Value("Encounter", string.IsNullOrEmpty(Document.Info.bossPrepEncounter) ? "Any" : Names.Spaced(Document.Info.bossPrepEncounter),
                "The last battle before the boss", ShowBossPrep);
        }

        private void AddList(PageContent content, List<string> list, System.Func<string, string> getName)
        {
            foreach (string id in list)
            {
                content.Item(getName(id), () =>
                {
                    Document.Change(Refresh.Contents, () => list.Remove(id));
                    Book.Rebuild();
                });
            }
        }

        private void Show(string title, List<PickerOption> options, System.Func<List<string>> list)
        {
            Book.Show(Picker.ForList(Book, title, options, list, Refresh.Contents));
        }

        private void ShowBossPrep()
        {
            List<PickerOption> options = GetEncounters();
            options.Insert(0, new PickerOption(null, "Any"));
            Book.Show(new Picker
            {
                Title = "Before the boss",
                Options = options,
                IsPicked = a => a == Document.Info.bossPrepEncounter,
                Pick = option => Document.Change(Refresh.Contents, () => Document.Info.bossPrepEncounter = option.Id)
            });
        }

        internal static List<PickerOption> GetBosses()
        {
            return OpponentManager.AllOpponents.Select(a => a.Id)
                .Where(a => GameBosses.ContainsKey(a) || a > Opponent.Type.NUM_TYPES)
                .Select(a => RegionSerializeInfo.EnumToString(a))
                .Select(a => new PickerOption(a, GetBossName(a), GetBossHint(a))).ToList();
        }

        private static string GetBossHint(string id)
        {
            return id == nameof(Opponent.Type.LeshyBoss) || id == nameof(Opponent.Type.PirateSkullBoss) ? "Made for the end of a run" : null;
        }

        private static string GetBossName(string id)
        {
            foreach (KeyValuePair<Opponent.Type, string> boss in GameBosses)
            {
                if (boss.Key.ToString() == id)
                {
                    return boss.Value;
                }
            }
            return Names.Spaced(Names.WithoutGuid(id));
        }

        internal static List<PickerOption> GetEncounters()
        {
            List<RegionData> regions = RegionStorage.AllRegions;
            return EncounterManager.AllEncountersCopy.GroupBy(a => a.name).Select(a => a.Key)
                .Select(a => new
                {
                    Name = a,
                    Regions = regions.Where(b => b.encounters.Exists(c => c != null && c.name == a)).Select(b => b.name).ToList()
                })
                .OrderByDescending(a => a.Regions.Count > 0).ThenBy(a => a.Name)
                .Select(a => new PickerOption(a.Name, Names.Spaced(a.Name), a.Regions.Count > 0 ? "Used in " + string.Join(", ", a.Regions) : "No region uses this")).ToList();
        }
    }
}
