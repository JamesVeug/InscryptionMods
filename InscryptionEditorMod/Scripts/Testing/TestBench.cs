using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Regions;
using InscryptionEditorMod.Session;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Testing
{
    /// <summary>
    /// Plays a battle at the editor's table with what is being edited. Afterwards the table is loaded again, so nothing of the battle stays.
    /// </summary>
    internal static class TestBench
    {
        private const int CopiesOfOnlyCard = 4;

        /// <summary>The least cards in a deck of nothing but the ones that are tried.</summary>
        private const int MinOnlyCards = 8;

        private const string Sacrifice = "Squirrel";

        private static EditorType type;
        private static TestRunner runner;

        /// <summary>A battle is on the table. The keyboard and the mouse belong to the game.</summary>
        public static bool Playing { get; private set; }

        /// <summary>What the last battle was played with.</summary>
        public static TestSetup Setup { get; private set; }

        /// <summary>How the last battle went, or null.</summary>
        public static TestResult Result { get; private set; }

        /// <summary>The names of the cards that are tried. Empty for a deck or an encounter.</summary>
        private static List<string> cardNames;

        /// <summary>How many cards the deck has before an event. Null for a battle.</summary>
        private static int? deckSize;

        /// <summary>Where it starts.</summary>
        private static TestPlace place;

        /// <summary>The menu brought the encounter or the boss, so <see cref="TestSetup.Opponent"/> does not count.</summary>
        private static bool ownEncounter;

        public static bool AgainstDummies => Playing && !ownEncounter && TestOpponents.IsDummy(Setup.Opponent);

        public static void Reset()
        {
            Playing = false;
            Setup = null;
            Result = null;
        }

        public static void Start(EditorType editorType)
        {
            type = editorType;
            Setup = editorType.Document.Test;
            place = editorType.Document.OnlyTestPlace ?? Setup.Place;
            Result = new TestResult { Deck = TestDecks.GetLabel(GetDeck(editorType.Document)), Opponent = TestOpponents.GetLabel(Setup.Opponent) };

            CardBattleNodeData node;
            TestBattle battle;
            try
            {
                battle = editorType.PrepareTest(Setup);
                Playing = true;
                ownEncounter = battle.Encounter != null || battle.Boss != null;
                if (ownEncounter)
                {
                    Result.Opponent = battle.BossName ?? battle.Title;
                }
                if (battle.Deck != null)
                {
                    Result.Deck = battle.Title;
                }
                else if (battle.Cards != null && Setup.Deck == TestSetup.OnlyThisCard)
                {
                    Result.Deck = "Only cards to try";
                }
                cardNames = (battle.Cards ?? new List<CardInfo> { battle.Card }).Where(a => a != null).Select(a => a.name).ToList();
                node = PrepareRun(battle);
                deckSize = battle.Event == null ? (int?)null : RunState.Run.playerDeck.Cards.Count;
            }
            catch
            {
                Playing = false;
                Result = null;
                editorType.EndTest();
                throw;
            }

            EditorController.Instance.BeginTest();
            MapPreview.SetVisible(true);
            Singleton<GameMap>.Instance.HideMapImmediate();
            MapPreview.ShowLook(RunState.CurrentMapRegion);
            Singleton<ExplorableAreaManager>.Instance.SetHangingLightShadowStrength(1f, 0.25f);
            Singleton<ItemsManager>.Instance.UpdateItems(true);

            runner = new GameObject("Editor Test").AddComponent<TestRunner>();
            runner.CardName = battle.Title ?? battle.Card.DisplayedNameLocalized;
            runner.Cost = Setup.GiveCost && place == TestPlace.OpeningHand ? battle.Card : null;
            Singleton<ViewManager>.Instance.SwitchToView(View.Default);
            Singleton<GameFlowManager>.Instance.StartGameStateDirect(battle.Event == null ? GameState.CardBattle : GameState.SpecialCardSequence, (NodeData)battle.Event ?? node);
        }

        /// <summary>
        /// Ends the battle where it is.
        /// </summary>
        public static void Stop() => End(TestOutcome.Stopped);

        /// <summary>
        /// The same for a test that is only a part of a battle.
        /// </summary>
        public static void End(TestOutcome outcome)
        {
            Singleton<TurnManager>.Instance.StopAllCoroutines();
            Finish(outcome);
        }

        public static void Finish(TestOutcome outcome)
        {
            if (!Playing)
            {
                return;
            }

            // First, so a problem below can't make every try to go on end here again
            Playing = false;
            Result.Outcome = outcome;
            Result.Turns = Singleton<TurnManager>.Instance.TurnNumber;
            Result.Event = deckSize == null ? null : string.Join(", ", RunState.Run.playerDeck.Cards.Skip(deckSize.Value).Select(GameLists.GetCardName));
            Object.Destroy(runner.gameObject);
            type.EndTest();
            EditorSession.LoadTable();
        }

        #region Setting up

        /// <summary>
        /// The player can't have it, so it does not go in the deck.
        /// </summary>
        private static bool IsLeshysOnly(EditorDocument document) => document.OnlyTestPlace == TestPlace.LeshysBoard;

        /// <summary>
        /// The deck that is played with. One of only this card is impossible when the player can't have it.
        /// </summary>
        public static string GetDeck(EditorDocument document)
        {
            return IsLeshysOnly(document) && document.Test.Deck == TestSetup.OnlyThisCard ? TestDecks.All.First().name : document.Test.Deck;
        }

        private static CardBattleNodeData PrepareRun(TestBattle battle)
        {
            RunState run = RunState.Run;
            Setup.ApplyLuck();
            run.consumables.Clear();
            run.currency += battle.Teeth;
            SaveManager.SaveFile.RiggedDraws.Clear();
            if (battle.Deck != null)
            {
                run.playerDeck = battle.Deck;
                run.totems = new List<TotemDefinition>();
                run.consumables.AddRange(battle.Items);
            }
            else
            {
                AddDeck(run, battle);
            }

            if (battle.Boss != null)
            {
                return new BossBattleNodeData
                {
                    bossType = battle.Boss.Value,
                    specialBattleId = BossBattleSequencer.GetSequencerIdForBoss(battle.Boss.Value),
                    difficulty = Setup.Difficulty
                };
            }
            if (battle.Encounter != null)
            {
                // The game adds the boulders and trees itself, as in a run
                CardBattleNodeData node = Setup.LeshysTotem ? new TotemBattleNodeData() : new CardBattleNodeData();
                node.blueprint = battle.Encounter;
                node.difficulty = Setup.Difficulty;
                return node;
            }
            return new CardBattleNodeData
            {
                blueprint = TestOpponents.GetBlueprint(Setup.Opponent),
                difficulty = Setup.Difficulty,
                PredefinedStartConditions = new List<EncounterData.StartCondition> { GetStartCondition(battle) }
            };
        }

        /// <summary>
        /// A test deck with what is tried in it.
        /// </summary>
        private static void AddDeck(RunState run, TestBattle battle)
        {
            string deckName = GetDeck(type.Document);
            TestDeck deck = deckName == TestSetup.OnlyThisCard ? null : TestDecks.Get(deckName);
            run.playerDeck = new DeckInfo();
            run.totems = new List<TotemDefinition>();
            if (deck != null)
            {
                TestDecks.AddTo(run, deck, Setup.Stage);
            }
            for (int i = 0; i < (IsLeshysOnly(type.Document) || battle.Card == null || battle.Cards != null ? 0 : deck == null ? CopiesOfOnlyCard : 1); i++)
            {
                run.playerDeck.AddCard(CardLoader.GetCardByName(battle.Card.name));
            }
            for (int i = 0; battle.Cards != null && (i == 0 || deck == null && run.playerDeck.Cards.Count < MinOnlyCards); i++)
            {
                battle.Cards.ForEach(a => run.playerDeck.AddCard(CardLoader.GetCardByName(a.name)));
            }
            if (battle.Totem != null)
            {
                run.totems = new List<TotemDefinition> { battle.Totem };
            }

            run.consumables.AddRange(battle.Items ?? TestDecks.GetItems(deck, Setup.Stage));
            if (place == TestPlace.OpeningHand && battle.Card != null)
            {
                SaveManager.SaveFile.RiggedDraws.Add(battle.Card.name);
            }
        }

        private static EncounterData.StartCondition GetStartCondition(TestBattle battle)
        {
            // An encounter has the boulders and trees that it would have in a run
            EncounterData.StartCondition start = TestOpponents.IsDummy(Setup.Opponent)
                ? new EncounterData.StartCondition()
                : EncounterBuilder.BuildTerrainCondition(false, SaveManager.SaveFile.GetCurrentRandomSeed());

            CardInfo[] board = TestOpponents.GetBoard(Setup.Opponent);
            Array.Copy(board, start.cardsInOpponentSlots, board.Length);
            battle.Board?.ForEach(a => PlaceInFreeSlot(start.cardsInPlayerSlots, a));
            if (battle.Card == null)
            {
                return start;
            }

            switch (place)
            {
                case TestPlace.OpeningHand when Setup.GiveCost:
                    for (int i = 0; i < battle.Card.BloodCost; i++)
                    {
                        PlaceInFreeSlot(start.cardsInPlayerSlots, CardLoader.GetCardByName(Sacrifice));
                    }
                    break;
                case TestPlace.YourBoard:
                    PlaceInFreeSlot(start.cardsInPlayerSlots, battle.Card);
                    break;
                case TestPlace.Evolved:
                    PlaceInFreeSlot(start.cardsInPlayerSlots, battle.Evolution);
                    break;
                case TestPlace.LeshysBoard when battle.Card.HasTrait(Trait.Giant):
                    // It takes all the slots from the first one
                    start.cardsInOpponentSlots = new CardInfo[start.cardsInOpponentSlots.Length];
                    start.cardsInOpponentSlots[0] = battle.Card;
                    break;
                case TestPlace.LeshysBoard:
                    // Where the first card of the player usually goes
                    start.cardsInOpponentSlots[1] = battle.Card;
                    break;
            }
            return start;
        }

        /// <summary>
        /// The middle first, so there is a slot on both sides of it.
        /// </summary>
        private static void PlaceInFreeSlot(CardInfo[] slots, CardInfo card)
        {
            foreach (int slot in new[] { 1, 2, 0, 3 })
            {
                if (slots[slot] == null)
                {
                    slots[slot] = card;
                    return;
                }
            }
        }

        #endregion

        #region Watching

        public static void CountDamage(int damage, bool toPlayer)
        {
            if (Playing && toPlayer)
            {
                Result.DamageTaken += damage;
            }
            else if (Playing)
            {
                Result.DamageDealt += damage;
            }
        }

        public static void CountDeath(PlayableCard card, bool wasSacrifice)
        {
            if (Playing && !wasSacrifice && !card.OpponentCard && !card.Dead && card.Info.name != Sacrifice)
            {
                Result.Died.Add(card.Info.DisplayedNameEnglish);
            }
        }

        public static void CountPlayed(PlayableCard card)
        {
            if (Playing && !card.OpponentCard && cardNames.Contains(card.Info.name))
            {
                Result.TimesPlayed++;
            }
        }

        #endregion
    }
}
