using System;
using System.Collections.Generic;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Testing;

namespace InscryptionEditorMod.Sigils.Pages
{
    /// <summary>
    /// Goes to the sandbox, and shows what happened there the last time.
    /// </summary>
    internal class SandboxPage : BookPage<SigilDocument>
    {
        private const int ShownLines = 40;

        private readonly SigilEditor editor;

        public override string Title => "Sandbox";

        public SandboxPage(SigilEditor editor)
        {
            this.editor = editor;
        }

        public override void Build(PageContent content)
        {
            content.Note("A table with your sigil on a card, and a button for everything that can happen to it: draw, play, attack, be hit, die... Next to it stands what the sigil did, step by step, and why something did not happen.");

            content.Heading("The cards");
            content.Value("With the sigil", Names.OfCard(Document.TestCard), "The card that gets it. Its own sigils stay on it", () => ShowCards("With the sigil", Document.TestCard, Document.SetTestCard));
            content.Value("Across from it", Names.OfCard(Document.OtherCard), "The card on the other side, to attack and be attacked by", () => ShowCards("Across from it", Document.OtherCard, a => Document.OtherCard = a));

            content.Space();
            content.Button("Start the sandbox", Start, "It does not have to be saved");
            content.Note($"{TestRunner.StopKey} goes back to the editor. Everything else works as in a battle, so you can also play your cards and ring the bell.");

            IReadOnlyList<string> lines = editor.LastLog;
            if (lines.Count > 0)
            {
                content.Heading("The last time");
                for (int i = Math.Max(0, lines.Count - ShownLines); i < lines.Count; i++)
                {
                    content.Note(lines[i]);
                }
            }
        }

        private void Start()
        {
            try
            {
                editor.StartSandbox();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                Book.Notify("Could not start the sandbox: " + e.Message);
            }
        }

        private void ShowCards(string title, string current, Action<string> set)
        {
            Book.Show(new Picker
            {
                Title = title,
                Options = GameLists.GetCards(),
                IsPicked = a => a == current,
                Pick = option => set(option.Id)
            });
        }
    }
}
