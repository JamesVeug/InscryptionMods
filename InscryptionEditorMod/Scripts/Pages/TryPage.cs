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

        public override void Build(PageContent content)
        {
            AddLastResult(content);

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
            content.Value("Against", TestOpponents.GetLabel(Setup.Opponent), "Dummies, or any encounter", ShowOpponents);
            if (!TestOpponents.IsDummy(Setup.Opponent))
            {
                content.Slider("Difficulty", () => Setup.Difficulty, a => Setup.Difficulty = (int)a, 0f, TestSetup.MaxDifficulty, 1f, null, "The stage below sets it to what the game has there");
            }

            AddDeck(content, only == null ? "The card is added to it" : "To play against the card");
            AddSeed(content);
            AddStart(content);
        }

        protected void AddDeck(PageContent content, string hint)
        {
            content.Heading("Your deck");
            content.Value("Deck", TestDecks.GetLabel(TestBench.GetDeck(Document)), hint, ShowDecks);
            content.Choice("Stage", TestDecks.StageNames, Setup.Stage - 1, a => Setup.SetStage(a + 1), "How far the deck has grown. Click for the next one");
        }

        protected void AddSeed(PageContent content)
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
            content.Note($"{TestRunner.StopKey} ends the battle at any time. Nothing of it is kept: no candle is lost, and your own runs do not change.");
        }

        /// <summary>
        /// How the last battle went, if it was with this.
        /// </summary>
        protected void AddLastResult(PageContent content)
        {
            if (TestBench.Result != null && TestBench.Setup == Setup)
            {
                AddResult(content, TestBench.Result);
            }
        }

        private void AddResult(PageContent content, TestResult result)
        {
            content.Heading(result.Outcome == TestOutcome.Won ? "You won" : result.Outcome == TestOutcome.Lost ? "You lost" : "Stopped");
            content.Value("Against", result.Opponent);
            content.Value("Deck", result.Deck);
            content.Value("Turns", result.Turns.ToString());
            content.Value("Damage", $"{result.DamageDealt} dealt, {result.DamageTaken} taken");
            if (Document.OnlyTestPlace == null)
            {
                content.Value("Card played", result.TimesPlayed == 1 ? "once" : $"{result.TimesPlayed} times");
            }
            if (result.Died.Count > 0)
            {
                content.Note("Your cards that died: " + string.Join(", ", result.Died.GroupBy(a => a).Select(a => a.Count() > 1 ? $"{a.Key} ({a.Count()})" : a.Key)));
            }
        }

        private void Play()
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

        private void ShowDecks()
        {
            List<PickerOption> options = TestDecks.GetOptions();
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
