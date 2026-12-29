using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionAPI.TalkingCards.Create;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Cards.Talking;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Cards.Pages
{
    /// <summary>
    /// What a talking card says, and when.
    /// </summary>
    public class LinesPage : BookPage<CardDocument>
    {
        private const string NewLine = "...";

        private readonly CardTable table;

        /// <summary>The number of the event whose lines are shown. The others are only a row each, because a card can have many.</summary>
        private int? openEvent = 0;

        private CardTalk Talk => Document.Talk;

        public override string Title => "Lines";
        public override string Tab => "Lines";

        public LinesPage(CardTable table)
        {
            this.table = table;
        }

        public override void OnClosed() => table.StopSpeaking();

        /// <summary>
        /// Shows the lines of an event.
        /// </summary>
        /// <returns>False if the card has nothing to say then.</returns>
        public bool OpenEvent(string id)
        {
            int index = Talk?.Events.FindIndex(a => string.Equals(a.eventName, id, StringComparison.OrdinalIgnoreCase)) ?? -1;
            openEvent = index < 0 ? openEvent : index;
            return index >= 0;
        }

        public override void Build(PageContent content)
        {
            if (Talk == null)
            {
                content.Note("This card does not talk. Give it a face first.");
                content.Button("To its face...", () => Book.Turn(Book.Pages.First(a => a is FacePage)));
                return;
            }

            content.Heading("When it talks");
            for (int i = 0; i < Talk.Events.Count; i++)
            {
                if (Talk.Events[i].eventName != TalkEvent.DrawnFallback)
                {
                    AddEvent(content, i);
                }
            }
            content.Button("Add another moment...", ShowEvents);
            if (Talk.FindEvent(TalkEvent.Drawn) != null)
            {
                content.Toggle("Always when drawn", () => Talk.AlwaysTalksWhenDrawn, a => Talk.AlwaysTalksWhenDrawn = a, Refresh.None, "No: it says nothing half of the times it is drawn, like the game's own cards");
            }

            content.Heading("In a line");
            content.Note("[e:Anger] changes the face, from there to the end of the line. Emotions it has no face for show the usual one.");
            content.Note("[w:0.5] waits half a second. [c:R]red[c:] makes a word red, [c:#40A060] any color. [shake:1] shakes the card, [size:3] makes the text smaller and [t:15] slower. [leshy:Quiet, you.] lets Leshy say something.");
        }

        #region Events

        private void AddEvent(PageContent content, int index)
        {
            DialogueEventStrings talkEvent = Talk.Events[index];
            bool open = index == openEvent;
            int sets = 1 + GetRepeats(talkEvent).Length;
            content.Item($"{(open ? "-" : "+")} {TalkEvent.GetLabel(talkEvent.eventName)}{(sets > 1 ? $" ({sets} times)" : string.Empty)}", () => RemoveEvent(index),
                TalkEvent.Find(talkEvent.eventName)?.When ?? "The game never does this", () =>
                {
                    openEvent = open ? (int?)null : index;
                    Book.Rebuild();
                });
            if (!open)
            {
                return;
            }

            AddLines(content, () => Talk.Events[index].mainLines ?? new string[0], a => Talk.Events[index].mainLines = a);
            string[][] repeats = GetRepeats(talkEvent);
            for (int i = 0; i < repeats.Length; i++)
            {
                int repeat = i;
                content.Item(repeat == 0 ? "The next time" : $"Time {repeat + 2}", () => SetRepeats(index, GetRepeats(index).Where((_, j) => j != repeat).ToArray()), keepWithNext: true);
                AddLines(content, () => GetRepeats(index)[repeat], a =>
                {
                    string[][] changed = (string[][])GetRepeats(index).Clone();
                    changed[repeat] = a;
                    Talk.Events[index].repeatLines = changed;
                });
            }
            content.Button("Something else the next time", () => SetRepeats(index, GetRepeats(index).Append(new[] { NewLine }).ToArray()),
                repeats.Length == 0 ? "Now it always says the same" : "After the last one it picks one of these, but not the first lines");
        }

        private string[][] GetRepeats(int index) => GetRepeats(Talk.Events[index]);

        private static string[][] GetRepeats(DialogueEventStrings talkEvent) => talkEvent.repeatLines?.Select(a => a ?? new string[0]).ToArray() ?? new string[0][];

        private void SetRepeats(int index, string[][] repeats)
        {
            Document.Change(Refresh.None, () => Talk.Events[index].repeatLines = repeats);
            Book.Rebuild();
        }

        private void RemoveEvent(int index)
        {
            Document.Change(Refresh.None, () => Talk.Events.RemoveAt(index));
            openEvent = null;
            Book.Rebuild();
        }

        private void ShowEvents()
        {
            Book.Show(new Picker
            {
                Title = "When it talks",
                Options = TalkEvent.All.Where(a => Talk.FindEvent(a.Id) == null).Select(a => new PickerOption(a.Id, a.Label, a.When)).ToList(),
                Pick = option =>
                {
                    Document.Change(Refresh.None, () => Talk.Events.Add(new DialogueEventStrings(option.Id, new[] { NewLine }, new string[0][])));
                    openEvent = Talk.Events.Count - 1;
                    Book.Rebuild();
                }
            });
        }

        #endregion

        private void AddLines(PageContent content, Func<string[]> get, Action<string[]> set)
        {
            void Set(IEnumerable<string> lines)
            {
                Document.Change(Refresh.None, () => set(lines.ToArray()));
                Book.Rebuild();
            }

            for (int i = 0; i < get().Length; i++)
            {
                int index = i;
                content.LongTextField(() => get()[index] ?? string.Empty, text =>
                {
                    if (text != get()[index])
                    {
                        Set(get().Select((a, j) => j == index ? text : a));
                    }
                }, () => Set(get().Where((_, j) => j != index)), "Click to write. Enter when you are done");
            }
            content.Buttons(
                new PageButton("Add a line", () => Set(get().Append(NewLine))),
                new PageButton("Hear it", () => table.SayNext(get()), "The card on the table says it now"));
        }
    }
}
