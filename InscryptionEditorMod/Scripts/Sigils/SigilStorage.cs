using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using InscryptionAPI.Card;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using JLPlugin.Data;
using TinyJson;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// A file with a sigil, somewhere in the plugins folder.
    /// </summary>
    internal class SigilFile
    {
        public string Path;

        /// <summary>What cards call it: the GUID, an underscore and the English name.</summary>
        public string Id;
        public string Name;
        public bool IsOwn;

        /// <summary>The folder of the mod it is in.</summary>
        public string Mod;
    }

    /// <summary>
    /// The folder with the player's sigils, and the files with those of other mods.
    /// </summary>
    internal static class SigilStorage
    {
        private const string FileSuffix = "_sigil.jldr2";

        private static readonly char[] NameEnds = { '_', '.' };

        public static string Folder => Path.Combine(Plugin.ModFolder, "Sigils");

        /// <summary>For the sigil on the table, which is in the game without being saved.</summary>
        public static string TestFolder => Path.Combine(UnityEngine.Application.temporaryCachePath, "EditorSigil");

        public static string GetFilePath(string folder, string id) => Path.Combine(folder, EditorStorage.ToFileName(id) + FileSuffix);

        public static SigilFile FindOwn(string id) => GetFiles(Folder).Find(a => a.Id == id);

        /// <summary>
        /// Every file with a sigil that JSONLoader can load, the player's own first.
        /// </summary>
        public static List<SigilFile> GetFiles() => GetFiles(Folder).Concat(GetFiles(Paths.PluginPath).Where(a => !a.IsOwn)).GroupBy(a => a.Id).Select(a => a.First()).ToList();

        private static List<SigilFile> GetFiles(string folder)
        {
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*" + FileSuffix, SearchOption.AllDirectories).Select(ReadFile).Where(a => a != null).ToList()
                : new List<SigilFile>();
        }

        private static SigilFile ReadFile(string path)
        {
            try
            {
                Dictionary<string, object> tree = Read(path);
                string name = tree.GetText("name");
                return new SigilFile
                {
                    Path = path,
                    Name = name,
                    Id = ToId(tree.GetText("GUID"), name),
                    IsOwn = EditorStorage.IsSameFile(Path.GetDirectoryName(path), Folder),
                    Mod = path.Substring(Paths.PluginPath.Length + 1).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0]
                };
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not read {path}: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Everything that is in the file. JSONLoader's own reader is used, because it allows more than others, like comments.
        /// </summary>
        public static Dictionary<string, object> Read(string path)
        {
            return path.FromFilePath<object>() as Dictionary<string, object> ?? throw new FormatException("It is not valid JSON. A comma or a bracket may be missing");
        }

        public static string ToId(string guid, string name) => $"{ToGuid(guid)}_{name}";

        /// <summary>JSONLoader takes its own GUID for a sigil without one.</summary>
        public static string ToGuid(string guid) => string.IsNullOrEmpty(guid) ? JLPlugin.Plugin.PluginGuid : guid;

        /// <summary>
        /// Cards write the GUID and the name as one word. JSONLoader splits that at the last underscore or dot, so a name can't have those.
        /// </summary>
        /// <param name="text">The name, or the whole id.</param>
        public static string ToValidName(string text, string guid)
        {
            string start = guid + "_";
            string name = text.StartsWith(start, StringComparison.OrdinalIgnoreCase) ? text.Substring(start.Length) : text;
            return string.Join(" ", name.Split(NameEnds.Append(' ').ToArray(), StringSplitOptions.RemoveEmptyEntries));
        }

        /// <returns>What is wrong with the name, or null if a new sigil can have it.</returns>
        public static string CheckNewName(string name, string guid)
        {
            if (EditorStorage.ToFileName(name).Length == 0)
            {
                return "A sigil needs a name with letters or numbers";
            }
            return IsFree(name, guid) ? null : $"There is already a sigil called {name}";
        }

        public static string GetFreeName(string wanted, string guid)
        {
            string start = ToValidName(wanted, guid);
            string name = start;
            for (int i = 2; !IsFree(name, guid); i++)
            {
                name = $"{start} {i}";
            }
            return name;
        }

        /// <summary>
        /// Two sigils of different mods can share a name, but nobody could tell them apart in the rulebook.
        /// </summary>
        private static bool IsFree(string name, string guid)
        {
            return !File.Exists(GetFilePath(Folder, ToId(guid, name))) && FindOwn(ToId(guid, name)) == null
                && !AbilityManager.AllAbilities.Exists(a => string.Equals(a.Info.rulebookName, name, StringComparison.OrdinalIgnoreCase) && !SigilDocument.IsPreview(a.ModGUID, a.Info.rulebookName))
                && !SpecialTriggeredAbilityManager.AllSpecialTriggers.Exists(a => string.Equals(a.AbilityName, name, StringComparison.OrdinalIgnoreCase) && !SigilDocument.IsPreview(a.ModGUID, a.AbilityName));
        }

        /// <summary>
        /// The file with a picture: next to the sigil, or anywhere in the plugins folder, like JSONLoader does.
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
        /// Puts a saved sigil in the game.
        /// </summary>
        public static void Register(string path)
        {
            SigilData.Register(SigilData.FromFile(path), Path.GetDirectoryName(path));
            GameLists.ForgetSigils();
        }
    }
}
