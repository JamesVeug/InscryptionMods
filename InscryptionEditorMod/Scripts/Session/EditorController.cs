using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using InscryptionEditorMod.Testing;
using UnityEngine;

namespace InscryptionEditorMod.Session
{
    /// <summary>
    /// Runs the editor at the table: waits until it is there, then holds the book next to it and keeps both up to date.
    /// </summary>
    public class EditorController : MonoBehaviour
    {
        private const float CameraSpeed = 6f;

        private readonly ContentsPage contentsPage = new ContentsPage();

        /// <summary>The table and the book are there.</summary>
        public bool Ready { get; private set; }

        public static EditorController Instance { get; private set; }

        public EditorBook Book { get; private set; }

        private static EditorDocument Document => EditorSession.Document;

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

            Book = EditorBook.Create();
            EditorSession.OnTable.Enter();
            ShowPages();
            if (TestBench.Result != null)
            {
                Book.Turn(Book.Pages.First(a => a is TryPage));
            }
            Ready = true;
        }

        /// <summary>
        /// Opens a menu.
        /// </summary>
        /// <param name="type">Null for the contents page.</param>
        public void Select(EditorType type)
        {
            if (type != EditorSession.Current)
            {
                EditorSession.OnTable.Leave();
                EditorSession.Current = type;
                EditorSession.OnTable.Enter();
            }
            ShowPages();
        }

        private void ShowPages()
        {
            List<BookPage> pages = new List<BookPage> { contentsPage };
            if (EditorSession.Current != null)
            {
                pages.AddRange(EditorSession.Current.Pages);
            }
            Book.SetPages(pages, pages[pages.Count > 1 ? 1 : 0]);
        }

        private void Update()
        {
            if (EditorSession.TableLost)
            {
                EditorSession.RestoreTable();
                return;
            }
            if (!Ready || TestBench.Playing)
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

            bool mouseInUse = Book.HasMouse || Book.IsTyping;
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f && !mouseInUse)
            {
                EditorSession.OnTable.TurnWheel(wheel);
                Book.Rebuild();
            }

            // A key may have closed the editor or started a test
            if (Ready && !TestBench.Playing)
            {
                EditorSession.OnTable.Update(mouseInUse);
            }
        }

        /// <summary>
        /// Clears the table for a battle. It is loaded again afterwards.
        /// </summary>
        internal void BeginTest()
        {
            LeaveTable();
            Singleton<InteractionCursor>.Instance.InteractionDisabled = false;
            Singleton<ViewManager>.Instance.Controller.LockState = ViewLockState.Unlocked;
        }

        /// <summary>
        /// Takes everything of the editor off the table, if it is there already.
        /// </summary>
        internal void LeaveTable()
        {
            if (Ready)
            {
                Ready = false;
                EditorSession.OnTable.Leave();
                Book.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Called before the table is left, while everything on it is still there.
        /// </summary>
        public void Stop()
        {
            Ready = false;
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
            else if (control && Document != null && (Input.GetKeyDown(KeyCode.Y) || Input.GetKeyDown(KeyCode.Z) && IsShiftHeld()))
            {
                Document.Redo();
                Book.Rebuild();
            }
            else if (control && Input.GetKeyDown(KeyCode.Z) && Document != null)
            {
                Document.Undo();
                Book.Rebuild();
            }
            else if (control && Input.GetKeyDown(KeyCode.S) && Document != null)
            {
                Save();
            }
            else if (EditorSession.OnTable.UpdateKeys(control))
            {
                Book.Rebuild();
            }
        }

        private static bool IsShiftHeld() => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        /// <returns>Whether it worked. If not, the book says why.</returns>
        public bool Save()
        {
            bool saved = false;
            try
            {
                Document.Save();
                Book.Notify($"Saved {Document.Name}");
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

            EditorSession.OnTable.GetCamera(Book.Open, out Vector3 position, out Quaternion rotation);
            float amount = 1f - Mathf.Exp(-CameraSpeed * Time.unscaledDeltaTime);
            Transform cameraParent = Singleton<ViewManager>.Instance.CameraParent;
            cameraParent.localPosition = Vector3.Lerp(cameraParent.localPosition, position, amount);
            cameraParent.localRotation = Quaternion.Slerp(cameraParent.localRotation, rotation, amount);
        }
    }
}
