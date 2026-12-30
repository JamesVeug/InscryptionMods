using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// One card on the table, with a caption below it.
    /// </summary>
    public class CardView
    {
        private const string CardPrefab = "Prefabs/Cards/SelectableCard";

        // Half the height of a card, and a little space
        private const float CaptionTop = -0.98f;

        private const float CardHeight = 1.9f;

        // Less than this is the edge of a glow
        private const float MinGlow = 0.2f;

        // The animations of a card can set its position and size back, so those are on an object around it
        private readonly Transform holder;
        private readonly StageCaption caption;

        private Card card;
        private string styles;
        private GameObject portrait;

        /// <summary>It is made of another object, over the whole side of the board. Here it is as high as any card, but wider.</summary>
        public bool IsGiant { get; private set; }

        /// <summary>What the card looks like now, without the light on the table. Null before it is shown.</summary>
        public Texture Picture => card == null ? null : card.StatsLayer.Material.mainTexture;

        /// <summary>For places that are not needed now.</summary>
        public bool Shown { set => holder.gameObject.SetActive(value); }

        /// <param name="title">Null for no caption.</param>
        public CardView(Transform root, string title)
        {
            holder = new GameObject("Card View").transform;
            holder.SetParent(root, false);
            if (title != null)
            {
                caption = new StageCaption(holder, title, CaptionTop);
            }
        }

        /// <param name="width">How far it is to the next card, for the caption.</param>
        public void Place(Vector3 position, float scale, float width)
        {
            holder.localPosition = position;
            holder.localScale = Vector3.one * scale;
            caption?.Place(scale, width);
        }

        /// <param name="remark">A second line for the caption.</param>
        /// <param name="adjust">Changes how it is drawn, before its styles do.</param>
        public void Show(CardInfo info, string remark = null, Action<CardRenderInfo> adjust = null)
        {
            info = WithFaceForPaper(WithoutMissing(info));

            // Most styles never take back what they did to a card, so other styles need a new one
            string newStyles = string.Join(",", info.appearanceBehaviour);
            bool giant = info.HasTrait(Trait.Giant);

            // Neither does the game expect a card that talks to get another face
            if (card == null || styles != newStyles || IsGiant != giant || portrait != info.AnimatedPortrait)
            {
                IsGiant = giant;
                Spawn();
                styles = newStyles;
                portrait = info.AnimatedPortrait;
            }

            card.ClearAppearanceBehaviours();
            CardRenderInfo renderInfo = card.RenderInfo;
            renderInfo.forceEmissivePortrait = false;
            renderInfo.portraitOverride = null;
            renderInfo.hidePortrait = false;
            adjust?.Invoke(renderInfo);
            card.SetInfo(info);

            caption?.Show(remark);
        }

        /// <summary>
        /// A card of P03 that talks has a face for the screens of Act 3. The game looks for it on a card of paper too, and fails.
        /// </summary>
        private static CardInfo WithFaceForPaper(CardInfo info)
        {
            if (!info.appearanceBehaviour.Contains(CardAppearanceBehaviour.Appearance.DynamicPortrait) || info.AnimatedPortrait == null)
            {
                return info;
            }
            CardInfo card = WithoutTalk(info);
            card.appearanceBehaviour = info.appearanceBehaviour.Where(a => a != CardAppearanceBehaviour.Appearance.DynamicPortrait)
                .Append(CardAppearanceBehaviour.Appearance.AnimatedPortrait).Distinct().ToList();
            return card;
        }

        /// <summary>
        /// The card without what comes from mods that are not installed: the game throws on the first name it does not know, and shows nothing.
        /// </summary>
        public static CardInfo WithoutMissing(CardInfo info)
        {
            List<Ability> abilities = info.abilities.FindAll(a => AbilityManager.AllAbilities.Exists(b => b.Id == a && b.Info != null));
            List<SpecialTriggeredAbility> specials = info.specialAbilities.FindAll(a =>
                SpecialTriggeredAbilityManager.AllSpecialTriggers.Exists(b => b.Id == a && b.AbilityBehaviour != null));
            List<CardAppearanceBehaviour.Appearance> styles = info.appearanceBehaviour.FindAll(a =>
                CardAppearanceBehaviourManager.AllAppearances.Exists(b => b.Id == a && b.AppearanceBehaviour != null));
            bool isStatKnown = info.specialStatIcon == SpecialStatIcon.None || StatIconManager.AllStatIcons.Exists(a => a.Id == info.specialStatIcon && a.Info != null);
            if (isStatKnown && abilities.Count == info.abilities.Count && specials.Count == info.specialAbilities.Count && styles.Count == info.appearanceBehaviour.Count)
            {
                return info;
            }

            CardInfo card = (CardInfo)info.Clone();
            card.Mods = info.Mods;
            card.abilities = abilities;
            card.specialAbilities = specials;
            card.appearanceBehaviour = styles;
            card.specialStatIcon = isStatKnown ? info.specialStatIcon : SpecialStatIcon.None;
            return card;
        }

        /// <summary>
        /// A copy of the card that does not talk, for a place where the game finds no face for it.
        /// </summary>
        public static CardInfo WithoutTalk(CardInfo info)
        {
            // Never destroy this one: a clone of the game still shares its object with the original
            CardInfo card = (CardInfo)info.Clone();
            card.Mods = info.Mods;
            card.specialAbilities = info.specialAbilities.Where(a => !MakesTalk(a)).ToList();
            return card;
        }

        public static bool IsTalking(CardInfo card) => card.specialAbilities.Exists(MakesTalk);

        // The game's own cards have a chooser that adds the voice
        private static bool MakesTalk(SpecialTriggeredAbility ability) => ability == SpecialTriggeredAbility.TalkingCardChooser
            || typeof(TalkingCard).IsAssignableFrom(SpecialTriggeredAbilityManager.AllSpecialTriggers.Find(a => a.Id == ability)?.AbilityBehaviour);

        /// <summary>
        /// Shows the card face down, like one that is still to be chosen.
        /// </summary>
        /// <param name="info">Any card. Nothing of it can be seen.</param>
        public void ShowBack(CardInfo info, Texture back, string remark = null)
        {
            if (card == null)
            {
                Show(info);
                card.SetFaceDown(true, true);
            }
            // The game shows it mirrored, which gives an empty card if the texture does not repeat
            back.wrapMode = TextureWrapMode.Repeat;
            card.SetCardback(back);
            caption?.Show(remark);
        }

        /// <summary>
        /// The color that the card has where the ray hits it, without the light on the table. Null if it does not hit the card.
        /// </summary>
        public Color32? GetColor(Ray ray)
        {
            if (card == null)
            {
                return null;
            }

            Transform face = card.StatsLayer.transform;
            new Plane(face.forward, face.position).Raycast(ray, out float distance);
            Vector2 place = (Vector2)face.InverseTransformPoint(ray.GetPoint(distance)) + new Vector2(0.5f, 0.5f);
            if (distance <= 0f || !new Rect(0f, 0f, 1f, 1f).Contains(place))
            {
                return null;
            }

            Material material = card.StatsLayer.Material;
            Color glow = CardDisplayer3D.EmissionEnabledForCard(card.RenderInfo, null) ? GetColor(material.GetTexture("_EmissionMap"), place) : Color.black;
            Color color = glow.maxColorComponent > MinGlow ? glow : GetColor(material.mainTexture, place);
            color.a = 1f;
            return color;
        }

        private static Color GetColor(Texture texture, Vector2 place)
        {
            // The picture of a card that moves is still in the graphics card
            Texture2D picture = texture as Texture2D ?? RenderTextureSnapshotter.CopyRenderTexture((RenderTexture)texture, FilterMode.Point);
            Color color = picture.GetPixel((int)(place.x * picture.width), (int)(place.y * picture.height));
            if (picture != texture)
            {
                Object.Destroy(picture);
            }
            return color;
        }

        private void Spawn()
        {
            if (card != null)
            {
                // Destroying waits for the end of the frame
                card.gameObject.SetActive(false);
                Object.Destroy(card.gameObject);
            }

            GameObject prefab = IsGiant ? Singleton<CardSpawner>.Instance.GiantPlayableCardPrefab : ResourceBank.Get<GameObject>(CardPrefab);
            card = Object.Instantiate(prefab, holder).GetComponent<Card>();
            card.transform.localPosition = Vector3.zero;
            card.transform.localRotation = Quaternion.identity;

            // The middle of a giant card is not where its object is, because it covers the slots next to it
            Transform face = card.StatsLayer.transform;
            float scale = CardHeight * holder.lossyScale.y / face.lossyScale.y;
            card.transform.localScale *= scale;
            card.transform.localPosition = -holder.InverseTransformPoint(face.position);
            card.SetFaceDown(false, true);
            card.SetEnabled(false);
        }
    }
}
