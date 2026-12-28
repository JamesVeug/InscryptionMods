using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace InscryptionEditorMod.Agents
{
    /// <summary>
    /// Writes the answers of the tools.
    /// </summary>
    internal static class AgentJson
    {
        /// <summary>
        /// JSONLoader's writer goes by the declared type, which is only "object" for the answers of these tools.
        /// </summary>
        public static string Write(object value)
        {
            switch (value)
            {
                case null:
                    return "null";
                case bool flag:
                    return flag ? "true" : "false";
                case string _:
                case int _:
                case float _:
                case double _:
                    return value is string text ? Quote(text) : Convert.ToString(value, CultureInfo.InvariantCulture);
                case Enum choice:
                    return Quote(choice.ToString());
                case IDictionary dictionary:
                    return "{" + string.Join(",", dictionary.Keys.Cast<object>().Select(a => Quote(a.ToString()) + ":" + Write(dictionary[a]))) + "}";
                case IEnumerable list:
                    return "[" + string.Join(",", list.Cast<object>().Select(Write)) + "]";
                default:
                    // Fields in most of JSONLoader's classes, properties in those of the API
                    IEnumerable<string> fields = value.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public)
                        .Select(a => Quote(a.Name) + ":" + Write(a.GetValue(value)));
                    IEnumerable<string> properties = value.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public)
                        .Where(a => a.CanRead && a.CanWrite).Select(a => Quote(a.Name) + ":" + Write(a.GetValue(value)));
                    return "{" + string.Join(",", fields.Concat(properties)) + "}";
            }
        }

        private static string Quote(string text)
        {
            StringBuilder quoted = new StringBuilder("\"");
            foreach (char character in text)
            {
                if (character == '"' || character == '\\')
                {
                    quoted.Append('\\').Append(character);
                }
                else if (character < ' ')
                {
                    quoted.Append("\\u").Append(((int)character).ToString("x4"));
                }
                else
                {
                    quoted.Append(character);
                }
            }
            return quoted.Append('"').ToString();
        }
    }
}
