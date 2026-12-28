using DiskCardGame;
using InscryptionEditorMod.Regions;
using UnityEngine;
using UnityEngine.PostProcessing;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// The table without the map, with an even light for cards that lean towards the camera.
    /// </summary>
    public class EmptyTable
    {
        /// <summary>From the camera to the cards.</summary>
        public const float Distance = 9f;

        /// <summary>From the middle of the screen to its upper edge, at that distance.</summary>
        public const float HalfHeight = 4.68f;

        private const float LightIntensity = 0.75f;

        private static readonly Color LightColor = new Color(1f, 0.93f, 0.82f);

        // Next to the book, and in the middle of the screen when it is put away
        private static readonly Vector3 CameraPosition = new Vector3(5f, 14.6f, -7.2f);
        private static readonly Quaternion CameraRotation = Quaternion.Euler(52.5f, 0f, 0f);
        private const float BookOffset = 3.2f;

        private PostProcessingBehaviour cameraLook;
        private PostProcessingProfile usualLook;

        /// <summary>For what lies on the table. Its place is the camera's, so (0, 0, <see cref="Distance"/>) is the middle of the screen.</summary>
        public Transform Root { get; private set; }

        public static void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation)
        {
            position = CameraPosition - (bookOpen ? Vector3.zero : new Vector3(BookOffset, 0f, 0f));
            rotation = CameraRotation;
        }

        public void Create()
        {
            MapPreview.SetVisible(false);
            MapPreview.PlayAmbientLoop(null);

            // The lamp of the cabin only lights the middle
            ExplorableAreaManager cabin = Singleton<ExplorableAreaManager>.Instance;
            cabin.SetHangingLightColors(cabin.MapZoneMainLightColor, Color.black);
            SetLampShown(false);
            Singleton<CameraEffects>.Instance.SetFogEnabled(false);
            Singleton<TableVisualEffectsManager>.Instance.SetFogPlaneShown(false);
            RemoveColorFringes();

            Transform room = Singleton<ViewManager>.Instance.CameraParent.parent;
            Root = new GameObject("Editor Table").transform;
            Root.position = room == null ? CameraPosition : room.TransformPoint(CameraPosition);
            Root.rotation = CameraRotation;

            Light light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(Root, false);
            light.type = LightType.Directional;
            light.cullingMask = cabin.hangingCardsLight.cullingMask;
            light.color = LightColor;
            light.intensity = LightIntensity;
        }

        public void Clear()
        {
            Singleton<ExplorableAreaManager>.Instance.ResetHangingLightsToZoneColors(0f);
            SetLampShown(true);
            if (cameraLook != null)
            {
                cameraLook.profile = usualLook;
            }
            if (Root != null)
            {
                Object.Destroy(Root.gameObject);
            }
        }

        /// <summary>
        /// The game splits the colors at the edges of the screen, which makes the cards there hard to read.
        /// </summary>
        private void RemoveColorFringes()
        {
            // The game shares its look between scenes, so only a copy of it can be changed
            cameraLook = Singleton<CameraEffects>.Instance.GetComponent<PostProcessingBehaviour>();
            usualLook = cameraLook.profile;
            cameraLook.profile = Object.Instantiate(usualLook);
            cameraLook.profile.chromaticAberration.enabled = false;
        }

        private static void SetLampShown(bool shown)
        {
            foreach (Renderer part in Singleton<ExplorableAreaManager>.Instance.HangingLight.transform.parent.GetComponentsInChildren<Renderer>(true))
            {
                part.enabled = shown;
            }
        }
    }
}
