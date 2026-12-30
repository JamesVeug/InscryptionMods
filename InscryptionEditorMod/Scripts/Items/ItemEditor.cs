using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using InscryptionEditorMod.Effects.Testing;
using InscryptionEditorMod.Items.Pages;
using InscryptionEditorMod.Items.Testing;
using InscryptionEditorMod.Session;
using InscryptionEditorMod.Testing;
using UnityEngine;

namespace InscryptionEditorMod.Items
{
    /// <summary>
    /// The menu for items. The item is in the game as it is now, with its model on the table and its page of the rulebook.
    /// </summary>
    internal class ItemEditor : EditorType<ItemDocument>, ISandboxEditor
    {
        private const float FileCheckInterval = 1f;
        private const string CodeHint = "Made in code: only its name, texts, icon, sounds and numbers can be copied";

        private readonly ItemTable table = new ItemTable();
        private readonly ItemDrawPage drawPage = new ItemDrawPage();
        private readonly ItemTryPage tryPage;

        private float nextFileCheck;
        private bool showTryPage;

        public override string Id => "item";
        public override string Title => "Items";
        public override string Description => "Something for the pack: use it in a battle to hurt, heal, draw or summon, or put a card in a bottle. Try it as often as you like.";
        public override DocumentTools Tools { get; }
        public override bool HasTest => true;

        /// <summary>What happened the last time it was tried.</summary>
        public IReadOnlyList<string> LastLog { get; private set; } = new List<string>();

        public ItemEditor()
        {
            Tools = new ItemTools(() => Current);
            tryPage = new ItemTryPage(this);
        }

        protected override List<BookPage> CreatePages()
        {
            return new List<BookPage>
            {
                new ItemStartPage(),
                new ItemEffectPage(),
                new ItemLeshyPage(),
                new ItemUsePage(),
                new ItemLookPage(),
                drawPage,
                tryPage
            };
        }

        #region Opening

        /// <summary>
        /// The player's own, those of other mods that are made with JSONLoader, and last the ones that are made in code.
        /// </summary>
        public override List<PickerOption> GetNames()
        {
            List<EffectFile> files = ItemStorage.GetFiles();
            Dictionary<string, ConsumableItemData> items = ItemsUtil.AllConsumables.GroupBy(a => a.name).ToDictionary(a => a.Key, a => a.First());
            List<PickerOption> options = files.OrderByDescending(a => a.IsOwn).ThenBy(a => a.Name).Select(a =>
            {
                items.TryGetValue(a.Id, out ConsumableItemData known);
                return new PickerOption(a.Id, a.IsOwn ? $"{a.Name} (yours)" : a.Name, a.IsOwn ? "Yours" : a.Mod, () => known?.rulebookSprite) { Details = known?.rulebookDescription, Modded = true };
            }).ToList();

            HashSet<string> withFile = new HashSet<string>(files.Select(a => a.Id));

            // The one that is being edited is in the game too, but not in a file yet
            foreach (ConsumableItemData item in items.Values.Where(a => !withFile.Contains(a.name) && !(IsOpen && a.name == Current.Name)).OrderBy(a => GameLists.GetItemName(a.name)))
            {
                string label = GameLists.GetItemName(item.name);
                bool isBottle = JLPlugin.Data.ItemData.GetBottledCard(item) != null;
                bool isModded = InscryptionAPI.Items.ConsumableItemManager.NewConsumableItemDatas.Contains(item);
                options.Add(new PickerOption(item.name, isBottle ? label : $"{label} (text and icon)", isBottle ? item.name : CodeHint, () => item.rulebookSprite)
                {
                    Details = isBottle ? item.rulebookDescription : $"{item.rulebookDescription}\n\n{CodeHint}.",
                    Modded = isModded
                });
            }
            return options;
        }

        protected override ItemDocument Create(string name) => ItemDocument.CreateBlank(name);

        protected override ItemDocument Load(string name, string copyName) => ItemDocument.Open(name, copyName);

        protected override void Show(ItemDocument newDocument)
        {
            // The old one goes back to how it was saved
            if (IsOpen)
            {
                Current.RestoreSaved();
            }
            LastLog = new List<string>();
            base.Show(newDocument);
        }

        #endregion

        #region On the table

        public override void Enter()
        {
            table.Create();
            Current.RefreshAll();
        }

        public override void Leave()
        {
            table.Clear();
            if (!TestBench.Playing)
            {
                Current.RestoreSaved();
            }
        }

        public override void Close()
        {
            if (IsOpen)
            {
                Current.RestoreSaved();
            }
        }

        public override void Update(bool mouseInUse)
        {
            EditorBook book = EditorController.Instance.Book;
            if (showTryPage)
            {
                showTryPage = false;
                book.Turn(tryPage);
            }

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

            table.Arrange(book.Open && book.CurrentPage == drawPage);
            string problem = Current.Problem;
            if (Current.UpdatePreview())
            {
                table.Show(Current.Problem == null ? Current.InGame : null);
                if (Current.Problem != problem)
                {
                    book.Rebuild();
                }
            }
        }

        public override void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation) => CardStage.GetCamera(bookOpen, out position, out rotation);

        #endregion

        #region Testing

        /// <summary>All but the deck of only this card, because there is no card.</summary>
        public override List<PickerOption> GetTestDecks() => TestDecks.GetOptions().Where(a => a.Id != TestSetup.OnlyThisCard).ToList();

        public override TestBattle PrepareTest(TestSetup setup)
        {
            Current.Register(true);
            if (Current.Problem != null)
            {
                throw new InvalidOperationException(Current.Problem);
            }

            // It made its pages when the table was loaded, and a click on the item opens the page
            RuleBookController rulebook = Singleton<RuleBookController>.Instance;
            rulebook.PageData = rulebook.bookInfo.ConstructPageData(rulebook.abilityCategory);
            ItemSandbox.Begin(Current);
            return new TestBattle
            {
                Title = Current.EnglishName,
                Items = new List<string> { Current.Name },
                Board = new List<CardInfo> { CardLoader.GetCardByName(Current.YourCard) }
            };
        }

        public override void EndTest()
        {
            LastLog = EffectSandbox.Instance == null ? LastLog : EffectSandbox.Instance.GetLines();
            EffectSandbox.End();
            showTryPage = true;

            // It is not a battle that was won or lost
            TestBench.Reset();
        }

        public void StartSandbox(AgentArguments arguments)
        {
            if (arguments.Has("card"))
            {
                Current.YourCard = SandboxTool.FindCard(arguments.Text("card"));
            }
            if (arguments.Has("other"))
            {
                Current.LeshysCard = SandboxTool.FindCard(arguments.Text("other"));
            }
            TestBench.Start(this);
        }

        #endregion
    }
}
