using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Pages;

namespace InscryptionEditorMod.Regions.Pages
{
    /// <summary>
    /// What Leshy says on arriving in the region.
    /// </summary>
    public class RegionLeshyPage : LeshyPage<RegionDocument>
    {
        private const string FirstHint = "Said on arriving from another region, so not in the first region of a run";
        private const string LaterHint = "Leshy goes through the later visits one at a time. After the last one he picks any of them";

        public override void Build(PageContent content)
        {
            AddLines(content, "First visit", FirstHint, () => Document.Info.dialogueEvent.mainLines ?? new string[0], a => Document.Info.dialogueEvent.mainLines = a);
            for (int i = 0; i < GetVisits().Length; i++)
            {
                int index = i;
                AddLines(content, $"Visit {index + 2}", LaterHint, () => GetVisits()[index], a =>
                {
                    string[][] visits = GetVisits();
                    visits[index] = a;
                    Document.Info.dialogueEvent.repeatLines = visits;
                }, () => SetVisits(GetVisits().Where((_, j) => j != index).ToArray()));
            }

            content.Space();
            content.Button("Add a later visit", () => SetVisits(GetVisits().Append(new[] { NewLine }).ToArray()), "Without any, the first visit is repeated");
        }

        /// <summary>A new list, so changing it does not change the one that undo goes back to.</summary>
        private string[][] GetVisits() => Document.Info.dialogueEvent.repeatLines?.Select(a => a ?? new string[0]).ToArray() ?? new string[0][];

        private void SetVisits(string[][] visits) => Change(() => Document.Info.dialogueEvent.repeatLines = visits);
    }
}
