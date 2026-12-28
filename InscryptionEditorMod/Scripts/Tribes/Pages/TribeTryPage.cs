using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using InscryptionEditorMod.Testing;

namespace InscryptionEditorMod.Tribes.Pages
{
    /// <summary>
    /// Trying the tribe: a choice that offers it, and a battle with a totem for it.
    /// </summary>
    public class TribeTryPage : TryPage
    {
        private const string OnlyTheseCards = "Only the cards below";

        private new TribeDocument Document => (TribeDocument)base.Document;

        private TribeTest Test => Document.TribeTest;

        public override void Build(PageContent content)
        {
            AddResult(content);

            content.Heading("A choice between tribes");
            content.Button("Offer it", () => Start(TribeEditor.ChoiceEvent), "Like the event on the map, with two tribes of the game next to it");
            if (!Document.Info.appearInTribeChoices)
            {
                content.Note("In a run the game never offers this tribe, because that is off on the first page.");
            }

            content.Heading("A battle with its totem");
            content.Value("The totem gives", GameLists.GetSigils().Find(a => a.Id == Test.Sigil)?.Label ?? Test.Sigil, "Every card of the tribe gets this sigil", ShowSigils);
            AddOpponent(content);
            content.Value("Deck", Setup.Deck == TestSetup.OnlyThisCard ? OnlyTheseCards : Setup.Deck, "The cards below are added to it", ShowOwnDecks);
            AddStage(content);
            content.Button("Start the battle", () => Start(null), "It does not have to be saved");

            content.Heading("Cards with the tribe");
            foreach (string card in Test.GetCards(Document))
            {
                bool own = Document.Cards.Contains(card);
                content.Item(Names.OfCard(card), own ? null : () => RemoveCard(card), own ? "One of yours, from the Cards page" : "Has the tribe only in the test");
            }
            content.Button("Other cards for the test...", ShowCards, "Cards of the game that get the tribe only in the test");

            AddLuck(content);
            AddStopNote(content);
        }

        private void Start(string playedEvent)
        {
            Setup.Event = playedEvent;
            Play();
        }

        private void RemoveCard(string card)
        {
            Test.BorrowedCards.Remove(card);
            Book.Rebuild();
        }

        private void ShowOwnDecks()
        {
            List<PickerOption> options = TestDecks.GetOptions();
            PickerOption only = options.Find(a => a.Id == TestSetup.OnlyThisCard);
            only.Label = OnlyTheseCards;
            only.Hint = "To draw nothing else";
            ShowDecks(options);
        }

        private void ShowSigils()
        {
            Book.Show(new Picker
            {
                Title = "The totem gives",
                Options = GameLists.GetSigils(),
                IsPicked = a => a == Test.Sigil,
                Pick = option => Test.Sigil = option.Id
            });
        }

        private void ShowCards()
        {
            Book.Show(new Picker
            {
                Title = "Cards for the test",
                Options = GameLists.GetDeckCards().Where(a => !Document.Cards.Contains(a.Id)).ToList(),
                Multiple = true,
                IsPicked = a => Test.BorrowedCards.Contains(a),
                Pick = option =>
                {
                    if (!Test.BorrowedCards.Remove(option.Id))
                    {
                        Test.BorrowedCards.Add(option.Id);
                    }
                }
            });
        }
    }
}
