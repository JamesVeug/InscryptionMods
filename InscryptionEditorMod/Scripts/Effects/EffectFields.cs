using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using JLPlugin.Data;

namespace InscryptionEditorMod.Effects
{
    internal enum EffectFieldKind
    {
        /// <summary>A text, a number or an expression. JSONLoader reads all of these as text.</summary>
        Text,
        Texts,
        Number,
        Flag,

        /// <summary>An object with fields of its own.</summary>
        Object,
        Objects,

        /// <summary>Actions that other mods have added to JSONLoader, by name.</summary>
        CustomActions
    }

    internal class EffectField
    {
        public string Name;
        public EffectFieldKind Kind;

        /// <summary>JSONLoader's class of the object, or of those in the list.</summary>
        public Type Type;
    }

    /// <summary>
    /// The fields that JSONLoader reads. They come from its own classes, so a new one is in the editor right away.
    /// </summary>
    internal static class EffectFields
    {
        /// <summary>JSONLoader keeps these here during a battle. They are not meant for the file.</summary>
        private static readonly string[] BattleFields = { "variables", "generatedVariables", "self", "TurnsInPlay", "ability", "specialAbility", "specialStatIcon", "consumableItem" };

        private static readonly Dictionary<Type, List<EffectField>> Known = new Dictionary<Type, List<EffectField>>();

        /// <summary>What one part of a sigil can do when it is triggered.</summary>
        public static IEnumerable<EffectField> Actions
        {
            get => Of(typeof(AbilityBehaviourData)).Where(a => a.Name != nameof(AbilityBehaviourData.trigger) && a.Name != nameof(AbilityBehaviourData.actionOrder));
        }

        public static List<EffectField> Of(Type type)
        {
            if (!Known.TryGetValue(type, out List<EffectField> fields))
            {
                Known[type] = fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public)
                    .Where(a => !BattleFields.Contains(a.Name) && !(type == typeof(moveCards) && a.Name == nameof(moveCards.movingLeft)) && a.GetCustomAttribute<IgnoreDataMemberAttribute>() == null).Select(Create).ToList();
            }
            return fields;
        }

        public static EffectField FindAction(string name) => Actions.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));

        private static EffectField Create(FieldInfo field)
        {
            Type type = Nullable.GetUnderlyingType(field.FieldType) ?? field.FieldType;
            Type item = type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>) ? type.GetGenericArguments()[0] : null;
            EffectFieldKind kind = type == typeof(string) ? EffectFieldKind.Text
                : type == typeof(int) ? EffectFieldKind.Number
                : type == typeof(bool) ? EffectFieldKind.Flag
                : item == typeof(string) ? EffectFieldKind.Texts
                : item != null ? EffectFieldKind.Objects
                : type.IsGenericType ? EffectFieldKind.CustomActions
                : EffectFieldKind.Object;
            return new EffectField { Name = field.Name, Kind = kind, Type = item ?? type };
        }
    }
}
