using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Cards;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// A totem with the sigil on its bottom, made of the game's own pieces, with a caption below it.
    /// </summary>
    internal class SigilTotemView
    {
        private const string Pieces = "Prefabs/Items/TotemPieces/";

        /// <summary>The one that every player has first.</summary>
        private const string TopPrefab = Pieces + "TotemTop_Squirrel";

        private const string BottomPrefab = Pieces + "TotemBottom_CardGainAbility";

        /// <summary>Where the game puts the top.</summary>
        private const float TopHeight = 1.15f;

        private const float CaptionGap = 0.03f;

        // The icon and the face are at the back of the pieces, and the game turns the whole totem
        private static readonly Quaternion Rotation = Quaternion.Euler(0f, 180f, 0f);

        private readonly Transform holder;
        private readonly Transform body;
        private readonly Transform below;
        private readonly StageCaption caption;
        private readonly CompositeTotemPiece bottom;

        /// <summary>Of the pieces, in their own size.</summary>
        private readonly Bounds bounds;

        /// <summary>Only what is an icon on a card can be on a totem.</summary>
        public bool Shown { set => holder.gameObject.SetActive(value); }

        public SigilTotemView(Transform root, string title)
        {
            body = new GameObject("Totem").transform;
            CompositeTotemPiece top = AddPiece(TopPrefab, TopHeight);
            bottom = AddPiece(BottomPrefab, 0f);
            CardStage.LightLikeCards(body.gameObject);

            // That light comes from the camera, so the icon would shine
            bottom.emissiveRenderer.material.SetFloat("_Glossiness", 0f);

            bounds = bottom.GetComponentInChildren<Renderer>().bounds;
            foreach (Renderer part in new[] { top, bottom }.SelectMany(a => a.GetComponentsInChildren<Renderer>()))
            {
                bounds.Encapsulate(part.bounds);
            }

            holder = new GameObject("Totem View").transform;
            holder.SetParent(root, false);
            body.SetParent(holder, false);
            body.localRotation = Rotation;
            below = new GameObject("Below").transform;
            below.SetParent(holder, false);
            caption = new StageCaption(below, title, -CaptionGap);
        }

        private CompositeTotemPiece AddPiece(string prefab, float height)
        {
            CompositeTotemPiece piece = Object.Instantiate(ResourceBank.Get<GameObject>(prefab), body).GetComponent<CompositeTotemPiece>();

            // Its animations can set its position back
            piece.Anim.enabled = false;
            piece.transform.localPosition = new Vector3(0f, height, 0f);
            return piece;
        }

        /// <param name="position">Of the middle.</param>
        /// <param name="captionScale">Of the cards next to it, so the words are as large.</param>
        /// <param name="width">How far it is to what lies next to it, for the caption.</param>
        public void Place(Vector3 position, float height, float captionScale, float width)
        {
            float scale = height / bounds.size.y;
            holder.localPosition = position;
            body.localScale = Vector3.one * scale;
            body.localPosition = Rotation * -bounds.center * scale;
            below.localPosition = new Vector3(0f, -height * 0.5f, 0f);
            below.localScale = Vector3.one * captionScale;
            caption.Place(captionScale, width);
        }

        /// <param name="remark">A second line for the caption.</param>
        public void Show(Ability ability, string remark = null)
        {
            bottom.SetData(new TotemBottomData(ability) { effect = TotemEffect.CardGainAbility });

            // A click would open the rulebook
            bottom.SetIconInteractable(false);
            caption.Show(remark);
        }
    }
}
