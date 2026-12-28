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

        public int Seed = Random.Range(0, 100000);

        public void SetStage(int stage)
        {
            Stage = Mathf.Clamp(stage, 1, MaxStage);
            Difficulty = UsualDifficulties[Stage - 1];
        }
    }

    /// <summary>
    /// What a menu puts into the battle.
    /// </summary>
    public class TestBattle
    {
        public CardInfo Card;

        /// <summary>What the card grows into.</summary>
        public CardInfo Evolution;

        /// <summary>All the cards of the player, for a menu that tries a deck. There is no card then.</summary>
        public DeckInfo Deck;

        /// <summary>What is in the pack with that deck.</summary>
        public List<string> Items;

        /// <summary>What that deck is called.</summary>
        public string Name;
    }
}
