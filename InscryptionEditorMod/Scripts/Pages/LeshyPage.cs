using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Pages
{
    /// <summary>
    /// A text that Leshy says at one moment.
    /// </summary>
    public class LeshyLine
    {
        /// <summary>What the page shows above it.</summary>
        public string Name;

        /// <summary>The hint of the name: when he says it.</summary>
        public string When;

        /// <summary>For a click on the name.</summary>
        public Action Click;

        public Func<string> Get;
        public Action<string> Set;

        /// <summary>Takes it away. Null if it is always there, and only empty when he says nothing.</summary>
        public Action Remove;

        /// <summary>What else to know for typing it.</summary>
        public string TextHint;

        /// <summary>How it is said, if that is not in the usual way.</summary>
        public Func<IEnumerator> Say;

        /// <summary>In front of "Hear it".</summary>
        public PageButton[] Buttons = new PageButton[0];
    }

    /// <summary>
    /// What Leshy says about what is being edited, the same in every menu: the name of a line, its text below it, and its buttons.
    /// James asked for nothing else on it, so everything that explains something is a hint.
    /// </summary>
    public abstract class LeshyPage<TDocument> : BookPage<TDocument> where TDocument : EditorDocument
    {
        /// <summary>What a new line starts with.</summary>
        protected const string NewLine = "...";

        private const string TypeHint = "Click to type, Enter when you are done. [c:bR]red[c:] colors a word. Others: G gold, B blue, O orange, gray, or any color like #40A060";
        private const float SecondsPerLine = 3f;
        private const float Gap = 0.4f;

        private Coroutine playing;

        public override string Title => "Leshy";

        /// <summary>What another text changes on the table.</summary>
        protected virtual Refresh LineRefresh => Refresh.None;

        public override void OnClosed() => Stop();

        /// <summary>
        /// A moment with one text.
        /// </summary>
        protected void AddLine(PageContent content, LeshyLine line)
        {
            AddName(content, line.Name, line.When, null, line.Click);
            AddText(content, line.Get, line.Set, line.Remove, line.TextHint);
            AddButtons(content, line.Buttons, new[] { line.Get() }, line.Say ?? (() => Say(new[] { line.Get() })));
        }

        /// <summary>
        /// A moment with any number of texts, which he says after each other.
        /// </summary>
        /// <param name="remove">Takes the whole moment away. Null if it is always there.</param>
        protected void AddLines(PageContent content, string name, string when, Func<string[]> get, Action<string[]> set, Action remove = null)
        {
            void Set(IEnumerable<string> lines) => Change(() => set(lines.ToArray()));

            AddName(content, name, when, remove, null);
            for (int i = 0; i < get().Length; i++)
            {
                int index = i;
                AddText(content, () => get()[index], text => set(get().Select((a, j) => j == index ? text : a).ToArray()), () => Set(get().Where((_, j) => j != index)), null);
            }
            AddButtons(content, new[] { new PageButton("Add a line", () => Set(get().Append(NewLine)), "He says it after the ones above") }, get(), () => Say(get()));
        }

        /// <summary>
        /// Changes something as one step to undo, and shows it.
        /// </summary>
        protected void Change(Action change)
        {
            Document.Change(LineRefresh, change);
            Book.Rebuild();
        }

        private static void AddName(PageContent content, string name, string when, Action remove, Action click)
        {
            if (content.Rows.Count > 0)
            {
                content.Space(Gap);
            }
            content.Item(name, remove, when, click, keepWithNext: true, indent: 0f);
        }

        private void AddText(PageContent content, Func<string> get, Action<string> set, Action remove, string hint)
        {
            content.LongTextField(() => get() ?? string.Empty, text =>
            {
                if (text != (get() ?? string.Empty))
                {
                    Change(() => set(text));
                }
            }, remove, hint == null ? TypeHint : $"{hint}\n{TypeHint}");
        }

        private void AddButtons(PageContent content, PageButton[] buttons, string[] texts, Func<IEnumerator> say)
        {
            if (texts.Any(a => !string.IsNullOrEmpty(a)))
            {
                buttons = buttons.Append(new PageButton("Hear it", () => Play(say()), "He says it now")).ToArray();
            }
            if (buttons.Length > 0)
            {
                content.Buttons(buttons);
            }
        }

        #region Hearing it

        private void Play(IEnumerator lines)
        {
            Stop();
            playing = Book.StartCoroutine(PlayUntilDone(lines));
        }

        private void Stop()
        {
            if (playing != null)
            {
                Book.StopCoroutine(playing);
                playing = null;
                Singleton<TextDisplayer>.Instance.Clear();
            }
        }

        private IEnumerator PlayUntilDone(IEnumerator lines)
        {
            yield return lines;
            playing = null;
        }

        private static IEnumerator Say(IEnumerable<string> lines)
        {
            foreach (string line in lines.Where(a => !string.IsNullOrEmpty(a)).ToList())
            {
                yield return Singleton<TextDisplayer>.Instance.ShowThenClear(line, SecondsPerLine, 0.3f);
            }
        }

        #endregion
    }
}
