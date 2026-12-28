using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiskCardGame;
using InscryptionAPI.TalkingCards.Animation;
using InscryptionAPI.TalkingCards.Create;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using JSONLoader.Data.TalkingCards;
using UnityEngine;

namespace InscryptionEditorMod.Cards.Talking
{
    /// <summary>
    /// What makes a card talk: its faces, its voice and its lines, as in its _talk.jldr2 file.
    /// The emotion Neutral is the usual face. The others only have what is different from that.
    /// </summary>
    public class CardTalk
    {
        public const string Neutral = nameof(Emotion.Neutral);

        private const string NewLine = "...";

        /// <summary>By their names in the file. A name that is not in here is of a file that is missing.</summary>
        private readonly Dictionary<string, EditorPicture> pictures;

        private readonly EmotionImages neutral;

        /// <summary>Also those that the game does not know, to keep them in the file.</summary>
        private readonly List<EmotionImages> emotions;

        private readonly FaceInfo info;

        /// <summary>What tells a text editor how to check the file. JSONLoader does not know it, so it is kept here.</summary>
        private string schema;

        public string CardName { get; set; }

        public List<DialogueEventStrings> Events { get; set; }

        /// <summary>A sound of the player, or null for one of the game.</summary>
        public TalkVoice Voice { get; private set; }

        private CardTalk(TalkingJSONData data, Dictionary<string, EditorPicture> pictures, TalkVoice voice)
        {
            CardName = data.cardName;
            neutral = new EmotionImages(Neutral, data.faceSprite, data.eyeSprites, data.mouthSprites, data.emissionSprite, data.emissionSprites);
            emotions = (data.emotions ?? new EmotionImages[0]).Where(a => a != null).Select(Copy).ToList();
            info = Copy(data.faceInfo ?? new FaceInfo());
            Events = (data.dialogueEvents ?? new DialogueEventStrings[0]).Where(a => a != null).Select(Copy).ToList();
            this.pictures = pictures;
            Voice = voice;
        }

        /// <summary>
        /// A card that has no face yet.
        /// </summary>
        public static CardTalk Create(string cardName)
        {
            return new CardTalk(new TalkingJSONData(cardName, null), new Dictionary<string, EditorPicture>(), null)
            {
                Events = { new DialogueEventStrings(TalkEvent.Drawn, new[] { NewLine }, new string[0][]) }
            };
        }

        #region Copies

        public CardTalk Copy() => new CardTalk(ToData(), new Dictionary<string, EditorPicture>(pictures), Voice) { schema = schema };

        // Pairs of images are never changed, only replaced
        private static EmotionImages Copy(EmotionImages a) => new EmotionImages(a.emotion, a.faceSprite, a.eyeSprites, a.mouthSprites, a.emissionSprite, a.emissionSprites);

        private static FaceInfo Copy(FaceInfo a) => new FaceInfo(a.blinkRate, a.voiceId, a.voiceSoundPitch, a.customVoice);

        private static DialogueEventStrings Copy(DialogueEventStrings a)
        {
            return new DialogueEventStrings(a.eventName, a.mainLines?.ToArray(), a.repeatLines?.Select(b => b?.ToArray()).ToArray());
        }

        private TalkingJSONData ToData()
        {
            bool hasInfo = info.blinkRate != null || info.voiceId != null || info.voiceSoundPitch != null || info.customVoice != null;
            return new TalkingJSONData(CardName, neutral.faceSprite, neutral.eyeSprites, neutral.mouthSprites, neutral.emissionSprite, neutral.emissionSprites,
                emotions.Count == 0 ? null : emotions.ToArray(), hasInfo ? info : null, Events.ToArray());
        }

        public bool IsSameAs(CardTalk other)
        {
            return ToData().ToJSON() == other.ToData().ToJSON() && Voice == other.Voice &&
                   GetNames().All(a => FindPicture(a) == other.FindPicture(a));
        }

        #endregion

        #region Files

        /// <param name="path">A _talk.jldr2 file.</param>
        public static CardTalk Load(string path)
        {
            TalkingJSONData data = TalkingJSONData.FromFile(path);
            string directory = Path.GetDirectoryName(path);

            Match schema = Regex.Match(File.ReadAllText(path), "\"\\$schema\"\\s*:\\s*\"[^\"]*\"");
            CardTalk talk = new CardTalk(data, new Dictionary<string, EditorPicture>(), null) { schema = schema.Success ? schema.Value : null };
            foreach (string name in talk.GetNames())
            {
                string file = FindFile(name, directory);
                EditorPicture picture = file == null ? null : EditorPicture.Load(file);
                if (picture == null)
                {
                    Plugin.Log.LogWarning($"Could not load picture {name}");
                    continue;
                }
                talk.pictures[name] = picture;
            }

            if (!string.IsNullOrWhiteSpace(talk.info.customVoice))
            {
                string file = FindFile(talk.info.customVoice, directory);
                talk.Voice = file == null ? null : TalkVoice.Load(file);
                if (talk.Voice == null)
                {
                    Plugin.Log.LogWarning($"Could not load sound {talk.info.customVoice}");
                }
            }
            return talk;
        }

        /// <summary>
        /// JSONLoader takes a file from any mod if it is not next to the card.
        /// </summary>
        private static string FindFile(string name, string directory)
        {
            string path = Path.Combine(directory, name);
            if (File.Exists(path) || Path.IsPathRooted(name))
            {
                return File.Exists(path) ? path : null;
            }
            return Directory.GetFiles(BepInEx.Paths.PluginPath, Path.GetFileName(name), SearchOption.AllDirectories).FirstOrDefault();
        }

        /// <param name="keepFiles">Go on using pictures and a voice that are in the folder already. Not for a card that shares them with another one.</param>
        /// <returns>What is in the file, with the names of the pictures as they are there.</returns>
        public CardTalk SaveTo(string path, bool keepFiles)
        {
            string folder = Path.GetDirectoryName(path);
            CardTalk saved = new CardTalk(ToData(), new Dictionary<string, EditorPicture>(), Voice?.SaveTo(folder, CardName, keepFiles));
            if (saved.Voice != null)
            {
                saved.info.customVoice = saved.Voice.FileName;
            }

            // The names that stay can't be used for others
            Dictionary<string, string> files = new Dictionary<string, string>();
            foreach (string name in GetNames().Where(a => keepFiles && IsSaved(a, folder)))
            {
                files[name] = name;
            }
            foreach (EmotionImages images in AllFaces)
            {
                foreach (TalkPart part in TalkPart.All)
                {
                    string name = part.GetName(images);
                    EditorPicture picture = FindPicture(name);
                    if (picture != null && !files.ContainsKey(name))
                    {
                        files[name] = GetFreeName($"{CardName}_talk_{images.emotion.ToLowerInvariant()}_{part.Id}", files.Values);
                        picture.Save(Path.Combine(folder, files[name]));
                    }
                }
            }

            string Rename(string name) => name != null && files.TryGetValue(name, out string file) ? file : name;
            FaceImages RenamePair(FaceImages pair) => pair == null ? null : new FaceImages(Rename(pair.open), Rename(pair.closed));
            foreach (EmotionImages images in saved.AllFaces)
            {
                images.faceSprite = Rename(images.faceSprite);
                images.eyeSprites = RenamePair(images.eyeSprites);
                images.mouthSprites = RenamePair(images.mouthSprites);
                images.emissionSprite = Rename(images.emissionSprite);
                images.emissionSprites = RenamePair(images.emissionSprites);
            }
            foreach (KeyValuePair<string, string> file in files)
            {
                saved.pictures[file.Value] = pictures[file.Key];
            }

            string json = saved.ToData().ToJSON();
            File.WriteAllText(path, schema == null ? json : json.Insert(json.IndexOf('{') + 1, $"\n\t{schema},"));
            return saved;
        }

        /// <summary>
        /// Whether the picture is still in the file that it was loaded from, in this folder.
        /// </summary>
        private bool IsSaved(string name, string folder)
        {
            EditorPicture picture = FindPicture(name);
            return picture?.File != null && File.Exists(picture.File) && EditorStorage.IsSameFile(Path.Combine(folder, name), picture.File) &&
                   File.GetLastWriteTimeUtc(picture.File) == picture.FileTime;
        }

        private static string GetFreeName(string start, IEnumerable<string> taken)
        {
            string name = start + ".png";
            for (int i = 2; taken.Contains(name, StringComparer.OrdinalIgnoreCase); i++)
            {
                name = $"{start}{i}.png";
            }
            return name;
        }

        /// <summary>
        /// Loads pictures again that were saved in a paint program.
        /// </summary>
        public bool ReloadChanged()
        {
            bool changed = false;
            foreach (KeyValuePair<string, EditorPicture> pair in pictures.ToList())
            {
                // A file made by hand can have larger ones, which stay as they are
                Texture2D old = pair.Value.Texture;
                bool fits = old.width <= TalkPart.Size.x && old.height <= TalkPart.Size.y;
                pictures[pair.Key] = pair.Value.Reload(path => fits ? EditorPicture.Load(path, TalkPart.Size) : EditorPicture.Load(path));
                changed |= pictures[pair.Key] != pair.Value;
            }
            return changed;
        }

        #endregion

        #region Faces

        private IEnumerable<EmotionImages> AllFaces => emotions.Prepend(neutral);

        /// <summary>The emotions it has a face for, starting with the usual one.</summary>
        public List<string> Emotions => emotions.Select(a => ToEmotion(a.emotion)).Where(a => a != null).Prepend(Neutral).Distinct().ToList();

        /// <summary>Those that a card can have.</summary>
        public static string[] AllEmotions { get; } = Enum.GetNames(typeof(Emotion)).Except(new[] { nameof(Emotion.None) }).ToArray();

        /// <returns>The name as the game writes it, or null if there is no such emotion.</returns>
        public static string ToEmotion(string text) => AllEmotions.FirstOrDefault(a => string.Equals(a, text, StringComparison.OrdinalIgnoreCase));

        private EmotionImages Find(string emotion) => emotion == Neutral ? neutral : emotions.Find(a => ToEmotion(a.emotion) == emotion);

        /// <summary>
        /// Adds an emotion that looks like the usual face until it gets pictures of its own.
        /// </summary>
        public void AddEmotion(string emotion)
        {
            if (Find(emotion) == null)
            {
                emotions.Add(new EmotionImages(emotion));
            }
        }

        public void RemoveEmotion(string emotion) => emotions.RemoveAll(a => ToEmotion(a.emotion) == emotion);

        /// <summary>
        /// The picture that is seen, which can be that of the usual face. Null for none.
        /// </summary>
        public EditorPicture GetPicture(string emotion, TalkPart part)
        {
            EmotionImages images = Find(emotion);
            return FindPicture(part.GetName(images != null && part.IsSet(images) ? images : neutral));
        }

        /// <summary>Whether it is different from the usual face.</summary>
        public bool HasOwn(string emotion, TalkPart part)
        {
            EmotionImages images = Find(emotion);
            return images != null && (images == neutral ? part.GetName(neutral) != null : part.IsSet(images) && !part.IsSame(images, neutral));
        }

        /// <param name="picture">Null for nothing in this place.</param>
        public void SetPicture(string emotion, TalkPart part, EditorPicture picture)
        {
            string name = picture == null ? null : AddPicture($"{emotion}_{part.Id}", picture);
            if (emotion != Neutral)
            {
                AddEmotion(emotion);
                part.SetName(Find(emotion), name ?? TalkingJSONData.EmptyPicture, neutral);
                return;
            }

            // The other half of a pair is in the file too, although it is only that of the usual face. So it goes along with it
            List<EmotionImages> same = emotions.FindAll(a => part.IsPair && part.IsSet(a) && part.IsSame(a, neutral));
            part.SetName(neutral, name);
            foreach (EmotionImages images in same)
            {
                part.SetName(images, name ?? TalkingJSONData.EmptyPicture, neutral);
            }
        }

        /// <summary>
        /// Gives an emotion the picture of the usual face again.
        /// </summary>
        public void ResetPicture(string emotion, TalkPart part)
        {
            if (emotion != Neutral && Find(emotion) is EmotionImages images)
            {
                part.SetName(images, part.GetName(neutral) ?? TalkingJSONData.EmptyPicture, neutral);
            }
        }

        /// <summary>
        /// Where the picture comes from, for a page of the book.
        /// </summary>
        public string Describe(string emotion, TalkPart part)
        {
            if (emotion != Neutral && !HasOwn(emotion, part))
            {
                return "as usual";
            }
            string name = part.GetName(Find(emotion));
            return name == null || name == TalkingJSONData.EmptyPicture ? "none" : EditorPicture.Describe(FindPicture(name), name);
        }

        private EditorPicture FindPicture(string name) => name != null && pictures.TryGetValue(name, out EditorPicture picture) ? picture : null;

        /// <returns>The name it has until it is saved.</returns>
        private string AddPicture(string start, EditorPicture picture)
        {
            string name = GetFreeName(start, pictures.Keys.Concat(GetNames()));
            pictures[name] = picture;
            return name;
        }

        private List<string> GetNames()
        {
            return AllFaces.SelectMany(a => TalkPart.All.Select(b => b.GetName(a))).Where(a => a != null && a != TalkingJSONData.EmptyPicture).Distinct().ToList();
        }

        /// <summary>
        /// The moving face, for a card that is not in the game.
        /// </summary>
        public GameObject CreatePortrait()
        {
            TalkingJSONData data = Copy().ToData();
            data.emotions = data.emotions?.Where(a => ToEmotion(a.emotion) != null).ToArray();
            data.faceInfo = new FaceInfo(info.blinkRate, info.voiceId, info.voiceSoundPitch, Voice?.GetFile());
            return data.CreatePortrait(a => FindPicture(a)?.Sprite, string.Empty);
        }

        /// <summary>
        /// Changes how a face moves that <see cref="CreatePortrait"/> has made.
        /// </summary>
        public void ApplyNumbers(CharacterFace face)
        {
            face.eyes.blinkRate = Clamp(BlinkRate);
            face.voiceSoundPitch = Clamp(VoicePitch);
        }

        #endregion

        #region Voice

        /// <summary>What the API allows for both numbers.</summary>
        public const float MinNumber = 0.1f;
        public const float MaxNumber = 10f;

        private static float Clamp(float value) => Mathf.Clamp(value, MinNumber, MaxNumber);

        /// <summary>The seconds between two blinks.</summary>
        public float BlinkRate
        {
            get => info.blinkRate ?? GeneratePortrait.BlinkRate;
            set => info.blinkRate = value;
        }

        public float VoicePitch
        {
            get => info.voiceSoundPitch ?? GeneratePortrait.VoicePitch;
            set => info.voiceSoundPitch = value;
        }

        /// <summary>One of <see cref="TalkVoice.OfTheGame"/>. A sound of the player goes before it.</summary>
        public string VoiceId => info.voiceId != null && TalkVoice.OfTheGame.ContainsKey(info.voiceId) ? info.voiceId : GeneratePortrait.VoiceId;

        /// <summary>The name of the player's sound in the file, or null.</summary>
        public string CustomVoice => string.IsNullOrWhiteSpace(info.customVoice) ? null : info.customVoice;

        public void SetVoice(string voiceId)
        {
            Voice = null;
            info.customVoice = null;
            info.voiceId = voiceId;
        }

        public void SetVoice(TalkVoice voice)
        {
            Voice = voice;
            info.customVoice = voice.FileName;
        }

        public string DescribeVoice() => Voice != null ? Voice.FileName : CustomVoice != null ? $"{CustomVoice} (missing)" : TalkVoice.OfTheGame[VoiceId];

        #endregion

        #region Lines

        public DialogueEventStrings FindEvent(string id) => Events.Find(a => a.eventName == id);

        /// <summary>Without this the game leaves out what the card says on being drawn half of the time.</summary>
        public bool AlwaysTalksWhenDrawn
        {
            get => FindEvent(TalkEvent.DrawnFallback) != null;
            set
            {
                if (value && !AlwaysTalksWhenDrawn)
                {
                    Events.Add(new DialogueEventStrings(TalkEvent.DrawnFallback, new string[0], new string[0][]));
                }
                else if (!value)
                {
                    Events.RemoveAll(a => a.eventName == TalkEvent.DrawnFallback);
                }
            }
        }

        /// <summary>The names that the events have in the game.</summary>
        public IEnumerable<string> EventIds => Events.Select(a => $"{CardName}_{a.eventName}");

        #endregion
    }
}
