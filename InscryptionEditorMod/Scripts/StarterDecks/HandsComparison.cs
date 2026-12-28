using System.Collections.Generic;
using System.Linq;
using InscryptionAPI.Ascension;

namespace InscryptionEditorMod.StarterDecks
{
    /// <summary>
    /// Opening hands of the deck, and how they compare with those of the game's own decks on the same seed.
    /// </summary>
    public class HandsComparison
    {
        private const int ShownHands = 10;

        /// <summary>Enough for a percentage.</summary>
        private const int ComparedHands = 200;

        private static HandsComparison last;

        private string madeFor;

        /// <summary>The ones to look at.</summary>
        public OpeningHands Shown { get; private set; }

        /// <summary>More of them, only to count.</summary>
        public OpeningHands Compared { get; private set; }

        public List<(string Deck, OpeningHands Hands)> OfTheGame { get; private set; }

        /// <summary>
        /// Draws them again only after something has changed that matters, because pages ask at every change.
        /// </summary>
        public static HandsComparison Get(StarterDeckDocument document)
        {
            int seed = document.Test.Seed;
            int given = document.RunsGivenUp;
            string key = $"{seed} {given} {string.Join(",", document.Info.cards)}";
            if (last?.madeFor != key)
            {
                last = new HandsComparison
                {
                    madeFor = key,
                    Shown = OpeningHands.Draw(document.Info.cards, given, seed, ShownHands),
                    Compared = OpeningHands.Draw(document.Info.cards, given, seed, ComparedHands),
                    OfTheGame = StarterDeckManager.BaseGameDecks.Select(a => (StarterDeckStorage.GetTitle(a), OpeningHands.Draw(a.CardNames, given, seed, ComparedHands))).ToList()
                };
            }
            return last;
        }
    }
}
