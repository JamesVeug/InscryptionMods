using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TinyJson;
using UnityEngine;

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

        public AgentArguments(Dictionary<string, object> values)
        {
            this.values = values;
        }

        public bool Has(string name) => values.TryGetValue(name, out object value) && value != null;

        public string Text(string name) => Require<string>(name, "a text");

        public Dictionary<string, object> Object(string name) => Require<Dictionary<string, object>>(name, "an object");

        public List<string> Texts(string name) => Require<List<object>>(name, "a list").OfType<string>().ToList();

        /// <summary>A list of lists of texts, like [["a","b"],["c"]].</summary>
        public List<List<string>> TextLists(string name)
        {
            return Require<List<object>>(name, "a list").Select(a => (a as List<object> ?? throw new ArgumentException($"{name} has to be a list of lists")).OfType<string>().ToList()).ToList();
        }

        /// <summary>A list of objects, each read like the arguments themselves.</summary>
        public List<AgentArguments> Items(string name)
        {
            return Require<List<object>>(name, "a list").Select(a => new AgentArguments(a as Dictionary<string, object> ?? throw new ArgumentException($"{name} has to be a list of objects"))).ToList();
        }

        /// <summary>A list of pairs of whole numbers, like [[3,4],[10,4]].</summary>
        public List<Vector2Int> Points(string name)
        {
            return Require<List<object>>(name, "a list").Select(a => a is List<object> pair && pair.Count == 2 && pair.TrueForAll(b => b is IConvertible && !(b is string))
                ? new Vector2Int(Convert.ToInt32(pair[0], CultureInfo.InvariantCulture), Convert.ToInt32(pair[1], CultureInfo.InvariantCulture))
                : throw new ArgumentException($"{name} has to be a list of points, like [[3,4],[10,4]]")).ToList();
        }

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
