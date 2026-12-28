using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JLPlugin.V2.Data;

namespace InscryptionEditorMod.Cards.Pages
{
    /// <summary>
    /// What the card can do.
    /// </summary>
    public class SigilsPage : BookPage<CardDocument>
    {
        private CardSerializeInfo Info => Document.Info;

        public override string Title => "Sigils";

        public override void Build(PageContent content)
        {
            CardLists.Add(content, Book, Document, "Sigils", "None yet. A card shows up to two sigils well; more become small.", "Add sigils...",
                GameLists.GetSigils, () => Info.abilities, a => Info.abilities = a);
            CardLists.Add(content, Book, Document, "Hidden abilities", "What single cards do without a sigil for it. Many only work on the card they were made for.", "Add hidden abilities...",
                GameLists.GetSpecialAbilities, () => Info.specialAbilities, a => Info.specialAbilities = a);
        }
    }
}
