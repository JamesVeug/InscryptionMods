using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Session;
using InscryptionEditorMod.Testing;
using InscryptionEditorMod.Tribes.Pages;
using UnityEngine;

namespace InscryptionEditorMod.Tribes
{
    /// <summary>
    /// The menu for tribes. A card with its icon and the back for a choice lie on the empty table.
    /// </summary>
    public class TribeEditor : EditorType<TribeDocument>
    {
        /// <summary>For <see cref="TestSetup.Event"/>: choosing a card by its tribe, instead of a battle.</summary>
        public const string ChoiceEvent = "choice";

        private const float FileCheckInterval = 1f;

        private readonly TribeTable table = new TribeTable();
        private readonly TribeDrawPage drawPage;

        private float nextFileCheck;

        public override string Id => "tribe";
        public override string Title => "Tribes";
        public override string Description => "An icon for cards that belong together, for totems and for a choice between tribes. Draw it, and give it to your cards.";
        public override DocumentTools Tools { get; }
        public override bool HasTest => true;

        public TribeEditor()
        {
            Tools = new TribeTools(() => Current);
            drawPage = new TribeDrawPage(table);
        }

        protected override List<BookPage> CreatePages()
        {
            return new List<BookPage>
            {
                new TribePage(),
                new TribePicturesPage(table, drawPage),
                drawPage,
                new TribeCardsPage(),
                new TribeTryPage()
            };
        }

        #region Opening

        public override List<PickerOption> GetNames() => GameLists.GetTribes();

        public override IEnumerable<string> GetOwnNames(NameList list) => list == NameList.Tribes ? TribeStorage.GetOwnIds() : base.GetOwnNames(list);

        public override PickerOption GetOption(NameList list)
        {
            return list == NameList.Tribes ? new PickerOption(Current.Name, Current.Info.name, null, () => Current.Icon?.Texture) : null;
        }

        protected override TribeDocument Create(string name) => TribeDocument.CreateBlank(name);

        protected override TribeDocument Load(string name, string copyName) => TribeDocument.Open(name, copyName);

        #endregion

        #region On the table

        public override void Enter()
        {
            table.Create();
            Current.UpdateCards();
            Current.RefreshAll();
        }

        public override void Leave() => table.Clear();

        public override void Update(bool mouseInUse)
        {
            EditorBook book = EditorController.Instance.Book;
            if (Time.unscaledTime >= nextFileCheck)
            {
                nextFileCheck = Time.unscaledTime + FileCheckInterval;
                if (Current.ReloadChanged())
                {
                    Current.Changed(Refresh.Everything);
                    book.Notify("Loaded the changed picture");
                    book.Rebuild();
                }
            }

            table.SetLayout(book.Open && book.CurrentPage == drawPage);
            if (Current.TakeRefresh() != Refresh.None)
            {
                table.Show(Current);
            }
        }

        public override void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation) => CardStage.GetCamera(bookOpen, out position, out rotation);

        #endregion

        #region Testing

        public override TestBattle PrepareTest(TestSetup setup)
        {
            List<string> names = Current.TribeTest.GetCards(Current);
            if (names.Count == 0)
            {
                throw new InvalidOperationException("no card has the tribe. Pick some on this page");
            }

            Tribe tribe = Current.RegisterForTest();
            foreach (CardInfo card in CardManager.AllCardsCopy.Where(a => names.Contains(a.name) && !a.tribes.Contains(tribe)))
            {
                // In a new list, because this copy shares the old one with the card itself. After the test the copies are made again
                card.tribes = card.tribes.Append(tribe).ToList();
            }

            List<CardInfo> cards = names.Select(CardLoader.GetCardByName).ToList();
            return new TestBattle
            {
                Title = Current.Info.name,
                Card = cards[0],
                Evolution = CardEditor.GetEvolution(cards[0]),
                Cards = cards,
                Totem = new TotemDefinition { tribe = tribe, ability = ImportExportUtils.ParseEnum<Ability>(Current.TribeTest.Sigil) },
                Event = setup.Event == ChoiceEvent ? CreateChoice(tribe, setup.Seed) : null
            };
        }

        public override void EndTest()
        {
            Current.UnregisterTest();
            CardManager.SyncCardList();
        }

        /// <summary>
        /// The tribe between two of the game, like the choices on the map.
        /// </summary>
        private static CardChoicesNodeData CreateChoice(Tribe tribe, int seed)
        {
            List<Tribe> others = new List<Tribe> { Tribe.Bird, Tribe.Canine, Tribe.Hooved, Tribe.Insect, Tribe.Reptile };
            int first = seed % others.Count;
            int second = (first + 1 + seed / others.Count % (others.Count - 1)) % others.Count;
            return new CardChoicesNodeData
            {
                choicesType = CardChoicesType.Tribe,
                overrideChoices = new[] { others[first], tribe, others[second] }.Select(a => new CardChoice { tribe = a }).ToList()
            };
        }

        #endregion
    }
}
