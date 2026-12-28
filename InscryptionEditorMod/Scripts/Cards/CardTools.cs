using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DiskCardGame;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Cards.Pages;
using InscryptionEditorMod.Cards.Talking;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionAPI.TalkingCards.Create;
using JLPlugin.V2.Data;
using TinyJson;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// What agents can do with a card.
    /// </summary>
    internal class CardTools : DocumentTools<CardDocument, CardSerializeInfo>
    {
        private const string DecalSlot = "decal";

        /// <summary>Not a field of the card's file, because it has a file of its own.</summary>
        private const string TalkField = "talk";

        private readonly CardTable table;
        private readonly FacePage facePage;
        private readonly LinesPage linesPage;

        protected override string[] FileFields { get; } =
        {
            "texture", "emissionTexture", "altTexture", "altEmissionTexture", "pixelTexture", "titleGraphic", "tailLostPortrait", "decals", "filePath", "modPrefix"
        };

        protected override string NameField => nameof(CardSerializeInfo.name);

        public CardTools(Func<CardDocument> getDocument, CardTable table, FacePage facePage, LinesPage linesPage) : base(getDocument)
        {
            this.table = table;
            this.facePage = facePage;
            this.linesPage = linesPage;
        }

        /// <summary>
        /// A text as it is in the file: the English one, or all of them by field name if there are translations.
        /// </summary>
        protected override object ToAnswer(object value)
        {
            return !(value is LocalizableField field) ? value
                : field.rows.Count > 1 ? field.rows.ToDictionary(a => a.Key, a => (object)a.Value)
                : (object)CardDocument.GetText(field);
        }

        /// <summary>
        /// "displayedName_es" is a translation of displayedName.
        /// </summary>
        protected override string ToFieldName(string sent)
        {
            string start = sent.Split('_')[0];
            return SameName(start, nameof(CardSerializeInfo.displayedName)) || SameName(start, nameof(CardSerializeInfo.description)) ? start : sent;
        }

        protected override object Merge(FieldInfo field, object old, object value, object sent)
        {
            if (value is LocalizableField texts)
            {
                foreach (KeyValuePair<string, string> row in texts.rows)
                {
                    ((LocalizableField)old).SetValue(row.Key, row.Value);
                }
                return old;
            }
            return value;
        }

        protected override void AfterChange(List<string> changed)
        {
            if (changed.Contains(nameof(CardSerializeInfo.specialStatIcon)))
            {
                CardRules.AddAbilityOfStatIcon(Document.Info);
            }
            if (changed.Contains(nameof(CardSerializeInfo.traits)) && CardRules.IsPartlyGiant(Document.Info))
            {
                CardRules.SetGiant(Document.Info, Document.Info.traits.Contains(nameof(Trait.Giant)));
            }
        }

        protected override IEnumerable<(string Field, string Catalog, IEnumerable<string> Names)> GetNames()
        {
            CardSerializeInfo info = Document.Info;
            yield return (nameof(info.abilities), "sigils", info.abilities);
            yield return (nameof(info.specialAbilities), "specialAbilities", info.specialAbilities);
            yield return (nameof(info.specialStatIcon), "statIcons", new[] { info.specialStatIcon });
            yield return (nameof(info.metaCategories), "metaCategories", info.metaCategories);
            yield return (nameof(info.appearanceBehaviour), "appearances", info.appearanceBehaviour);
            yield return (nameof(info.tribes), "tribes", info.tribes);
            yield return (nameof(info.traits), "traits", info.traits);
            yield return (nameof(info.evolveIntoName), "cards", new[] { info.evolveIntoName });
            yield return (nameof(info.tailName), "cards", new[] { info.tailName });
            yield return (nameof(info.iceCubeName), "cards", new[] { info.iceCubeName });
        }

        public override string SetPicture(AgentArguments arguments)
        {
            string id = arguments.Has("slot") ? arguments.Text("slot") : CardPictureSlot.Portrait.Id;
            bool remove = arguments.Flag("remove");
            string path = remove ? null : CheckFile(arguments.Text("path"));
            if (SameName(id, DecalSlot))
            {
                return SetDecal(path);
            }

            if (CardDrawPage.TryParseId(id, out string emotion, out TalkPart part))
            {
                return SetTalkPicture(emotion, part, path);
            }

            CardPictureSlot slot = CardPictureSlot.All.FirstOrDefault(a => SameName(a.Id, id))
                ?? throw new ArgumentException($"A card has no picture {id}. It has {string.Join(", ", CardPictureSlot.All.Select(a => a.Id))} and {DecalSlot}, and if it talks {string.Join(", ", TalkPart.All.Select(a => a.Id))}, or like anger.face for another emotion");
            EditorPicture picture = remove ? null : slot.Load(path, Document.Shape) ?? throw new ArgumentException($"{path} is not a PNG or JPG");
            Document.SetPicture(slot, picture);
            return picture == null ? null : $"{slot.Id}, {picture.Texture.width} x {picture.Texture.height}";
        }

        /// <param name="path">Null to take off all of them.</param>
        private string SetDecal(string path)
        {
            EditorPicture decal = path == null ? null : EditorPicture.Load(path) ?? throw new ArgumentException($"{path} is not a PNG or JPG");
            Document.Change(Refresh.Everything, () =>
            {
                if (decal == null)
                {
                    Document.Pictures.Decals.Clear();
                }
                else
                {
                    Document.Pictures.Decals.Add(decal);
                }
            });
            return $"decals on the card: {Document.Pictures.Decals.Count}";
        }

        public override void AddStatus(Dictionary<string, object> status)
        {
            status["pictures"] = CardPictureSlot.All.Where(a => Document.Pictures[a] != null).Select(a => a.Id).ToList();
            if (Document.Missing != null)
            {
                status["missing"] = Document.Missing;
            }
            if (Document.Talk != null)
            {
                status["face"] = GetTalkPictures();
                status["speaking"] = table.IsSpeaking;
            }
        }

        #region Talking

        public override Dictionary<string, object> Get(List<string> fields)
        {
            Dictionary<string, object> values = base.Get(fields);
            if (fields == null || fields.Contains(TalkField, StringComparer.OrdinalIgnoreCase))
            {
                values[TalkField] = GetTalk();
            }
            return values;
        }

        private object GetTalk()
        {
            CardTalk talk = Document.Talk;
            return talk == null ? (object)false : new Dictionary<string, object>
            {
                ["emotions"] = talk.Emotions,
                ["pictures"] = GetTalkPictures(),
                ["voice"] = talk.CustomVoice ?? talk.VoiceId,
                ["pitch"] = talk.VoicePitch,
                ["blinkRate"] = talk.BlinkRate,
                ["dialogueEvents"] = talk.Events
            };
        }

        /// <summary>
        /// The parts that have a picture of their own, by the names that the tools use.
        /// </summary>
        private List<string> GetTalkPictures()
        {
            return Document.Talk.Emotions.SelectMany(a => TalkPart.All.Where(b => Document.Talk.HasOwn(a, b)).Select(b => CardDrawPage.GetId(a, b))).ToList();
        }

        public override Dictionary<string, object> Set(Dictionary<string, object> sent)
        {
            string key = sent.Keys.FirstOrDefault(a => SameName(a, TalkField));
            if (key == null)
            {
                return base.Set(sent);
            }

            Dictionary<string, object> others = sent.Where(a => a.Key != key).ToDictionary(a => a.Key, a => a.Value);
            Dictionary<string, object> unknown = others.Count > 0 ? base.Set(others) : new Dictionary<string, object>();
            SetTalk(sent[key]);

            List<string> unknownEvents = Document.Talk?.Events.Select(a => a.eventName).Where(a => a != TalkEvent.DrawnFallback && TalkEvent.Find(a) == null).ToList();
            if (unknownEvents?.Count > 0)
            {
                unknown["dialogueEvents"] = unknownEvents;
            }
            return unknown;
        }

        /// <param name="sent">False to take the talking part off, true to add it, or values of it, which adds it too.</param>
        private void SetTalk(object sent)
        {
            if (sent is bool on)
            {
                if (on && Document.Talk == null)
                {
                    CheckCanTalk();
                    Document.StartTalking();
                }
                else if (!on && Document.Talk != null)
                {
                    Document.StopTalking();
                }
                return;
            }

            // Everything is read before anything changes, so a mistake leaves the card as it was
            AgentArguments values = new AgentArguments(sent as Dictionary<string, object> ?? throw new ArgumentException($"{TalkField} has to be true, false or an object. editor_get shows its form"));
            List<Action<CardTalk>> changes = new List<Action<CardTalk>>();
            if (values.Has("emotions"))
            {
                List<string> emotions = values.Texts("emotions").Select(a => CardTalk.ToEmotion(a) ?? throw new ArgumentException($"There is no emotion {a}. There are {string.Join(", ", CardTalk.AllEmotions)}")).ToList();
                changes.Add(talk =>
                {
                    talk.Emotions.Except(emotions).Where(a => a != CardTalk.Neutral).ToList().ForEach(talk.RemoveEmotion);
                    emotions.ForEach(talk.AddEmotion);
                });
            }
            if (values.Has("voice"))
            {
                string id = values.Text("voice");
                TalkVoice voice = TalkVoice.OfTheGame.ContainsKey(id) ? null : TalkVoice.Load(CheckFile(id)) ?? throw new ArgumentException($"{id} is not a sound");
                changes.Add(talk =>
                {
                    if (voice == null)
                    {
                        talk.SetVoice(id);
                    }
                    else
                    {
                        talk.SetVoice(voice);
                    }
                });
            }
            if (values.Has("pitch"))
            {
                float pitch = values.Number("pitch");
                changes.Add(talk => talk.VoicePitch = pitch);
            }
            if (values.Has("blinkRate"))
            {
                float blinkRate = values.Number("blinkRate");
                changes.Add(talk => talk.BlinkRate = blinkRate);
            }
            if (values.Has("dialogueEvents"))
            {
                List<DialogueEventStrings> events = values.Items("dialogueEvents").Select(ReadEvent).ToList();
                changes.Add(talk => talk.Events = events);
            }
            if (changes.Count == 0)
            {
                throw new ArgumentException($"{TalkField} can have emotions, voice, pitch, blinkRate and dialogueEvents. Its pictures are set with editor_picture");
            }

            if (Document.Talk == null)
            {
                CheckCanTalk();
                Document.StartTalking();
            }
            Document.Change(Refresh.Everything, () => changes.ForEach(a => a(Document.Talk)));
        }

        private static DialogueEventStrings ReadEvent(AgentArguments sent)
        {
            string[][] repeats = sent.Has("repeatLines") ? sent.TextLists("repeatLines").Select(a => a.ToArray()).ToArray() : new string[0][];
            return new DialogueEventStrings(sent.Text("eventName"), sent.Has("mainLines") ? sent.Texts("mainLines").ToArray() : new string[0], repeats);
        }

        private void CheckCanTalk()
        {
            if (CardRules.IsGiant(Document.Info))
            {
                throw new InvalidOperationException("A giant card can't talk");
            }
        }

        /// <param name="path">Null for nothing in this place, or for another emotion that of the usual face.</param>
        private string SetTalkPicture(string emotion, TalkPart part, string path)
        {
            EditorPicture picture = path == null ? null : EditorPicture.Load(path, TalkPart.Size) ?? throw new ArgumentException($"{path} is not a PNG or JPG");
            if (Document.Talk == null)
            {
                throw new InvalidOperationException($"This card does not talk. editor_set {{\"{TalkField}\":true}} changes that");
            }
            if (picture == null && emotion != CardTalk.Neutral)
            {
                Document.Change(Refresh.Everything, () => Document.Talk.ResetPicture(emotion, part));
                return null;
            }
            Document.SetTalkPicture(emotion, part, picture);
            return picture == null ? null : $"{CardDrawPage.GetId(emotion, part)}, {picture.Texture.width} x {picture.Texture.height}";
        }

        public override void View(AgentArguments arguments)
        {
            if (arguments.Has("emotion") || arguments.Has("eyesClosed") || arguments.Has("mouthOpen"))
            {
                facePage.Pose = ReadPose(arguments);
            }
            if (arguments.Has("event") && !linesPage.OpenEvent(arguments.Text("event")))
            {
                throw new ArgumentException($"The card has no lines for {arguments.Text("event")}");
            }
        }

        private FacePose ReadPose(AgentArguments arguments)
        {
            string emotion = arguments.Has("emotion") ? arguments.Text("emotion") : CardTalk.Neutral;
            if (Document.Talk?.Emotions.Contains(CardTalk.ToEmotion(emotion)) != true)
            {
                throw new ArgumentException($"The card has no face for {emotion}. It has {string.Join(", ", Document.Talk?.Emotions ?? new List<string>())}");
            }
            FacePose pose = new FacePose { EyesClosed = arguments.Flag("eyesClosed"), MouthOpen = arguments.Flag("mouthOpen") };
            Enum.TryParse(CardTalk.ToEmotion(emotion), out pose.Emotion);
            return pose;
        }

        public override IEnumerator Talk(AgentArguments arguments)
        {
            if (!Document.ShowsFace)
            {
                throw new InvalidOperationException($"This card does not talk. editor_set {{\"{TalkField}\":true}} changes that");
            }

            table.SayNext(arguments.Has("lines") ? arguments.Texts("lines") : GetLines(arguments));
            while (table.IsSpeaking)
            {
                yield return null;
            }
        }

        private List<string> GetLines(AgentArguments arguments)
        {
            string id = arguments.Text("event");
            DialogueEventStrings talkEvent = Document.Talk.Events.Find(a => SameName(a.eventName, id)) ?? throw new ArgumentException($"The card has no lines for {id}");
            linesPage.OpenEvent(id);

            int time = arguments.Has("time") ? (int)arguments.Number("time") : 1;
            int times = 1 + (talkEvent.repeatLines?.Length ?? 0);
            if (time < 1 || time > times)
            {
                throw new ArgumentException($"{id} has lines for {times} times");
            }
            return (time == 1 ? talkEvent.mainLines : talkEvent.repeatLines[time - 2])?.ToList() ?? new List<string>();
        }

        #endregion
    }
}
