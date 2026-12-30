using System.IO;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.Guid;
using InscryptionAPI.Helpers;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;
using TinyJson;
using UnityEngine;

namespace InscryptionEditorMod.Tribes
{
    /// <summary>
    /// Puts tribes of files in the game while it runs, as often as they change. JSONLoader only loads them once, when the game starts.
    /// </summary>
    internal static class TribeLoading
    {
        /// <summary>
        /// Adds the first tribe of a file to the game. One that is there already gets the new values and pictures instead, and stays on the cards that have it.
        /// </summary>
        public static Tribe Register(string path)
        {
            // JSONLoader's own reader, so this is the tribe that players get
            TribeList.TribeInfo data = path.FromFilePath<TribeList>().tribes[0];
            string directory = Path.GetDirectoryName(path);
            Texture2D icon = LoadTexture(data.tribeIcon, directory);
            Texture2D back = LoadTexture(data.choiceCardBackTexture, directory);
            back = back != null ? back : TribeBack.Create(icon);

            Tribe tribe = GuidManager.GetEnumValue<Tribe>(data.guid, data.name);
            if (!TribeManager.IsCustomTribe(tribe))
            {
                TribeManager.Add(data.guid, data.name, icon, data.appearInTribeChoices, back);
            }

            TribeManager.TribeInfo info = TribeManager.GetCustomTribeInfo(tribe);
            info.icon = icon == null ? null : icon.ConvertTexture();
            info.cardback = back;
            info.tribeChoice = data.appearInTribeChoices;
            return tribe;
        }

        /// <summary>
        /// Takes a tribe out of the game that a mod has added.
        /// </summary>
        public static void Unregister(Tribe tribe)
        {
            TribeManager.tribes.RemoveAll(a => a.tribe == tribe);
            TribeManager.tribeTypes.RemoveAll(a => a == tribe);
        }

        /// <summary>
        /// What a file for this tribe has in it, without the pictures.
        /// </summary>
        public static TribeList.TribeInfo FromTribe(Tribe tribe)
        {
            TribeManager.TribeInfo info = TribeManager.GetCustomTribeInfo(tribe);
            return info == null
                ? new TribeList.TribeInfo { name = tribe.ToString(), appearInTribeChoices = tribe != Tribe.Squirrel }
                : new TribeList.TribeInfo { name = info.name, guid = info.guid, appearInTribeChoices = info.tribeChoice };
        }

        private static Texture2D LoadTexture(string file, string directory)
        {
            Texture2D texture = null;
            string path = EditorStorage.FindNextTo(directory, file);
            ImportExportUtils.ApplyValue(ref texture, ref path, true, "Tribes", "texture");
            return texture;
        }
    }
}
