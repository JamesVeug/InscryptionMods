using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Tribes.Pages
{
    /// <summary>
    /// Which of the player's own cards have the tribe.
    /// </summary>
    public class TribeCardsPage : BookPage<TribeDocument>
    {
        public override string Title => "Cards";

        public override void Build(PageContent content)
        {
            content.Heading("Your cards with this tribe");
            if (Document.Cards.Count == 0)
            {
                content.Note("None yet.");
            }
            foreach (string card in Document.Cards)
            {
                content.Item(Names.OfCard(card), () => Remove(card), IsOffered(card) ? null : "Not offered in card choices, so it can't come from a choice between tribes");
            }
            content.Button("Give it to your cards...", ShowCards, "They change when you save the tribe");
            content.Note("Cards of the game and of mods stay as they are. Open a copy of one in the menu for cards, and pick the tribe there on the Kind page.");
        }

        /// <summary>
        /// Whether the game has a card to give when the tribe is chosen. It does not offer a tribe without one.
        /// </summary>
        public static bool HasOfferedCard(TribeDocument document) => document.Cards.Exists(IsOffered);

        private static bool IsOffered(string name)
        {
            CardInfo card = CardManager.AllCardsCopy.Find(a => a.name == name);
            return card != null && card.temple == CardTemple.Nature && card.metaCategories.Contains(CardMetaCategory.ChoiceNode);
        }

        private void ShowCards()
        {
            List<PickerOption> options = OwnCards.GetOptions();
            Picker picker = Picker.ForList(Book, "Your cards", options, () => Document.Cards, Refresh.Everything);
            picker.EmptyText = options.Count == 0 ? "You have no cards of your own yet. Make them in the menu for cards." : picker.EmptyText;
            Book.Show(picker);
        }

        private void Remove(string card)
        {
            Document.Change(Refresh.Everything, () => Document.Cards.Remove(card));
            Book.Rebuild();
        }
    }
}
