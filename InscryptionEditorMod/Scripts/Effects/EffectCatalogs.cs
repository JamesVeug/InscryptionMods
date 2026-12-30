using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// The lists for agents of what the effect of a sigil or an item can be made of.
    /// </summary>
    internal static class EffectCatalogs
    {
        public static List<PickerOption> GetTriggers(EffectOwner owner)
        {
            return owner.Triggers.All.Where(a => !a.Hidden).Select(a => new PickerOption(EffectTriggers.ToType(a), $"When {a.Label}")
            {
                Details = a.Variables.Length == 0 ? a.Details : $"{a.Details} Has {string.Join(", ", a.Variables.Select(b => $"[{b}]"))}."
            }).ToList();
        }

        public static List<PickerOption> GetActions(EffectOwner owner)
        {
            return owner.Guide.Actions.Select(a => new PickerOption(a.Name, owner.Guide.GetAction(a.Name).Label, a.Kind == EffectFieldKind.Objects ? "a list" : "an object")
            {
                Details = $"{owner.Guide.GetAction(a.Name).Details} Fields: {(a.Kind == EffectFieldKind.CustomActions ? "those of the mod" : DescribeFields(a.Type))}"
            }).ToList();
        }

        /// <summary>The ready-made values of the book, as they are in the file. "{0}" is for a name or a number.</summary>
        public static List<PickerOption> GetValues(EffectOwner owner)
        {
            return owner.Guide.GetPresets().SelectMany(a => a.Presets.Where(b => !b.IsNothing).Select(b => new PickerOption(JsonTree.WriteLine(b.GetValue("{0}")), b.Label, a.Field)
            {
                Details = b.Needs == null ? null : $"Only when there is a [{b.Needs}]"
            })).ToList();
        }

        /// <summary>"slot {index, isOpponentSlot}, damage".</summary>
        private static string DescribeFields(Type type)
        {
            return string.Join(", ", EffectFields.Of(type).Select(a => a.Kind == EffectFieldKind.Object ? $"{a.Name} {{{DescribeFields(a.Type)}}}"
                : a.Kind == EffectFieldKind.Objects ? $"{a.Name} [{{{DescribeFields(a.Type)}}}]" : a.Kind == EffectFieldKind.Texts ? $"{a.Name} [texts]" : a.Name));
        }
    }
}
