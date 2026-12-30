using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using TinyJson;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// Reads and writes JSONLoader's classes. Its own writer breaks texts with quotes in them and turns numbers that are left out into 0,
    /// and its reader stops at a null or at a number where it wants a text. What is written here is fine for both.
    /// </summary>
    internal static class JsonFile
    {
        public static T Read<T>(string path) => FromTree<T>(JsonTree.Read(File.ReadAllText(path)));

        public static void Write(string path, object value) => File.WriteAllText(path, JsonTree.Write(ToTree(value)));

        public static T Copy<T>(T value) => FromTree<T>(ToTree(value));

        #region Writing

        /// <summary>
        /// Only what has a value.
        /// </summary>
        public static object ToTree(object value)
        {
            switch (value)
            {
                case null:
                case string _:
                case bool _:
                case int _:
                case double _:
                    return value;
                case float number:
                    // As a double it would get more digits than were meant
                    return double.Parse(number.ToString("R", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
                case Enum choice:
                    return choice.ToString();
                case IDictionary dictionary:
                    return dictionary.Keys.Cast<object>().Where(a => dictionary[a] != null).ToDictionary(a => a.ToString(), a => ToTree(dictionary[a]));
                case IEnumerable list:
                    return list.Cast<object>().Select(ToTree).ToList();
                default:
                    return ToNode(value);
            }
        }

        private static Dictionary<string, object> ToNode(object value)
        {
            Dictionary<string, object> node = new Dictionary<string, object>();
            foreach (FieldInfo field in GetFields(value.GetType()))
            {
                object content = field.GetValue(value);
                if (content is LocalizableField texts)
                {
                    // Every language is a field of its own, the English one without anything behind its name
                    foreach (KeyValuePair<string, string> text in texts.rows.Where(a => a.Value != null).OrderByDescending(a => a.Key == texts.englishFieldName))
                    {
                        node[text.Key] = text.Value;
                    }
                }
                else if (content != null)
                {
                    node[field.Name] = ToTree(content);
                }
            }
            return node;
        }

        #endregion

        #region Reading

        public static T FromTree<T>(object tree) => (T)FromTree(tree, typeof(T));

        private static object FromTree(object tree, Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (tree == null || type == typeof(object))
            {
                return tree;
            }
            if (type == typeof(string))
            {
                return JsonTree.ToText(tree);
            }
            if (type.IsEnum)
            {
                return Enum.Parse(type, JsonTree.ToText(tree), true);
            }
            if (type.IsPrimitive)
            {
                return ToNumber(tree, type);
            }

            Type item = GetItemType(type);
            if (item != null)
            {
                List<object> items = tree as List<object> ?? throw new FormatException("There has to be a list");
                Array array = Array.CreateInstance(item, items.Count);
                for (int i = 0; i < items.Count; i++)
                {
                    array.SetValue(FromTree(items[i], item), i);
                }
                return type.IsArray ? array : Activator.CreateInstance(type, array);
            }

            Dictionary<string, object> node = tree as Dictionary<string, object> ?? throw new FormatException("There has to be an object");
            object value = Activator.CreateInstance(type, true);
            if (value is IDictionary dictionary)
            {
                foreach (KeyValuePair<string, object> pair in node)
                {
                    dictionary[pair.Key] = FromTree(pair.Value, type.GetGenericArguments()[1]);
                }
                return value;
            }
            Fill(value, node);
            return value;
        }

        private static void Fill(object value, Dictionary<string, object> node)
        {
            List<FieldInfo> fields = GetFields(value.GetType()).ToList();
            foreach (KeyValuePair<string, object> pair in node.Where(a => a.Value != null))
            {
                FieldInfo field = fields.Find(a => IsSame(a.Name, pair.Key));
                if (field != null && field.FieldType != typeof(LocalizableField))
                {
                    try
                    {
                        field.SetValue(value, FromTree(pair.Value, field.FieldType));
                    }
                    catch (FormatException e)
                    {
                        throw new FormatException($"{field.Name}: {e.Message}");
                    }
                    continue;
                }

                field ??= fields.Find(a => a.FieldType == typeof(LocalizableField) && pair.Key.StartsWith(a.Name + "_", StringComparison.OrdinalIgnoreCase));
                if (field?.GetValue(value) is LocalizableField texts)
                {
                    texts.rows[texts.englishFieldName + pair.Key.Substring(texts.englishFieldName.Length)] = JsonTree.ToText(pair.Value);
                }
            }
        }

        private static object ToNumber(object tree, Type type)
        {
            try
            {
                return Convert.ChangeType(tree, type, CultureInfo.InvariantCulture);
            }
            catch (Exception e) when (e is InvalidCastException || e is OverflowException || e is FormatException)
            {
                throw new FormatException($"{JsonTree.ToText(tree)} is not {(type == typeof(bool) ? "true or false" : "a number")}");
            }
        }

        #endregion

        /// <summary>
        /// The same tree as JSONLoader's reader needs it: without nulls, and with quotes around everything that it takes as a text.
        /// Fields that the class does not have stay as they are.
        /// </summary>
        public static Dictionary<string, object> Fit(Dictionary<string, object> node, Type type) => (Dictionary<string, object>)FitValue(node, type);

        private static object FitValue(object tree, Type type)
        {
            switch (tree)
            {
                case Dictionary<string, object> node:
                    List<FieldInfo> fields = GetFields(type).ToList();
                    return node.Where(a => a.Value != null).ToDictionary(a => a.Key, a => FitValue(a.Value, GetFieldType(fields, a.Key)));
                case List<object> list:
                    return list.Where(a => a != null).Select(a => FitValue(a, GetItemType(type) ?? typeof(object))).ToList();
                default:
                    return type == typeof(string) ? JsonTree.ToText(tree) : tree;
            }
        }

        private static Type GetFieldType(List<FieldInfo> fields, string name)
        {
            FieldInfo field = fields.Find(a => IsSame(a.Name, name));
            return field == null ? typeof(object) : field.FieldType == typeof(LocalizableField) ? typeof(string) : field.FieldType;
        }

        private static IEnumerable<FieldInfo> GetFields(Type type) => type.GetFields(BindingFlags.Instance | BindingFlags.Public);

        /// <returns>What a list or an array is of. Null for any other type.</returns>
        private static Type GetItemType(Type type)
        {
            return type.IsArray ? type.GetElementType() : type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>) ? type.GetGenericArguments()[0] : null;
        }

        private static bool IsSame(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
