using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using InscryptionEditorMod.Effects.Pages;

namespace InscryptionEditorMod.Sigils.Pages
{
    /// <summary>
    /// What Leshy says the first time that the sigil does something, and the lines in its effect.
    /// </summary>
    internal class SigilLeshyPage : EffectLeshyPage
    {
        private const string FirstTime = "abilityLearnedDialogue";

        private new SigilDocument Document => (SigilDocument)base.Document;

        public override void Build(PageContent content)
        {
            bool isSigil = Document.Kind == SigilKind.Sigil;
            if (isSigil || !string.IsNullOrEmpty(Document.Tree.GetText(FirstTime)))
            {
                AddField(content, FirstTime, "First time seen", isSigil ? "Said the first time that it does something on a card of yours" : "Never said: the game only has this for a sigil with an icon on the card");
            }
            AddEffectLines(content);
        }
    }
}
