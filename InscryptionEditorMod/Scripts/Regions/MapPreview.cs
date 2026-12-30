using System;
using System.Collections.Generic;
using DiskCardGame;
using InscryptionAPI.Encounters;
using InscryptionEditorMod.Editing;
using UnityEngine;
using Random = UnityEngine.Random;

namespace InscryptionEditorMod.Regions
{
    /// <summary>
    /// Shows a region on the table without playing the animations the game has for it.
    /// </summary>
    public static class MapPreview
    {
        public const int MaxSeed = 99999;

        private const int AmbientSource = 4;
        private const float AmbientVolume = 0.125f;

        private static PaperGameMap Map => PaperGameMap.Instance;

        /// <summary>
        /// Decides the path, and the places and sizes of the props. Only for this preview: every run makes its own map.
        /// </summary>
        public static int Seed { get; private set; } = Random.Range(0, MaxSeed + 1);

        /// <summary>How far along the path the visible part of the map starts.</summary>
        public static float Progress { get; private set; }

        public static float MaxProgress => Mathf.Max(0f, RunState.Run.map.EndNode.position.y - RunState.Run.map.RootNode.position.y - 0.4f);

        public static void Show(RegionData region, Refresh refresh)
        {
            if ((refresh & Refresh.Textures) != 0)
            {
                Map.UpdateTextures();
            }
            if ((refresh & Refresh.Look) != 0)
            {
                ShowLook(region);
            }
            if ((refresh & Refresh.Particles) != 0)
            {
                Map.ClearRegionParticles(true);
                Map.SpawnParticles();
            }
            if ((refresh & Refresh.Scenery) != 0)
            {
                SpawnMap();
            }
            if ((refresh & Refresh.Sound) != 0)
            {
                PlayAmbientLoop(region.ambientLoopId);
            }
        }

        /// <summary>
        /// Another path with other places for the props, like the next run would have.
        /// </summary>
        public static void Shuffle() => SetSeed(Random.Range(0, MaxSeed + 1));

        /// <summary>
        /// The same seed always gives the same map, as long as the region stays the same.
        /// </summary>
        public static void SetSeed(int seed)
        {
            Seed = Mathf.Clamp(seed, 0, MaxSeed);

            PickBoss(RunState.CurrentMapRegion, Seed);
            Random.State state = Random.state;
            Random.InitState(Seed);
            RunState.Run.GenerateMapDataForCurrentRegion();
            Random.state = state;

            Progress = Mathf.Min(Progress, MaxProgress);
            SpawnMap();
        }

        /// <summary>
        /// The API picks the bosses when a run starts. A region that the run gets later would have the boss of the one before it.
        /// </summary>
        public static void PickBoss(RegionData region, int seed)
        {
            if (region.bosses == null || region.bosses.Count == 0)
            {
                return;
            }
            List<Opponent.Type> bosses = OpponentManager.RunStateOpponents;
            while (bosses.Count <= RunState.CurrentRegionTier)
            {
                bosses.Add(Opponent.Type.ProspectorBoss);
            }
            bosses[RunState.CurrentRegionTier] = region.bosses[seed % region.bosses.Count];
            OpponentManager.RunStateOpponents = bosses;
        }

        public static void SetProgress(float progress)
        {
            Progress = Mathf.Clamp(progress, 0f, MaxProgress);
            SpawnMap();
        }

        /// <summary>
        /// Clears the map off the table, or puts it back. The game's own way takes seconds, and rolls it up.
        /// </summary>
        public static void SetVisible(bool visible)
        {
            Map.scrollRenderer.enabled = visible;
            Map.dynamicElementsParent.gameObject.SetActive(visible);
            PlayerMarker.Instance.gameObject.SetActive(visible);
            if (!visible)
            {
                Map.ClearRegionParticles(true);
            }
        }

        public static void PlayAmbientLoop(string loopId)
        {
            if (string.IsNullOrEmpty(loopId))
            {
                AudioController.Instance.StopLoop(AmbientSource);
                return;
            }

            AudioController.Instance.SetLoopAndPlay(loopId, AmbientSource);
            AudioController.Instance.SetLoopVolumeImmediate(AmbientVolume, AmbientSource);
        }

        /// <summary>
        /// The light and the air of a region.
        /// </summary>
        public static void ShowLook(RegionData region)
        {
            Singleton<ExplorableAreaManager>.Instance.SetHangingLightColors(region.boardLightColor, region.cardsLightColor);

            CameraEffects camera = Singleton<CameraEffects>.Instance;
            TableVisualEffectsManager table = Singleton<TableVisualEffectsManager>.Instance;
            camera.SetFogEnabled(region.fogEnabled);
            table.SetFogPlaneShown(region.fogEnabled);
            if (region.fogEnabled)
            {
                camera.SetFogProfile(region.fogProfile);
                camera.SetFogAlpha(region.fogAlpha);
            }

            bool dust = !region.dustParticlesDisabled;
            if (table.dustParticles.gameObject.activeSelf != dust)
            {
                table.SetDustParticlesActive(dust);
            }
        }

        private static void SpawnMap()
        {
            Map.mapProgress = RunState.Run.map.RootNode.position.y - 0.05f + Progress;

            // The game picks some props and heights with Unity's own randomness. With the same seed every time, a slider only moves what it is for
            Random.State state = Random.state;
            Random.InitState(Seed);
            Map.GenerateMap();
            Random.state = state;

            Map.DataReader.ShowMapSection(new Vector2(0f, 1f));
            Map.DataReader.OnMapUnrollEnd();
            Singleton<MapNodeManager>.Instance.SetAllNodesInteractable(false);
        }
    }
}
