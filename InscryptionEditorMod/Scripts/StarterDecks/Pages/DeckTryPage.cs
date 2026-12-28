using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Pages;
using InscryptionEditorMod.Testing;
using UnityEngine;
using Random = UnityEngine.Random;

namespace InscryptionEditorMod.StarterDecks.Pages
{
    /// <summary>
    /// Playing a first battle with the deck, or with another starter deck to compare.
    /// </summary>
    public class DeckTryPage : TryPage
    {
        private new StarterDeckDocument Document => (StarterDeckDocument)base.Document;

        protected override bool TriesCard => false;

        public override void Build(PageContent content)
        {
            AddResults(content);

            content.Heading("Your deck");
            content.Value("Deck", GetDeckOptions().Find(a => a.Id == Setup.Deck)?.Label ?? Setup.Deck, "This one, or another starter deck to compare it with in the same battle", ShowDecks);
            content.Choice("The game adds", NewRun.AddedNames, Document.RunsGivenUp, a => Document.RunsGivenUp = a, NewRun.AddedHint);
            content.Note("With the items of a new run: a squirrel in a bottle, pliers and a fish hook.");

            content.Heading("The battle");
            AddOpponent(content);
            content.Button("Another battle of region 1", () =>
            {
                Setup.Seed = Random.Range(0, MaxSeed + 1);
                Setup.SetStage(1);
                Setup.Opponent = NewRun.GetRandomFight(Setup);
                Book.Rebuild();
            }, "Any encounter that a run can start with, and other luck");

            AddLuck(content);
            AddStart(content);
        }

        /// <summary>
        /// The last battle, and every deck that has played the same one.
        /// </summary>
        private void AddResults(PageContent content)
        {
            DeckTestResult last = StarterDeckEditor.Results.LastOrDefault();
            if (last == null || TestBench.Result == null || TestBench.Setup != Setup)
            {
                return;
            }

            List<DeckTestResult> same = StarterDeckEditor.Results.Where(a => a.IsSameBattle(last)).ToList();
            AddResult(content, last.Result);
            if (same.Count > 1)
            {
                content.Heading("In the same battle");
                foreach (TestResult result in same.Select(a => a.Result))
                {
                    content.Value(result.Deck, $"{result.Outcome.ToString().ToLowerInvariant()}, {result.Turns} {(result.Turns == 1 ? "turn" : "turns")}, {result.DamageDealt} : {result.DamageTaken}", "Damage dealt and taken");
                }
            }
        }

        private static List<PickerOption> GetDeckOptions() => Session.EditorSession.Current.GetTestDecks();

        private void ShowDecks()
        {
            Book.Show(new Picker
            {
                Title = "Deck",
                Options = GetDeckOptions(),
                IsPicked = a => a == Setup.Deck,
                Pick = option => Setup.Deck = option.Id
            });
        }
    }
}
