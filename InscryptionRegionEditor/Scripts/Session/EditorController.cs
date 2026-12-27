using System;
using System.Collections;
using System.Collections.Generic;
using DiskCardGame;
using InscryptionRegionEditor.Book;
using InscryptionRegionEditor.Painting;
using InscryptionRegionEditor.Pages;
using InscryptionRegionEditor.Regions;
using UnityEngine;

namespace InscryptionRegionEditor.Session
{
    /// <summary>
    /// Runs the editor at the table: waits for the map, then holds the book next to it and keeps both up to date.
    /// </summary>
    public class EditorController : MonoBehaviour
    {
        private const float FileCheckInterval = 1f;
        private const float CameraSpeed = 6f;
        private const float BrushWheelStep = 0.05f;
        private const float MapWheelStep = 0.12f;

        // Next to the book, and with the whole table to itself
        private static readonly Vector3 SideCameraPosition = new Vector3(5f, 14.6f, -7.2f);
        private static readonly Vector3 SideCameraRotation = new Vector3(52.5f, 0f, 0f);

        private float nextFileCheck;

        /// <summary>The map has been unrolled and the book is there.</summary>
        public bool Ready { get; private set; }

        public static EditorController Instance { get; private set; }

        public EditorBook Book { get; private set; }
        public MapBrush Brush { get; private set; }

        /// <summary>Clears the props and the path off the map while painting, to see all of it.</summary>
        public bool HideProps { get; set; }

        private static RegionDocument Document => EditorSession.Document;

        private void Awake()
        {
            Instance = this;
            PauseMenu.pausingDisabled = true;
        }

        private IEnumerator Start()
        {
            yield return new WaitUntil(() => Singleton<GameMap>.Instance != null && Singleton<GameMap>.Instance.FullyUnrolled
                && Singleton<ViewManager>.Instance.Controller.LockState == ViewLockState.Unlocked);

            Singleton<ViewManager>.Instance.Controller.LockState = ViewLockState.Locked;
            Singleton<InteractionCursor>.Instance.InteractionDisabled = true;

            Brush = MapBrush.Create();
            Book = EditorBook.Create(new List<BookPage>
            {
                new RegionPage(),
                new MapPage(),
                new PaintPage(),
                new LookPage(),
                new PropsPage(),
                new ImportPage(),
                new FightsPage(),
                new CardsPage(),
                new DialoguePage()
            });
            Show(Document);
            Ready = true;
        }

        /// <summary>
        /// Puts another region on the table.
        /// </summary>
        public void Show(RegionDocument document)
        {
            EditorSession.Document = document;
            document.RefreshAll();
            document.UpdatePreview();

            // The end of the path belongs to one of the region's bosses
            MapPreview.SetSeed(MapPreview.Seed);
            MapPreview.Show(document.Preview, Refresh.Everything & ~Refresh.Scenery);
            Book.Rebuild();
        }

        private void Update()
        {
            if (!Ready)
            {
                return;
            }

            if (!Singleton<InteractionCursor>.Instance.InteractionDisabled)
            {
                Singleton<InteractionCursor>.Instance.InteractionDisabled = true;
            }

            if (!Book.IsTyping)
            {
                UpdateKeys();
            }

            Brush.UpdateBrush(Document, Book.HasMouse || Book.IsTyping, Camera.main.ScreenPointToRay(Input.mousePosition));
            UpdateWheel();
            CheckFiles();

            Document.Map.Upload();
            Document.Glow.Upload();
            Refresh refresh = Document.UpdatePreview();
            if (refresh != Refresh.None)
            {
                MapPreview.Show(Document.Preview, refresh);
            }

            GameObject props = PaperGameMap.Instance.dynamicElementsParent.gameObject;
            bool showProps = !HideProps || !Brush.Active;
            if (props.activeSelf != showProps)
            {
                props.SetActive(showProps);
                PlayerMarker.Instance.gameObject.SetActive(showProps);
            }
        }

        /// <summary>
        /// Called before the table is left, while the region is still there.
        /// </summary>
        public void Stop()
        {
            Book.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        private void UpdateKeys()
        {
            bool control = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                Book.Open = !Book.Open;
            }
            else if (control && Input.GetKeyDown(KeyCode.Z))
            {
                Document.Undo();
                Book.Rebuild();
            }
            else if (!control && Input.GetKeyDown(KeyCode.R))
            {
                MapPreview.Shuffle();
                Book.Rebuild();
            }
            else if (control && Input.GetKeyDown(KeyCode.S))
            {
                Save();
            }
        }

        private void UpdateWheel()
        {
            float wheel = Input.mouseScrollDelta.y;
            if (wheel == 0f || Book.HasMouse || Book.IsTyping)
            {
                return;
            }

            if (Brush.Active)
            {
                Brush.Brush.Radius = Mathf.Clamp(Brush.Brush.Radius + wheel * BrushWheelStep, PaintPage.MinRadius, PaintPage.MaxRadius);
            }
            else
            {
                MapPreview.SetProgress(MapPreview.Progress + wheel * MapWheelStep);
            }
            Book.Rebuild();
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
            if (Document.Map.ReloadIfChanged() | Document.Glow.ReloadIfChanged())
            {
                Document.Changed(Refresh.Textures);
                Book.Notify("Loaded the changed picture");
                Book.Rebuild();
            }
        }

        /// <returns>Whether it worked. If not, the book says why.</returns>
        public bool Save()
        {
            bool saved = false;
            try
            {
                Document.Save();
                Book.Notify($"Saved {Document.Info.name}");
                saved = true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                Book.Notify("Could not save: " + e.Message);
            }
            Book.Rebuild();
            return saved;
        }

        private void LateUpdate()
        {
            if (!Ready)
            {
                return;
            }

            ViewInfo mapView = ViewManager.GetViewInfo(View.MapDefault);
            Vector3 position = Book.Open ? SideCameraPosition : mapView.camPosition;
            Quaternion rotation = Quaternion.Euler(Book.Open ? SideCameraRotation : mapView.camRotation);

            float amount = 1f - Mathf.Exp(-CameraSpeed * Time.unscaledDeltaTime);
            Transform cameraParent = Singleton<ViewManager>.Instance.CameraParent;
            cameraParent.localPosition = Vector3.Lerp(cameraParent.localPosition, position, amount);
            cameraParent.localRotation = Quaternion.Slerp(cameraParent.localRotation, rotation, amount);
        }
    }
}
