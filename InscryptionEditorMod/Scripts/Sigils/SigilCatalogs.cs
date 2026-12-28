using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// The lists for agents of what a sigil can be made of.
    /// </summary>
    internal static class SigilCatalogs
    {
        public static List<PickerOption> GetTriggers()
        {
            return SigilTriggers.All.Select(a => new PickerOption(SigilTriggers.ToType(a), $"When {a.Label}")
            {
                Details = a.Variables.Length == 0 ? a.Details : $"{a.Details} Has {string.Join(", ", a.Variables.Select(b => $"[{b}]"))}."
            }).ToList();
        }

        public static List<PickerOption> GetActions()
        {
            return SigilFields.Actions.Select(a => new PickerOption(a.Name, SigilGuide.GetAction(a.Name).Label, a.Kind == SigilFieldKind.Objects ? "a list" : "an object")
            {
                Details = $"{SigilGuide.GetAction(a.Name).Details} Fields: {(a.Kind == SigilFieldKind.CustomActions ? "those of the mod" : DescribeFields(a.Type))}"
            }).ToList();
        }

        /// <summary>The ready-made values of the book, as they are in the file. "{0}" is for a name or a number.</summary>
        public static List<PickerOption> GetValues()
        {
            return SigilGuide.GetPresets().SelectMany(a => a.Presets.Where(b => !b.IsNothing).Select(b => new PickerOption(JsonTree.WriteLine(b.GetValue("{0}")), b.Label, a.Field)
            {
                Details = b.Needs == null ? null : $"Only when there is a [{b.Needs}]"
            })).ToList();
        }

        /// <summary>"slot {index, isOpponentSlot}, damage".</summary>
        private static string DescribeFields(Type type)
        {
            return string.Join(", ", SigilFields.Of(type).Select(a => a.Kind == SigilFieldKind.Object ? $"{a.Name} {{{DescribeFields(a.Type)}}}"
                : a.Kind == SigilFieldKind.Objects ? $"{a.Name} [{{{DescribeFields(a.Type)}}}]" : a.Kind == SigilFieldKind.Texts ? $"{a.Name} [texts]" : a.Name));
        }
    }
}
