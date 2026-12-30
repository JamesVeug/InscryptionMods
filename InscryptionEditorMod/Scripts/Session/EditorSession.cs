using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Saves;
using InscryptionEditorMod.Bosses;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Encounters;
using InscryptionEditorMod.Items;
using InscryptionEditorMod.Masks;
using InscryptionEditorMod.Regions;
using InscryptionEditorMod.Sigils;
using InscryptionEditorMod.StarterDecks;
using InscryptionEditorMod.Testing;
using InscryptionEditorMod.Tribes;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InscryptionEditorMod.Session
{
    /// <summary>
    /// A throwaway run that only exists to have a table to edit on.
    /// It lives in memory: <see cref="SavePatches"/> keeps the game from writing it, and closing loads the real save again.
    /// </summary>
    public static class EditorSession
    {
        private const string TableScene = "Part1_Cabin";

        private static readonly System.Reflection.FieldInfo ModdedSaveManager_IsSystemDirty =
            HarmonyLib.AccessTools.Field(typeof(ModdedSaveManager), "isSystemDirty");

        private static string returnScene;
        private static bool loadingTable;

        public static bool Active { get; private set; }

        /// <summary>Something else than the editor wanted to leave the table, see <see cref="KeepTable"/>.</summary>
        internal static bool TableLost { get; private set; }

        /// <summary>Every menu, in the order of the contents page.</summary>
        public static IReadOnlyList<EditorType> Types { get; private set; } = new List<EditorType>();

        /// <summary>The menu that is open, or null for the contents page.</summary>
        public static EditorType Current { get; internal set; }

        /// <summary>What the table shows. The first menu's document is behind the contents page.</summary>
        public static EditorType OnTable => Current ?? Types[0];

        /// <summary>What is being edited. Null on the contents page.</summary>
        public static EditorDocument Document => Current?.Document;

        /// <summary>The region on the table while the editor has one. During a test it is the game's own.</summary>
        internal static RegionData TableRegion => Active && !TestBench.Playing ? OnTable.TableRegion ?? Types[0].TableRegion : null;

        internal static void Initialize()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        public static void Open()
        {
            if (Active)
            {
                return;
            }

            // What the game does before it loads a run. It has to come first, because the API may have something to save here
            SaveManager.LoadFromFile();

            TestBench.Reset();
            returnScene = SceneLoader.ActiveSceneName;
            Active = true;
            TableLost = false;
            Types = new List<EditorType> { new RegionEditor(), new CardEditor(), new SigilEditor(), new TribeEditor(), new StarterDeckEditor(), new EncounterEditor(), new ItemEditor(), new MaskEditor(), new BossEditor() };
            Types[0].CreateNew();
            LoadTable();
        }

        /// <summary>
        /// Loads the table with nothing on it but the map. What is being edited stays open.
        /// </summary>
        internal static void LoadTable()
        {
            SaveFile.IsAscension = true;
            AscensionSaveData.Data.activeChallenges = new List<AscensionChallenge>();
            AscensionSaveData.Data.NewRun(new List<CardInfo> { CardLoader.GetCardByName("Squirrel") });
            RunState.Run.consumables.Clear();
            RunState.Run.runIntroCompleted = true;

            loadingTable = true;
            LoadingScreenManager.LoadScene(TableScene);
            loadingTable = false;
        }

        /// <summary>
        /// Other mods can start or load a run from anywhere, like the Debug Menu with F9 and F5. That would take the table away under the editor, with everything that is not saved.
        /// So the editor stays, and gets a new table when the other mod is done.
        /// </summary>
        /// <returns>Whether the other scene should not be loaded.</returns>
        internal static bool KeepTable()
        {
            if (!Active || loadingTable)
            {
                return false;
            }
            TableLost = true;
            StopGameFlow();
            return true;
        }

        /// <summary>
        /// Goes back to the editor after <see cref="KeepTable"/>, also from a test.
        /// </summary>
        internal static void RestoreTable()
        {
            TableLost = false;
            Plugin.Log.LogInfo("Another mod wanted to load a run. Went back to the editor instead");
            if (TestBench.Playing)
            {
                TestBench.Stop();
                return;
            }
            EditorController.Instance.LeaveTable();
            LoadTable();
        }

        public static void Close()
        {
            if (!Active)
            {
                return;
            }

            EditorController.Instance.Stop();

            StopGameFlow();
            PauseMenu.pausingDisabled = false;
            AudioController.Instance.StopAllLoops();

            foreach (EditorType type in Types)
            {
                type.Close();
            }

            // Still active here, so nothing of the throwaway run can be written while the real save is loaded
            ModdedNumbers numbers = new ModdedNumbers();
            ModdedSaveManager_IsSystemDirty.SetValue(null, false);
            SaveManager.LoadFromFile();
            ModdedSaveManager_IsSystemDirty.SetValue(null, numbers.Restore());

            Current = null;
            Types = new List<EditorType>();
            Active = false;
            SceneLoader.Load(returnScene);
        }

        /// <summary>
        /// It would look for the map of the next run or of the one in the real save, until the table is gone.
        /// </summary>
        private static void StopGameFlow()
        {
            // Not there on the loading screen
            if (Singleton<GameFlowManager>.Instance != null)
            {
                Singleton<GameFlowManager>.Instance.enabled = false;
            }
        }

        /// <summary>
        /// The names of everything that has changes that are not saved, in any menu.
        /// </summary>
        public static List<string> GetUnsaved()
        {
            return Types.Where(a => a.IsOpen && a.Document.HasUnsavedChanges).Select(a => a.Document.Name).ToList();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Active && scene.name == TableScene)
            {
                new GameObject("Editor").AddComponent<EditorController>();
            }
        }
    }
}
