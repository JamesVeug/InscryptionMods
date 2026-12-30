using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Cards.Pages;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using InscryptionEditorMod.Session;
using InscryptionEditorMod.Testing;
using UnityEngine;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// The menu for cards. The card lies on the empty table and shows every change.
    /// </summary>
    public class CardEditor : EditorType<CardDocument>
    {
        private const float FileCheckInterval = 1f;

        private readonly CardTable table = new CardTable();
        private readonly CardDrawPage drawPage;

        private float nextFileCheck;

        public override string Id => "card";
        public override string Title => "Cards";
        public override string Description => "Power, health and cost, sigils, portrait, and what a card turns into. Try it in a battle before you save it.";
        public override DocumentTools Tools { get; }
        public override bool HasTest => true;

        public CardEditor()
        {
            drawPage = new CardDrawPage(table);
            Tools = new CardTools(() => Current);
        }

        protected override List<BookPage> CreatePages()
        {
            return new List<BookPage>
            {
                new CardPage(),
                new StatsPage(),
                new SigilsPage(),
                new KindPage(),
                new PicturesPage(),
                drawPage,
                new CardLeshyPage(),
                new ChangesPage(),
                new TryPage(),
                new DecksPage()
            };
        }

        #region Opening

        public override List<PickerOption> GetNames() => GameLists.GetCards();

        public override IEnumerable<string> GetOwnNames(NameList list)
        {
            return list == NameList.Cards || list == NameList.DeckCards || list == NameList.TerrainCards ? CardStorage.GetOwnNames() : base.GetOwnNames(list);
        }

        public override PickerOption GetOption(NameList list)
        {
            if (list != NameList.Cards && list != NameList.DeckCards && list != NameList.TerrainCards)
            {
                return null;
            }
            Current.UpdatePreview();
            CardInfo card = Current.Preview;
            return GameLists.Has(list, card) ? new PickerOption(card.name, GameLists.GetCardName(card), null, () => card.portraitTex) : null;
        }

        protected override CardDocument Create(string name) => CardDocument.CreateBlank(name);

        protected override CardDocument Load(string name, string copyName) => CardDocument.Open(name, copyName);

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
            if (Time.unscaledTime >= nextFileCheck)
            {
                nextFileCheck = Time.unscaledTime + FileCheckInterval;
                if (Current.ReloadChangedPictures())
                {
                    Current.Changed(Refresh.Everything);
                    EditorController.Instance.Book.Notify("Loaded the changed picture");
                    EditorController.Instance.Book.Rebuild();
                }
            }

            EditorBook book = EditorController.Instance.Book;
            bool drawing = book.Open && book.CurrentPage == drawPage;
            table.SetLayout(drawing ? drawPage.TableLayout : CardTableLayout.Usual, drawing && drawPage.ShowsLayers);

            if (Current.UpdatePreview())
            {
                table.Show(Current);
            }
            table.Update();
        }

        public override void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation) => CardStage.GetCamera(bookOpen, out position, out rotation);

        #endregion

        #region Testing

        public override TestBattle PrepareTest(TestSetup setup)
        {
            string name = Current.RegisterForTest().name;
            CardInfo card = CardLoader.GetCardByName(name);
            return new TestBattle { Card = card, Evolution = GetEvolution(card) };
        }

        public override void EndTest() => Current.UnregisterTest();

        /// <summary>
        /// What a card with an evolution grows into. The game makes an elder version of any other card.
        /// </summary>
        public static CardInfo GetEvolution(CardInfo card)
        {
            return card.evolveParams?.evolution != null ? card.evolveParams.evolution : EvolveParams.GetDefaultEvolution(card);
        }

        #endregion
    }
}
