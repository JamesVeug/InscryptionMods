using System;
using System.Collections.Generic;
using System.Linq;
using JLPlugin.Data;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// One thing that a part of a sigil does.
    /// </summary>
    internal class EffectAction
    {
        /// <summary>The name in the file, which is also its kind.</summary>
        public string Name;

        /// <summary>The fields it has in the file.</summary>
        public Dictionary<string, object> Node;

        /// <summary>The list it is in. Null for an action that a part can have only once.</summary>
        public List<object> List;
    }

    /// <summary>
    /// Reads and changes the actions of one part of a sigil, in the order in which JSONLoader runs them:
    /// all of one kind together, and the kinds in the order of actionOrder.
    /// </summary>
    internal static class EffectActions
    {
        private const string ActionOrder = "actionOrder";

        public static List<EffectAction> GetActions(Dictionary<string, object> behaviour)
        {
            return GetKinds(behaviour).SelectMany(a => GetActions(behaviour, a)).ToList();
        }

        private static IEnumerable<EffectAction> GetActions(Dictionary<string, object> behaviour, string kind)
        {
            return behaviour.Get(kind) is List<object> list
                ? list.OfType<Dictionary<string, object>>().Select(a => new EffectAction { Name = kind, Node = a, List = list })
                : behaviour.GetObject(kind) is Dictionary<string, object> node ? new[] { new EffectAction { Name = kind, Node = node } } : new EffectAction[0];
        }

        /// <summary>The kinds of actions it has, in running order. The ones without an order are last.</summary>
        private static List<string> GetKinds(Dictionary<string, object> behaviour)
        {
            List<string> order = GetOrder(behaviour);
            return order.Concat(EffectFields.Actions.Select(a => a.Name).Except(order)).Where(a => GetActions(behaviour, a).Any()).ToList();
        }

        private static List<string> GetOrder(Dictionary<string, object> behaviour)
        {
            return AConfigilData.GetActionOrder(behaviour.GetList(ActionOrder)?.Select(JsonTree.ToText).ToList());
        }

        /// <summary>Whether a part can have only one of these, and has it.</summary>
        public static bool IsTaken(Dictionary<string, object> behaviour, EffectField action)
        {
            return action.Kind != EffectFieldKind.Objects && behaviour.Get(action.Name) != null;
        }

        /// <returns>The new action.</returns>
        public static EffectAction Add(Dictionary<string, object> behaviour, EffectField action, Dictionary<string, object> node)
        {
            if (action.Kind != EffectFieldKind.Objects)
            {
                behaviour.Set(action.Name, node);
                return new EffectAction { Name = action.Name, Node = node };
            }

            List<object> list = behaviour.GetList(action.Name);
            if (list == null)
            {
                behaviour.Set(action.Name, list = new List<object>());
            }
            list.Add(node);
            return new EffectAction { Name = action.Name, Node = node, List = list };
        }

        public static void Remove(Dictionary<string, object> behaviour, EffectAction action)
        {
            action.List?.Remove(action.Node);
            if (action.List == null || action.List.Count == 0)
            {
                behaviour.Set(action.Name, null);
            }
        }

        /// <summary>
        /// Makes it run before the one in front of it, or after the next one. Another kind goes along as a whole, because JSONLoader keeps those together.
        /// </summary>
        /// <returns>Whether it could.</returns>
        public static bool Move(Dictionary<string, object> behaviour, EffectAction action, int direction)
        {
            int index = action.List?.IndexOf(action.Node) ?? 0;
            int count = action.List?.Count ?? 1;
            if (index + direction >= 0 && index + direction < count)
            {
                action.List.RemoveAt(index);
                action.List.Insert(index + direction, action.Node);
                return true;
            }

            List<string> known = GetOrder(behaviour);
            List<string> kinds = GetKinds(behaviour).Where(known.Contains).ToList();
            int place = kinds.IndexOf(action.Name);
            if (place < 0 || place + direction < 0 || place + direction >= kinds.Count)
            {
                return false;
            }
            kinds.RemoveAt(place);
            kinds.Insert(place + direction, action.Name);
            behaviour.Set(ActionOrder, kinds.Cast<object>().ToList());
            return true;
        }
    }
}
