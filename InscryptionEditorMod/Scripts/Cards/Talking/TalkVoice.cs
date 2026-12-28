using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionAPI.Sound;
using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Cards.Talking
{
    /// <summary>
    /// A sound of the player that a card talks with. It is kept here, so it can still be saved when the file is gone.
    /// </summary>
    public class TalkVoice
    {
        /// <summary>Those of the game, and what they are called here.</summary>
        public static readonly IReadOnlyDictionary<string, string> OfTheGame = new Dictionary<string, string>
        {
            ["female1_voice"] = "Woman",
            ["kobold_voice"] = "Kobold",
            ["cat_voice"] = "Cat"
        };

        private readonly byte[] bytes;
        private readonly string file;
        private readonly DateTime time;

        public string FileName => Path.GetFileName(file);

        private bool IsUnchanged => File.Exists(file) && File.GetLastWriteTimeUtc(file) == time;

        private TalkVoice(string file)
        {
            this.file = file;
            bytes = File.ReadAllBytes(file);
            time = File.GetLastWriteTimeUtc(file);
        }

        /// <returns>Null if it is not a sound that the game can play.</returns>
        public static TalkVoice Load(string path) => IsSound(path) ? new TalkVoice(path) : null;

        public static bool IsSound(string path) => SoundManager.AudioTypes.Keys.Contains(Path.GetExtension(path).ToLowerInvariant());

        /// <summary>
        /// A file with this sound, to play it now.
        /// </summary>
        public string GetFile()
        {
            if (IsUnchanged)
            {
                return file;
            }
            string copy = Path.Combine(Application.temporaryCachePath, "EditorVoice", FileName);
            Directory.CreateDirectory(Path.GetDirectoryName(copy));
            File.WriteAllBytes(copy, bytes);
            return copy;
        }

        /// <summary>
        /// Puts it next to the files of the card.
        /// </summary>
        /// <param name="keep">Go on using the file if it is in the folder already.</param>
        /// <returns>The voice that is there now.</returns>
        public TalkVoice SaveTo(string folder, string cardName, bool keep)
        {
            if (keep && IsUnchanged && EditorStorage.IsSameFile(Path.GetDirectoryName(file), folder))
            {
                return this;
            }
            string path = Path.Combine(folder, $"{cardName}_voice{Path.GetExtension(file).ToLowerInvariant()}");
            File.WriteAllBytes(path, bytes);
            return new TalkVoice(path);
        }
    }
}
