using System.Linq;
using DiskCardGame;
using InscryptionAPI.Totems;
using InscryptionEditorMod.Cards;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Tribes
{
    /// <summary>
    /// The totem top that the API makes for a tribe, with a caption below it.
    /// </summary>
    public class TotemTopView
    {
        /// <summary>As high as a card of the same scale.</summary>
        private const float Height = 1.9f;

        private const float CaptionTop = -Height * 0.5f - 0.03f;

        // The icon is at the back of the model. It faces the camera, so its shape is not skewed; away from the middle of the screen the sides are seen too
        private static readonly Quaternion Rotation = Quaternion.Euler(0f, 180f, 0f);

        // The animations of the top can set its position back, so that is on an object around it
        private readonly Transform holder;
        private readonly StageCaption caption;
        private readonly CompositeTotemPiece top;

        /// <summary>What the API shows for a tribe without an icon.</summary>
        private readonly Texture noIcon;

        public TotemTopView(Transform root, string title)
        {
            holder = new GameObject("Totem View").transform;
            holder.SetParent(root, false);
            caption = new StageCaption(holder, title, CaptionTop);

            GameObject prefab = TotemManager.DefaultTotemTop?.Prefab;
            if (prefab == null)
            {
                // The settings of the API can turn its totem tops off
                holder.gameObject.SetActive(false);
                return;
            }

            // This finds the place of the icon. The tribe may not be in the game yet, so it can't give its icon here
            top = Object.Instantiate(prefab).GetComponent<CompositeTotemPiece>();
            top.SetData(new TotemTopData(Tribe.None));
            noIcon = top.emissiveRenderer.material.mainTexture;
            top.Anim.enabled = false;

            // That light comes from the camera, so the icon would shine and hardly be darker than the stone, as it is in the game
            CardStage.LightLikeCards(top.gameObject);
            top.emissiveRenderer.material.SetFloat("_Glossiness", 0f);

            // The icon comes in the middle and the rest of the model behind it, where it does not cover the caption
            float scale = Height / top.GetComponentsInChildren<Renderer>().Max(a => a.bounds.size.y);
            Vector3 middle = top.emissiveRenderer.bounds.center;
            top.transform.SetParent(holder, false);
            top.transform.localScale *= scale;
            top.transform.localRotation = Rotation;
            top.transform.localPosition = Rotation * -middle * scale;
        }

        /// <param name="width">How far it is to what lies next to it, for the caption.</param>
        public void Place(Vector3 position, float scale, float width)
        {
            holder.localPosition = position;
            holder.localScale = Vector3.one * scale;
            caption.Place(scale, width);
        }

        /// <param name="icon">Null for a tribe without one.</param>
        /// <param name="remark">A second line for the caption.</param>
        public void Show(Texture icon, string remark = null)
        {
            if (top != null)
            {
                top.emissiveRenderer.material.mainTexture = icon != null ? icon : noIcon;
                caption.Show(remark);
            }
        }
    }
}
