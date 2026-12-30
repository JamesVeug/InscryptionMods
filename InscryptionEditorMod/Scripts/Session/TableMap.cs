using DiskCardGame;
using UnityEngine;

namespace InscryptionEditorMod.Session
{
    /// <summary>
    /// The map of the throwaway run. It is only in the way of the menus, and its region gives a test its light.
    /// </summary>
    public static class TableMap
    {
        private const int AmbientSource = 4;

        /// <summary>
        /// Clears the map off the table, or puts it back. The game's own way takes seconds, and rolls it up.
        /// </summary>
        public static void SetVisible(bool visible)
        {
            PaperGameMap map = PaperGameMap.Instance;
            map.scrollRenderer.enabled = visible;
            map.dynamicElementsParent.gameObject.SetActive(visible);
            PlayerMarker.Instance.gameObject.SetActive(visible);
            if (!visible)
            {
                map.ClearRegionParticles(true);
            }
        }

        public static void StopAmbientLoop() => AudioController.Instance.StopLoop(AmbientSource);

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
    }
}
