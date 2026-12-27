using System.Collections.Generic;
using DiskCardGame;
using InscryptionAPI.Saves;
using InscryptionRegionEditor.Regions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace InscryptionRegionEditor.Session
{
    /// <summary>
    /// A throwaway run that only exists to have a table and a map to edit regions on.
    /// It lives in memory: <see cref="SavePatches"/> keeps the game from writing it, and closing loads the real save again.
    /// </summary>
    public static class EditorSession
    {
        private const string TableScene = "Part1_Cabin";

        private static string returnScene;

        public static bool Active { get; private set; }

        /// <summary>The region on the table.</summary>
        public static RegionDocument Document { get; set; }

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

            returnScene = SceneLoader.ActiveSceneName;
            Active = true;
            Document = RegionDocument.CreateBlank();
            Document.UpdatePreview();

            SaveFile.IsAscension = true;
            AscensionSaveData.Data.activeChallenges = new List<AscensionChallenge>();
            AscensionSaveData.Data.NewRun(new List<CardInfo> { CardLoader.GetCardByName("Squirrel") });
            RunState.Run.runIntroCompleted = true;

            LoadingScreenManager.LoadScene(TableScene);
        }

        public static void Close()
        {
            if (!Active)
            {
                return;
            }

            EditorController.Instance.Stop();
            PauseMenu.pausingDisabled = false;
            AudioController.Instance.StopAllLoops();

            // Still active here, so nothing of the throwaway run can be written while the real save is loaded
            ModdedSaveManager_IsSystemDirty.SetValue(null, false);
            SaveManager.LoadFromFile();

            Document = null;
            Active = false;
            SceneLoader.Load(returnScene);
        }

        private static readonly System.Reflection.FieldInfo ModdedSaveManager_IsSystemDirty =
            HarmonyLib.AccessTools.Field(typeof(ModdedSaveManager), "isSystemDirty");

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Active && scene.name == TableScene)
            {
                new GameObject("Region Editor").AddComponent<EditorController>();
            }
        }
    }
}
