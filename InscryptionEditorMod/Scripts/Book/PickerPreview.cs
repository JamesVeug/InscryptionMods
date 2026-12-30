using System;
using System.Linq;
using UnityEngine;

namespace InscryptionEditorMod.Book
{
    /// <summary>
    /// A model with a front, which stays in sight.
    /// </summary>
    public class PreviewModel
    {
        public readonly GameObject Prefab;

        /// <summary>Turns the front to someone who looks along z.</summary>
        public readonly Quaternion ToCamera;

        /// <param name="prefab">Null for a model that is missing.</param>
        public PreviewModel(GameObject prefab, Quaternion toCamera)
        {
            Prefab = prefab;
            ToCamera = toCamera;
        }
    }

    /// <summary>
    /// Shows the option under the mouse: pictures flat on the page, props as a turning model. One with a front only turns a little to both sides.
    /// </summary>
    public class PickerPreview : MonoBehaviour
    {
        public const float Size = 6f;

        private const float Margin = 0.4f;
        private const float TurnSpeed = 40f;
        private const float Tilt = -15f;

        /// <summary>How far a model with a front turns, in degrees, and how long it takes to be back.</summary>
        private const float SwayAngle = 35f;
        private const float SwayTime = 5f;

        /// <summary>The one that shows the book.</summary>
        public Camera Camera { get; set; }

        private GameObject shown;
        private bool turning;
        private bool swaying;
        private float started;

        public void SetPosition(Vector2 center)
        {
            transform.localPosition = PageSurface.ToLocal(center, 0.05f);
        }

        public void Show(object content)
        {
            Clear();
            switch (content)
            {
                case Texture2D texture:
                    ShowPicture(texture, new Rect(0, 0, texture.width, texture.height));
                    break;
                case Sprite sprite:
                    ShowPicture(sprite.texture, sprite.rect);
                    break;
                case GameObject prefab:
                    ShowModel(prefab, Quaternion.identity, a => a.magnitude);
                    turning = true;
                    break;
                case PreviewModel model when model.Prefab != null:
                    ShowModel(model.Prefab, model.ToCamera, a => Mathf.Max(a.x, a.y));
                    swaying = true;
                    started = Time.unscaledTime;
                    break;
            }
        }

        public void Clear()
        {
            Destroy(shown);
            shown = null;
            transform.localRotation = Quaternion.identity;
            turning = false;
            swaying = false;
        }

        private void ShowPicture(Texture2D texture, Rect rect)
        {
            shown = new GameObject("Picture") { layer = GetLayer() };
            shown.transform.SetParent(transform, false);
            SpriteRenderer spriteRenderer = shown.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            spriteRenderer.sortingOrder = 4;
            Vector2 size = spriteRenderer.sprite.bounds.size;
            shown.transform.localScale = Vector3.one * ((Size - Margin) / Mathf.Max(size.x, size.y));
        }

        /// <param name="getSize">What has to fit in the frame, of the size of the model.</param>
        private void ShowModel(GameObject prefab, Quaternion rotation, Func<Vector3, float> getSize)
        {
            // Made inactive, so its scripts never start before they are removed
            GameObject inactive = new GameObject("Model");
            inactive.SetActive(false);
            GameObject model = Instantiate(prefab, inactive.transform);
            model.SetActive(true);
            foreach (MonoBehaviour script in model.GetComponentsInChildren<MonoBehaviour>(true))
            {
                DestroyImmediate(script);
            }
            foreach (Transform child in model.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = GetLayer();
            }

            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = rotation * model.transform.localRotation;
            inactive.SetActive(true);
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer part in renderers.Skip(1))
                {
                    bounds.Encapsulate(part.bounds);
                }
                model.transform.position -= bounds.center;
                inactive.transform.localScale = Vector3.one * ((Size - Margin * 3f) / Mathf.Max(getSize(bounds.size), 0.001f));
            }

            // In front of the paper by its own size, so no part of it is inside the book. Towards the camera, so it stays in the middle of the frame
            inactive.transform.SetParent(transform, false);
            Vector3 toCamera = transform.InverseTransformPoint(Camera.transform.position);
            inactive.transform.localPosition = toCamera * (Size * 0.5f / -toCamera.z);
            inactive.transform.localRotation = Quaternion.Euler(Tilt, 0f, 0f);
            shown = inactive;
        }

        private void Update()
        {
            if (shown == null)
            {
                return;
            }
            if (turning)
            {
                shown.transform.Rotate(0f, TurnSpeed * Time.unscaledDeltaTime, 0f, Space.Self);
            }
            else if (swaying)
            {
                float angle = Mathf.Sin((Time.unscaledTime - started) / SwayTime * 2f * Mathf.PI) * SwayAngle;
                shown.transform.localRotation = Quaternion.Euler(Tilt, 0f, 0f) * Quaternion.Euler(0f, angle, 0f);
            }
        }

        private static int GetLayer() => LayerMask.NameToLayer("RuleBook");
    }
}
