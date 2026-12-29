using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;

namespace InscryptionEditorMod.Cards.Pages
{
    /// <summary>
    /// What Leshy says about the card. What a talking card says itself is on the page Lines.
    /// </summary>
    public class CardLeshyPage : LeshyPage<CardDocument>
    {
        protected override Refresh LineRefresh => Refresh.Contents;

        public override void Build(PageContent content)
        {
            AddLine(content, new LeshyLine
            {
                Name = "First time offered",
                When = "Said the first time that you can pick the card",
                Get = () => CardDocument.GetText(Document.Info.description),
                Set = a => CardDocument.SetText(Document.Info.description, a)
            });
        }
    }
}
