using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.StarterDecks
{
    /// <summary>
    /// The first cards of a battle, without the squirrel that is always there.
    /// </summary>
    public class OpeningHand
    {
        public List<CardInfo> Cards;

        /// <summary>Those that can be played at once, with that squirrel and the other cards.</summary>
        public List<CardInfo> Playable;
    }

    /// <summary>
    /// Draws opening hands with the code of the game, which makes sure of a card to play if the deck has one.
    /// </summary>
    public class OpeningHands
    {
        private const string FirstCard = "Squirrel";

        /// <summary>With that squirrel.</summary>
        private const int HandSize = 4;

        // Drawing one hand uses a few numbers in a row
        private const int SeedsPerHand = 10;

        public List<OpeningHand> Hands { get; } = new List<OpeningHand>();

        public int PlayableHands => Hands.Count(a => a.Playable.Count > 0);

        public float PlayablePart => PlayableHands / (float)Hands.Count;

        /// <summary>How many cards of a hand can be played.</summary>
        public float PlayableCards => (float)Hands.Average(a => a.Playable.Count);

        /// <summary>
        /// The same seed gives the same hands.
        /// </summary>
        /// <param name="cards">The starter deck. The game adds its own cards.</param>
        public static OpeningHands Draw(IEnumerable<string> cards, int runsGivenUp, int seed, int count)
        {
            OpeningHands hands = new OpeningHands();
            List<CardInfo> run = NewRun.Create(cards, runsGivenUp).Deck.Cards;
            CardInfo squirrel = CardLoader.GetCardByName(FirstCard);
            GameObject holder = new GameObject("Opening Hands");
            for (int i = 0; i < count; i++)
            {
                Deck deck = holder.AddComponent<Deck>();
                deck.Initialize(run, seed + i * SeedsPerHand);
                List<CardInfo> hand = deck.GetFairHand(HandSize, false, new List<CardInfo> { squirrel });
                hands.Hands.Add(new OpeningHand
                {
                    Cards = hand.Where(a => a != squirrel).ToList(),
                    Playable = hand.Where(a => a != squirrel && !a.HasTrait(Trait.Pelt) && deck.CardCanBePlayedByTurn2WithHand(a, hand)).ToList()
                });
            }
            Object.Destroy(holder);
            return hands;
        }
    }
}
