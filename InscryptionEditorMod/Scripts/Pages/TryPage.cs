using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Session;
using InscryptionEditorMod.Testing;

namespace InscryptionEditorMod.Pages
{
    /// <summary>
    /// Playing a battle with what is being edited.
    /// </summary>
    public class TryPage : BookPage
    {
        private static readonly string[] PlaceNames = { "In your opening hand", "On your side", "On Leshy's side", "On your side, evolved" };

        protected TestSetup Setup => Document.Test;

        public override string Title => "Try it";

        /// <summary>One card is tried, not a whole deck.</summary>
        protected virtual bool TriesCard => true;

        public override void Build(PageContent content)
        {
            AddResult(content);

            content.Heading("The battle");
            TestPlace? only = Document.OnlyTestPlace;
            if (only != null)
            {
                content.Value("The card starts", PlaceNames[(int)only.Value], "This card only works there");
            }
            else
            {
                content.Choice("The card starts", PlaceNames, (int)Setup.Place, a => Setup.Place = (TestPlace)a);
            }
            if ((only ?? Setup.Place) == TestPlace.OpeningHand)
            {
                content.ToolToggle("With its cost", Setup.GiveCost, a => Setup.GiveCost = a, "Start with the squirrels, bones, energy and gems it costs");
            }
            AddOpponent(content);

            AddDeck(content, only == null ? "The card is added to it" : "To play against the card");
            AddLuck(content);
            AddStart(content);
        }

        protected void AddOpponent(PageContent content)
        {
            content.Value("Against", TestOpponents.GetLabel(Setup.Opponent), "Dummies, or any encounter", ShowOpponents);
            if (!TestOpponents.IsDummy(Setup.Opponent))
            {
                content.Slider("Difficulty", () => Setup.Difficulty, a => Setup.Difficulty = (int)a, 0f, TestSetup.MaxDifficulty, 1f, null, "The stage below sets it to what the game has there");
            }
        }

        protected void AddDeck(PageContent content, string hint)
        {
            content.Heading("Your deck");
            content.Value("Deck", TestDecks.GetLabel(TestBench.GetDeck(Document)), hint, ShowDecks);
            AddStage(content);
        }

        protected void AddStage(PageContent content)
        {
            content.Choice("Stage", TestDecks.StageNames, Setup.Stage - 1, a => Setup.SetStage(a + 1), "How far the deck has grown. Click for the next one");
        }

        protected void AddLuck(PageContent content)
        {
            content.Heading("Luck");
            content.TextField("Seed", () => Setup.Seed.ToString(), SetSeed, "The same seed draws the same cards");
            content.Button("Random seed", () =>
            {
                Setup.Seed = TestSetup.GetRandomSeed();
                Book.Rebuild();
            });
        }

        protected void AddStart(PageContent content)
        {
            content.Space();
            content.Button("Start the battle", Play, "It does not have to be saved");
            AddStopNote(content);
        }

        protected static void AddStopNote(PageContent content)
        {
            content.Note($"{TestRunner.StopKey} ends the battle at any time. Nothing of it is kept: no candle is lost, and your own runs do not change.");
        }

        /// <summary>
        /// How the last test went, if it was one of this document.
        /// </summary>
        protected void AddResult(PageContent content)
        {
            if (TestBench.Result != null && TestBench.Setup == Setup)
            {
                AddResult(content, TestBench.Result);
            }
        }

        protected void AddResult(PageContent content, TestResult result)
        {
            if (result.Event != null)
            {
                content.Heading(result.Outcome == TestOutcome.Done ? "You chose" : "Stopped");
                content.Note(result.Event.Length == 0 ? "Nothing." : result.Event);
                return;
            }

            content.Heading(result.Outcome == TestOutcome.Won ? "You won" : result.Outcome == TestOutcome.Lost ? "You lost" : "Stopped");
            content.Value("Against", result.Opponent);
            content.Value("Deck", result.Deck);
            content.Value("Turns", result.Turns.ToString());
            content.Value("Damage", $"{result.DamageDealt} dealt, {result.DamageTaken} taken");
            if (Document.OnlyTestPlace == null && TriesCard)
            {
                content.Value("Card played", result.TimesPlayed == 1 ? "once" : $"{result.TimesPlayed} times");
            }
            if (result.Died.Count > 0)
            {
                content.Note("Your cards that died: " + string.Join(", ", result.Died.GroupBy(a => a).Select(a => a.Count() > 1 ? $"{a.Key} ({a.Count()})" : a.Key)));
            }
        }

        protected void Play()
        {
            try
            {
                TestBench.Start(EditorSession.Current);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                Book.Notify("Could not start the battle: " + e.Message);
            }
        }

        private void ShowOpponents()
        {
            Book.Show(new Picker
            {
                Title = "Against",
                Options = TestOpponents.GetOptions(),
                IsPicked = a => a == Setup.Opponent,
                Pick = option => Setup.Opponent = option.Id
            });
        }

        protected void ShowDecks() => ShowDecks(TestDecks.GetOptions());

        protected void ShowDecks(List<PickerOption> options)
        {
            if (Document.OnlyTestPlace != null)
            {
                options.RemoveAll(a => a.Id == TestSetup.OnlyThisCard);
            }
            Book.Show(new Picker
            {
                Title = "Deck",
                Options = options,
                IsPicked = a => a == TestBench.GetDeck(Document),
                Pick = option => Setup.Deck = option.Id
            });
        }

        private void SetSeed(string text)
        {
            if (int.TryParse(text, out int seed) && seed >= 0 && seed <= TestSetup.MaxSeed)
            {
                Setup.Seed = seed;
            }
            else
            {
                Book.Notify($"The seed has to be a number up to {TestSetup.MaxSeed}");
            }
        }
    }
}
