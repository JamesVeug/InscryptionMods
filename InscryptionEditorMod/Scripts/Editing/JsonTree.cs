using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// A JSON file as it is: objects are dictionaries and lists are lists. Nothing in it gets lost, also what JSONLoader does not know.
    /// JSONLoader does not look at the case of names, so neither does this.
    /// </summary>
    internal static class JsonTree
    {
        public static object Get(this Dictionary<string, object> node, string name)
        {
            string key = node.FindKey(name);
            return key == null ? null : node[key];
        }

        public static Dictionary<string, object> GetObject(this Dictionary<string, object> node, string name) => node.Get(name) as Dictionary<string, object>;

        public static List<object> GetList(this Dictionary<string, object> node, string name) => node.Get(name) as List<object>;

        /// <summary>A number, true or false also counts as text, because JSONLoader reads it as that. Null if there is nothing.</summary>
        public static string GetText(this Dictionary<string, object> node, string name) => ToText(node.Get(name));

        public static int? GetNumber(this Dictionary<string, object> node, string name)
        {
            return double.TryParse(node.GetText(name), NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? (int)number : (int?)null;
        }

        public static bool? GetFlag(this Dictionary<string, object> node, string name) => bool.TryParse(node.GetText(name), out bool flag) ? flag : (bool?)null;

        public static string ToText(object value)
        {
            switch (value)
            {
                case null:
                    return null;
                case bool flag:
                    return flag ? "true" : "false";
                case string text:
                    return text;
                case IFormattable number:
                    return number.ToString(null, CultureInfo.InvariantCulture);
                default:
                    return Write(value);
            }
        }

        /// <summary>
        /// Changes a value in its place. A new one comes at the end.
        /// </summary>
        /// <param name="value">Null takes the name out of the file.</param>
        public static void Set(this Dictionary<string, object> node, string name, object value)
        {
            string key = node.FindKey(name);
            if (value != null)
            {
                node[key ?? name] = value;
            }
            else if (key != null)
            {
                // A dictionary would fill the hole with whatever is added next, so the order of the file would change
                List<KeyValuePair<string, object>> rest = node.Where(a => a.Key != key).ToList();
                node.Clear();
                foreach (KeyValuePair<string, object> pair in rest)
                {
                    node.Add(pair.Key, pair.Value);
                }
            }
        }

        public static string FindKey(this Dictionary<string, object> node, string name)
        {
            return node.ContainsKey(name) ? name : node.Keys.FirstOrDefault(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
        }

        public static object Copy(object value)
        {
            switch (value)
            {
                case Dictionary<string, object> node:
                    return Copy(node);
                case List<object> list:
                    return list.ConvertAll(Copy);
                default:
                    return value;
            }
        }

        public static Dictionary<string, object> Copy(Dictionary<string, object> node) => node.ToDictionary(a => a.Key, a => Copy(a.Value));

        /// <summary>
        /// Whether both have the same in them, whatever the order and the case of the names.
        /// </summary>
        public static bool IsSame(object a, object b)
        {
            if (a is Dictionary<string, object> node && b is Dictionary<string, object> other)
            {
                return node.Count == other.Count && node.All(c => IsSame(c.Value, other.Get(c.Key)));
            }
            if (a is List<object> list && b is List<object> otherList)
            {
                return list.Count == otherList.Count && list.Zip(otherList, IsSame).All(c => c);
            }
            return ToText(a) == ToText(b);
        }

        /// <summary>
        /// Reads a file or a message. Like JSONLoader it allows comments and a comma too many. Whole numbers are int, others double.
        /// </summary>
        public static object Read(string text)
        {
            Reader reader = new Reader(text);
            object value = reader.ReadValue();
            reader.CheckEnd();
            return value;
        }

        /// <summary>
        /// The text for a file, one line for each value.
        /// </summary>
        public static string Write(object value)
        {
            StringBuilder text = new StringBuilder();
            Write(text, value, "\n");
            return text.ToString();
        }

        /// <summary>The same on one line. A text stays as it is.</summary>
        public static string WriteLine(object value) => value is string text ? text : string.Join(" ", Write(value).Split(new[] { '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries));

        private static void Write(StringBuilder text, object value, string line)
        {
            switch (value)
            {
                case null:
                    text.Append("null");
                    break;
                case string words:
                    WriteText(text, words);
                    break;
                case double number:
                    text.Append(number.ToString("R", CultureInfo.InvariantCulture));
                    break;
                case Dictionary<string, object> node:
                    WriteItems(text, '{', '}', node, line, (pair, inner) =>
                    {
                        WriteText(text, pair.Key);
                        text.Append(": ");
                        Write(text, pair.Value, inner);
                    });
                    break;
                case List<object> list:
                    WriteItems(text, '[', ']', list, line, (item, inner) => Write(text, item, inner));
                    break;
                default:
                    text.Append(ToText(value));
                    break;
            }
        }

        private static void WriteItems<T>(StringBuilder text, char open, char close, ICollection<T> items, string line, Action<T, string> write)
        {
            text.Append(open);
            string inner = line + "\t";
            bool first = true;
            foreach (T item in items)
            {
                text.Append(first ? inner : "," + inner);
                write(item, inner);
                first = false;
            }
            text.Append(first ? string.Empty : line).Append(close);
        }

        private static void WriteText(StringBuilder text, string words)
        {
            text.Append('"');
            foreach (char character in words)
            {
                switch (character)
                {
                    case '"':
                    case '\\':
                        text.Append('\\').Append(character);
                        break;
                    case '\n':
                        text.Append("\\n");
                        break;
                    case '\r':
                        text.Append("\\r");
                        break;
                    case '\t':
                        text.Append("\\t");
                        break;
                    default:
                        text.Append(character < ' ' ? "\\u" + ((int)character).ToString("x4") : character.ToString());
                        break;
                }
            }
            text.Append('"');
        }

        private class Reader
        {
            private const string Punctuation = "{}[],:\"";

            private readonly string text;
            private int position;

            public Reader(string text)
            {
                this.text = text;
            }

            public object ReadValue()
            {
                switch (Peek())
                {
                    case '{':
                        return ReadObject();
                    case '[':
                        return ReadList();
                    case '"':
                        return ReadText();
                    default:
                        return ReadWord();
                }
            }

            public void CheckEnd()
            {
                SkipBlanks();
                if (position < text.Length)
                {
                    throw Error($"There is something after the end: {text[position]}");
                }
            }

            private Dictionary<string, object> ReadObject()
            {
                Dictionary<string, object> node = new Dictionary<string, object>();
                position++;
                while (!TakeEnd('}'))
                {
                    if (Peek() != '"')
                    {
                        throw Error("A name in quotes is missing");
                    }
                    string name = ReadText();
                    if (Peek() != ':')
                    {
                        throw Error($"There is no colon after {name}");
                    }
                    position++;

                    // The last one counts, like in JSONLoader
                    node[node.FindKey(name) ?? name] = ReadValue();
                }
                return node;
            }

            private List<object> ReadList()
            {
                List<object> list = new List<object>();
                position++;
                while (!TakeEnd(']'))
                {
                    list.Add(ReadValue());
                }
                return list;
            }

            /// <summary>
            /// Goes past the commas in front of the next value.
            /// </summary>
            /// <returns>Whether this was the end of the list or object instead.</returns>
            private bool TakeEnd(char end)
            {
                while (Peek() == ',')
                {
                    position++;
                }
                if (Peek() != end)
                {
                    return false;
                }
                position++;
                return true;
            }

            private string ReadText()
            {
                StringBuilder words = new StringBuilder();
                for (position++; position < text.Length; position++)
                {
                    char character = text[position];
                    if (character == '"')
                    {
                        position++;
                        return words.ToString();
                    }
                    words.Append(character == '\\' ? ReadEscaped() : character);
                }
                throw Error("A text has no quote at its end");
            }

            /// <summary>Leaves the position at the last character of it.</summary>
            private char ReadEscaped()
            {
                position++;
                char character = position < text.Length ? text[position] : throw Error("The file ends in a text");
                switch (character)
                {
                    case 'n':
                        return '\n';
                    case 'r':
                        return '\r';
                    case 't':
                        return '\t';
                    case 'b':
                        return '\b';
                    case 'f':
                        return '\f';
                    case 'u' when position + 4 < text.Length && int.TryParse(text.Substring(position + 1, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int code):
                        position += 4;
                        return (char)code;
                    default:
                        return character;
                }
            }

            private object ReadWord()
            {
                int start = position;
                while (position < text.Length && !char.IsWhiteSpace(text[position]) && Punctuation.IndexOf(text[position]) < 0 && !IsComment())
                {
                    position++;
                }

                string word = text.Substring(start, position - start);
                switch (word.ToLowerInvariant())
                {
                    case "":
                        throw Error("A value is missing");
                    case "null":
                        return null;
                    case "true":
                        return true;
                    case "false":
                        return false;
                }
                if (int.TryParse(word, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int whole))
                {
                    return whole;
                }
                return double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) ? (object)number : throw Error($"{word} needs quotes around it");
            }

            /// <summary>The next character that means something.</summary>
            private char Peek()
            {
                SkipBlanks();
                return position < text.Length ? text[position] : throw Error("It ends too early. A bracket may be missing");
            }

            private void SkipBlanks()
            {
                while (position < text.Length)
                {
                    if (IsComment())
                    {
                        string end = text[position + 1] == '/' ? "\n" : "*/";
                        int found = text.IndexOf(end, position + 2, StringComparison.Ordinal);
                        position = found < 0 ? text.Length : found + end.Length;
                    }
                    else if (char.IsWhiteSpace(text[position]) || text[position] == '\uFEFF')
                    {
                        position++;
                    }
                    else
                    {
                        return;
                    }
                }
            }

            private bool IsComment() => text[position] == '/' && position + 1 < text.Length && (text[position + 1] == '/' || text[position + 1] == '*');

            private FormatException Error(string problem) => new FormatException($"{problem} (line {text.Take(position).Count(a => a == '\n') + 1})");
        }
    }
}
