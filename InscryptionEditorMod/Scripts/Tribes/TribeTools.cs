using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Testing;
using JLPlugin.Data;

namespace InscryptionEditorMod.Tribes
{
    /// <summary>
    /// What agents can do with a tribe.
    /// </summary>
    internal class TribeTools : DocumentTools<TribeDocument, TribeList.TribeInfo>
    {
        /// <summary>Not in the file of the tribe but in those of the cards.</summary>
        private const string CardsField = "cards";

        private const string IconSlot = "icon";
        private const string BackSlot = "back";

        protected override string[] FileFields { get; } = { "guid", "tribeIcon", "choiceCardBackTexture" };

        protected override string NameField => nameof(TribeList.TribeInfo.name);

        public TribeTools(Func<TribeDocument> getDocument) : base(getDocument)
        {
        }

        public override Dictionary<string, object> Get(List<string> fields)
        {
            Dictionary<string, object> values = base.Get(fields);
            if (fields == null || fields.Exists(a => SameName(a, CardsField)))
            {
                values[CardsField] = Document.Cards;
            }
            return values;
        }

        public override Dictionary<string, object> Set(Dictionary<string, object> sent)
        {
            // Until it is saved the id goes along with the name, as in the book
            string titleKey = sent.Keys.FirstOrDefault(a => SameName(a, nameof(TribeList.TribeInfo.displayedName)));
            if (titleKey != null && !Document.HasFixedName && !sent.Keys.Any(a => SameName(a, NameField)))
            {
                string id = Document.ToValidName(sent[titleKey] as string ?? "");
                if (Document.CheckNewName(id) == null)
                {
                    sent = new Dictionary<string, object>(sent) { [NameField] = id };
                }
            }

            string key = sent.Keys.FirstOrDefault(a => SameName(a, CardsField));
            if (key == null)
            {
                return base.Set(sent);
            }

            List<string> cards = (sent[key] as List<object> ?? throw new ArgumentException($"{CardsField} has to be a list of names")).OfType<string>().Distinct().ToList();
            List<string> foreign = cards.FindAll(a => !CardStorage.IsOwnCard(a));
            if (foreign.Count > 0)
            {
                throw new ArgumentException($"Only the user's own cards can change, not {string.Join(", ", foreign)}. Make a copy of a card with editor_load");
            }
            Dictionary<string, object> unknown = base.Set(sent.Where(a => a.Key != key).ToDictionary(a => a.Key, a => a.Value));
            Document.Change(Refresh.Contents, () =>
            {
                Document.Cards.Clear();
                Document.Cards.AddRange(cards);
            });
            return unknown;
        }

        protected override IEnumerable<(string Field, string Catalog, IEnumerable<string> Names)> GetNames() => Enumerable.Empty<(string, string, IEnumerable<string>)>();

        public override string SetPicture(AgentArguments arguments)
        {
            string slot = arguments.Has("slot") ? arguments.Text("slot") : IconSlot;
            bool isIcon = SameName(slot, IconSlot);
            if (!isIcon && !SameName(slot, BackSlot))
            {
                throw new ArgumentException($"A tribe has no picture {slot}. It has {IconSlot} and {BackSlot}");
            }

            if (!isIcon && arguments.Flag("fromIcon"))
            {
                Document.SetBackFromIcon();
                return $"{slot}, made from the icon";
            }

            string path = arguments.Flag("remove") ? null : CheckFile(arguments.Text("path"));
            EditorPicture picture = path == null ? null
                : EditorPicture.Load(path, isIcon ? TribeDocument.IconSize : TribeDocument.BackSize) ?? throw new ArgumentException($"{path} is not a PNG or JPG");
            if (isIcon)
            {
                Document.SetIcon(picture);
            }
            else
            {
                Document.SetBack(picture);
            }
            return picture == null ? null : $"{slot}, {picture.Texture.width} x {picture.Texture.height}";
        }

        public override void AddStatus(Dictionary<string, object> status)
        {
            status["icon"] = EditorPicture.Describe(Document.Icon, Document.Info.tribeIcon);
            status["cardBack"] = Document.Back == null ? "Made from the icon" : EditorPicture.Describe(Document.Back);
            status[CardsField] = Document.Cards;
        }

        public override void SetTest(AgentArguments arguments, TestSetup setup)
        {
            if (arguments.Has("sigil"))
            {
                string sigil = arguments.Text("sigil");
                Document.TribeTest.Sigil = AgentCatalogs.FindUnknown("sigils", new[] { sigil }).Count == 0 ? sigil : throw new ArgumentException($"There is no sigil {sigil}. editor_list sigils has the names");
            }
            if (arguments.Has(CardsField))
            {
                List<string> cards = arguments.Texts(CardsField);
                List<string> unknown = AgentCatalogs.FindUnknown("cards", cards);
                Document.TribeTest.BorrowedCards = unknown.Count == 0 ? cards : throw new ArgumentException($"There are no cards {string.Join(", ", unknown)}. editor_list cards has the names");
            }
        }
    }
}
