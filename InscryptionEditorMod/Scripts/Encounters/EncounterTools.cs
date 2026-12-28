using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Editing;
using EncounterData = JLPlugin.Data.EncounterData;

namespace InscryptionEditorMod.Encounters
{
    /// <summary>
    /// What agents can do with an encounter.
    /// </summary>
    internal class EncounterTools : DocumentTools<EncounterDocument, EncounterData.EncounterInfo>
    {
        protected override string[] FileFields { get; } = new string[0];

        protected override string NameField => nameof(EncounterData.EncounterInfo.name);

        public EncounterTools(Func<EncounterDocument> getDocument) : base(getDocument)
        {
        }

        protected override void AfterChange(List<string> changed) => Document.Complete();

        protected override IEnumerable<(string Field, string Catalog, IEnumerable<string> Names)> GetNames()
        {
            EncounterData.EncounterInfo info = Document.Info;
            yield return (nameof(info.regions), "regions", info.regions);
            yield return (nameof(info.dominantTribes), "tribes", info.dominantTribes);
            yield return (nameof(info.redundantAbilities), "sigils", info.redundantAbilities);
            yield return (nameof(info.randomReplacementCards), "cards", info.randomReplacementCards);
            yield return (nameof(info.unlockedCardPrerequisites), "cards", info.unlockedCardPrerequisites);
            yield return (nameof(info.turns), "cards", info.turns.SelectMany(a => a.cardInfo).SelectMany(a => new[] { a.card, a.difficultyReplacement }));
        }

        public override string SetPicture(AgentArguments arguments) => throw new InvalidOperationException("An encounter has no pictures");

        public override void AddStatus(Dictionary<string, object> status)
        {
            Document.UpdatePreview();
            Document.RefreshAll();
            float power = EncounterPlan.GetPower(Document.Preview, Document.Difficulty);
            status["preview"] = new Dictionary<string, object>
            {
                ["difficulty"] = Document.Difficulty,
                ["turns"] = EncounterPlan.Build(Document).Select(a => a.Select(b => b.name).ToList()).ToList(),
                ["power"] = Math.Round(power, 1),
                ["expectedPower"] = EncounterPlan.GetExpectedPower(Document.Difficulty),
                ["balance"] = EncounterPlan.Describe(power, Document.Difficulty)
            };
        }

        public override void View(AgentArguments arguments)
        {
            if (arguments.Has("difficulty"))
            {
                Document.Difficulty = (int)arguments.Number("difficulty");
            }
            if (arguments.Has("seed"))
            {
                Document.Test.Seed = (int)arguments.Number("seed");
            }
            if (arguments.Has("turn"))
            {
                Document.Pick((int)arguments.Number("turn") - 1, arguments.Has("card") ? (int)arguments.Number("card") - 1 : -1);
            }
        }
    }
}
