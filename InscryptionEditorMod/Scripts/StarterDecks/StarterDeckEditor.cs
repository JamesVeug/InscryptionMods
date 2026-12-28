using System.Collections.Generic;
using System.Linq;
using InscryptionAPI.Ascension;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Session;
using InscryptionEditorMod.StarterDecks.Pages;
using InscryptionEditorMod.Testing;
using UnityEngine;

namespace InscryptionEditorMod.StarterDecks
{
    /// <summary>
    /// The menu for starter decks. The cards lie on the empty table, below the deck as the start screen shows it.
    /// </summary>
    public class StarterDeckEditor : EditorType<StarterDeckDocument>
    {
        private const float FileCheckInterval = 1f;

        private readonly StarterDeckTable table = new StarterDeckTable();
        private readonly DeckDrawPage drawPage = new DeckDrawPage();

        private float nextFileCheck;

        public override string Id => "starterDeck";
        public override string Title => "Starter Decks";
        public override string Description => "The cards a run starts with, and the icon to pick them by. See its opening hands and try it in a first battle before you save it.";
        public override DocumentTools Tools { get; }
        public override bool HasTest => true;

        /// <summary>Every battle since the editor was opened, to compare decks in the same one.</summary>
        public static List<DeckTestResult> Results { get; } = new List<DeckTestResult>();

        public StarterDeckEditor()
        {
            Tools = new StarterDeckTools(() => Current);
            Results.Clear();
        }

        protected override List<BookPage> CreatePages()
        {
            return new List<BookPage>
            {
                new DeckPage(),
                new DeckCardsPage(),
                new IconPage(),
                drawPage,
                new HandsPage(),
                new DeckTryPage()
            };
        }

        #region Opening

        public override List<PickerOption> GetNames() => StarterDeckStorage.GetOptions();

        protected override StarterDeckDocument Create(string name) => StarterDeckDocument.CreateBlank(name);

        protected override StarterDeckDocument Load(string name, string copyName) => StarterDeckDocument.Open(name, copyName);

        #endregion

        #region On the table

        public override void Enter()
        {
            table.Create();
            Current.RefreshAll();
        }

        public override void Leave() => table.Clear();

        public override void Update(bool mouseInUse)
        {
            EditorBook book = EditorController.Instance.Book;
            if (Time.unscaledTime >= nextFileCheck)
            {
                nextFileCheck = Time.unscaledTime + FileCheckInterval;
                if (Current.ReloadIcon())
                {
                    book.Notify("Loaded the changed picture");
                    book.Rebuild();
                }
            }

            table.SetLayout(book.Open && book.CurrentPage == drawPage);
            Refresh refresh = Current.TakeRefresh();
            if ((refresh & Refresh.Textures) != 0)
            {
                table.ShowIcon(Current);
            }
            if ((refresh & Refresh.Contents) != 0)
            {
                table.ShowCards(Current);
            }
        }

        public override void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation) => CardStage.GetCamera(bookOpen, out position, out rotation);

        #endregion

        #region Testing

        public override List<PickerOption> GetTestDecks()
        {
            List<PickerOption> options = StarterDeckStorage.GetOptions();
            options.ForEach(a => a.Hint = "To compare it with your deck in the same battle");
            options.Insert(0, new PickerOption(TestSetup.OnlyThisCard, "This deck", "As it is now, also if it is not saved"));
            return options;
        }

        public override TestBattle PrepareTest(TestSetup setup)
        {
            bool own = setup.Deck == TestSetup.OnlyThisCard;
            StarterDeckManager.FullStarterDeck other = own ? null : StarterDeckStorage.Find(setup.Deck);
            IEnumerable<string> cards = own ? Current.Info.cards : other.CardNames;
            NewRun run = NewRun.Create(cards, Current.RunsGivenUp);
            return new TestBattle { Deck = run.Deck, Items = run.Items, Title = own ? Current.Info.displayedName : StarterDeckStorage.GetTitle(other) };
        }

        public override void EndTest()
        {
            if (TestBench.Result != null)
            {
                Results.Add(new DeckTestResult(TestBench.Setup, TestBench.Result));
            }
        }

        #endregion
    }

    /// <summary>
    /// How a deck did in a battle, with what makes it the same battle for another deck.
    /// </summary>
    public class DeckTestResult
    {
        private readonly string opponent;
        private readonly int difficulty;
        private readonly int seed;

        public TestResult Result { get; }

        public DeckTestResult(TestSetup setup, TestResult result)
        {
            opponent = setup.Opponent;
            difficulty = setup.Difficulty;
            seed = setup.Seed;
            Result = result;
        }

        public bool IsSameBattle(DeckTestResult other) => opponent == other.opponent && difficulty == other.difficulty && seed == other.seed;
    }
}
