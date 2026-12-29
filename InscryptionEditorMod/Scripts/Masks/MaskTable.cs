using DiskCardGame;
using InscryptionAPI.Masks;
using InscryptionEditorMod.Cards;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Masks
{
    /// <summary>
    /// The mask above the table, where it can be turned, or on Leshy's face.
    /// </summary>
    public class MaskTable
    {
        /// <summary>For the light of the cards. The rest of the table only has the orange lamp.</summary>
        private const string LitLayer = "CardRenderPlane";

        private const float DegreesPerPixel = 0.4f;
        private const float MaxTilt = 85f;
        private const float MinZoom = 0.5f;
        private const float MaxZoom = 2.5f;

        /// <summary>From the lowest to the highest point of the mask, on the table and next to a picture that is being drawn.</summary>
        private const float Height = 6.2f;
        private const float SmallHeight = 2.3f;

        /// <summary>The front of a mask is at -y and its top at z, and the camera looks along z.</summary>
        private static readonly Quaternion ToCamera = Quaternion.LookRotation(Vector3.up, Vector3.forward);

        // Right in front of Leshy's face. The camera turns a little to have him next to the book
        private static readonly Vector3 LeshyPosition = new Vector3(0f, 7.75f, -1.5f);
        private const float LeshyTilt = -2f;
        private const float BookOffset = 0.6f;
        private const float BookTurn = 15f;

        private readonly CardStage stage = new CardStage();
        private Transform holder;
        private GameObject model;
        private CustomMask mask;
        private MaskDocument shown;

        private bool drawing;
        private float aspect;
        private float size = 1f;
        private float turn;
        private float tilt;
        private float zoom = 1f;

        /// <summary>Leshy wears it.</summary>
        public bool Worn { get; private set; }

        public void Create()
        {
            stage.Create();
            CardStage.SetLampShown(false);
            holder = new GameObject("Mask").transform;
            holder.SetParent(stage.Root, false);
            Arrange();
        }

        public void Clear()
        {
            TakeOff();
            stage.Clear();
        }

        /// <param name="isDrawing">Makes room for the picture that is being drawn.</param>
        public void SetLayout(bool isDrawing)
        {
            float newAspect = Screen.width / (float)Screen.height;
            if (drawing != isDrawing || aspect != newAspect)
            {
                drawing = isDrawing;
                aspect = newAspect;
                Arrange();
            }
        }

        public void Show(MaskDocument document)
        {
            if (shown != document)
            {
                shown = document;
                zoom = 1f;
                SetAngles(0f, 0f);
            }
            mask = document.CreatePreview();
            if (model != null)
            {
                Object.Destroy(model);
            }
            model = Object.Instantiate(MaskShape.GetPrefab(mask.ModelType), holder);
            model.SetActive(true);
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = LayerMask.NameToLayer(LitLayer);
            }
            Center();

            // The same code as in the game puts the picture on it
            ((MaskBehaviour)model.AddComponent(mask.BehaviourType)).Initialize(mask);
            if (Worn)
            {
                ShownMask.Mask = mask;
                LeshyAnimationController.Instance.SpawnMask(mask.ID, true);
            }
        }

        #region Turning

        /// <param name="pixels">How far the mouse has moved.</param>
        public void Turn(Vector2 pixels) => SetAngles(turn - pixels.x * DegreesPerPixel, tilt + pixels.y * DegreesPerPixel);

        /// <param name="newTurn">0 is the front, 90 its left side.</param>
        /// <param name="newTilt">Above 0 it is seen from below.</param>
        public void SetAngles(float newTurn, float newTilt)
        {
            turn = Mathf.Repeat(newTurn + 180f, 360f) - 180f;
            tilt = Mathf.Clamp(newTilt, -MaxTilt, MaxTilt);
            Arrange();
        }

        public void Zoom(float amount)
        {
            zoom = Mathf.Clamp(zoom * (1f + amount * 0.1f), MinZoom, MaxZoom);
            Arrange();
        }

        /// <summary>
        /// Puts the middle of the model where it turns around, and finds out how large it is.
        /// </summary>
        private void Center()
        {
            holder.localRotation = Quaternion.identity;
            holder.localScale = Vector3.one;
            model.transform.SetParent(null, true);
            model.transform.position = Vector3.zero;
            model.transform.rotation = MaskShape.GetPrefab(mask.ModelType).transform.localRotation;

            Bounds bounds = default;
            foreach (MeshRenderer part in model.GetComponentsInChildren<MeshRenderer>())
            {
                if (bounds.size == Vector3.zero)
                {
                    bounds = part.bounds;
                }
                bounds.Encapsulate(part.bounds);
            }
            size = Mathf.Max(bounds.size.x, bounds.size.z);

            Quaternion rotation = model.transform.rotation;
            model.transform.SetParent(holder, false);
            model.transform.localRotation = ToCamera * rotation;
            model.transform.localPosition = ToCamera * -bounds.center;
            Arrange();
        }

        private void Arrange()
        {
            if (holder == null)
            {
                return;
            }

            // The picture is at the left edge of the screen, so the mask goes along with that
            Vector2 place = drawing ? new Vector2(-CardStage.HalfHeight * aspect + 2.2f, -3.3f) : new Vector2(-4.3f, 0f);
            holder.localPosition = new Vector3(place.x, place.y, CardStage.Distance);
            holder.localScale = Vector3.one * ((drawing ? SmallHeight : Height * zoom) / size);

            // Without a turn it faces the camera, also at the side of the screen, and the light comes from there
            Quaternion facing = Quaternion.FromToRotation(Vector3.forward, holder.localPosition);
            holder.localRotation = facing * Quaternion.Euler(tilt, turn, 0f);
            stage.Root.GetComponentInChildren<Light>().transform.localRotation = facing;
        }

        #endregion

        #region On Leshy

        /// <summary>
        /// Leshy puts it on, as in a fight.
        /// </summary>
        public void PutOn()
        {
            Worn = true;
            ShownMask.Mask = mask;
            holder.gameObject.SetActive(false);
            LeshyAnimationController.Instance.PutOnMask(mask.ID);
        }

        public void TakeOff()
        {
            if (!Worn)
            {
                return;
            }

            Worn = false;
            ShownMask.Mask = null;
            LeshyAnimationController leshy = LeshyAnimationController.Instance;
            Object.Destroy(leshy.CurrentMask);
            Object.Destroy(leshy.currentHeldMask);
            leshy.CurrentMask = null;
            holder.gameObject.SetActive(true);
        }

        public void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation)
        {
            if (!Worn)
            {
                CardStage.GetCamera(bookOpen, out position, out rotation);
                return;
            }
            position = LeshyPosition + new Vector3(bookOpen ? BookOffset : 0f, 0f, 0f);
            rotation = Quaternion.Euler(LeshyTilt, bookOpen ? BookTurn : 0f, 0f);
        }

        #endregion
    }
}
