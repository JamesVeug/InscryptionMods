using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Bosses.Pages;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Session;
using InscryptionEditorMod.Testing;
using JLPlugin.Data;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// What agents can do with a boss.
    /// </summary>
    internal class BossTools : DocumentTools<BossDocument, BossData>
    {
        private const string Icon = "icon";

        protected override string[] FileFields { get; } = { nameof(BossData.mapIcon) };

        protected override string NameField => nameof(BossData.name);

        public BossTools(Func<BossDocument> getDocument) : base(getDocument)
        {
        }

        protected override void Prepare(Dictionary<string, object> sent, BossData values)
        {
            if (values.phases != null && (values.phases.Count == 0 || values.phases.Count > BossData.MaxPhases))
            {
                throw new ArgumentException($"A boss has 1 to {BossData.MaxPhases} phases");
            }
            string unknown = values.dialogueEvents?.Select(a => a?.eventName).FirstOrDefault(a => !BossData.Moments.Contains(a));
            if (unknown != null)
            {
                throw new ArgumentException($"There is no moment {unknown}. eventName has to be one of {string.Join(", ", BossData.Moments)}");
            }
            foreach (BossChange change in values.phases?.SelectMany(a => a.changes ?? new List<BossChange>()) ?? new BossChange[0])
            {
                Check<BossData.ChangeType>(change.type, "type");
                Check<BossData.Side>(change.side, "side");
                Check<BossData.Place>(change.place, "place");
            }
        }

        private static void Check<T>(string value, string field) where T : struct
        {
            if (!string.IsNullOrEmpty(value) && !Enum.TryParse(value, true, out T _))
            {
                throw new ArgumentException($"{field} can't be {value}. It has to be one of {string.Join(", ", Enum.GetNames(typeof(T)))}");
            }
        }

        protected override void AfterChange(List<string> changed)
        {
            foreach (BossPhase phase in Document.Info.phases.Where(a => a != null))
            {
                phase.music = TakeOver(phase.music);
                phase.ambience = TakeOver(phase.ambience);
            }
            Document.Complete();
        }

        /// <summary>An agent can send the full path of a sound.</summary>
        private string TakeOver(string sound) => sound != null && Path.IsPathRooted(sound) ? Document.AddFile(CheckFile(sound)) : sound;

        protected override IEnumerable<(string Field, string Catalog, IEnumerable<string> Names)> GetNames()
        {
            BossData info = Document.Info;
            const string Phases = nameof(BossData.phases);
            yield return (Phases, "encounters", info.phases.Select(a => a.encounter));
            yield return (Phases, "masks", WithoutNone(info.phases.Select(a => a.mask)));
            yield return (Phases, "scenery", WithoutNone(info.phases.Select(a => a.scenery)));
            yield return (Phases, "sounds", WithoutNone(info.phases.SelectMany(a => new[] { a.music, a.ambience })).Where(a => !BossCatalog.IsSound(a)));
            yield return (Phases, "cards", info.phases.SelectMany(a => a.changes).SelectMany(a => a.cards.Append(a.from)));
            yield return (nameof(BossData.startingCards), "cards", info.startingCards.queue.Concat(info.startingCards.opponent).Concat(info.startingCards.player));
        }

        private static IEnumerable<string> WithoutNone(IEnumerable<string> names) => names.Where(a => a != null && a != BossData.None);

        /// <summary>
        /// One more picture of the icon on the map, or without any.
        /// </summary>
        public override string SetPicture(AgentArguments arguments)
        {
            if (arguments.Has("slot") && arguments.Text("slot") != Icon)
            {
                throw new ArgumentException($"A boss only has the slot {Icon}");
            }
            if (arguments.Flag("remove"))
            {
                Document.Change(Refresh.Contents, () => Document.Info.mapIcon.Clear());
                return Icon;
            }

            string path = CheckFile(arguments.Text("path"));
            if (!EditorStorage.IsImage(path))
            {
                throw new ArgumentException($"{path} is not a PNG or JPG");
            }
            Document.Change(Refresh.Contents, () => Document.Info.mapIcon.Add(Document.AddFile(path)));
            return Icon;
        }

        public override void AddStatus(Dictionary<string, object> status)
        {
            status["phase"] = Document.PickedPhase + 1;
            status["regions"] = BossCatalog.GetRegions(Document.Name);
        }

        public override void View(AgentArguments arguments)
        {
            if (arguments.Has("phase"))
            {
                Document.PickPhase((int)arguments.Number("phase") - 1);
            }
            if (arguments.Has("change"))
            {
                EditorSession.Current.Pages.OfType<BossPhasesPage>().First().Open((int)arguments.Number("change") - 1);
            }
        }

        public override void SetTest(AgentArguments arguments, TestSetup setup)
        {
            if (arguments.Has("stage") && !arguments.Has("difficulty"))
            {
                setup.Difficulty = BossDocument.GetDifficulty(setup.Stage);
            }
            if (arguments.Has("phase"))
            {
                setup.Phase = (int)arguments.Number("phase");
            }
        }
    }
}
