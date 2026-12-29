using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using JLPlugin.Data;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// What agents can do with a sigil. They get and send the file as it is.
    /// </summary>
    internal class SigilTools : DocumentTools
    {
        private const string NameField = "name";

        /// <summary>These belong to files, which have their own tool.</summary>
        private static readonly string[] FileFields = { "texture", "pixelTexture" };

        private readonly Func<SigilDocument> getDocument;

        private SigilDocument Document => getDocument();

        public SigilTools(Func<SigilDocument> getDocument)
        {
            this.getDocument = getDocument;
        }

        public override Dictionary<string, object> Get(List<string> fields)
        {
            // Everything that a sigil can have, so an agent sees the names of what is left out
            return Document.Tree.Keys.Concat(EffectFields.Of(typeof(SigilData)).Select(a => a.Name)).Distinct(StringComparer.OrdinalIgnoreCase)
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
            Normalize(sent, typeof(SigilData), string.Empty, unknown);

            // Renaming has its own rules and undo step
            string name = sent.GetText(NameField);
            if (name != null)
            {
                sent.Set(NameField, null);
                string problem = Document.Rename(name);
                if (problem != null)
                {
                    throw new ArgumentException(problem);
                }
            }

            string guid = sent.GetText("GUID");
            if (guid != null)
            {
                sent.Set("GUID", null);
                string problem = Document.SetGuid(guid);
                if (problem != null)
                {
                    throw new ArgumentException(problem);
                }
            }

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

        private static void Check(string field)
        {
            if (FileFields.Contains(field, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"{field} belongs to a file. Use editor_picture or editor_draw");
            }
            List<string> known = EffectFields.Of(typeof(SigilData)).Select(a => a.Name).ToList();
            if (!known.Contains(WithoutLanguage(field), StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"There is no {field}. The fields are {string.Join(", ", known.Except(FileFields))}");
            }
        }

        /// <summary>"name_es" is a translation of name.</summary>
        private static string WithoutLanguage(string field)
        {
            string start = field.Split('_')[0].ToLowerInvariant();
            return start == NameField || start == "description" ? start : field;
        }

        #region Checking

        /// <summary>
        /// Gives every value the form in which JSONLoader reads it, and collects what it or the game does not know.
        /// </summary>
        /// <param name="path">Where this is in the file, for the answer.</param>
        private static void Normalize(Dictionary<string, object> node, Type type, string path, Dictionary<string, object> unknown)
        {
            List<EffectField> fields = EffectFields.Of(type);
            foreach (string key in node.Keys.ToList())
            {
                string place = path + key;
                EffectField field = fields.Find(a => string.Equals(a.Name, key, StringComparison.OrdinalIgnoreCase));
                if (field == null)
                {
                    if (type != typeof(SigilData))
                    {
                        unknown[place] = "JSONLoader has no such field. There are " + string.Join(", ", fields.Select(a => a.Name));
                    }
                    continue;
                }
                if (node[key] != null)
                {
                    node[key] = Normalize(node[key], field, type, place, unknown);
                }
            }
        }

        private static object Normalize(object value, EffectField field, Type owner, string place, Dictionary<string, object> unknown)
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

        private static string FindProblem(Type owner, EffectField field, string text)
        {
            if (owner == typeof(trigger) && field.Name == nameof(trigger.triggerType))
            {
                return EffectTriggers.Find(text) == null ? $"JSONLoader has no trigger {text}. editor_list sigilTriggers has them" : null;
            }

            Func<List<Book.PickerOption>> names = EffectGuide.GetField(owner, field).Names;
            return names == null || text.Length == 0 || text == "None" || EffectGuide.IsExpression(text) || names().Exists(a => a.Id == text) ? null : $"The game has no {text}";
        }

        #endregion

        public override string SetPicture(AgentArguments arguments)
        {
            string id = arguments.Has("slot") ? arguments.Text("slot") : "icon";
            bool small = string.Equals(id, "pixel", StringComparison.OrdinalIgnoreCase);
            if (!small && !string.Equals(id, "icon", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"A sigil has no picture {id}. It has icon and pixel");
            }

            EditorPicture picture = null;
            if (!arguments.Flag("remove"))
            {
                string path = CheckFile(arguments.Text("path"));
                picture = EditorPicture.Load(path, small ? Document.PixelSize : SigilDocument.IconSize) ?? throw new ArgumentException($"{path} is not a PNG or JPG");
            }
            if (small)
            {
                Document.SetPixelIcon(picture);
            }
            else
            {
                Document.SetIcon(picture);
            }
            return picture == null ? null : $"{id}, {picture.Texture.width} x {picture.Texture.height}";
        }

        public override void AddStatus(Dictionary<string, object> status)
        {
            status["pictures"] = new[] { ("icon", Document.Icon), ("pixel", Document.PixelIcon) }.Where(a => a.Item2 != null).Select(a => a.Item1).ToList();
            status["testCard"] = Document.TestCard;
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
