using DiskCardGame;
using GBC;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// A card as Act 2 shows it, made of the game's own object, with a caption below it.
    /// </summary>
    public class PixelCardView
    {
        private const string CardPrefab = "Prefabs/GBCCardBattle/PixelSelectableCard";

        /// <summary>In Act 2, where 100 pixels are 1.</summary>
        private const float PixelHeight = 0.56f;

        /// <summary>As high as a card of the same scale.</summary>
        private const float Height = 1.9f;

        private const float CaptionTop = -Height * 0.5f - 0.03f;

        /// <summary>No light falls on it, so at full strength it is far brighter than the cards next to it.</summary>
        private const float Brightness = 0.6f;

        // The animations of a card can set its size back, so that is on an object around it
        private readonly Transform holder;
        private readonly StageCaption caption;
        private readonly PixelSelectableCard card;

        /// <summary>For when there is nothing to see.</summary>
        public bool Shown { set => holder.gameObject.SetActive(value); }

        public PixelCardView(Transform root, string title)
        {
            holder = new GameObject("Act 2 Card View").transform;
            holder.SetParent(root, false);
            caption = new StageCaption(holder, title, CaptionTop);

            Transform size = new GameObject("Size").transform;
            size.SetParent(holder, false);
            size.localScale = Vector3.one * (Height / PixelHeight);
            card = Object.Instantiate(ResourceBank.Get<GameObject>(CardPrefab), size).GetComponent<PixelSelectableCard>();
            card.transform.localPosition = Vector3.zero;

            // Only for the collection of Act 2
            card.SetNewBadgeShown(false);
            card.ShowCount(1);
            foreach (Transform part in card.GetComponentsInChildren<Transform>(true))
            {
                // In Act 2 another camera draws it
                part.gameObject.layer = holder.gameObject.layer;
            }
            foreach (SpriteRenderer part in card.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Color color = part.color;
                part.color = new Color(color.r * Brightness, color.g * Brightness, color.b * Brightness, color.a);
            }
        }

        /// <param name="width">How far it is to what lies next to it, for the caption.</param>
        public void Place(Vector3 position, float scale, float width)
        {
            holder.localPosition = position;
            holder.localScale = Vector3.one * scale;
            caption.Place(scale, width);
        }

        /// <param name="remark">A second line for the caption.</param>
        public void Show(CardInfo info, string remark = null)
        {
            card.SetInfo(CardView.WithoutTalk(CardView.WithoutMissing(info)));
            card.SetEnabled(false);
            caption.Show(remark);
        }
    }
}
