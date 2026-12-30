using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Pages;
using InscryptionEditorMod.Testing;
using UnityEngine;

namespace InscryptionEditorMod.Bosses.Pages
{
    /// <summary>
    /// Playing the battle against the boss, or a part of it.
    /// </summary>
    public class BossTryPage : TryPage
    {
        private new BossDocument Document => (BossDocument)base.Document;

        private BossTestPart Part => BossTestPart.Find(Setup, Document.Info.phases.Count);

        public override void Build(PageContent content)
        {
            if (TestBench.Result?.Outcome != TestOutcome.Done)
            {
                AddResult(content);
            }

            content.Heading("The battle");
            content.Value("Play", Part.Label, Part.Hint, ShowParts);
            content.Slider("Difficulty", () => Setup.Difficulty, a => Setup.Difficulty = Mathf.RoundToInt(a), 0f, TestSetup.MaxDifficulty, 1f, null, "The stage below sets it to what the game has at the end of that region");

            content.Heading("Your deck");
            content.Value("Deck", TestDecks.GetLabel(TestBench.GetDeck(Document)), "To play against it", ShowDecks);
            content.Choice("Stage", TestDecks.StageNames, Setup.Stage - 1, a =>
            {
                Setup.SetStage(a + 1);
                Setup.Difficulty = BossDocument.GetDifficulty(Setup.Stage);
            }, "How far the deck has grown. Click for the next one");

            AddLuck(content);
            AddStart(content);
        }

        private void ShowParts()
        {
            Book.Show(new Picker
            {
                Title = "Play",
                Options = BossTestPart.GetAll(Document.Info.phases.Count).Select(a => new PickerOption(a.Id, a.Label, a.Hint)).ToList(),
                IsPicked = a => a == Part.Id,
                Pick = option =>
                {
                    BossTestPart picked = BossTestPart.GetAll(Document.Info.phases.Count).First(a => a.Id == option.Id);
                    Setup.Event = picked.Event;
                    Setup.Phase = picked.Phase;
                }
            });
        }
    }
}
