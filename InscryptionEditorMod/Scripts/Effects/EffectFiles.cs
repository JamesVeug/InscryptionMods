using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using TinyJson;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// Finds and reads files the way JSONLoader does.
    /// </summary>
    internal static class EffectFiles
    {
        /// <summary>
        /// Everything that is in the file. JSONLoader's own reader is used, because it allows more than others, like comments.
        /// </summary>
        public static Dictionary<string, object> Read(string path)
        {
            return path.FromFilePath<object>() as Dictionary<string, object> ?? throw new FormatException("It is not valid JSON. A comma or a bracket may be missing");
        }

        /// <summary>
        /// The file with a picture: next to the one that uses it, or anywhere in the plugins folder, like JSONLoader does.
        /// </summary>
        /// <returns>Null if there is none.</returns>
        public static string FindPicture(string file, string folder)
        {
            if (string.IsNullOrEmpty(file) || file.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                return null;
            }
            string path = Path.Combine(folder, file);
            return File.Exists(path) ? path : Directory.GetFiles(Paths.PluginPath, Path.GetFileName(file), SearchOption.AllDirectories).FirstOrDefault();
        }

        /// <summary>JSONLoader takes its own GUID for a file without one.</summary>
        public static string ToGuid(string guid) => string.IsNullOrEmpty(guid) ? JLPlugin.Plugin.PluginGuid : guid;

        /// <summary>
        /// "name_es" and "description_ko". JSONLoader keeps every text in another language it gets, so they are left out of what is only shown.
        /// </summary>
        /// <param name="texts">The fields that can have a language behind them.</param>
        public static void RemoveTranslations(Dictionary<string, object> tree, params string[] texts)
        {
            foreach (string field in tree.Keys.Where(a => Array.Exists(texts, b => a.StartsWith(b + "_", StringComparison.OrdinalIgnoreCase))).ToList())
            {
                tree.Set(field, null);
            }
        }
    }
}
