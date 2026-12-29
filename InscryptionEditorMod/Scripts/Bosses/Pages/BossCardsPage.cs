using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;

namespace InscryptionEditorMod.Bosses.Pages
{
    /// <summary>
    /// What is on the table when the battle starts.
    /// </summary>
    public class BossCardsPage : BookPage<BossDocument>
    {
        private BossCards Cards => Document.Info.startingCards;

        public override string Title => "Cards";

        public override void OnOpened() => Document.PickPhase(0);

        public override void Build(PageContent content)
        {
            content.Heading("Behind Leshy's cards");
            CardPlaces.Add(content, Book, () => Cards.queue);
            content.Heading("Leshy's side");
            CardPlaces.Add(content, Book, () => Cards.opponent);
            content.Heading("Your side");
            CardPlaces.Add(content, Book, () => Cards.player);
        }
    }
}
