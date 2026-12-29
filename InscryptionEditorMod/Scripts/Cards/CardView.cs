using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Cards.Talking;
using TMPro;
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
        private const float CaptionSize = 2.4f;

        // Three lines, for where the cards are close together
        private const float CaptionHeight = 0.78f;

        // Half the height of a card, and a little space
        private const float CaptionTop = -0.98f;

        // Smaller cards do not get smaller letters than this
        private const float MinCaptionScale = 0.8f;

        private const float CardHeight = 1.9f;

        // Less than this is the edge of a glow
        private const float MinGlow = 0.2f;

        /// <summary>How long the last words stay on the card before its name comes back.</summary>
        private const float LastWordsTime = 1.2f;

        // The animations of a card can set its position and size back, so those are on an object around it
        private readonly Transform holder;
        private readonly TextMeshPro caption;
        private readonly string title;

        private Card card;
        private string styles;
        private GameObject portrait;

        // For a card that talks
        private Coroutine speaking;
        private bool hasSpoken;
        private CharacterFace posedFace;
        private FacePose shownPose;

        /// <summary>It is made of another object, over the whole side of the board. Here it is as high as any card, but wider.</summary>
        public bool IsGiant { get; private set; }

        /// <summary>What the card looks like now, without the light on the table. Null before it is shown.</summary>
        public Texture Picture => card == null ? null : card.StatsLayer.Material.mainTexture;

        /// <summary>For places that are not needed now.</summary>
        public bool Shown { set => holder.gameObject.SetActive(value); }

        /// <param name="title">Null for no caption.</param>
        public CardView(Transform root, string title)
        {
            this.title = title;
            holder = new GameObject("Card View").transform;
            holder.SetParent(root, false);
            if (title != null)
            {
                caption = AddCaption();
            }
        }

        private TextMeshPro AddCaption()
        {
            TextMeshPro text = new GameObject("Caption").AddComponent<TextMeshPro>();
            text.transform.SetParent(holder, false);
            text.transform.localPosition = new Vector3(0f, CaptionTop, 0f);
            text.rectTransform.pivot = new Vector2(0.5f, 1f);
            text.font = EditorBook.FindFont();
            text.alignment = TextAlignmentOptions.Top;
            text.color = new Color(0.9f, 0.68f, 0.42f);
            text.enableWordWrapping = true;
            text.enableAutoSizing = true;
            return text;
        }

        /// <param name="width">How far it is to the next card, for the caption.</param>
        public void Place(Vector3 position, float scale, float width)
        {
            holder.localPosition = position;
            holder.localScale = Vector3.one * scale;
            if (caption != null)
            {
                float captionScale = Mathf.Max(scale, MinCaptionScale) / scale;
                caption.rectTransform.sizeDelta = new Vector2(width / scale * 0.95f, CaptionHeight * captionScale);
                caption.fontSizeMax = CaptionSize * captionScale;
                caption.fontSizeMin = caption.fontSizeMax * 0.5f;
            }
        }

        /// <param name="remark">A second line for the caption.</param>
        /// <param name="adjust">Changes how it is drawn, before its styles do.</param>
        public void Show(CardInfo info, string remark = null, Action<CardRenderInfo> adjust = null)
        {
            info = WithFaceForPaper(info);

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
            UpdateTalking();

            SetCaption(remark);
        }

        private void SetCaption(string remark)
        {
            if (caption != null)
            {
                caption.text = string.IsNullOrEmpty(remark) ? title : $"{title}\n<size=85%><alpha=#B0>{remark}";
            }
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
            SetCaption(remark);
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

        #region Talking

        /// <summary>The part of the card that talks. Null for a card that does not.</summary>
        private TalkingCard Talking => card == null ? null : card.GetComponent<TalkingCard>();

        /// <summary>Whether it is saying something now.</summary>
        public bool IsSpeaking => speaking != null;

        /// <summary>
        /// Lets the card say lines one after the other, with its face and voice, as it does in the game.
        /// </summary>
        public void Say(IReadOnlyList<string> lines)
        {
            StopSpeaking();
            if (Talking != null)
            {
                speaking = Talking.StartCoroutine(Speak(Talking, lines));
            }
        }

        public void StopSpeaking()
        {
            if (speaking == null)
            {
                return;
            }
            TalkingCard talking = Talking;
            talking.StopCoroutine(speaking);
            if (talking.Text != null)
            {
                talking.Text.Clear();
            }
            EndSpeaking(talking);
        }

        private IEnumerator Speak(TalkingCard talking, IReadOnlyList<string> lines)
        {
            // One that has just been made has to find its face first
            yield return new WaitUntil(() => HasStarted(talking.Face));
            foreach (string line in lines)
            {
                yield return talking.PlayLine(new DialogueEvent.Line { text = line });
            }
            yield return new WaitForSeconds(LastWordsTime);
            EndSpeaking(talking);
        }

        private void EndSpeaking(TalkingCard talking)
        {
            speaking = null;
            hasSpoken = true;
            posedFace = null;
            ShowName(talking);
        }

        /// <summary>
        /// The words are where the name was, and after them the card no longer finds that place by itself.
        /// </summary>
        private static void ShowName(TalkingCard talking) => (talking as PaperTalkingCard)?.ResetName();

        /// <summary>
        /// Takes over what can change without another face.
        /// </summary>
        private void UpdateTalking()
        {
            TalkingCard talking = Talking;
            if (talking == null || talking.Face == null)
            {
                return;
            }
            CharacterFace changed = portrait.GetComponentInChildren<CharacterFace>(true);
            talking.Face.eyes.blinkRate = changed.eyes.blinkRate;
            talking.Face.voiceSoundPitch = changed.voiceSoundPitch;
            if (hasSpoken && !IsSpeaking)
            {
                ShowName(talking);
            }
        }

        /// <summary>
        /// Called every frame, because a new face only listens after a moment.
        /// </summary>
        public void SetPose(FacePose pose)
        {
            CharacterFace face = Talking?.Face;
            if (IsSpeaking || !HasStarted(face) || face == posedFace && pose.Equals(shownPose))
            {
                return;
            }

            posedFace = face;
            shownPose = pose;
            face.SetEmotion(pose.Emotion);
            face.Eyes.SetEyesClosed(pose.EyesClosed);
            if (pose.MouthOpen)
            {
                face.Mouth.OpenMouth();
            }
            else
            {
                face.Mouth.CloseMouth();
            }
        }

        private static bool HasStarted(CharacterFace face) => face != null && face.currentEmotion != Emotion.None;

        #endregion

        private void Spawn()
        {
            speaking = null;
            hasSpoken = false;
            posedFace = null;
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
