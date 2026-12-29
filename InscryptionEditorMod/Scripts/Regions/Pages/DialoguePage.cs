using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Regions.Pages
{
    /// <summary>
    /// What Leshy says on arriving in the region.
    /// </summary>
    public class DialoguePage : BookPage<RegionDocument>
    {
        private const string NewLine = "...";
        private const float SecondsPerLine = 3f;

        private Coroutine playing;

        public override string Title => "Leshy's words";
        public override string Tab => "Leshy";

        public override void Build(PageContent content)
        {
            content.Heading("The first visit");
            AddLines(content, () => Document.Info.dialogueEvent.mainLines ?? new string[0], a => Document.Info.dialogueEvent.mainLines = a);

            content.Heading("Later visits");
            content.Note("Leshy goes through these one visit at a time. Without any, the first visit is repeated.");
            for (int i = 0; i < GetVisits().Length; i++)
            {
                int index = i;
                content.Item($"Visit {index + 2}", () => SetVisits(GetVisits().Where((_, j) => j != index).ToArray()), keepWithNext: true);
                AddLines(content, () => GetVisits()[index], a =>
                {
                    string[][] visits = (string[][])GetVisits().Clone();
                    visits[index] = a;
                    Document.Info.dialogueEvent.repeatLines = visits;
                });
            }
            content.Button("Add a later visit", () => SetVisits(GetVisits().Concat(new[] { new[] { NewLine } }).ToArray()));

            content.Heading("Colors");
            content.Note("[c:bR]red[c:] makes a word red. Others: [c:G]green[c:] [c:B]blue[c:] [c:O]orange[c:] [c:gray]grey[c:]");
        }

        public override void OnClosed() => Stop();

        private string[][] GetVisits() => Document.Info.dialogueEvent.repeatLines ?? new string[0][];

        private void SetVisits(string[][] visits)
        {
            Document.Change(Refresh.None, () => Document.Info.dialogueEvent.repeatLines = visits);
            Book.Rebuild();
        }

        private void AddLines(PageContent content, Func<string[]> get, Action<string[]> set)
        {
            void Set(string[] lines)
            {
                Document.Change(Refresh.None, () => set(lines));
                Book.Rebuild();
            }

            for (int i = 0; i < get().Length; i++)
            {
                int index = i;
                content.LongTextField(() => get()[index], text =>
                {
                    if (text != get()[index])
                    {
                        Set(get().Select((a, j) => j == index ? text : a).ToArray());
                    }
                }, () => Set(get().Where((_, j) => j != index).ToArray()), "Click to write. Enter when you are done");
            }
            content.Buttons(
                new PageButton("Add a line", () => Set(get().Concat(new[] { NewLine }).ToArray())),
                new PageButton("Hear it", () => Play(get()), "Leshy says it now"));
        }

        private void Play(IEnumerable<string> lines)
        {
            Stop();
            playing = Book.StartCoroutine(PlaySequence(lines.ToList()));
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

        private IEnumerator PlaySequence(List<string> lines)
        {
            foreach (string line in lines)
            {
                yield return Singleton<TextDisplayer>.Instance.ShowThenClear(line, SecondsPerLine, 0.3f);
            }
            playing = null;
        }
    }
}
