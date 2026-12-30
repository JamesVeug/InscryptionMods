using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;

namespace InscryptionEditorMod.Items
{
    /// <summary>
    /// What agents can do with an item. They get and send the file as it is.
    /// </summary>
    internal class ItemTools : EffectTools<ItemDocument>
    {
        protected override Type DataType => typeof(JLPlugin.Data.ItemData);
        protected override string NameField => ItemDocument.NameField;
        protected override string[] Texts { get; } = { ItemDocument.NameField, ItemDocument.RulebookText, ItemDocument.LeshysText };
        protected override string[] FileFields { get; } = { ItemDocument.IconField };
        protected override string[] UselessFields { get; } = { "activationCost" };

        public ItemTools(Func<ItemDocument> getDocument) : base(getDocument)
        {
        }

        public override Dictionary<string, object> Set(Dictionary<string, object> sent)
        {
            Dictionary<string, object> unknown = base.Set(sent);
            void Check(string field, string problem, Func<string, bool> isKnown)
            {
                string value = sent.GetText(field);
                if (!string.IsNullOrEmpty(value) && !isKnown(value))
                {
                    unknown[field] = problem;
                }
            }

            Check(ItemDocument.BottledCardField, "The game has no such card. editor_list cards has the names", a => AgentCatalogs.FindUnknown("cards", new[] { a }).Count == 0);
            Check(ItemDocument.ModelField, "The models are " + string.Join(", ", Enumerable.Range(0, ItemModels.Names.Count).Select(ItemModels.GetId)), a => ItemModels.GetIndex(a) >= 0);
            Check(ItemDocument.CategoryField, "The rulebooks are " + string.Join(", ", ItemRulebooks.Ids), a => ItemRulebooks.Ids.Contains(a));
            foreach (string field in ItemDocument.SoundFields)
            {
                Check(field, "The game has no such sound. editor_list itemSounds has the names", a => ItemSounds.GetOptions().Exists(b => string.Equals(b.Id, a, StringComparison.OrdinalIgnoreCase)));
            }
            return unknown;
        }

        public override string SetPicture(AgentArguments arguments)
        {
            string id = arguments.Has("slot") ? arguments.Text("slot") : "icon";
            if (!string.Equals(id, "icon", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"An item has no picture {id}. It has icon");
            }

            EditorPicture picture = null;
            if (!arguments.Flag("remove"))
            {
                string path = CheckFile(arguments.Text("path"));
                picture = EditorPicture.Load(path, ItemDocument.IconSize) ?? throw new ArgumentException($"{path} is not a PNG or JPG");
            }
            Document.SetIcon(picture);
            return picture == null ? null : $"{id}, {picture.Texture.width} x {picture.Texture.height}";
        }

        public override void AddStatus(Dictionary<string, object> status)
        {
            status["kind"] = Document.BottledCard == null ? "effect" : "bottle";
            status["pictures"] = Document.Icon == null ? new string[0] : new[] { "icon" };
            status["yourCard"] = Document.YourCard;
            status["leshysCard"] = Document.LeshysCard;
            if (Document.Missing != null)
            {
                status["missing"] = Document.Missing;
            }
            if (Document.Problem != null)
            {
                status["problem"] = Document.Problem;
            }
        }
    }
}
