using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Encounters.Pages;
using InscryptionEditorMod.Pages;
using InscryptionEditorMod.Session;
using InscryptionEditorMod.Testing;
using UnityEngine;
using EncounterData = JLPlugin.Data.EncounterData;

namespace InscryptionEditorMod.Encounters
{
    /// <summary>
    /// The menu for encounters. The cards that Leshy plays lie on the table, a column for each turn.
    /// </summary>
    public class EncounterEditor : EditorType<EncounterDocument>
    {
        private readonly EncounterTable table = new EncounterTable();
        private readonly PreviewPage previewPage = new PreviewPage();

        // What is on the table, to notice when something else has to be
        private string shown;

        public override string Id => "encounter";
        public override string Title => "Encounters";
        public override string Description => "The battles on the map: what Leshy plays in each turn, and how that grows. See it at every difficulty, and fight it.";
        public override DocumentTools Tools { get; }
        public override bool HasTest => true;

        public EncounterEditor()
        {
            Tools = new EncounterTools(() => Current);
        }

        protected override List<BookPage> CreatePages()
        {
            return new List<BookPage>
            {
                new EncounterPage(),
                new TurnsPage(),
                new RandomPage(),
                new TotemPage(),
                new RarePage(),
                previewPage,
                new EncounterTryPage(),
                new DecksPage()
            };
        }

        #region Opening

        public override List<PickerOption> GetNames()
        {
            List<PickerOption> options = GameLists.GetEncounters();
            foreach (PickerOption option in options)
            {
                if (EncounterStorage.IsOwnEncounter(option.Id))
                {
                    option.Label += " (yours)";
                }
            }
            return options.OrderByDescending(a => EncounterStorage.IsOwnEncounter(a.Id)).ToList();
        }

        protected override EncounterDocument Create(string name) => EncounterDocument.CreateBlank(name);

        protected override EncounterDocument Load(string name, string copyName) => EncounterDocument.Open(name, copyName);

        #endregion

        #region On the table

        public override void Enter()
        {
            table.Create();
            shown = null;
            Current.RefreshAll();
        }

        public override void Leave() => table.Clear();

        public override void Update(bool mouseInUse)
        {
            EditorBook book = EditorController.Instance.Book;
            bool played = book.CurrentPage == previewPage || book.CurrentPage is TryPage;
            string wanted = played ? $"{Current.Difficulty} {Current.Test.Seed} {Current.Test.Stage}" : $"plan {Current.PickedTurn} {Current.PickedCard}";
            wanted += $" {Screen.width} {Screen.height}";
            if (Current.UpdatePreview() || shown != wanted)
            {
                shown = wanted;
                table.Show(played ? GetPlayed() : GetPlan());
            }
        }

        public override void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation) => CardStage.GetCamera(bookOpen, out position, out rotation);

        /// <summary>
        /// What Leshy plays at the difficulty of the preview.
        /// </summary>
        private List<List<PlannedCard>> GetPlayed()
        {
            return EncounterPlan.Build(Current).Select(a => a.Select(b => new PlannedCard { Card = b }).ToList()).ToList();
        }

        /// <summary>
        /// Every card with what can happen to it, also those that are not installed.
        /// </summary>
        private List<List<PlannedCard>> GetPlan()
        {
            return Current.Info.turns.Select((turn, i) => turn.cardInfo.Select((card, j) => GetPlanned(card, i == Current.PickedTurn && j == Current.PickedCard)).ToList()).ToList();
        }

        private static PlannedCard GetPlanned(EncounterData.TurnCardInfo card, bool picked)
        {
            // Without a card of its own there is only the one that comes later
            string name = card.card.Length > 0 ? card.card : card.difficultyReplacement;
            CardInfo found = CardManager.AllCardsCopy.CardByName(name);
            string caption = CardTexts.Describe(card);
            if (found == null)
            {
                string missing = name.Length == 0 ? "no card" : $"{name} is missing";
                caption = caption.Length == 0 ? missing : $"{missing}\n{caption}";
            }
            return new PlannedCard { Card = found, Caption = caption, Picked = picked };
        }

        #endregion

        #region Testing

        public override TestBattle PrepareTest(TestSetup setup)
        {
            EncounterBlueprintData encounter = Current.RegisterForTest();
            return new TestBattle { Encounter = encounter, Title = Names.Spaced(encounter.name) };
        }

        public override void EndTest() => Current.UnregisterTest();

        #endregion
    }
}
