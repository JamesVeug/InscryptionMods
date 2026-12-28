using System.IO;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Cards.Talking;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using JLPlugin.V2.Data;

namespace InscryptionEditorMod.Cards.Pages
{
    /// <summary>
    /// Makes a card talk: the pictures of its face for every emotion, its voice, and how often it blinks.
    /// </summary>
    public class FacePage : BookPage<CardDocument>
    {
        private const int ButtonsPerRow = 3;
        private const float LargestPitch = 3f;
        private const float LongestBlink = 8f;

        private readonly CardTable table;

        private string emotion = CardTalk.Neutral;
        private FacePose pose;

        private CardTalk Talk => Document.Talk;

        public override string Title => "Face";
        public override string Tab => "Face";

        /// <summary>The emotion that is on the page. Undo can take it away.</summary>
        public string Emotion
        {
            get => Talk != null && Talk.Emotions.Contains(emotion) ? emotion : CardTalk.Neutral;
            set => emotion = value;
        }

        /// <summary>What the card on the table does while this page is open.</summary>
        public FacePose Pose
        {
            get
            {
                System.Enum.TryParse(Emotion, out pose.Emotion);
                return pose;
            }
            set
            {
                pose = value;
                emotion = value.Emotion.ToString();
            }
        }

        public FacePage(CardTable table)
        {
            this.table = table;
        }

        public override void OnClosed() => table.StopSpeaking();

        public override void Build(PageContent content)
        {
            if (Talk == null)
            {
                AddStart(content);
                return;
            }
            if (!Document.ShowsFace)
            {
                content.Note("A giant card can't talk. Make it a usual card again on the Kind page, or take its face off below.");
            }
            else if (Document.Info.temple == nameof(CardTemple.Tech))
            {
                content.Note("A card of P03 gets a face for the screens of Act 3. For Act 1 and Kaycee's Mod, pick another scrybe on the Kind page.");
            }

            content.Heading("Emotion");
            AddEmotions(content);
            foreach (TalkPart part in TalkPart.All)
            {
                AddPart(content, part);
            }
            content.Buttons(
                new PageButton("Draw it here...", Draw, "Draw the parts pixel by pixel, one over the other"),
                new PageButton("Import folder", OwnFiles.OpenFolder, "Put your own pictures and sounds in there"));
            content.Note($"PNGs with a transparent background, {TalkPart.Size.x} x {TalkPart.Size.y} pixels, that lie over each other. The card shows a face in its own colors.");

            content.Heading("On the card now");
            content.ToolToggle("Eyes closed", pose.EyesClosed, a => pose.EyesClosed = a, "To see that picture. Otherwise it blinks");
            content.ToolToggle("Mouth open", pose.MouthOpen, a => pose.MouthOpen = a, "To see that picture");

            content.Heading("Voice and blinking");
            content.Value("Voice", Talk.DescribeVoice(), "One of the game, or a short sound of your own. It plays for every letter", ShowVoices);
            content.Slider("Pitch", () => Talk.VoicePitch, a => Talk.VoicePitch = a, CardTalk.MinNumber, LargestPitch, 0.05f, Refresh.Look, "1 is as it was recorded. Less is lower", CardTalk.MaxNumber);
            content.Slider("Blinks every", () => Talk.BlinkRate, a => Talk.BlinkRate = a, CardTalk.MinNumber, LongestBlink, 0.1f, Refresh.Look, "The seconds between two blinks", CardTalk.MaxNumber);
            content.Buttons(
                new PageButton("Say something", () => Say("Can you hear me?"), "Hear the voice, with this face"),
                new PageButton("To its lines...", () => Book.Turn(Book.Pages.First(a => a is LinesPage))));

            content.Space();
            content.Button("Take the face off", () =>
            {
                Document.StopTalking();
                Book.Rebuild();
            }, "It does not talk any more and shows its portrait again. Saving removes the file for it");
        }

        private void AddStart(PageContent content)
        {
            content.Note("This card does not talk. A talking card has a face that moves instead of a portrait, and says something when it is drawn, played or attacked, like the Stoat.");
            if (CardRules.IsGiant(Document.Info))
            {
                content.Note("A giant card can't talk.");
                return;
            }
            content.Button("Make it talk", () =>
            {
                Document.StartTalking();
                Book.Rebuild();
            }, "The portrait it has now becomes its face");
        }

        #region Faces

        private void AddEmotions(PageContent content)
        {
            PageButton[] buttons = Talk.Emotions.Select(a => new PageButton(a == CardTalk.Neutral ? "Usual" : a, () =>
            {
                emotion = a;
                Book.Rebuild();
            }) { Active = a == Emotion }).ToArray();
            for (int i = 0; i < buttons.Length; i += ButtonsPerRow)
            {
                content.Buttons(buttons.Skip(i).Take(ButtonsPerRow).ToArray());
            }

            if (Talk.Emotions.Count < CardTalk.AllEmotions.Length)
            {
                content.Button("Add an emotion...", ShowEmotions, $"Another face for some of its words, with [e:{CardTalk.AllEmotions[1]}] in a line");
            }
            if (Emotion != CardTalk.Neutral)
            {
                content.Note($"[e:{Emotion}] in a line changes to this face. What you leave as usual is that of the usual face.");
                content.Button($"Remove {Emotion}", () =>
                {
                    string removed = Emotion;
                    Document.Change(Refresh.Everything, () => Talk.RemoveEmotion(removed));
                    Book.Rebuild();
                });
            }
        }

        private void ShowEmotions()
        {
            Book.Show(new Picker
            {
                Title = "Emotion",
                Options = CardTalk.AllEmotions.Except(Talk.Emotions).Select(a => new PickerOption(a)).ToList(),
                Pick = option =>
                {
                    Document.Change(Refresh.Everything, () => Talk.AddEmotion(option.Id));
                    emotion = option.Id;
                    Book.Rebuild();
                }
            });
        }

        private void AddPart(PageContent content, TalkPart part)
        {
            string shown = Emotion;
            System.Action remove = null;
            if (Talk.HasOwn(shown, part))
            {
                remove = () =>
                {
                    Document.Change(Refresh.Everything, () => Remove(shown, part));
                    Book.Rebuild();
                };
            }
            content.Item($"{part.Label}: {Talk.Describe(shown, part)}", remove, part.Hint ?? "Pick a picture", () => ShowFiles(shown, part), () => Talk.GetPicture(shown, part)?.Texture);
        }

        private void Remove(string from, TalkPart part)
        {
            if (from == CardTalk.Neutral)
            {
                Talk.SetPicture(from, part, null);
            }
            else
            {
                Talk.ResetPicture(from, part);
            }
        }

        private void ShowFiles(string shown, TalkPart part)
        {
            PictureFiles.Show(Book, part.Label, CardStorage.Folder, path => EditorPicture.Load(path, TalkPart.Size), Talk.GetPicture(shown, part), picture => Document.SetTalkPicture(shown, part, picture));
        }

        private void Draw()
        {
            CardDrawPage page = Book.Pages.OfType<CardDrawPage>().First();
            page.Open(CardDrawPage.GetId(Emotion, TalkPart.Face));
        }

        #endregion

        private void ShowVoices()
        {
            Picker picker = OwnFiles.CreatePicker("Voice", EditorStorage.GetFiles(CardStorage.Folder).Where(TalkVoice.IsSound).ToList(), false, path =>
            {
                TalkVoice voice = TalkVoice.Load(path);
                Document.Change(Refresh.Textures, () => Talk.SetVoice(voice));
                Hear();
            });
            System.Action<PickerOption> pickFile = picker.Pick;
            picker.Options.InsertRange(0, TalkVoice.OfTheGame.Select(a => new PickerOption(a.Key, a.Value, "From the game")));
            picker.IsPicked = option => Talk.Voice == null ? option == Talk.VoiceId : Path.GetFileName(option) == Talk.Voice.FileName;
            picker.Pick = option =>
            {
                if (!TalkVoice.OfTheGame.ContainsKey(option.Id))
                {
                    pickFile(option);
                    return;
                }
                Document.Change(Refresh.Textures, () => Talk.SetVoice(option.Id));
                Hear();
            };
            Book.Show(picker);
        }

        private void Hear()
        {
            Book.Rebuild();
            Say("Like this?");
        }

        /// <summary>
        /// Waits for a card that the last change has made again.
        /// </summary>
        private void Say(string text) => table.SayNext(new[] { $"[e:{Emotion}]{text}" });
    }
}
