using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using JLPlugin.Data;

namespace InscryptionEditorMod.Sigils
{
    internal enum SigilFieldKind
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

    internal class SigilField
    {
        public string Name;
        public SigilFieldKind Kind;

        /// <summary>JSONLoader's class of the object, or of those in the list.</summary>
        public Type Type;
    }

    /// <summary>
    /// The fields that JSONLoader reads. They come from its own classes, so a new one is in the editor right away.
    /// </summary>
    internal static class SigilFields
    {
        /// <summary>JSONLoader keeps these here during a battle. They are not meant for the file.</summary>
        private static readonly string[] BattleFields = { "variables", "generatedVariables", "self", "TurnsInPlay", "ability", "specialAbility", "specialStatIcon", "consumableItem" };

        private static readonly Dictionary<Type, List<SigilField>> Known = new Dictionary<Type, List<SigilField>>();

        /// <summary>What one part of a sigil can do when it is triggered.</summary>
        public static IEnumerable<SigilField> Actions
        {
            get => Of(typeof(AbilityBehaviourData)).Where(a => a.Name != nameof(AbilityBehaviourData.trigger) && a.Name != nameof(AbilityBehaviourData.actionOrder));
        }

        public static List<SigilField> Of(Type type)
        {
            if (!Known.TryGetValue(type, out List<SigilField> fields))
            {
                Known[type] = fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public)
                    .Where(a => !BattleFields.Contains(a.Name) && !(type == typeof(moveCards) && a.Name == nameof(moveCards.movingLeft)) && a.GetCustomAttribute<IgnoreDataMemberAttribute>() == null).Select(Create).ToList();
            }
            return fields;
        }

        public static SigilField FindAction(string name) => Actions.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));

        private static SigilField Create(FieldInfo field)
        {
            Type type = Nullable.GetUnderlyingType(field.FieldType) ?? field.FieldType;
            Type item = type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>) ? type.GetGenericArguments()[0] : null;
            SigilFieldKind kind = type == typeof(string) ? SigilFieldKind.Text
                : type == typeof(int) ? SigilFieldKind.Number
                : type == typeof(bool) ? SigilFieldKind.Flag
                : item == typeof(string) ? SigilFieldKind.Texts
                : item != null ? SigilFieldKind.Objects
                : type.IsGenericType ? SigilFieldKind.CustomActions
                : SigilFieldKind.Object;
            return new SigilField { Name = field.Name, Kind = kind, Type = item ?? type };
        }
    }
}
