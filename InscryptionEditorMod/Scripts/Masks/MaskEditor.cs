using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Masks.Pages;
using InscryptionEditorMod.Session;
using InscryptionEditorMod.Testing;
using UnityEngine;

namespace InscryptionEditorMod.Masks
{
    /// <summary>
    /// The menu for the masks that Leshy puts on. The mask hangs above the empty table, or is on his face.
    /// </summary>
    public class MaskEditor : EditorType<MaskDocument>
    {
        private const float FileCheckInterval = 1f;

        private readonly MaskTable table = new MaskTable();
        private readonly MaskDrawPage drawPage = new MaskDrawPage();
        private readonly MaskTryPage tryPage;

        private float nextFileCheck;

        /// <summary>Where the mouse was, while it turns the mask.</summary>
        private Vector2? dragged;

        public override string Id => "mask";
        public override string Title => "Masks";
        public override string Description => "What Leshy puts on his face for a fight or an event. Draw your own, or paint one of the game.";
        public override DocumentTools Tools { get; }
        public override bool HasTest => true;

        public MaskEditor()
        {
            Tools = new MaskTools(() => Current, table, ShowOnLeshy);
            tryPage = new MaskTryPage(table);
        }

        protected override List<BookPage> CreatePages()
        {
            return new List<BookPage>
            {
                new MaskPage(),
                new MaskLookPage(drawPage),
                drawPage,
                tryPage
            };
        }

        #region Opening

        public override List<PickerOption> GetNames() => MaskCatalog.GetMasks();

        protected override MaskDocument Create(string name) => MaskDocument.CreateBlank(name);

        protected override MaskDocument Load(string name, string copyName) => MaskDocument.Open(name, copyName);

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
                if (Current.ReloadChanged())
                {
                    Current.Changed(Refresh.Everything);
                    book.Notify("Loaded the changed picture");
                    book.Rebuild();
                }
            }

            if (book.CurrentPage != tryPage)
            {
                table.Remove();
            }
            else if (table.Update())
            {
                book.Rebuild();
            }
            table.SetLayout(book.Open && book.CurrentPage == drawPage);
            if (Current.TakeRefresh() != Refresh.None)
            {
                table.Show(Current);
            }
            TurnWithMouse(mouseInUse);
        }

        private void TurnWithMouse(bool mouseInUse)
        {
            Vector2 mouse = Input.mousePosition;
            if (Input.GetMouseButtonDown(0) && !mouseInUse && !table.Worn)
            {
                dragged = mouse;
            }
            else if (!Input.GetMouseButton(0))
            {
                dragged = null;
            }
            else if (dragged != null)
            {
                table.Turn(mouse - dragged.Value);
                dragged = mouse;
            }
        }

        public override void TurnWheel(float amount) => table.Zoom(amount);

        public override void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation) => table.GetCamera(bookOpen, out position, out rotation);

        /// <summary>
        /// For agents: goes to the page where Leshy can wear it.
        /// </summary>
        private void ShowOnLeshy(bool worn)
        {
            if (!worn)
            {
                table.TakeOff();
                return;
            }

            EditorController.Instance.Book.Turn(tryPage);
            if (table.TakingOff)
            {
                table.Remove();
            }
            if (!table.Worn)
            {
                table.PutOn();
            }
        }

        #endregion

        #region Testing

        public override TestBattle PrepareTest(TestSetup setup)
        {
            if (Current.Worn == null)
            {
                throw new InvalidOperationException($"there is no mask {Current.Info.maskType}. Is a mod missing?");
            }
            MaskScene scene = MaskScene.Find(Current.Worn, setup.Event)
                ?? throw new InvalidOperationException(MaskScene.Get(Current.Worn).Any() ? "this mask has no event" : "the game itself never puts this mask on");

            TestBattle battle = new TestBattle { Title = Current.Name };
            scene.Prepare(battle);
            table.Remove();
            ShownMask.Mask = Current.RegisterForTest();
            return battle;
        }

        public override void EndTest()
        {
            ShownMask.Mask = null;
            Current.UnregisterTest();
        }

        #endregion
    }
}
