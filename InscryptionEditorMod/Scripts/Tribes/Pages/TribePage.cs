using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using JLPlugin.Data;

namespace InscryptionEditorMod.Tribes.Pages
{
    /// <summary>
    /// Opening, saving and naming the tribe, and where it is offered.
    /// </summary>
    public class TribePage : DocumentPage<TribeDocument>
    {
        private TribeList.TribeInfo Info => Document.Info;

        public override string Title => "Tribe";
        protected override string Noun => "tribe";
        protected override string NewHint => "Starts without an icon";

        public override void Build(PageContent content)
        {
            if (Document.HasFixedName)
            {
                content.Value("Name", Document.Name, "Cards and runs know the tribe by this, so it can't change anymore");
            }
            else
            {
                AddName(content, "Name", () => Document.Name, "Cards know the tribe by this. It can't change anymore once the tribe is saved");
            }
            AddButtons(content);

            content.Heading("Where it is offered");
            content.Toggle("In tribe choices", () => Info.appearInTribeChoices, a => Info.appearInTribeChoices = a, Refresh.Contents, "The event on the map that shows three card backs");
            if (Info.appearInTribeChoices && !TribeCardsPage.HasOfferedCard(Document))
            {
                content.Note("The game leaves it out until a card has the tribe that is offered in card choices. Give it to one on the Cards page.");
            }
            content.Note("The Woodcarver can offer a totem top for it as soon as a card of the tribe is in the deck.");
        }
    }
}
