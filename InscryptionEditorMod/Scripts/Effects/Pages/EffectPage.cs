using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Effects.Pages
{
    /// <summary>
    /// What a sigil or an item does: a list of parts, each with a moment, a condition and the actions for it.
    /// </summary>
    internal class EffectPage : BookPage<EffectDocument>
    {
        private const string Trigger = "trigger";
        private const string TriggerType = "triggerType";
        private const string Condition = "activatesForCardsWithCondition";
        private const int MaxHealthLevel = 10;

        private EffectOwner Owner => Document.Owner;

        public override string Title => "Effect";

        public override void Build(PageContent content)
        {
            List<Dictionary<string, object>> behaviours = Document.GetBehaviours();
            if (!Owner.HasCard)
            {
                content.Note("An item is not a card. To do something to a card, let it happen for each of some cards, or take a random slot.");
            }
            else if (behaviours.Count == 0)
            {
                content.Note("A sigil waits for something to happen, and then does something. For example: when it is drawn, give a card to your hand. Start with when.");
            }
            for (int i = 0; i < behaviours.Count; i++)
            {
                AddBehaviour(content, behaviours[i], i);
            }

            content.Space();
            List<EffectTrigger> triggers = Document.GetTriggers().ToList();
            if (triggers.Count == 1)
            {
                content.Button(behaviours.Count == 0 ? $"When {triggers[0].Label}..." : "Something else after that", () => PickTrigger(null, triggers[0]), "Another part, which can happen for other cards");
            }
            else
            {
                content.Button(behaviours.Count == 0 ? "When does it do something?..." : "Another moment...", () => ShowTriggers(null), "What has to happen for it");
            }
            content.Button("What can be between ( )...", ShowExpressions, "Everything an expression can use. A click copies it, Ctrl + V puts it in a text");
        }

        #region Moments

        private void AddBehaviour(PageContent content, Dictionary<string, object> behaviour, int index)
        {
            string type = EffectTriggers.GetTriggerType(behaviour);
            EffectTrigger trigger = Owner.Triggers.Find(type);
            EffectRows rows = new EffectRows(content, Book, Document, Owner.GetVariables(behaviour));
            string key = $"{Owner.Noun}/{index}";

            content.Heading($"When {Owner.Triggers.Describe(type)}");
            content.Value("When", trigger?.Label ?? type ?? "Not picked yet", trigger?.Details ?? "Click for a list", () => ShowTriggers(behaviour));
            if (trigger?.HasNumber == true)
            {
                AddHealthLevel(content, behaviour, trigger);
            }
            AddCause(rows, behaviour, type, key);

            List<EffectAction> actions = EffectActions.GetActions(behaviour);
            if (actions.Count == 0)
            {
                content.Note("Nothing happens yet.");
            }
            for (int i = 0; i < actions.Count; i++)
            {
                EffectRows actionRows = new EffectRows(content, Book, Document, Owner.GetVariables(behaviour, actions[i].Name));
                AddAction(content, actionRows, behaviour, actions[i], i, $"{key}/{actions[i].Name}/{i}", actions.Count);
            }
            content.Buttons(
                new PageButton("Do something...", () => ShowActions(behaviour, trigger, index), "What happens then"),
                new PageButton("Remove all of this", () => RemoveBehaviour(behaviour), "This moment and everything that happens then"));
        }

        /// <summary>Which card it is about, or when it can be clicked.</summary>
        private void AddCause(EffectRows rows, Dictionary<string, object> behaviour, string type, string key)
        {
            bool isButton = type == EffectTriggers.Activate;
            EffectField field = EffectFields.Of(typeof(JLPlugin.Data.trigger)).Find(a => a.Name == Condition);
            Dictionary<string, object> node = behaviour.GetObject(Trigger) ?? new Dictionary<string, object>();
            if ((type == "Passive" || type == EffectTriggers.Number) && node.Get(Condition) == null)
            {
                return;
            }
            rows.AddField(node, field, !Owner.HasCard
                ? new EffectFieldGuide { Label = "Happens", Empty = "Once", Presets = CardlessPresets.Causes, Hint = "Once, or for each card for which this is true. [TriggerCard] is that card" }
                : isButton
                ? new EffectFieldGuide { Label = "Only if", Empty = "Always", Presets = EffectPresets.ActivateConditions, Hint = "A click does nothing if this is not true" }
                : new EffectFieldGuide { Label = "For", Empty = "Only this card", Presets = EffectPresets.Causes, Hint = "Which card it has to happen to. [TriggerCard] is that card, [BaseCard] the one with this sigil" }, $"{key}/for", 0);
        }

        private void AddHealthLevel(PageContent content, Dictionary<string, object> behaviour, EffectTrigger trigger)
        {
            Dictionary<string, object> node = behaviour.GetObject(Trigger);
            content.WholeSlider("Health", () => int.TryParse(EffectTriggers.GetNumber(node.GetText(TriggerType)), out int number) ? number : 0,
                a => node.Set(TriggerType, EffectTriggers.WithNumber(trigger, a)), 0, MaxHealthLevel, Refresh.Contents, "This much or less", 99);
        }

        /// <param name="behaviour">The one that gets another trigger. Null for a new one.</param>
        private void ShowTriggers(Dictionary<string, object> behaviour)
        {
            Book.Show(new Picker
            {
                Title = "When...",
                Options = Document.GetTriggers().Select(a => new PickerOption(a.Id, a.Label) { Details = a.Details }).ToList(),
                IsPicked = id => behaviour != null && Owner.Triggers.Find(EffectTriggers.GetTriggerType(behaviour))?.Id == id,
                Pick = option => PickTrigger(behaviour, Owner.Triggers.Find(option.Id))
            });
        }

        private void PickTrigger(Dictionary<string, object> behaviour, EffectTrigger trigger)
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
                    node.Set(TriggerType, EffectTriggers.ToType(trigger));
                    return;
                }

                Document.AddBehaviour(EffectTriggers.CreateBehaviour(trigger));
            });
            Book.Rebuild();
        }

        private void RemoveBehaviour(Dictionary<string, object> behaviour)
        {
            Document.Change(Refresh.Everything, () => Document.RemoveBehaviour(behaviour));
            Book.Rebuild();
        }

        #endregion

        #region Actions

        private void AddAction(PageContent content, EffectRows rows, Dictionary<string, object> behaviour, EffectAction action, int index, string key, int count)
        {
            EffectField field = EffectFields.FindAction(action.Name);
            content.Item($"{index + 1}. {Owner.Guide.Summarize(action.Name, action.Node)}", () =>
            {
                Document.Change(Refresh.Everything, () => EffectActions.Remove(behaviour, action));
                Book.Rebuild();
            }, Owner.Guide.GetAction(action.Name).Details, () => Book.ToggleExpanded(key));
            if (!Book.IsExpanded(key))
            {
                return;
            }

            EffectLeshyPage leshy = EffectLeshyPage.IsLine(action) ? Book.Pages.OfType<EffectLeshyPage>().FirstOrDefault() : null;
            if (leshy != null)
            {
                content.Button("To the page Leshy", () => Book.Turn(leshy), "The text is there, with all other lines");
            }
            else if (field.Kind == EffectFieldKind.CustomActions)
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

        private void Move(Dictionary<string, object> behaviour, EffectAction action, int direction)
        {
            string key = GetKey(behaviour, action);
            bool moved = false;
            Document.Change(Refresh.Contents, () => moved = EffectActions.Move(behaviour, action, direction));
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

        private string GetKey(Dictionary<string, object> behaviour, EffectAction action)
        {
            return $"{Owner.Noun}/{Document.GetBehaviours().IndexOf(behaviour)}/{action.Name}/{EffectActions.GetActions(behaviour).FindIndex(a => a.Node == action.Node)}";
        }

        private void ShowActions(Dictionary<string, object> behaviour, EffectTrigger trigger, int index)
        {
            IEnumerable<EffectField> actions = Owner.Guide.Actions.Where(a => trigger?.OnlyAction == null ? a.Name != "getStatValues" : a.Name == trigger.OnlyAction);
            Book.Show(new Picker
            {
                Title = "Do something",
                Options = actions.Select(a => new PickerOption(a.Name, Owner.Guide.GetAction(a.Name).Label) { Details = Owner.Guide.GetAction(a.Name).Details }).OrderBy(a => a.Label).ToList(),
                Pick = option => AddNewAction(behaviour, EffectFields.FindAction(option.Id))
            });
        }

        private void AddNewAction(Dictionary<string, object> behaviour, EffectField field)
        {
            if (EffectActions.IsTaken(behaviour, field))
            {
                Book.Notify("This can only be there once for each moment. Change the one that is there, or add the same moment again");
                return;
            }

            EffectAction action = null;
            Document.Change(Refresh.Everything, () => action = EffectActions.Add(behaviour, field, Owner.Guide.CreateAction(field.Name, Owner.GetVariables(behaviour, field.Name))));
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
                Options = EffectExpressions.GetOptions(Owner),
                Pick = option =>
                {
                    GUIUtility.systemCopyBuffer = option.Id;
                    Book.Notify($"Copied {option.Id}. Click on a text and press Ctrl + V");
                }
            });
        }
    }
}
