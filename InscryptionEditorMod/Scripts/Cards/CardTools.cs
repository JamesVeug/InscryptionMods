using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DiskCardGame;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using JLPlugin.V2.Data;
using TinyJson;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// What agents can do with a card.
    /// </summary>
    internal class CardTools : DocumentTools<CardDocument, CardSerializeInfo>
    {
        private const string DecalSlot = "decal";

        protected override string[] FileFields { get; } =
        {
            "texture", "emissionTexture", "altTexture", "altEmissionTexture", "pixelTexture", "titleGraphic", "tailLostPortrait", "decals", "filePath", "modPrefix"
        };

        protected override string NameField => nameof(CardSerializeInfo.name);

        public CardTools(Func<CardDocument> getDocument) : base(getDocument)
        {
        }

        /// <summary>
        /// A text as it is in the file: the English one, or all of them by field name if there are translations.
        /// </summary>
        protected override object ToAnswer(object value)
        {
            return !(value is LocalizableField field) ? value
                : field.rows.Count > 1 ? field.rows.ToDictionary(a => a.Key, a => (object)a.Value)
                : (object)CardDocument.GetText(field);
        }

        /// <summary>
        /// "displayedName_es" is a translation of displayedName.
        /// </summary>
        protected override string ToFieldName(string sent)
        {
            string start = sent.Split('_')[0];
            return SameName(start, nameof(CardSerializeInfo.displayedName)) || SameName(start, nameof(CardSerializeInfo.description)) ? start : sent;
        }

        protected override object Merge(FieldInfo field, object old, object value, object sent)
        {
            if (value is LocalizableField texts)
            {
                foreach (KeyValuePair<string, string> row in texts.rows)
                {
                    ((LocalizableField)old).SetValue(row.Key, row.Value);
                }
                return old;
            }
            return value;
        }

        protected override void AfterChange(List<string> changed)
        {
            if (changed.Contains(nameof(CardSerializeInfo.specialStatIcon)))
            {
                CardRules.AddAbilityOfStatIcon(Document.Info);
            }
            if (changed.Contains(nameof(CardSerializeInfo.traits)) && CardRules.IsPartlyGiant(Document.Info))
            {
                CardRules.SetGiant(Document.Info, Document.Info.traits.Contains(nameof(Trait.Giant)));
            }
        }

        protected override IEnumerable<(string Field, string Catalog, IEnumerable<string> Names)> GetNames()
        {
            CardSerializeInfo info = Document.Info;
            yield return (nameof(info.abilities), "sigils", info.abilities);
            yield return (nameof(info.specialAbilities), "specialAbilities", info.specialAbilities);
            yield return (nameof(info.specialStatIcon), "statIcons", new[] { info.specialStatIcon });
            yield return (nameof(info.metaCategories), "metaCategories", info.metaCategories);
            yield return (nameof(info.appearanceBehaviour), "appearances", info.appearanceBehaviour);
            yield return (nameof(info.tribes), "tribes", info.tribes);
            yield return (nameof(info.traits), "traits", info.traits);
            yield return (nameof(info.evolveIntoName), "cards", new[] { info.evolveIntoName });
            yield return (nameof(info.tailName), "cards", new[] { info.tailName });
            yield return (nameof(info.iceCubeName), "cards", new[] { info.iceCubeName });
        }

        public override string SetPicture(AgentArguments arguments)
        {
            string id = arguments.Has("slot") ? arguments.Text("slot") : CardPictureSlot.Portrait.Id;
            bool remove = arguments.Flag("remove");
            string path = remove ? null : CheckFile(arguments.Text("path"));
            if (SameName(id, DecalSlot))
            {
                return SetDecal(path);
            }

            CardPictureSlot slot = CardPictureSlot.All.FirstOrDefault(a => SameName(a.Id, id))
                ?? throw new ArgumentException($"A card has no picture {id}. It has {string.Join(", ", CardPictureSlot.All.Select(a => a.Id))} and {DecalSlot}");
            EditorPicture picture = remove ? null : slot.Load(path, Document.Shape) ?? throw new ArgumentException($"{path} is not a PNG or JPG");
            Document.SetPicture(slot, picture);
            return picture == null ? null : $"{slot.Id}, {picture.Texture.width} x {picture.Texture.height}";
        }

        /// <param name="path">Null to take off all of them.</param>
        private string SetDecal(string path)
        {
            EditorPicture decal = path == null ? null : EditorPicture.Load(path) ?? throw new ArgumentException($"{path} is not a PNG or JPG");
            Document.Change(Refresh.Everything, () =>
            {
                if (decal == null)
                {
                    Document.Pictures.Decals.Clear();
                }
                else
                {
                    Document.Pictures.Decals.Add(decal);
                }
            });
            return $"decals on the card: {Document.Pictures.Decals.Count}";
        }

        public override void AddStatus(Dictionary<string, object> status)
        {
            status["pictures"] = CardPictureSlot.All.Where(a => Document.Pictures[a] != null).Select(a => a.Id).ToList();
            if (Document.Missing != null)
            {
                status["missing"] = Document.Missing;
            }
        }
    }
}
