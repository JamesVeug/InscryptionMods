using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// A file with a sigil or an item, somewhere in the plugins folder.
    /// </summary>
    internal class EffectFile
    {
        public string Path;

        /// <summary>What other files call it.</summary>
        public string Id;
        public string Name;
        public bool IsOwn;

        /// <summary>The folder of the mod it is in.</summary>
        public string Mod;
    }

    /// <summary>
    /// Finds and reads files the way JSONLoader does.
    /// </summary>
    internal static class EffectFiles
    {
        /// <summary>The lists are made again and again, and a file of a mod stays as it is.</summary>
        private static readonly HashSet<string> reported = new HashSet<string>();

        /// <summary>
        /// Everything that is in the file.
        /// </summary>
        public static Dictionary<string, object> Read(string path)
        {
            return JsonTree.Read(File.ReadAllText(path)) as Dictionary<string, object> ?? throw new FormatException("It has no { } around it");
        }

        /// <summary>
        /// Every file that JSONLoader can load, the player's own first.
        /// </summary>
        /// <param name="suffix">How the names of these files end.</param>
        /// <param name="ownFolder">The one with the player's own.</param>
        /// <param name="getNames">Finds the id and the name in a file.</param>
        public static List<EffectFile> GetAll(string suffix, string ownFolder, Func<Dictionary<string, object>, (string Id, string Name)> getNames)
        {
            return GetOwn(suffix, ownFolder, getNames).Concat(GetFiles(Paths.PluginPath, suffix, ownFolder, getNames).Where(a => !a.IsOwn)).GroupBy(a => a.Id).Select(a => a.First()).ToList();
        }

        /// <summary>
        /// Only the player's own.
        /// </summary>
        public static List<EffectFile> GetOwn(string suffix, string ownFolder, Func<Dictionary<string, object>, (string Id, string Name)> getNames) => GetFiles(ownFolder, suffix, ownFolder, getNames);

        private static List<EffectFile> GetFiles(string folder, string suffix, string ownFolder, Func<Dictionary<string, object>, (string Id, string Name)> getNames)
        {
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*" + suffix, SearchOption.AllDirectories).Select(a => ReadFile(a, ownFolder, getNames)).Where(a => a != null).ToList()
                : new List<EffectFile>();
        }

        private static EffectFile ReadFile(string path, string ownFolder, Func<Dictionary<string, object>, (string Id, string Name)> getNames)
        {
            try
            {
                (string id, string name) = getNames(Read(path));
                return new EffectFile
                {
                    Path = path,
                    Name = name,
                    Id = id,
                    IsOwn = EditorStorage.IsSameFile(Path.GetDirectoryName(path), ownFolder),
                    Mod = path.Substring(Paths.PluginPath.Length + 1).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0]
                };
            }
            catch (Exception e)
            {
                string problem = $"Could not read {path}: {e.Message}";
                if (reported.Add(problem))
                {
                    Plugin.Log.LogWarning(problem);
                }
                return null;
            }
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

        /// <summary>
        /// Gives the pictures of actions their whole path when they are next to the file. JSONLoader only looks in the folder of the mods.
        /// A decal is known by that text, so the action that takes it away gets the same one.
        /// </summary>
        public static void FindActionPictures(List<AbilityBehaviourData> behaviours, string folder)
        {
            foreach (changeAppearance action in (behaviours ?? new List<AbilityBehaviourData>()).Where(a => a?.changeAppearance != null).SelectMany(a => a.changeAppearance).Where(a => a != null))
            {
                action.changePortrait = EditorStorage.FindNextTo(folder, action.changePortrait);
                action.addDecals = action.addDecals?.Select(a => EditorStorage.FindNextTo(folder, a)).ToList();
                action.removeDecals = action.removeDecals?.Select(a => EditorStorage.FindNextTo(folder, a)).ToList();
            }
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
