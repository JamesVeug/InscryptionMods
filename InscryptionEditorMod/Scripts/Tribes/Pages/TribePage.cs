using System.Linq;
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
            content.TextField("Name", () => Info.displayedName, SetTitle, "Only shown in lists, like those of this editor. You can always change it");
            if (Document.HasFixedName)
            {
                content.Value("Id", Document.Name, "Cards and runs know the tribe by this, so it stays when you change the name");
            }
            else
            {
                AddName(content, "Id", () => Document.Name, "Cards know the tribe by this. It can't change anymore once the tribe is saved");
            }
            AddButtons(content);

            content.Heading("Where it is offered");
            content.Toggle("In tribe choices", () => Info.appearInTribeChoices, a => Info.appearInTribeChoices = a, Refresh.Contents, "The event on the map that shows three card backs");
            if (Info.appearInTribeChoices && !TribeCardsPage.HasOfferedCard(Document))
            {
                content.Note("The game leaves it out until a card has the tribe that is offered in card choices. Give it to one on the Cards page.");
            }
            content.Toggle("As a totem top", () => Info.appearInTotemChoices == true, a => Info.appearInTotemChoices = a, Refresh.Contents, "At the Woodcarver. The totem gives a sigil to all cards of the tribe");

            content.Heading("What it is");
            content.LongTextField(() => Info.description, a => Document.Change(Refresh.Contents, () => Info.description = a), null, "The game does not show this, but another mod can. Click to type");
        }

        private void SetTitle(string text)
        {
            if (!text.Any(char.IsLetterOrDigit))
            {
                Book.Notify("A tribe needs a name");
                return;
            }
            Document.SetTitle(text.Trim());
        }
    }
}
