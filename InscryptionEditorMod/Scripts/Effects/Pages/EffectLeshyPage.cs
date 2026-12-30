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

namespace InscryptionEditorMod.Effects.Pages
{
    /// <summary>
    /// The lines in an effect. The page Effect only shows where in the effect a line comes. A menu adds its other lines above them.
    /// </summary>
    internal abstract class EffectLeshyPage : LeshyPage<EffectDocument>
    {
        /// <summary>The action that says something.</summary>
        private const string Action = nameof(AbilityBehaviourData.showMessage);
        private const string Text = nameof(messageData.message);
        private const float UsualSeconds = 2f;

        /// <summary>From a bracket to the one that closes it.</summary>
        private static readonly Regex Expression = new Regex(@"\((?>[^()]+|(?<open>\()|(?<-open>\)))*(?(open)(?!))\)");

        private EffectOwner Owner => Document.Owner;

        protected override Refresh LineRefresh => Refresh.Everything;

        /// <summary>Whether an action of the page Effect is a line of this page.</summary>
        public static bool IsLine(EffectAction action) => action.Name == Action;

        /// <summary>
        /// A line that is a field at the top of the file.
        /// </summary>
        protected void AddField(PageContent content, string field, string name, string when)
        {
            AddLine(content, new LeshyLine
            {
                Name = name,
                When = when,
                Get = () => Document.Tree.GetText(field),
                Set = a => Document.Tree.Set(field, ToValue(a))
            });
        }

        protected void AddEffectLines(PageContent content)
        {
            List<Dictionary<string, object>> behaviours = Document.GetBehaviours();
            for (int i = 0; i < behaviours.Count; i++)
            {
                foreach (EffectAction line in EffectActions.GetActions(behaviours[i]).Where(IsLine))
                {
                    AddLine(content, behaviours[i], line, $"{Owner.Noun}/leshy/{i}");
                }
            }

            content.Space();
            content.Button("Add a line...", ShowMoments, "Pick when it is said");
        }

        private void AddLine(PageContent content, Dictionary<string, object> behaviour, EffectAction line, string key)
        {
            bool open = Book.IsExpanded(key);
            AddLine(content, new LeshyLine
            {
                Name = $"When {Owner.Triggers.Describe(EffectTriggers.GetTriggerType(behaviour))}",
                When = "Click to go to the page Effect. There you can change when it is said, and put it before or after the other things that happen",
                Click = () => Book.Turn(Book.Pages.OfType<EffectPage>().First()),
                Get = () => line.Node.GetText(Text),
                Set = a => line.Node.Set(Text, ToValue(a)),
                Remove = () => Change(() => Remove(behaviour, line)),
                TextHint = $"What is between ( ) is worked out in the battle, like: {(Owner.HasCard ? "Turn ([Turn])" : "You have ([BoneAmount]) bones")}",
                Say = () => Say(line.Node),
                Buttons = new[] { new PageButton("Who and how", () => Book.ToggleExpanded(key), "Who says it, the emotion and the letters, how long it stays, and when it is left out") { Active = open } }
            });
            if (!open)
            {
                return;
            }

            EffectRows rows = new EffectRows(content, Book, Document, Owner.GetVariables(behaviour));
            foreach (EffectField field in EffectFields.Of(typeof(messageData)).Where(a => a.Name != Text))
            {
                rows.AddField(line.Node, field, Owner.Guide.GetField(typeof(messageData), field), $"{key}/{field.Name}", 1);
            }
        }

        /// <summary>A field without a text is left out of the file.</summary>
        private static object ToValue(string text) => text.Length == 0 ? null : text;

        private void Remove(Dictionary<string, object> behaviour, EffectAction line)
        {
            EffectActions.Remove(behaviour, line);
            EffectTrigger trigger = Owner.Triggers.Find(EffectTriggers.GetTriggerType(behaviour));
            if (trigger != null && JsonTree.IsSame(behaviour, EffectTriggers.CreateBehaviour(trigger)))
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
                Options = Document.GetTriggers().Where(a => a.OnlyAction == null).Select(a => new PickerOption(a.Id, a.Label) { Details = a.Details }).ToList(),
                Pick = option => Change(() => AddBehaviour(Owner.Triggers.Find(option.Id)))
            });
        }

        /// <summary>
        /// Adds a part to the effect that only says something, so it does not get the conditions of another part.
        /// </summary>
        private void AddBehaviour(EffectTrigger trigger)
        {
            Dictionary<string, object> behaviour = EffectTriggers.CreateBehaviour(trigger);
            EffectActions.Add(behaviour, EffectFields.FindAction(Action), Owner.Guide.CreateAction(Action, Owner.GetVariables(behaviour)));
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
