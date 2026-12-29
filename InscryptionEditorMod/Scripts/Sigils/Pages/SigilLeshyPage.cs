using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using JLPlugin;
using JLPlugin.Data;

namespace InscryptionEditorMod.Sigils.Pages
{
    /// <summary>
    /// What Leshy says the first time that the sigil does something, and the lines in its effect. The page Effect only shows where in the effect a line comes.
    /// </summary>
    internal class SigilLeshyPage : LeshyPage<SigilDocument>
    {
        private const string FirstTime = "abilityLearnedDialogue";

        /// <summary>The action that says something.</summary>
        private const string Action = nameof(AbilityBehaviourData.showMessage);
        private const string Text = nameof(messageData.message);
        private const float UsualSeconds = 2f;

        /// <summary>From a bracket to the one that closes it.</summary>
        private static readonly Regex Expression = new Regex(@"\((?>[^()]+|(?<open>\()|(?<-open>\)))*(?(open)(?!))\)");

        protected override Refresh LineRefresh => Refresh.Everything;

        /// <summary>Whether an action of the page Effect is a line of this page.</summary>
        public static bool IsLine(SigilAction action) => action.Name == Action;

        public override void Build(PageContent content)
        {
            if (Document.Kind == SigilKind.Sigil || !string.IsNullOrEmpty(Document.Tree.GetText(FirstTime)))
            {
                AddLine(content, new LeshyLine
                {
                    Name = "First time seen",
                    When = Document.Kind == SigilKind.Sigil ? "Said the first time that it does something on a card of yours" : "Never said: the game only has this for a sigil with an icon on the card",
                    Get = () => Document.Tree.GetText(FirstTime),
                    Set = a => Document.Tree.Set(FirstTime, ToValue(a))
                });
            }

            List<Dictionary<string, object>> behaviours = Document.GetBehaviours();
            for (int i = 0; i < behaviours.Count; i++)
            {
                foreach (SigilAction line in SigilEffect.GetActions(behaviours[i]).Where(IsLine))
                {
                    AddLine(content, behaviours[i], line, $"sigil/leshy/{i}");
                }
            }

            content.Space();
            content.Button("Add a line...", ShowMoments, "Pick when it is said");
        }

        private void AddLine(PageContent content, Dictionary<string, object> behaviour, SigilAction line, string key)
        {
            bool open = Book.IsExpanded(key);
            AddLine(content, new LeshyLine
            {
                Name = $"When {SigilTriggers.Describe(SigilDocument.GetTriggerType(behaviour))}",
                When = "Click to go to the page Effect. There you can change when it is said, and put it before or after the other things that happen",
                Click = () => Book.Turn(Book.Pages.OfType<EffectPage>().First()),
                Get = () => line.Node.GetText(Text),
                Set = a => line.Node.Set(Text, ToValue(a)),
                Remove = () => Change(() => Remove(behaviour, line)),
                TextHint = "What is between ( ) is worked out in the battle, like: Turn ([Turn])",
                Say = () => Say(line.Node),
                Buttons = new[] { new PageButton("Who and how", () => Book.ToggleExpanded(key), "Who says it, the emotion and the letters, how long it stays, and when it is left out") { Active = open } }
            });
            if (!open)
            {
                return;
            }

            SigilRows rows = new SigilRows(content, Book, Document, SigilTriggers.GetVariables(behaviour));
            foreach (SigilField field in SigilFields.Of(typeof(messageData)).Where(a => a.Name != Text))
            {
                rows.AddField(line.Node, field, SigilGuide.GetField(typeof(messageData), field), $"{key}/{field.Name}", 1);
            }
        }

        /// <summary>A field without a text is left out of the file.</summary>
        private static object ToValue(string text) => text.Length == 0 ? null : text;

        private void Remove(Dictionary<string, object> behaviour, SigilAction line)
        {
            SigilEffect.Remove(behaviour, line);
            SigilTrigger trigger = SigilTriggers.Find(SigilDocument.GetTriggerType(behaviour));
            if (trigger != null && JsonTree.IsSame(behaviour, SigilTriggers.CreateBehaviour(trigger)))
            {
                // It was only there for the line
                Document.RemoveBehaviour(behaviour);
            }
        }

        private void ShowMoments()
        {
            Book.Show(new Picker
            {
                Title = "Say something when...",
                Options = SigilTriggers.All.Where(a => a.OnlyAction == null).Select(a => new PickerOption(a.Id, a.Label) { Details = a.Details }).ToList(),
                Pick = option => Change(() => AddBehaviour(SigilTriggers.Find(option.Id)))
            });
        }

        /// <summary>
        /// Adds a part to the effect that only says something, so it does not get the conditions of another part.
        /// </summary>
        private void AddBehaviour(SigilTrigger trigger)
        {
            Dictionary<string, object> behaviour = SigilTriggers.CreateBehaviour(trigger);
            SigilEffect.Add(behaviour, SigilFields.FindAction(Action), SigilGuide.GetAction(Action).Create());
            Document.AddBehaviour(behaviour);
        }

        /// <summary>
        /// Says it like JSONLoader does. Without a battle nothing between ( ) has a value.
        /// </summary>
        private static IEnumerator Say(Dictionary<string, object> node)
        {
            string text = Expression.Replace(node.GetText(Text) ?? string.Empty, "...");
            float seconds = float.TryParse(node.GetText(nameof(messageData.length)), NumberStyles.Float, CultureInfo.InvariantCulture, out float length) ? length : UsualSeconds;
            yield return Singleton<TextDisplayer>.Instance.ShowThenClear(text, seconds, 0f,
                Find(SigilDicts.Emotion, node.GetText(nameof(messageData.emotion)), Emotion.Neutral),
                Find(SigilDicts.LetterAnimation, node.GetText(nameof(messageData.letterAnimation)), TextDisplayer.LetterAnimation.Jitter),
                Find(SigilDicts.Speaker, node.GetText(nameof(messageData.speaker)), DialogueEvent.Speaker.Single));
        }

        private static T Find<T>(IDictionary<string, T> values, string name, T usual) => name != null && values.TryGetValue(name, out T value) ? value : usual;
    }
}
