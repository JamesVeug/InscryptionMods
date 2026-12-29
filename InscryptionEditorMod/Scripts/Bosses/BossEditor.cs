using System.Collections.Generic;
using DiskCardGame;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Bosses.Pages;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using InscryptionEditorMod.Testing;
using JLPlugin.Data;
using UnityEngine;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// The menu for bosses. Leshy sits across the table as he is in the phase that is picked.
    /// </summary>
    public class BossEditor : EditorType<BossDocument>
    {
        private readonly BossTable table = new BossTable();

        // What is on the table, to notice when something else has to be
        private int shownPhase;

        public override string Id => "boss";
        public override string Title => "Bosses";
        public override string Description => "What waits at the end of a region: its mask, music and table, what it plays with each candle, and what it says.";
        public override DocumentTools Tools { get; }
        public override bool HasTest => true;

        public BossEditor()
        {
            Tools = new BossTools(() => Current);
        }

        protected override List<BookPage> CreatePages()
        {
            return new List<BookPage>
            {
                new BossPage(),
                new BossLookPage(table),
                new BossPhasesPage(),
                new BossCardsPage(),
                new BossLeshyPage(),
                new BossTryPage(),
                new DecksPage()
            };
        }

        #region Opening

        public override List<PickerOption> GetNames() => BossCatalog.GetBosses();

        protected override BossDocument Create(string name) => BossDocument.CreateBlank(name);

        protected override BossDocument Load(string name, string copyName) => BossDocument.Open(name, copyName);

        #endregion

        #region On the table

        public override void Enter()
        {
            table.Create();
            Current.RefreshAll();
        }

        public override void Leave() => table.Clear();

        public override void Update(bool mouseInUse)
        {
            if (Current.TakeRefresh() != Refresh.None || shownPhase != Current.PickedPhase)
            {
                shownPhase = Current.PickedPhase;
                table.Show(Current);
            }
        }

        public override void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation) => BossTable.GetCamera(bookOpen, out position, out rotation);

        #endregion

        #region Testing

        public override TestBattle PrepareTest(TestSetup setup)
        {
            Opponent.Type boss = Current.RegisterForTest();
            foreach (string moment in BossData.Moments)
            {
                // As in the first fight against it, also in the next test
                DialogueEventsData.ResetEventRepeatCount(BossData.GetDialogueId(Current.Name, moment));
            }
            BossTestPart part = BossTestPart.Find(setup, Current.Info.phases.Count);
            BossTest.Begin(part);
            return new TestBattle { Boss = boss, BossName = Names.Spaced(Current.Name), Title = part.IsWhole ? Names.Spaced(Current.Name) : $"{Names.Spaced(Current.Name)}: {part.Label.ToLowerInvariant()}" };
        }

        public override void EndTest()
        {
            BossTest.End();
            Current.UnregisterTest();
        }

        #endregion
    }
}
