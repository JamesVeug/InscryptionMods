using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TinyJson;

namespace InscryptionEditorMod.Agents
{
    /// <summary>
    /// What the agent sent, with an error it can use when something is missing.
    /// </summary>
    public class AgentArguments
    {
        private readonly Dictionary<string, object> values;

        public AgentArguments(string json)
        {
            values = string.IsNullOrEmpty(json) ? null : json.FromJson<object>() as Dictionary<string, object>;
            values ??= new Dictionary<string, object>();
        }

        public bool Has(string name) => values.TryGetValue(name, out object value) && value != null;

        public string Text(string name) => Require<string>(name, "a text");

        public Dictionary<string, object> Object(string name) => Require<Dictionary<string, object>>(name, "an object");

        public List<string> Texts(string name) => Require<List<object>>(name, "a list").OfType<string>().ToList();

        public bool Flag(string name) => Has(name) && Require<bool>(name, "true or false");

        public float Number(string name)
        {
            return Has(name) && values[name] is IConvertible number && !(number is string) && !(number is bool)
                ? number.ToSingle(CultureInfo.InvariantCulture)
                : throw new ArgumentException($"{name} has to be a number");
        }

        private T Require<T>(string name, string kind)
        {
            return values.TryGetValue(name, out object value) && value is T typed ? typed : throw new ArgumentException($"{name} has to be {kind}");
        }
    }
}
