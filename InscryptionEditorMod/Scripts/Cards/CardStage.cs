using DiskCardGame;
using InscryptionEditorMod.Regions;
using UnityEngine;
using UnityEngine.PostProcessing;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// The empty table with an even light, for menus that show cards on it. Everything on it is a child of <see cref="Root"/>, and leans towards the camera so it can be read.
    /// </summary>
    public class CardStage
    {
        /// <summary>From the camera to the cards.</summary>
        public const float Distance = 9f;

        /// <summary>From the middle of the screen to its upper edge, at that distance.</summary>
        public const float HalfHeight = 4.68f;

        /// <summary>For anything else than a card that needs the light of the cards. The rest of the table only has the orange lamp.</summary>
        private const string LitLayer = "CardRenderPlane";

        private const float LightIntensity = 0.75f;

        private static readonly Color LightColor = new Color(1f, 0.93f, 0.82f);

        // Next to the book, and in the middle of the screen when it is put away
        private static readonly Vector3 CameraPosition = new Vector3(5f, 14.6f, -7.2f);
        private static readonly Vector3 CameraRotation = new Vector3(52.5f, 0f, 0f);
        private const float BookOffset = 3.2f;

        private PostProcessingBehaviour cameraLook;
        private PostProcessingProfile usualLook;

        /// <summary>Where the camera is. Its z goes away from it.</summary>
        public Transform Root { get; private set; }

        public static void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation)
        {
            position = CameraPosition - (bookOpen ? Vector3.zero : new Vector3(BookOffset, 0f, 0f));
            rotation = Quaternion.Euler(CameraRotation);
        }

        /// <param name="position">From the middle of the screen.</param>
        /// <param name="width">How far it is to the next card, for the caption.</param>
        public static void Place(CardView view, Vector2 position, float scale, float width) => view.Place(new Vector3(position.x, position.y, Distance), scale, width);

        /// <summary>
        /// Gives a model the same light as the cards.
        /// </summary>
        public static void LightLikeCards(GameObject model)
        {
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = LayerMask.NameToLayer(LitLayer);
            }
        }

        public void Create()
        {
            MapPreview.SetVisible(false);
            MapPreview.PlayAmbientLoop(null);

            // The lamp of the cabin only lights the middle, so the cards get an even light of their own
            ExplorableAreaManager cabin = Singleton<ExplorableAreaManager>.Instance;
            cabin.SetHangingLightColors(cabin.MapZoneMainLightColor, Color.black);
            Singleton<CameraEffects>.Instance.SetFogEnabled(false);
            RemoveColorFringes();
            Singleton<TableVisualEffectsManager>.Instance.SetFogPlaneShown(false);

            Root = new GameObject("Editor Cards").transform;
            Root.position = Singleton<ViewManager>.Instance.CameraParent.parent == null ? CameraPosition : Singleton<ViewManager>.Instance.CameraParent.parent.TransformPoint(CameraPosition);
            Root.rotation = Quaternion.Euler(CameraRotation);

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
        /// The lamp hangs in front of the upper half of the screen.
        /// </summary>
        public static void SetLampShown(bool shown)
        {
            foreach (Renderer part in Singleton<ExplorableAreaManager>.Instance.HangingLight.transform.parent.GetComponentsInChildren<Renderer>(true))
            {
                part.enabled = shown;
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
    }
}
