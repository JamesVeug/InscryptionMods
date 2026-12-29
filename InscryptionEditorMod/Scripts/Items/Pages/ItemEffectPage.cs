using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects.Pages;

namespace InscryptionEditorMod.Items.Pages
{
    /// <summary>
    /// What the item does, or the card that is in the bottle.
    /// </summary>
    internal class ItemEffectPage : EffectPage
    {
        private new ItemDocument Document => (ItemDocument)base.Document;

        public override void Build(PageContent content)
        {
            if (Document.BottledCard == null)
            {
                base.Build(content);
                return;
            }

            content.Heading("The card in the bottle");
            content.Value("Card", Names.OfCard(Document.BottledCard), "Click for another one", ShowCards);
            content.Note("Using the item puts this card in your hand. The bottle on the table shows it.");
            content.Space();
            content.Button("Give it an effect instead", () =>
            {
                Document.SetBottledCard(null);
                Book.Rebuild();
            }, "A stone with your icon, which can do anything a sigil can do");
        }

        private void ShowCards()
        {
            Book.Show(new Picker
            {
                Title = "Card in the bottle",
                Options = GameLists.GetCards(),
                IsPicked = a => a == Document.BottledCard,
                Pick = option => Document.SetBottledCard(option.Id)
            });
        }
    }
}
