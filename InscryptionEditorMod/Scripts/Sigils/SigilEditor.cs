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
using InscryptionEditorMod.Effects.Pages;
using InscryptionEditorMod.Effects.Testing;
using InscryptionEditorMod.Pages;
using InscryptionEditorMod.Session;
using InscryptionEditorMod.Sigils.Pages;
using InscryptionEditorMod.Sigils.Testing;
using InscryptionEditorMod.Testing;
using JLPlugin.V2.Data;
using UnityEngine;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// The menu for sigils. The sigil is in the game as it is now, on a card on the table and on a page of the rulebook.
    /// </summary>
    internal class SigilEditor : EditorType<SigilDocument>, ISandboxEditor
    {
        private const float FileCheckInterval = 1f;
        private const string CodeHint = "Made in code: only its name, text and icons can be copied";

        private readonly SigilTable table = new SigilTable();
        private readonly SigilDrawPage drawPage = new SigilDrawPage();
        private readonly SandboxPage sandboxPage;

        private float nextFileCheck;
        private bool showSandboxPage;

        /// <summary>The battle as it was set on the page Try it, while the sandbox uses another one.</summary>
        private Action restoreSetup;

        public override string Id => "sigil";
        public override string Title => "Sigils";
        public override string Description => "What happens when a card is played, hit, sacrificed... Build it from ready-made parts, draw its icon, and try it at once.";
        public override DocumentTools Tools { get; }
        public override bool HasTest => true;

        /// <summary>What happened in the sandbox the last time.</summary>
        public IReadOnlyList<string> LastLog { get; private set; } = new List<string>();

        public SigilEditor()
        {
            Tools = new SigilTools(() => Current);
            sandboxPage = new SandboxPage(this);
        }

        protected override List<BookPage> CreatePages()
        {
            return new List<BookPage>
            {
                new SigilPage(),
                new EffectPage(),
                new UsePage(),
                new SigilLeshyPage(),
                new IconsPage(),
                drawPage,
                sandboxPage,
                new TryPage(),
                new DecksPage()
            };
        }

        #region Opening

        /// <summary>
        /// The player's own, those of other mods that are made with JSONLoader, and last the ones that are made in code.
        /// </summary>
        public override List<PickerOption> GetNames()
        {
            List<EffectFile> files = SigilStorage.GetFiles();
            Dictionary<string, PickerOption> sigils = GameLists.GetSigils().ToDictionary(a => a.Id);
            List<PickerOption> options = files.OrderByDescending(a => a.IsOwn).ThenBy(a => a.Name).Select(a =>
            {
                PickerOption known = sigils.TryGetValue(a.Id, out PickerOption found) ? found : null;
                return new PickerOption(a.Id, a.IsOwn ? $"{a.Name} (yours)" : a.Name, a.IsOwn ? "Yours" : a.Mod, known?.Preview) { Details = known?.Details, Modded = true };
            }).ToList();

            HashSet<string> withFile = new HashSet<string>(files.Select(a => a.Id));

            // The one that is being edited is in the game too, but not in a file yet
            foreach (PickerOption sigil in sigils.Values.Where(a => !withFile.Contains(a.Id) && !(IsOpen && a.Id == Current.Name)))
            {
                options.Add(new PickerOption(sigil.Id, $"{sigil.Label} (text and icon)", CodeHint, sigil.Preview) { Details = $"{sigil.Details}\n\n{CodeHint}.", Modded = sigil.Modded });
            }
            return options;
        }

        /// <summary>Sigils, hidden abilities and numbers are in one folder, and a name is only in the list that it belongs in.</summary>
        public override IEnumerable<string> GetOwnNames(NameList list)
        {
            return list == NameList.Sigils || list == NameList.SpecialAbilities || list == NameList.StatIcons ? SigilStorage.GetOwnIds() : base.GetOwnNames(list);
        }

        public override PickerOption GetOption(NameList list)
        {
            NameList own = Current.Kind == SigilKind.Sigil ? NameList.Sigils : Current.Kind == SigilKind.Hidden ? NameList.SpecialAbilities : NameList.StatIcons;
            return list != own ? null : new PickerOption(Current.Name, Current.EnglishName, null, () => Current.Icon?.Texture)
            {
                Details = GameLists.WithoutCreature(Current.Tree.GetText("description") ?? string.Empty)
            };
        }

        protected override SigilDocument Create(string name) => SigilDocument.CreateBlank(name);

        protected override SigilDocument Load(string name, string copyName) => SigilDocument.Open(name, copyName);

        protected override void Show(SigilDocument newDocument)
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
            if (showSandboxPage)
            {
                showSandboxPage = false;
                book.Turn(sandboxPage);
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
                table.Show(Current);
                if (Current.Problem != problem)
                {
                    book.Rebuild();
                }
            }
        }

        public override void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation) => CardStage.GetCamera(bookOpen, out position, out rotation);

        #endregion

        #region Testing

        public override TestBattle PrepareTest(TestSetup setup)
        {
            Current.Register(true);
            if (Current.Problem != null)
            {
                throw new InvalidOperationException(Current.Problem);
            }
            CardInfo card = SigilTestCard.Register(Current);

            // It made its pages when the table was loaded, and a click on the sigil opens the page
            RuleBookController rulebook = Singleton<RuleBookController>.Instance;
            rulebook.PageData = rulebook.bookInfo.ConstructPageData(rulebook.abilityCategory);
            return new TestBattle { Card = card, Evolution = CardEditor.GetEvolution(card) };
        }

        public override void EndTest()
        {
            SigilTestCard.Unregister();
            if (restoreSetup == null)
            {
                return;
            }

            LastLog = EffectSandbox.Instance == null ? LastLog : EffectSandbox.Instance.GetLines();
            EffectSandbox.End();
            restoreSetup();
            restoreSetup = null;
            showSandboxPage = true;

            // It is not a battle that was won or lost
            TestBench.Reset();
        }

        /// <summary>
        /// A battle against nothing, with buttons for what can happen to the card.
        /// </summary>
        public void StartSandbox()
        {
            TestSetup setup = Current.Test;
            (string deck, string opponent, TestPlace place, bool giveCost) = (setup.Deck, setup.Opponent, setup.Place, setup.GiveCost);
            restoreSetup = () => (setup.Deck, setup.Opponent, setup.Place, setup.GiveCost) = (deck, opponent, place, giveCost);
            (setup.Deck, setup.Opponent, setup.Place, setup.GiveCost) = (TestSetup.OnlyThisCard, TestOpponents.Nothing, TestPlace.OpeningHand, false);
            TestBench.Start(this);
            SigilSandbox.Begin(Current);
        }

        public void StartSandbox(AgentArguments arguments)
        {
            if (arguments.Has("card"))
            {
                Current.SetTestCard(SandboxTool.FindCard(arguments.Text("card")));
            }
            if (arguments.Has("other"))
            {
                Current.OtherCard = SandboxTool.FindCard(arguments.Text("other"));
            }
            StartSandbox();
        }

        #endregion
    }
}
