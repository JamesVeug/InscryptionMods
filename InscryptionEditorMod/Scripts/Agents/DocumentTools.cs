using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Testing;
using TinyJson;

namespace InscryptionEditorMod.Agents
{
    /// <summary>
    /// The part of the tools for agents that depends on what is edited.
    /// </summary>
    public abstract class DocumentTools
    {
        /// <param name="fields">Null for all of them.</param>
        public abstract Dictionary<string, object> Get(List<string> fields);

        /// <summary>
        /// Changes the fields that were sent, in one step that can be undone.
        /// </summary>
        /// <returns>The names in those fields that the game does not know, by field.</returns>
        public abstract Dictionary<string, object> Set(Dictionary<string, object> sent);

        /// <returns>What is in the slot now.</returns>
        public abstract string SetPicture(AgentArguments arguments);

        /// <returns>The names of the props in the file.</returns>
        public virtual List<string> Import(string path) => throw new InvalidOperationException("Only a region has props of its own. Use editor_picture for a picture");

        public virtual void AddStatus(Dictionary<string, object> status)
        {
        }

        public virtual void View(AgentArguments arguments)
        {
        }

        /// <summary>
        /// Takes over what only this menu can set for a test.
        /// </summary>
        public virtual void SetTest(AgentArguments arguments, TestSetup setup)
        {
        }

        /// <summary>
        /// Lets what is on the table say something, until it is done.
        /// </summary>
        public virtual IEnumerator Talk(AgentArguments arguments) => throw new InvalidOperationException("Only a card can talk");

        public static string CheckFile(string path) => File.Exists(path) ? path : throw new ArgumentException($"There is no file {path}");
    }

    /// <typeparam name="TValues">JSONLoader's class for the file.</typeparam>
    public abstract class DocumentTools<TDocument, TValues> : DocumentTools where TDocument : EditorDocument
    {
        private static readonly FieldInfo[] Fields = typeof(TValues).GetFields(BindingFlags.Instance | BindingFlags.Public);

        private readonly Func<TDocument> getDocument;

        protected TDocument Document => getDocument();

        /// <summary>These belong to files, which have their own tools.</summary>
        protected abstract string[] FileFields { get; }

        protected abstract string NameField { get; }

        protected DocumentTools(Func<TDocument> getDocument)
        {
            this.getDocument = getDocument;
        }

        public override Dictionary<string, object> Get(List<string> fields)
        {
            return Fields.Where(a => fields == null || fields.Contains(a.Name, StringComparer.OrdinalIgnoreCase))
                .ToDictionary(a => a.Name, a => ToAnswer(a.GetValue(Document.Values)));
        }

        public override Dictionary<string, object> Set(Dictionary<string, object> sent)
        {
            List<FieldInfo> changed = sent.Keys.Select(FindField).Distinct().ToList();
            TValues values;
            try
            {
                values = AgentJson.Write(sent).FromJson<TValues>();
            }
            catch (FormatException)
            {
                throw new ArgumentException($"One of these is a number, but was sent as something else: {string.Join(", ", changed.Select(a => a.Name))}");
            }
            FieldInfo empty = changed.Find(a => a.GetValue(values) == null);
            if (empty != null)
            {
                throw new ArgumentException($"Could not read {empty.Name}. editor_get shows its form");
            }

            // Renaming has its own rules and undo step
            FieldInfo name = changed.Find(a => a.Name == NameField);
            if (name != null)
            {
                changed.Remove(name);
                string problem = Document.Rename((string)name.GetValue(values));
                if (problem != null)
                {
                    throw new ArgumentException(problem);
                }
            }

            Prepare(sent, values);
            if (changed.Count > 0)
            {
                Document.Change(Refresh.Everything, () =>
                {
                    foreach (FieldInfo field in changed)
                    {
                        object sentValue = sent.First(a => SameName(ToFieldName(a.Key), field.Name)).Value;
                        field.SetValue(Document.Values, Merge(field, field.GetValue(Document.Values), field.GetValue(values), sentValue));
                    }
                    AfterChange(changed.Select(a => a.Name).ToList());
                });
            }

            Dictionary<string, object> unknown = new Dictionary<string, object>();
            foreach ((string field, string catalog, IEnumerable<string> names) in GetNames())
            {
                if (changed.Exists(a => a.Name == field))
                {
                    List<string> missing = AgentCatalogs.FindUnknown(catalog, names);
                    if (missing.Count > 0)
                    {
                        unknown[field] = unknown.TryGetValue(field, out object others) ? ((List<string>)others).Concat(missing).Distinct().ToList() : missing;
                    }
                }
            }
            return unknown;
        }

        /// <summary>Every field with names of other things, and the list that those are in.</summary>
        protected abstract IEnumerable<(string Field, string Catalog, IEnumerable<string> Names)> GetNames();

        /// <summary>The field for a name in the file, if one field has more of them.</summary>
        protected virtual string ToFieldName(string sent) => sent;

        /// <summary>The form in which an agent gets a value, if it is not the one of the class.</summary>
        protected virtual object ToAnswer(object value) => value;

        /// <summary>
        /// Fills in what the agent left out.
        /// </summary>
        protected virtual void Prepare(Dictionary<string, object> sent, TValues values)
        {
        }

        /// <summary>
        /// For fields that can be sent in part.
        /// </summary>
        protected virtual object Merge(FieldInfo field, object old, object value, object sent) => value;

        protected virtual void AfterChange(List<string> changed)
        {
        }

        protected static bool SameName(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private FieldInfo FindField(string name)
        {
            if (FileFields.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"{name} belongs to a file. Use editor_picture or editor_import");
            }
            return Fields.FirstOrDefault(a => SameName(a.Name, ToFieldName(name)))
                ?? throw new ArgumentException($"There is no {name}. The fields are {string.Join(", ", Fields.Select(a => a.Name).Except(FileFields))}");
        }
    }
}
