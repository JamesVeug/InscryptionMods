using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// What has to be different in a file for JSONLoader 2.7.2 to do what the editor shows. It is added when an effect is written,
    /// and taken out again when it is read, so nothing else has to know about it.
    /// </summary>
    internal static class EffectWorkarounds
    {
        private const string Behaviours = "abilityBehaviour";
        private const string Trigger = "trigger";
        private const string TriggerType = "triggerType";
        private const string Condition = "activatesForCardsWithCondition";
        private const string RunOnCondition = "runOnCondition";
        private const string Never = "false";

        /// <summary>
        /// The condition of a click is asked once without any card, and then for each card on the table: the effect would happen as often as there are cards.
        /// </summary>
        private const string OnlyThisCard = "([TriggerCard] = null || [TriggerCard.Slot.Index] = [BaseCard.Slot.Index] && [TriggerCard.OpponentCard] = [BaseCard.OpponentCard]) && ";

        /// <summary>
        /// JSONLoader gives these as texts, and compares them like words: "10" is less than "3". Multiplying makes a number of them.
        /// </summary>
        private const string Numbers = "BoneAmount|EnergyAmount|ScaleBalance|TurnsInPlay|Turn";

        private static readonly Regex Number = new Regex($@"\[({Numbers})\](?!\s*\+\s*')");
        private static readonly Regex WrittenNumber = new Regex($@"\(\[({Numbers})\] \* 1\)");

        /// <summary>Actions that stop everything with an error if an item has them without this slot. There is no card to take it from.</summary>
        private static readonly Dictionary<string, string> NeededSlots = new Dictionary<string, string>
        {
            ["damageSlots"] = "slot",
            ["attackSlots"] = "attackerSlot",
            [MoveCards] = MoveFrom
        };

        /// <summary>
        /// Cards and slots that may not be there, like the attacker of a card that died by an item. Without them an effect would stop the battle with an error.
        /// </summary>
        private const string Unsure = @"(?:AttackerCard|VictimCard|TriggerCard|LastDrawnCard|SacrificeTargetCard|ChosenSlot\(\d+\))(?:\.Slot|\.Card)?";

        /// <summary>A card in the hand has none, but its sigils also hear the bell, cards that move and cards that are drawn.</summary>
        private const string OwnSlotName = @"BaseCard\.Slot";

        private const string IsThere = "[{0}] != null && ";

        private static readonly Regex UnsureValue = new Regex($@"\[({Unsure}(?![\w(])|{OwnSlotName}(?=\.))[^\]]*\]");

        /// <summary>In a condition only what is asked about them: whether they are there is a condition too.</summary>
        private static readonly Regex UnsureCondition = new Regex($@"\bHas\w+\(\s*\[({Unsure})(?![\w(])|\[({Unsure}|{OwnSlotName})\.(?!(?:Slot|Card)\])");

        private static readonly Regex SlotValue = new Regex(@"^(\d+|true|false|\[RandomSlot\.Index\]|\(.*\))$");
        private static readonly Regex WrittenGuard = new Regex(@"^\((?:\[([\w().]+)\] != null && )+(true|\(.*\))\)$", RegexOptions.Singleline);

        private const string MoveCards = "moveCards";
        private const string MoveFrom = "moveFromSlot";
        private const string MoveTo = "moveToSlot";
        private const string Replace = "replace";
        private const string SlotIndex = "index";
        private const string OnLeshysSide = "isOpponentSlot";

        private static readonly Dictionary<string, object> OwnSlot = new Dictionary<string, object> { [SlotIndex] = "([BaseCard.Slot.Index])", [OnLeshysSide] = "([BaseCard.OpponentCard])" };
        private static readonly Dictionary<string, object> RandomSlot = new Dictionary<string, object> { [SlotIndex] = "[RandomSlot.Index]", [OnLeshysSide] = "(![RandomSlot.IsPlayerSlot])" };

        /// <summary>
        /// The tree of a sigil or an item as it goes into the file.
        /// </summary>
        /// <param name="tree">A copy, which is changed.</param>
        public static void Add(Dictionary<string, object> tree, EffectOwner owner)
        {
            List<Dictionary<string, object>> behaviours = GetBehaviours(tree);
            foreach (Dictionary<string, object> behaviour in behaviours)
            {
                ChangeTexts(behaviour, AddNumbers);
                AddSlotNumbers(behaviour);
                ChangeMoves(behaviour, owner, AddOtherSlot);
                foreach (Dictionary<string, object> action in GetActions(behaviour))
                {
                    AddGuard(action, RunOnCondition);
                }

                Dictionary<string, object> trigger = behaviour.GetObject(Trigger);
                string condition = trigger?.GetText(Condition);
                if (owner.HasCard && IsClick(behaviour) && !string.IsNullOrEmpty(condition) && !condition.Contains("[TriggerCard"))
                {
                    trigger.Set(Condition, $"({OnlyThisCard}{condition})");
                }
                if (owner.HasCard && !IsClick(behaviour) && trigger != null)
                {
                    AddGuard(trigger, Condition);
                }
                if (!owner.HasCard)
                {
                    foreach (Dictionary<string, object> action in GetActionsWithoutSlot(behaviour).Where(a => string.IsNullOrEmpty(a.GetText(RunOnCondition))))
                    {
                        action.Set(RunOnCondition, Never);
                    }
                }
            }

            // Whether an item can be used is asked for the first part only, and without a card. That stops the battle if the condition is about one
            if (!owner.HasCard && behaviours.Count > 0 && !string.IsNullOrEmpty(behaviours[0].GetObject(Trigger)?.GetText(Condition)))
            {
                Dictionary<string, object> always = new Dictionary<string, object> { [Trigger] = new Dictionary<string, object> { [TriggerType] = EffectTriggers.Activate } };
                tree.Set(Behaviours, tree.GetList(Behaviours).Prepend(always).ToList());
            }
        }

        /// <summary>
        /// The tree of a file as the editor shows it.
        /// </summary>
        public static void Remove(Dictionary<string, object> tree, EffectOwner owner)
        {
            List<Dictionary<string, object>> behaviours = GetBehaviours(tree);
            if (!owner.HasCard && behaviours.Count > 1 && IsClick(behaviours[0]) && behaviours[0].Count == 1 && behaviours[0].GetObject(Trigger).Count == 1)
            {
                tree.Set(Behaviours, tree.GetList(Behaviours).Where(a => a != behaviours[0]).ToList());
            }

            foreach (Dictionary<string, object> behaviour in behaviours)
            {
                Dictionary<string, object> trigger = behaviour.GetObject(Trigger);
                string condition = trigger?.GetText(Condition);
                if (owner.HasCard && condition != null && condition.StartsWith("(" + OnlyThisCard) && condition.EndsWith(")"))
                {
                    trigger.Set(Condition, condition.Substring(OnlyThisCard.Length + 1, condition.Length - OnlyThisCard.Length - 2));
                }
                if (owner.HasCard && !IsClick(behaviour) && trigger != null)
                {
                    RemoveGuard(trigger, Condition);
                }
                if (!owner.HasCard)
                {
                    foreach (Dictionary<string, object> action in GetActionsWithoutSlot(behaviour).Where(a => a.GetText(RunOnCondition) == Never))
                    {
                        action.Set(RunOnCondition, null);
                    }
                }
                foreach (Dictionary<string, object> action in GetActions(behaviour))
                {
                    RemoveGuard(action, RunOnCondition);
                }
                ChangeMoves(behaviour, owner, RemoveOtherSlot);
                ChangeTexts(behaviour, RemoveNumbers);
            }
        }

        /// <summary>Everything that has a condition of its own.</summary>
        private static List<Dictionary<string, object>> GetActions(Dictionary<string, object> behaviour)
        {
            return EffectFields.Actions.Where(a => (a.Kind == EffectFieldKind.Objects || a.Kind == EffectFieldKind.Object) && EffectFields.Of(a.Type).Any(b => b.Name == RunOnCondition))
                .SelectMany(a => behaviour.Get(a.Name) is List<object> list ? list : new List<object> { behaviour.Get(a.Name) }).OfType<Dictionary<string, object>>().ToList();
        }

        /// <param name="field">The condition that decides whether the rest of the node is used.</param>
        private static void AddGuard(Dictionary<string, object> node, string field)
        {
            string condition = node.GetText(field);
            if (!string.IsNullOrEmpty(condition) && !(condition.StartsWith("(") && condition.EndsWith(")")))
            {
                return;
            }

            List<string> needed = GetUnsure(node, field, condition);
            if (needed.Count > 0)
            {
                node.Set(field, $"({string.Concat(needed.Select(a => string.Format(IsThere, a)))}{(string.IsNullOrEmpty(condition) ? "true" : condition)})");
            }
        }

        private static void RemoveGuard(Dictionary<string, object> node, string field)
        {
            Match match = WrittenGuard.Match(node.GetText(field) ?? string.Empty);
            if (!match.Success)
            {
                return;
            }

            // The player can have written one too, about something that would not be guarded
            string condition = match.Groups[2].Value == "true" ? null : match.Groups[2].Value;
            List<string> needed = GetUnsure(node, field, condition);
            if (match.Groups[1].Captures.Cast<Capture>().All(a => needed.Contains(a.Value)))
            {
                node.Set(field, condition);
            }
        }

        /// <returns>What has to be there for this node, if its condition is this.</returns>
        private static List<string> GetUnsure(Dictionary<string, object> node, string field, string condition)
        {
            List<string> texts = new List<string>();
            Dictionary<string, object> values = JsonTree.Copy(node);
            values.Set(field, null);
            ChangeTexts(values, a =>
            {
                texts.Add(a);
                return a;
            });
            condition ??= string.Empty;
            IEnumerable<string> asked = UnsureCondition.Matches(condition).Cast<Match>().Select(a => a.Groups[1].Success ? a.Groups[1].Value : a.Groups[2].Value)
                .Where(a => !condition.Contains($"[{a}] = null") && !condition.Contains($"[{a}] != null"));
            return texts.SelectMany(a => UnsureValue.Matches(a).Cast<Match>()).Select(a => a.Groups[1].Value).Concat(asked).Distinct().ToList();
        }

        /// <summary>
        /// JSONLoader takes away the card in the slot that a card moves to. If that is the card itself, the battle stops with an error. So its own slot
        /// never counts: a random slot is another one, and nothing is replaced in a fixed one. With two random slots there is no way to tell.
        /// </summary>
        /// <param name="change">Gets the object, the field of its condition, and the condition that it is another slot.</param>
        private static void ChangeMoves(Dictionary<string, object> behaviour, EffectOwner owner, Action<Dictionary<string, object>, string, string> change)
        {
            foreach (Dictionary<string, object> move in (behaviour.GetList(MoveCards) ?? new List<object>()).OfType<Dictionary<string, object>>())
            {
                Dictionary<string, object> from = move.GetObject(MoveFrom) ?? (owner.HasCard ? OwnSlot : null);
                Dictionary<string, object> to = move.GetObject(MoveTo);
                if (from == null || to == null)
                {
                    continue;
                }

                bool isFromRandom = !string.IsNullOrEmpty(from.GetText(EffectPresets.RandomSlotField));
                bool isToRandom = !string.IsNullOrEmpty(to.GetText(EffectPresets.RandomSlotField));
                if (isFromRandom && isToRandom)
                {
                    continue;
                }

                string other = GetOtherSlot(isFromRandom || isToRandom ? RandomSlot : from, isFromRandom ? to : isToRandom ? from : to);
                if (other != null)
                {
                    change(isToRandom ? to : isFromRandom ? from : move, isToRandom || isFromRandom ? EffectPresets.RandomSlotField : Replace, other);
                }
            }
        }

        /// <returns>The condition that these are two slots. Null if one of them is not a number or an expression.</returns>
        private static string GetOtherSlot(Dictionary<string, object> a, Dictionary<string, object> b)
        {
            string[] values = { a.GetText(SlotIndex), b.GetText(SlotIndex), a.GetText(OnLeshysSide), b.GetText(OnLeshysSide) };
            values = values.Select((value, i) => i > 1 && string.IsNullOrEmpty(value) ? "false" : value).ToArray();
            return values.All(value => value != null && SlotValue.IsMatch(value)) ? $"({values[0]} != {values[1]} || {values[2]} != {values[3]})" : null;
        }

        private static void AddOtherSlot(Dictionary<string, object> node, string field, string other)
        {
            string condition = node.GetText(field);
            if (string.IsNullOrEmpty(condition))
            {
                node.Set(field, other);
            }
            else if (condition == "true" || condition.StartsWith("(") && condition.EndsWith(")"))
            {
                node.Set(field, $"({other} && {condition})");
            }
        }

        private static void RemoveOtherSlot(Dictionary<string, object> node, string field, string other)
        {
            string condition = node.GetText(field);
            string start = $"({other} && ";
            if (condition == other)
            {
                node.Set(field, null);
            }
            else if (condition != null && condition.StartsWith(start) && condition.EndsWith(")"))
            {
                node.Set(field, condition.Substring(start.Length, condition.Length - start.Length - 1));
            }
        }

        private static string AddNumbers(string text)
        {
            return Number.Replace(text, a =>
            {
                // Outside of ( ) it is only words, and alone in them it is not compared with anything
                int depth = GetDepth(text, a.Index);
                bool isAlone = depth == 1 && text.Substring(0, a.Index).TrimEnd().EndsWith("(") && text.Substring(a.Index + a.Length).TrimStart().StartsWith(")");
                return depth == 0 || isAlone ? a.Value : $"({a.Value} * 1)";
            });
        }

        private static string RemoveNumbers(string text) => WrittenNumber.Replace(text, a => GetDepth(text, a.Index) == 0 ? a.Value : $"[{a.Groups[1].Value}]");

        /// <returns>How many ( are open at that place.</returns>
        private static int GetDepth(string text, int index) => text.Take(index).Sum(a => a == '(' ? 1 : a == ')' ? -1 : 0);

        private static List<Dictionary<string, object>> GetBehaviours(Dictionary<string, object> tree)
        {
            return (tree.GetList(Behaviours) ?? new List<object>()).OfType<Dictionary<string, object>>().ToList();
        }

        private static bool IsClick(Dictionary<string, object> behaviour) => EffectTriggers.GetTriggerType(behaviour) == EffectTriggers.Activate;

        private static IEnumerable<Dictionary<string, object>> GetActionsWithoutSlot(Dictionary<string, object> behaviour)
        {
            return NeededSlots.SelectMany(a => (behaviour.GetList(a.Key) ?? new List<object>()).OfType<Dictionary<string, object>>().Where(b => b.GetObject(a.Value) == null));
        }

        /// <summary>
        /// A random slot is no slot at all without a number, though the number is not used.
        /// </summary>
        private static void AddSlotNumbers(object value)
        {
            foreach (object child in GetChildren(value))
            {
                AddSlotNumbers(child);
            }
            if (value is Dictionary<string, object> node && !string.IsNullOrEmpty(node.GetText(EffectPresets.RandomSlotField)) && string.IsNullOrEmpty(node.GetText("index")))
            {
                node.Set("index", "0");
            }
        }

        private static IEnumerable<object> GetChildren(object value)
        {
            return value is Dictionary<string, object> node ? node.Values.ToList() : value as List<object> ?? Enumerable.Empty<object>();
        }

        private static void ChangeTexts(object value, Func<string, string> change)
        {
            if (value is Dictionary<string, object> node)
            {
                foreach (string field in node.Where(a => a.Value is string).Select(a => a.Key).ToList())
                {
                    node[field] = change((string)node[field]);
                }
            }
            else if (value is List<object> list)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    list[i] = list[i] is string text ? change(text) : list[i];
                }
            }
            foreach (object child in GetChildren(value))
            {
                ChangeTexts(child, change);
            }
        }
    }
}
