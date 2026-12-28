using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Testing;
using UnityEngine;
using Random = UnityEngine.Random;

namespace InscryptionEditorMod.StarterDecks.Pages
{
    /// <summary>
    /// How a battle starts with the deck, without playing one.
    /// </summary>
    public class HandsPage : BookPage<StarterDeckDocument>
    {
        private const float RowHeight = 1.05f;
        private const float NumberWidth = 1.2f;

        /// <summary>Without the squirrel.</summary>
        private const int CardsInHand = 3;

        private TestSetup Setup => Document.Test;

        public override string Title => "Hands";

        public override void Build(PageContent content)
        {
            HandsComparison hands = HandsComparison.Get(Document);
            content.Heading($"{hands.Shown.Hands.Count} opening hands");
            content.Choice("The game adds", NewRun.AddedNames, Document.RunsGivenUp, a => Document.RunsGivenUp = a, NewRun.AddedHint);
            content.Space(0.2f);
            for (int i = 0; i < hands.Shown.Hands.Count; i++)
            {
                AddHand(content, i + 1, hands.Shown.Hands[i]);
            }
            content.Note("Every hand also has a squirrel. The cards in grey need more than that to be played, or are pelts.");
            content.Value("With a card to play", $"{hands.Shown.PlayableHands} of {hands.Shown.Hands.Count}", "In the first turn, with that squirrel");
            content.Button("Draw other hands", () =>
            {
                Setup.Seed = Random.Range(0, 100000);
                Book.Rebuild();
            }, $"These are of seed {Setup.Seed}. A battle on the page Try it starts with the first one");

            content.Heading("Next to the decks of the game");
            AddComparison(content, "This deck", hands.Compared);
            foreach ((string deck, OpeningHands compared) in hands.OfTheGame)
            {
                AddComparison(content, deck, compared);
            }
            content.Note($"How many of {hands.Compared.Hands.Count} hands have a card to play in the first turn, and how many cards that are on average. The game always gives one if the deck has it, so less than 100% means: too few cards for one squirrel.");
        }

        private static void AddHand(PageContent content, int number, OpeningHand hand)
        {
            content.Add(RowHeight, (page, y) =>
            {
                page.Text(number.ToString(), new Rect(PageContent.Left, y, NumberWidth, 1f), color: PageSurface.FadedInk);
                float width = (PageContent.Width - NumberWidth) / CardsInHand;
                for (int i = 0; i < hand.Cards.Count; i++)
                {
                    Rect rect = new Rect(PageContent.Left + NumberWidth + i * width, y, width - 0.3f, 1f);
                    page.Text(GameLists.GetCardName(hand.Cards[i]), rect, color: hand.Playable.Contains(hand.Cards[i]) ? PageSurface.Ink : PageSurface.Line);
                }
            });
        }

        private static void AddComparison(PageContent content, string deck, OpeningHands hands)
        {
            content.Value(deck, $"{Mathf.RoundToInt(hands.PlayablePart * 100f)}%, {hands.PlayableCards:0.0} {(hands.PlayableCards == 1f ? "card" : "cards")}");
        }
    }
}
