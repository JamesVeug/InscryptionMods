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
            ["moveCards"] = "moveFromSlot"
        };

        /// <summary>
        /// Cards and slots that may not be there, like the attacker of a card that died by an item. Without them an action would stop the battle with an error.
        /// </summary>
        private const string Unsure = @"\[((?:AttackerCard|VictimCard|TriggerCard|LastDrawnCard|SacrificeTargetCard|ChosenSlot\(\d+\))(?:\.Slot|\.Card)?)\b[^\]]*\]";

        private const string IsThere = "[{0}] != null && ";

        private static readonly Regex UnsureValue = new Regex(Unsure.Replace(@"\b", @"(?![\w(])"));
        private static readonly Regex UnsureCondition = new Regex(@"\bHas\w+\(\s*" + Unsure.Replace(@"\b", @"(?![\w(])"));
        private static readonly Regex WrittenGuard = new Regex(@"^\((?:\[[\w().]+\] != null && )+(true|\(.*\))\)$", RegexOptions.Singleline);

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
                foreach (Dictionary<string, object> action in GetActions(behaviour))
                {
                    AddGuard(action);
                }

                Dictionary<string, object> trigger = behaviour.GetObject(Trigger);
                string condition = trigger?.GetText(Condition);
                if (owner.HasCard && IsClick(behaviour) && !string.IsNullOrEmpty(condition) && !condition.Contains("[TriggerCard"))
                {
                    trigger.Set(Condition, $"({OnlyThisCard}{condition})");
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
                if (!owner.HasCard)
                {
                    foreach (Dictionary<string, object> action in GetActionsWithoutSlot(behaviour).Where(a => a.GetText(RunOnCondition) == Never))
                    {
                        action.Set(RunOnCondition, null);
                    }
                }
                foreach (Dictionary<string, object> action in GetActions(behaviour))
                {
                    RemoveGuard(action);
                }
                ChangeTexts(behaviour, RemoveNumbers);
            }
        }

        /// <summary>Everything that has a condition of its own.</summary>
        private static List<Dictionary<string, object>> GetActions(Dictionary<string, object> behaviour)
        {
            return EffectFields.Actions.Where(a => (a.Kind == EffectFieldKind.Objects || a.Kind == EffectFieldKind.Object) && EffectFields.Of(a.Type).Any(b => b.Name == RunOnCondition))
                .SelectMany(a => behaviour.Get(a.Name) is List<object> list ? list : new List<object> { behaviour.Get(a.Name) }).OfType<Dictionary<string, object>>().ToList();
        }

        private static void AddGuard(Dictionary<string, object> action)
        {
            string condition = action.GetText(RunOnCondition);
            bool hasCondition = !string.IsNullOrEmpty(condition);
            if (hasCondition && !(condition.StartsWith("(") && condition.EndsWith(")")))
            {
                return;
            }

            List<string> texts = new List<string>();
            Dictionary<string, object> values = JsonTree.Copy(action);
            values.Set(RunOnCondition, null);
            ChangeTexts(values, a =>
            {
                texts.Add(a);
                return a;
            });
            List<string> needed = texts.SelectMany(a => UnsureValue.Matches(a).Cast<Match>()).Concat(UnsureCondition.Matches(condition ?? string.Empty).Cast<Match>())
                .Select(a => a.Groups[1].Value).Distinct().ToList();
            if (needed.Count > 0)
            {
                action.Set(RunOnCondition, $"({string.Concat(needed.Select(a => string.Format(IsThere, a)))}{(hasCondition ? condition : "true")})");
            }
        }

        private static void RemoveGuard(Dictionary<string, object> action)
        {
            Match match = WrittenGuard.Match(action.GetText(RunOnCondition) ?? string.Empty);
            if (match.Success)
            {
                action.Set(RunOnCondition, match.Groups[1].Value == "true" ? null : match.Groups[1].Value);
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
