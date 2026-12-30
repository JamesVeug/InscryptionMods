using System.Collections.Generic;
using DiskCardGame;
using UnityEngine;
using Random = UnityEngine.Random;

namespace InscryptionEditorMod.Testing
{
    /// <summary>
    /// Where the card that is tried starts.
    /// </summary>
    public enum TestPlace
    {
        OpeningHand,
        YourBoard,
        LeshysBoard,
        Evolved
    }

    /// <summary>
    /// What a test battle is played with.
    /// </summary>
    public class TestSetup
    {
        /// <summary>The id for a deck of nothing but the card that is tried.</summary>
        public const string OnlyThisCard = "";

        public const int MaxStage = 4;
        public const int MaxSeed = 99999;

        // Cards of an encounter stay away above 20, and the game adds 1 when no challenge is on
        public const int MaxDifficulty = 19;

        // In the middle of what the game uses for the fights of a region. There are none at the final boss
        private static readonly int[] UsualDifficulties = { 2, 8, 14, 17 };

        public string Deck = OnlyThisCard;

        /// <summary>Which region the deck has reached, from 1. The last one is the final boss.</summary>
        public int Stage = 1;

        public int Difficulty = UsualDifficulties[0];
        public string Opponent = TestOpponents.Wall;
        public TestPlace Place = TestPlace.OpeningHand;

        /// <summary>Start with everything the card costs.</summary>
        public bool GiveCost = true;

        /// <summary>Leshy has a totem, which only an encounter that is tried can have.</summary>
        public bool LeshysTotem;

        public int Seed = GetRandomSeed();

        /// <summary>What is played instead of a battle, for a menu that has that. Null for a battle.</summary>
        public string Event;

        /// <summary>The phase that a boss starts with, from 1.</summary>
        public int Phase = 1;

        public static int GetRandomSeed() => Random.Range(0, MaxSeed + 1);

        /// <summary>
        /// Gives the throwaway run the stage and the seed. The game adds the number of the place on the map to the seed. That is
        /// another one each time the table loads, so it is taken off: the same seed has to give the same battle.
        /// </summary>
        public void ApplyLuck()
        {
            RunState.Run.regionTier = Stage - 1;
            AscensionSaveData.Data.currentRunSeed = Seed;
            SaveManager.SaveFile.randomSeed = -RunState.Run.currentNodeId;
        }

        public void SetStage(int stage)
        {
            Stage = Mathf.Clamp(stage, 1, MaxStage);
            Difficulty = UsualDifficulties[Stage - 1];
        }
    }

    /// <summary>
    /// What a menu puts into the battle: a card, a deck, an encounter or a boss.
    /// </summary>
    public class TestBattle
    {
        /// <summary>Null if a deck or an encounter is tried.</summary>
        public CardInfo Card;

        /// <summary>What the card grows into.</summary>
        public CardInfo Evolution;

        /// <summary>What is tried, if that is not the card.</summary>
        public string Title;

        /// <summary>Everything that is added to the deck, if that is more than the card.</summary>
        public List<CardInfo> Cards;

        /// <summary>All the cards of the player, to try that deck.</summary>
        public DeckInfo Deck;

        /// <summary>What is in the pack, instead of the items of the test deck.</summary>
        public List<string> Items;

        /// <summary>Cards on the player's side from the start. Null for none.</summary>
        public List<CardInfo> Board;

        /// <summary>What Leshy plays, to try that encounter.</summary>
        public EncounterBlueprintData Encounter;

        /// <summary>The boss to fight, instead of a normal battle.</summary>
        public Opponent.Type? Boss;

        /// <summary>For the result.</summary>
        public string BossName;

        /// <summary>What the player can pay with.</summary>
        public int Teeth;

        /// <summary>The player's totem, instead of the one of the deck.</summary>
        public TotemDefinition Totem;

        /// <summary>An event of the map to play instead of a battle.</summary>
        public SpecialNodeData Event;
    }
}
