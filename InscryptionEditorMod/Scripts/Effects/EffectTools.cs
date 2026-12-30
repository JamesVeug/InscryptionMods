using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// What agents can do with a sigil or an item. They get and send the file as it is.
    /// </summary>
    internal abstract class EffectTools<TDocument> : DocumentTools where TDocument : EffectDocument
    {
        private const string GuidField = "GUID";

        private readonly Func<TDocument> getDocument;

        protected TDocument Document => getDocument();

        /// <summary>JSONLoader's class for the file.</summary>
        protected abstract Type DataType { get; }

        /// <summary>The field that names it, which has its own rules and undo step.</summary>
        protected abstract string NameField { get; }

        /// <summary>The fields that can have a language behind their name, like "name_es".</summary>
        protected abstract string[] Texts { get; }

        /// <summary>These belong to files, which have their own tool.</summary>
        protected abstract string[] FileFields { get; }

        /// <summary>The fields that JSONLoader reads, but that do nothing.</summary>
        protected virtual string[] UselessFields { get; } = new string[0];

        private IEnumerable<string> KnownFields => EffectFields.Of(DataType).Select(a => a.Name).Except(UselessFields);

        protected EffectTools(Func<TDocument> getDocument)
        {
            this.getDocument = getDocument;
        }

        public override Dictionary<string, object> Get(List<string> fields)
        {
            // Everything that the file can have, so an agent sees the names of what is left out
            return Document.Tree.Keys.Concat(KnownFields).Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(a => fields == null || fields.Contains(a, StringComparer.OrdinalIgnoreCase)).ToDictionary(a => a, a => Document.Tree.Get(a));
        }

        public override Dictionary<string, object> Set(Dictionary<string, object> sent)
        {
            sent = JsonTree.Copy(sent);
            foreach (string field in sent.Keys)
            {
                Check(field);
            }

            Dictionary<string, object> unknown = new Dictionary<string, object>();
            Normalize(sent, DataType, string.Empty, unknown);
            Rename(sent, NameField, Document.Rename);
            Rename(sent, GuidField, Document.SetGuid);
            if (sent.Count > 0)
            {
                Document.Change(Refresh.Everything, () =>
                {
                    foreach (KeyValuePair<string, object> value in sent)
                    {
                        Document.Tree.Set(value.Key, value.Value);
                    }
                });
            }
            return unknown;
        }

        private static void Rename(Dictionary<string, object> sent, string field, Func<string, string> rename)
        {
            string name = sent.GetText(field);
            if (name == null)
            {
                return;
            }
            sent.Set(field, null);
            string problem = rename(name);
            if (problem != null)
            {
                throw new ArgumentException(problem);
            }
        }

        private void Check(string field)
        {
            if (FileFields.Contains(field, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"{field} belongs to a file. Use editor_picture or editor_draw");
            }
            string start = field.Split('_')[0];
            if (!KnownFields.Contains(Texts.Contains(start, StringComparer.OrdinalIgnoreCase) ? start : field, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"There is no {field}. The fields are {string.Join(", ", KnownFields.Except(FileFields))}");
            }
        }

        #region Checking

        /// <summary>
        /// Gives every value the form in which JSONLoader reads it, and collects what it or the game does not know.
        /// </summary>
        /// <param name="path">Where this is in the file, for the answer.</param>
        private void Normalize(Dictionary<string, object> node, Type type, string path, Dictionary<string, object> unknown)
        {
            List<EffectField> fields = EffectFields.Of(type);
            foreach (string key in node.Keys.ToList())
            {
                string place = path + key;
                EffectField field = fields.Find(a => string.Equals(a.Name, key, StringComparison.OrdinalIgnoreCase));
                if (field == null)
                {
                    if (type != DataType)
                    {
                        unknown[place] = "JSONLoader has no such field. There are " + string.Join(", ", fields.Select(a => a.Name));
                    }
                    continue;
                }
                if (node[key] != null)
                {
                    node[key] = Normalize(node[key], field, type, place, unknown);
                    if (!Document.Owner.Guide.IsUsed(type, field))
                    {
                        unknown[place] = $"This does nothing for an {Document.Owner.Noun}, because there is no card that has it";
                    }
                }
            }
        }

        private object Normalize(object value, EffectField field, Type owner, string place, Dictionary<string, object> unknown)
        {
            switch (field.Kind)
            {
                case EffectFieldKind.Text:
                    if (value is Dictionary<string, object> || value is List<object>)
                    {
                        throw new ArgumentException($"{place} has to be a text, a number or an expression");
                    }
                    string text = JsonTree.ToText(value);
                    string problem = FindProblem(owner, field, text);
                    if (problem != null)
                    {
                        unknown[place] = problem;
                    }
                    return text;
                case EffectFieldKind.Number:
                    return int.TryParse(JsonTree.ToText(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) ? number : throw new ArgumentException($"{place} has to be a whole number");
                case EffectFieldKind.Flag:
                    return bool.TryParse(JsonTree.ToText(value), out bool flag) ? flag : throw new ArgumentException($"{place} has to be true or false");
                case EffectFieldKind.Texts:
                    return (value as List<object> ?? throw new ArgumentException($"{place} has to be a list of texts")).Select(a => (object)JsonTree.ToText(a)).ToList();
                case EffectFieldKind.Object:
                    // Texts in more languages are one text in the file
                    if (field.Type == typeof(TinyJson.LocalizableField))
                    {
                        return JsonTree.ToText(value);
                    }
                    Normalize(value as Dictionary<string, object> ?? throw new ArgumentException($"{place} has to be an object"), field.Type, place + ".", unknown);
                    return value;
                case EffectFieldKind.Objects:
                    List<object> list = value as List<object> ?? throw new ArgumentException($"{place} has to be a list of objects");
                    for (int i = 0; i < list.Count; i++)
                    {
                        Normalize(list[i] as Dictionary<string, object> ?? throw new ArgumentException($"{place} has to be a list of objects"), field.Type, $"{place}[{i}].", unknown);
                    }
                    return value;
                default:
                    return value;
            }
        }

        private string FindProblem(Type owner, EffectField field, string text)
        {
            if (owner == typeof(trigger) && field.Name == nameof(trigger.triggerType))
            {
                return Document.Owner.Triggers.FindProblem(text) is string problem ? $"{text}: {problem}. editor_list {Document.Owner.Noun}Triggers has them" : null;
            }
            if (!Document.Owner.HasCard && (text.Contains("[BaseCard") || text.Contains("[TurnsInPlay")))
            {
                return $"An {Document.Owner.Noun} is not a card, so there is no BaseCard. editor_list {Document.Owner.Noun}Expressions has what there is";
            }

            Func<List<Book.PickerOption>> names = Document.Owner.Guide.GetField(owner, field).Names;
            return names == null || text.Length == 0 || text == "None" || EffectGuide.IsExpression(text) || names().Exists(a => a.Id == text && a.Save == null) ? null : $"The game has no {text}";
        }

        #endregion
    }
}
