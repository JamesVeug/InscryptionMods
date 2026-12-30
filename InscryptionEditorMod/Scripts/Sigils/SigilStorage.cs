using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionAPI.Card;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;

namespace InscryptionEditorMod.Sigils
{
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

        public static EffectFile FindOwn(string id) => EffectFiles.GetOwn(FileSuffix, Folder, GetNames).Find(a => a.Id == id);

        public static IEnumerable<string> GetOwnIds() => EffectFiles.GetOwn(FileSuffix, Folder, GetNames).Select(a => a.Id);

        /// <summary>
        /// Every file with a sigil that JSONLoader can load, the player's own first.
        /// </summary>
        public static List<EffectFile> GetFiles() => EffectFiles.GetAll(FileSuffix, Folder, GetNames);

        private static (string Id, string Name) GetNames(Dictionary<string, object> tree)
        {
            string name = tree.GetText("name");
            return (ToId(tree.GetText("GUID"), name), name);
        }

        /// <summary>What cards call it: the GUID, an underscore and the English name.</summary>
        public static string ToId(string guid, string name) => $"{EffectFiles.ToGuid(guid)}_{name}";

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
        /// Puts a saved sigil in the game.
        /// </summary>
        public static void Register(string path)
        {
            SigilLoading.Register(path);
            GameLists.ForgetSigils();
        }
    }
}
