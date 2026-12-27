using System.Linq;
using UnityEngine;

namespace InscryptionRegionEditor.Book
{
    /// <summary>
    /// Shows the option under the mouse: pictures flat on the page, props as a turning model.
    /// </summary>
    public class PickerPreview : MonoBehaviour
    {
        public const float Size = 6f;

        private const float Margin = 0.4f;
        private const float TurnSpeed = 40f;

        private GameObject shown;
        private bool turning;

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
                    ShowModel(prefab);
                    break;
            }
        }

        public void Clear()
        {
            Destroy(shown);
            shown = null;
            transform.localRotation = Quaternion.identity;
            turning = false;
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

        private void ShowModel(GameObject prefab)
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
                inactive.transform.localScale = Vector3.one * ((Size - Margin * 3f) / Mathf.Max(bounds.size.magnitude, 0.001f));
            }

            // In front of the paper by its own size, so no part of it is inside the book
            inactive.transform.SetParent(transform, false);
            inactive.transform.localPosition = new Vector3(0f, 0f, -Size * 0.5f);
            inactive.transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);
            shown = inactive;
            turning = true;
        }

        private void Update()
        {
            if (turning && shown != null)
            {
                shown.transform.Rotate(0f, TurnSpeed * Time.unscaledDeltaTime, 0f, Space.Self);
            }
        }

        private static int GetLayer() => LayerMask.NameToLayer("RuleBook");
    }
}
