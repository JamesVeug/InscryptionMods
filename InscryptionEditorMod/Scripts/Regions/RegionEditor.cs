using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Regions.Pages;
using InscryptionEditorMod.Regions.Painting;
using InscryptionEditorMod.Session;
using UnityEngine;

namespace InscryptionEditorMod.Regions
{
    /// <summary>
    /// The menu for regions. The map of the game lies on the table and shows every change.
    /// </summary>
    public class RegionEditor : EditorType<RegionDocument>
    {
        private const float FileCheckInterval = 1f;
        private const float BrushWheelStep = 0.05f;
        private const float MapWheelStep = 0.12f;

        // Next to the book, and with the whole table to itself
        private static readonly Vector3 SideCameraPosition = new Vector3(5f, 14.6f, -7.2f);
        private static readonly Vector3 SideCameraRotation = new Vector3(52.5f, 0f, 0f);

        private float nextFileCheck;

        public static RegionEditor Instance => EditorSession.Types.OfType<RegionEditor>().First();

        public override string Id => "region";
        public override string Title => "Regions";
        public override string Description => "The maps of a run: picture, light, props, fights, cards and what Leshy says.";
        public override DocumentTools Tools { get; }
        public override RegionData TableRegion => IsOpen ? Current.Preview : null;

        public MapBrush Brush { get; private set; }

        /// <summary>Clears the props and the path off the map while painting, to see all of it.</summary>
        public bool HideProps { get; set; }

        public RegionEditor()
        {
            Tools = new RegionTools(() => Current);
        }

        protected override List<BookPage> CreatePages()
        {
            return new List<BookPage>
            {
                new RegionPage(),
                new MapPage(),
                new PaintPage(),
                new LookPage(),
                new PropsPage(),
                new ImportPage(),
                new FightsPage(),
                new CardsPage(),
                new RegionLeshyPage()
            };
        }

        #region Opening

        public override List<PickerOption> GetNames()
        {
            return GameLists.Regions
                .Select(a => RegionStorage.IsOwnRegion(a.name)
                    ? new PickerOption(a.name, a.name + " (yours)", "Continue with this region", () => a.mapAlbedo)
                    : new PickerOption(a.name, a.name, "Make a copy of this region", () => a.mapAlbedo))
                .OrderByDescending(a => RegionStorage.IsOwnRegion(a.Id)).ToList();
        }

        protected override RegionDocument Create(string name)
        {
            RegionDocument document = RegionDocument.CreateBlank();
            if (name != null)
            {
                document.SetName(name);
            }
            document.UpdatePreview();
            return document;
        }

        protected override RegionDocument Load(string name, string copyName) => RegionDocument.Open(name, copyName);

        protected override void Show(RegionDocument newDocument)
        {
            base.Show(newDocument);
            newDocument.UpdatePreview();
            if (EditorController.Instance == null || EditorSession.OnTable != this)
            {
                // There is no table yet to show it on
                return;
            }

            // The end of the path belongs to one of the region's bosses
            MapPreview.SetSeed(MapPreview.Seed);
            MapPreview.Show(newDocument.Preview, Refresh.Everything & ~Refresh.Scenery);
        }

        #endregion

        public override void Enter()
        {
            if (Brush == null)
            {
                Brush = MapBrush.Create();
            }
            MapPreview.SetVisible(true);
            Show(Current);
        }

        public override void Leave()
        {
            Brush.Active = false;
            MapPreview.SetVisible(false);
            MapPreview.PlayAmbientLoop(null);
        }

        public override void Update(bool mouseInUse)
        {
            Brush.UpdateBrush(Current, mouseInUse, Camera.main.ScreenPointToRay(Input.mousePosition));
            CheckFiles();

            Current.Map.Upload();
            Current.Glow.Upload();
            Refresh refresh = Current.UpdatePreview();
            if (refresh != Refresh.None)
            {
                MapPreview.Show(Current.Preview, refresh);
            }

            GameObject props = PaperGameMap.Instance.dynamicElementsParent.gameObject;
            bool showProps = !HideProps || !Brush.Active;
            if (props.activeSelf != showProps)
            {
                props.SetActive(showProps);
                PlayerMarker.Instance.gameObject.SetActive(showProps);
            }
        }

        public override bool UpdateKeys(bool control)
        {
            if (control || !Input.GetKeyDown(KeyCode.R))
            {
                return false;
            }
            MapPreview.Shuffle();
            return true;
        }

        public override void TurnWheel(float amount)
        {
            if (Brush.Active)
            {
                Brush.Brush.Radius = Mathf.Clamp(Brush.Brush.Radius + amount * BrushWheelStep, PaintPage.MinRadius, PaintPage.MaxRadius);
            }
            else
            {
                MapPreview.SetProgress(MapPreview.Progress + amount * MapWheelStep);
            }
        }

        public override void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation)
        {
            ViewInfo mapView = ViewManager.GetViewInfo(View.MapDefault);
            position = bookOpen ? SideCameraPosition : mapView.camPosition;
            rotation = Quaternion.Euler(bookOpen ? SideCameraRotation : mapView.camRotation);
        }

        /// <summary>
        /// Loads pictures again that were saved in a paint program.
        /// </summary>
        private void CheckFiles()
        {
            if (Time.unscaledTime < nextFileCheck)
            {
                return;
            }

            nextFileCheck = Time.unscaledTime + FileCheckInterval;
            if (Current.Map.ReloadIfChanged() | Current.Glow.ReloadIfChanged())
            {
                Current.Changed(Refresh.Textures);
                EditorController.Instance.Book.Notify("Loaded the changed picture");
                EditorController.Instance.Book.Rebuild();
            }
        }
    }
}
