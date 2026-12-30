using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;

namespace InscryptionEditorMod.Bosses.Pages
{
    /// <summary>
    /// A page about what a phase looks like. A later phase only has what is different from the one before.
    /// </summary>
    public abstract class BossPhasePage : BookPage<BossDocument>
    {
        protected const string AsBefore = "As before";
        protected const string BeforeHint = "As before: the same as in the phase before";

        protected BossTable Table { get; }

        protected BossPhase Phase => Document.Phase;

        protected bool IsLater => Document.PickedPhase > 0;

        protected BossPhasePage(BossTable table)
        {
            Table = table;
        }

        /// <summary>
        /// Something of a list, or nothing, or what the phase before had.
        /// </summary>
        protected void AddName(PageContent content, string label, string hint, Func<List<PickerOption>> getOptions, Func<string, string> getName, Func<BossPhase, string> get, Action<BossPhase, string> set)
        {
            content.Value(label, GetLabel(get(Phase), getName), IsLater ? $"{hint}. {BeforeHint}" : hint, () => Book.Show(new Picker
            {
                Title = label,
                Options = GetEmptyOptions(IsLater).Concat(getOptions()).ToList(),
                IsPicked = a => a == (get(Phase) ?? string.Empty),
                Hover = option =>
                {
                    BossPhase look = Document.GetLook();
                    set(look, Resolve(option.Id, get));
                    Table.ShowLook(look);
                },
                Pick = option => Document.Change(Refresh.Look, () => set(Phase, ToValue(option.Id))),
                Closed = Document.RefreshAll
            }));
        }

        protected string GetLabel(string value, Func<string, string> getName) => value == null ? IsLater ? AsBefore : "None" : value == BossData.None ? "None" : getName(value);

        /// <summary>
        /// The first ones of every list.
        /// </summary>
        protected static List<PickerOption> GetEmptyOptions(bool isLater)
        {
            return isLater
                ? new List<PickerOption> { new PickerOption(string.Empty, AsBefore, "The same as in the phase before"), new PickerOption(BossData.None, "None") }
                : new List<PickerOption> { new PickerOption(string.Empty, "None") };
        }

        protected static string ToValue(string id) => string.IsNullOrEmpty(id) ? null : id;

        /// <summary>What an option stands for in this phase.</summary>
        protected string Resolve(string id, Func<BossPhase, string> get)
        {
            return id == BossData.None ? null : string.IsNullOrEmpty(id) ? get(Document.GetLook(Document.PickedPhase - 1)) : id;
        }
    }
}
