using InscryptionEditorMod.Book;
using InscryptionEditorMod.Effects;
using InscryptionEditorMod.Effects.Pages;

namespace InscryptionEditorMod.Sigils.Pages
{
    /// <summary>
    /// What Leshy says the first time that the sigil does something, and the lines in its effect.
    /// </summary>
    internal class SigilDialoguePage : EffectDialoguePage
    {
        private const string FirstTime = "abilityLearnedDialogue";

        private new SigilDocument Document => (SigilDocument)base.Document;

        public override void Build(PageContent content)
        {
            content.Heading("The first time it is seen");
            if (Document.Kind == SigilKind.Sigil || GetFirstTime().Length > 0)
            {
                content.LongTextField(GetFirstTime, SetFirstTime, null, "Click to type what Leshy says. Empty: nothing");
            }
            if (Document.Kind != SigilKind.Sigil)
            {
                content.Note("The game only has this for a sigil with an icon on the card.");
            }
            base.Build(content);
        }

        private string GetFirstTime() => Document.Tree.GetText(FirstTime) ?? string.Empty;

        private void SetFirstTime(string text)
        {
            if (text != GetFirstTime())
            {
                Document.Set(FirstTime, text.Length == 0 ? null : text);
            }
        }
    }
}
