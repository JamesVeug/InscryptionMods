using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Sigils.Pages
{
    /// <summary>
    /// What the sigil does: a list of parts, each with a moment, a condition and the actions for it.
    /// </summary>
    internal class EffectPage : BookPage<SigilDocument>
    {
        private const string Trigger = "trigger";
        private const string TriggerType = "triggerType";
        private const string Condition = "activatesForCardsWithCondition";
        private const string Behaviours = "abilityBehaviour";
        private const int MaxHealthLevel = 10;

        public override string Title => "Effect";

        public override void Build(PageContent content)
        {
            List<Dictionary<string, object>> behaviours = Document.GetBehaviours();
            if (behaviours.Count == 0)
            {
                content.Note("A sigil waits for something to happen, and then does something. For example: when it is drawn, give a card to your hand. Start with when.");
            }
            for (int i = 0; i < behaviours.Count; i++)
            {
                AddBehaviour(content, behaviours[i], i);
            }

            content.Space();
            content.Button(behaviours.Count == 0 ? "When does it do something?..." : "Another moment...", () => ShowTriggers(null), "What has to happen for it");
            content.Button("What can be between ( )...", ShowExpressions, "Everything an expression can use. A click copies it, Ctrl + V puts it in a text");
        }

        #region Moments

        private void AddBehaviour(PageContent content, Dictionary<string, object> behaviour, int index)
        {
            string type = SigilDocument.GetTriggerType(behaviour);
            SigilTrigger trigger = SigilTriggers.Find(type);
            SigilRows rows = new SigilRows(content, Book, Document, SigilTriggers.GetVariables(behaviour));
            string key = $"sigil/{index}";

            content.Heading($"When {SigilTriggers.Describe(type)}");
            content.Value("When", trigger?.Label ?? type ?? "Not picked yet", trigger?.Details ?? "Click for a list", () => ShowTriggers(behaviour));
            if (trigger?.HasNumber == true)
            {
                AddHealthLevel(content, behaviour, trigger);
            }
            AddCause(rows, behaviour, type, key);

            List<SigilAction> actions = SigilEffect.GetActions(behaviour);
            if (actions.Count == 0)
            {
                content.Note("Nothing happens yet.");
            }
            for (int i = 0; i < actions.Count; i++)
            {
                AddAction(content, rows, behaviour, actions[i], i, $"{key}/{actions[i].Name}/{i}", actions.Count);
            }
            content.Buttons(
                new PageButton("Do something...", () => ShowActions(behaviour, trigger, index), "What happens then"),
                new PageButton("Remove all of this", () => RemoveBehaviour(behaviour), "This moment and everything that happens then"));
        }

        /// <summary>Which card it is about, or when it can be clicked.</summary>
        private void AddCause(SigilRows rows, Dictionary<string, object> behaviour, string type, string key)
        {
            bool isButton = type == SigilTriggers.Activate;
            SigilField field = SigilFields.Of(typeof(JLPlugin.Data.trigger)).Find(a => a.Name == Condition);
            Dictionary<string, object> node = behaviour.GetObject(Trigger) ?? new Dictionary<string, object>();
            if ((type == "Passive" || type == SigilTriggers.Number) && node.Get(Condition) == null)
            {
                return;
            }
            rows.AddField(node, field, isButton
                ? new SigilFieldGuide { Label = "Only if", Empty = "Always", Presets = SigilPresets.ActivateConditions, Hint = "A click does nothing if this is not true" }
                : new SigilFieldGuide { Label = "For", Empty = "Only this card", Presets = SigilPresets.Causes, Hint = "Which card it has to happen to. [TriggerCard] is that card, [BaseCard] the one with this sigil" }, $"{key}/for", 0);
        }

        private void AddHealthLevel(PageContent content, Dictionary<string, object> behaviour, SigilTrigger trigger)
        {
            Dictionary<string, object> node = behaviour.GetObject(Trigger);
            content.WholeSlider("Health", () => int.TryParse(SigilTriggers.GetNumber(node.GetText(TriggerType)), out int number) ? number : 0,
                a => node.Set(TriggerType, SigilTriggers.WithNumber(trigger, a)), 0, MaxHealthLevel, Refresh.Contents, "This much or less", 99);
        }

        /// <param name="behaviour">The one that gets another trigger. Null for a new one.</param>
        private void ShowTriggers(Dictionary<string, object> behaviour)
        {
            IEnumerable<SigilTrigger> triggers = SigilTriggers.All.Where(a => a.Id != SigilTriggers.Number || Document.Kind == SigilKind.Number);
            Book.Show(new Picker
            {
                Title = "When...",
                Options = triggers.Select(a => new PickerOption(a.Id, a.Label) { Details = a.Details }).ToList(),
                IsPicked = id => behaviour != null && SigilTriggers.Find(SigilDocument.GetTriggerType(behaviour))?.Id == id,
                Pick = option => PickTrigger(behaviour, SigilTriggers.Find(option.Id))
            });
        }

        private void PickTrigger(Dictionary<string, object> behaviour, SigilTrigger trigger)
        {
            Document.Change(Refresh.Everything, () =>
            {
                if (behaviour != null)
                {
                    Dictionary<string, object> node = behaviour.GetObject(Trigger);
                    if (node == null)
                    {
                        behaviour.Set(Trigger, node = new Dictionary<string, object>());
                    }
                    node.Set(TriggerType, SigilTriggers.ToType(trigger));
                    return;
                }

                List<object> list = Document.Tree.GetList(Behaviours);
                if (list == null)
                {
                    Document.Tree.Set(Behaviours, list = new List<object>());
                }
                list.Add(new Dictionary<string, object> { [Trigger] = SigilPresets.Node(TriggerType, SigilTriggers.ToType(trigger)) });
            });
            Book.Rebuild();
        }

        private void RemoveBehaviour(Dictionary<string, object> behaviour)
        {
            Document.Change(Refresh.Everything, () => Document.Tree.GetList(Behaviours).Remove(behaviour));
            Book.Rebuild();
        }

        #endregion

        #region Actions

        private void AddAction(PageContent content, SigilRows rows, Dictionary<string, object> behaviour, SigilAction action, int index, string key, int count)
        {
            SigilField field = SigilFields.FindAction(action.Name);
            content.Item($"{index + 1}. {SigilGuide.Summarize(action.Name, action.Node)}", () =>
            {
                Document.Change(Refresh.Everything, () => SigilEffect.Remove(behaviour, action));
                Book.Rebuild();
            }, SigilGuide.GetAction(action.Name).Details, () => Book.ToggleExpanded(key));
            if (!Book.IsExpanded(key))
            {
                return;
            }

            if (field.Kind == SigilFieldKind.CustomActions)
            {
                rows.AddCustomActions(action.Node, key, 1);
            }
            else
            {
                rows.AddFields(action.Node, field.Type, key, 1);
            }
            if (count > 1)
            {
                content.Buttons(
                    new PageButton("Earlier", () => Move(behaviour, action, -1), "Things of the same kind always happen after each other, so another kind changes places as a whole"),
                    new PageButton("Later", () => Move(behaviour, action, 1), "Things of the same kind always happen after each other, so another kind changes places as a whole"));
            }
            content.Space(0.3f);
        }

        private void Move(Dictionary<string, object> behaviour, SigilAction action, int direction)
        {
            string key = GetKey(behaviour, action);
            bool moved = false;
            Document.Change(Refresh.Contents, () => moved = SigilEffect.Move(behaviour, action, direction));
            if (!moved)
            {
                Book.Notify(direction < 0 ? "It is already the first" : "It is already the last");
                return;
            }

            // It stays open in its new place
            string newKey = GetKey(behaviour, action);
            if (newKey != key)
            {
                Book.ToggleExpanded(key);
                if (!Book.IsExpanded(newKey))
                {
                    Book.ToggleExpanded(newKey);
                }
            }
            Book.Rebuild();
        }

        private string GetKey(Dictionary<string, object> behaviour, SigilAction action)
        {
            return $"sigil/{Document.GetBehaviours().IndexOf(behaviour)}/{action.Name}/{SigilEffect.GetActions(behaviour).FindIndex(a => a.Node == action.Node)}";
        }

        private void ShowActions(Dictionary<string, object> behaviour, SigilTrigger trigger, int index)
        {
            IEnumerable<SigilField> actions = SigilFields.Actions.Where(a => trigger?.OnlyAction == null ? a.Name != "getStatValues" : a.Name == trigger.OnlyAction);
            Book.Show(new Picker
            {
                Title = "Do something",
                Options = actions.Select(a => new PickerOption(a.Name, SigilGuide.GetAction(a.Name).Label) { Details = SigilGuide.GetAction(a.Name).Details }).OrderBy(a => a.Label).ToList(),
                Pick = option => AddNewAction(behaviour, SigilFields.FindAction(option.Id))
            });
        }

        private void AddNewAction(Dictionary<string, object> behaviour, SigilField field)
        {
            if (SigilEffect.IsTaken(behaviour, field))
            {
                Book.Notify("This can only be there once for each moment. Change the one that is there, or add the same moment again");
                return;
            }

            SigilAction action = null;
            Document.Change(Refresh.Everything, () => action = SigilEffect.Add(behaviour, field, SigilGuide.GetAction(field.Name).Create()));
            string key = GetKey(behaviour, action);
            if (!Book.IsExpanded(key))
            {
                Book.ToggleExpanded(key);
            }
            Book.Rebuild();
        }

        #endregion

        private void ShowExpressions()
        {
            Book.Show(new Picker
            {
                Title = "What can be between ( )",
                Options = SigilExpressions.GetOptions(),
                Pick = option =>
                {
                    GUIUtility.systemCopyBuffer = option.Id;
                    Book.Notify($"Copied {option.Id}. Click on a text and press Ctrl + V");
                }
            });
        }
    }
}
