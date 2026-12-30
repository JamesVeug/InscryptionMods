using System.Collections.Generic;
using DiskCardGame;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Bosses.Pages;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using InscryptionEditorMod.Session;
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
        private const float FileCheckInterval = 1f;

        private readonly BossTable table = new BossTable();
        private readonly BossDrawPage drawPage;
        private readonly BossPropsPage propsPage;

        // What is on the table, to notice when something else has to be
        private int shownPhase;
        private float nextFileCheck;

        public override string Id => "boss";
        public override string Title => "Bosses";
        public override string Description => "What waits at the end of a region: its mask, music and table, what it plays with each candle, and what it says.";
        public override DocumentTools Tools { get; }
        public override bool HasTest => true;

        public BossEditor()
        {
            Tools = new BossTools(() => Current);
            drawPage = new BossDrawPage();
            propsPage = new BossPropsPage(table, drawPage);
        }

        protected override List<BookPage> CreatePages()
        {
            return new List<BookPage>
            {
                new BossPage(drawPage),
                new BossLookPage(table),
                propsPage,
                drawPage,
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
            EditorBook book = EditorController.Instance.Book;
            if (Time.unscaledTime >= nextFileCheck)
            {
                nextFileCheck = Time.unscaledTime + FileCheckInterval;
                if (Current.ReloadChanged())
                {
                    Current.Changed(Refresh.Everything);
                    book.Notify("Loaded the changed picture");
                    book.Rebuild();
                }
            }

            if (Current.TakeRefresh() != Refresh.None || shownPhase != Current.PickedPhase)
            {
                shownPhase = Current.PickedPhase;
                table.Show(Current);
            }
            table.Update();
        }

        public override void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation)
        {
            BookPage page = EditorController.Instance.Book.CurrentPage;
            if (bookOpen && page == drawPage && drawPage.TryGetCamera(out position, out rotation))
            {
                return;
            }
            if (bookOpen && page == propsPage && propsPage.TryGetCamera(out position, out rotation))
            {
                return;
            }
            BossTable.GetCamera(bookOpen, out position, out rotation);
        }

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
