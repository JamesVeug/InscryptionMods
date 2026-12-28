using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.StarterDecks.Pages
{
    /// <summary>
    /// The cards that the run starts with.
    /// </summary>
    public class DeckCardsPage : BookPage<StarterDeckDocument>
    {
        /// <summary>The decks of the game all have this many.</summary>
        private const int UsualCards = 3;

        private string[] Cards => Document.Info.cards;

        public override string Title => "Cards";

        public override void Build(PageContent content)
        {
            content.Heading($"In the deck: {Cards.Length}");
            for (int i = 0; i < Cards.Length; i++)
            {
                int index = i;
                CardInfo card = CardManager.AllCardsCopy.Find(a => a.name == Cards[index]);
                content.Item(Names.OfCard(Cards[i]), () => SetCards(Cards.Where((_, a) => a != index)), "Click to add another one of it",
                    () => SetCards(Cards.Take(index + 1).Concat(Cards.Skip(index))), () => card?.portraitTex);
            }
            content.Button("Add a card...", ShowCards, "Any card of the game or a mod");
            AddNotes(content);

            content.Heading("What the game adds");
            foreach (string added in NewRun.AddedNames)
            {
                content.Item(added, null);
            }
            content.Note("One of these comes with every deck. Pelts for a run after one that got past the first region, the others after one or more that were given up in it. The items are a squirrel in a bottle, pliers and a fish hook.");
        }

        private void AddNotes(PageContent content)
        {
            if (Cards.Length == 0)
            {
                content.Note("A deck without cards does not show on the start screen.");
            }
            else if (Cards.Length != UsualCards)
            {
                content.Note($"The decks of the game have {UsualCards} cards. {(Cards.Length > UsualCards ? "More makes a run easier" : "Fewer makes a run harder")}, but also changes how soon the good ones are drawn.");
            }

            List<string> withoutPicture = Document.GetInstalledCards().Where(a => a.pixelPortrait == null).Select(GameLists.GetCardName).Distinct().ToList();
            if (withoutPicture.Count > 0)
            {
                content.Note($"The start screen shows cards with their picture for Act 2, which {string.Join(" and ", withoutPicture)} {(withoutPicture.Count == 1 ? "does" : "do")} not have. That place stays empty there.");
            }

            List<string> missing = Document.GetMissingCards();
            if (missing.Count > 0)
            {
                content.Note($"Not installed: {string.Join(", ", missing)}. Players without the mod get the deck without {(missing.Count == 1 ? "it" : "them")}.");
            }
        }

        private void SetCards(IEnumerable<string> cards)
        {
            Document.SetCards(cards);
            Book.Rebuild();
        }

        private void ShowCards()
        {
            Book.Show(new Picker
            {
                Title = "Add a card",
                Options = GameLists.GetDeckCards(),
                Pick = option => SetCards(Cards.Append(option.Id))
            });
        }
    }
}
