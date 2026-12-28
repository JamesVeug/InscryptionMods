using System;
using System.Linq;
using JSONLoader.Data.TalkingCards;
using UnityEngine;

namespace InscryptionEditorMod.Cards.Talking
{
    /// <summary>
    /// One of the pictures that a talking face is made of, and where the file has its name.
    /// All but the face itself come in pairs: open and closed.
    /// </summary>
    public class TalkPart
    {
        public static readonly TalkPart Face = new TalkPart("face", "Face", null, null, false) { Hint = "What does not move. The eyes and the mouth lie over it" };
        public static readonly TalkPart EyesOpen = CreateEyes("eyesOpen", "Eyes open", true);
        public static readonly TalkPart EyesClosed = CreateEyes("eyesClosed", "Eyes closed", false);
        public static readonly TalkPart MouthOpen = CreateMouth("mouthOpen", "Mouth open", true);
        public static readonly TalkPart MouthClosed = CreateMouth("mouthClosed", "Mouth closed", false);
        public static readonly TalkPart EmissionOpen = CreateEmission("emissionOpen", "Emission, eyes open", true);
        public static readonly TalkPart EmissionClosed = CreateEmission("emissionClosed", "Emission, eyes closed", false);

        public static readonly TalkPart[] All = { Face, EyesOpen, EyesClosed, MouthOpen, MouthClosed, EmissionOpen, EmissionClosed };

        /// <summary>That of a portrait. A smaller picture stands at the bottom, in the middle.</summary>
        public static readonly Vector2Int Size = new Vector2Int(114, 94);

        private readonly Func<EmotionImages, FaceImages> getPair;
        private readonly Action<EmotionImages, FaceImages> setPair;
        private readonly bool open;

        public string Id { get; }
        public string Label { get; }
        public string Hint { get; private set; }

        public bool IsPair => getPair != null;
        public bool IsEmission => this == EmissionOpen || this == EmissionClosed;

        /// <summary>The other half of a pair.</summary>
        private TalkPart Other => All.First(a => a != this && a.getPair == getPair);

        private TalkPart(string id, string label, Func<EmotionImages, FaceImages> getPair, Action<EmotionImages, FaceImages> setPair, bool open)
        {
            Id = id;
            Label = label;
            this.getPair = getPair;
            this.setPair = setPair;
            this.open = open;
        }

        #region Pairs

        private static FaceImages GetEyes(EmotionImages a) => a.eyeSprites;

        private static FaceImages GetMouth(EmotionImages a) => a.mouthSprites;

        /// <summary>
        /// Older files have one picture, that is only there while the eyes are open.
        /// </summary>
        private static FaceImages GetEmission(EmotionImages a)
        {
            return string.IsNullOrWhiteSpace(a.emissionSprite) ? a.emissionSprites : new FaceImages(a.emissionSprite, TalkingJSONData.EmptyPicture);
        }

        private static TalkPart CreateEyes(string id, string label, bool open)
        {
            return new TalkPart(id, label, GetEyes, (a, b) => a.eyeSprites = b, open) { Hint = open ? null : "For blinking" };
        }

        private static TalkPart CreateMouth(string id, string label, bool open)
        {
            return new TalkPart(id, label, GetMouth, (a, b) => a.mouthSprites = b, open) { Hint = open ? "Open and closed take turns while it talks" : null };
        }

        private static TalkPart CreateEmission(string id, string label, bool open)
        {
            return new TalkPart(id, label, GetEmission, (a, b) =>
            {
                a.emissionSprite = null;
                a.emissionSprites = b;
            }, open) { Hint = "What glows over the face when the card has got a sigil" };
        }

        #endregion

        /// <summary>Whether an emotion has pictures of its own for this. Half a pair counts too, and then the other half is empty.</summary>
        public bool IsSet(EmotionImages images) => IsPair ? getPair(images) != null : !string.IsNullOrWhiteSpace(images.faceSprite);

        /// <returns>Null for none.</returns>
        public string GetName(EmotionImages images)
        {
            FaceImages pair = getPair?.Invoke(images);
            string name = !IsPair ? images.faceSprite : open ? pair?.open : pair?.closed;
            return string.IsNullOrWhiteSpace(name) ? null : name;
        }

        /// <summary>
        /// Leaves the other half of a pair as it is.
        /// </summary>
        public void SetName(EmotionImages images, string name)
        {
            if (!IsPair)
            {
                images.faceSprite = name;
                return;
            }
            string other = Other.GetName(images);
            setPair(images, name == null && other == null ? null : open ? new FaceImages(name, other) : new FaceImages(other, name));
        }

        /// <summary>
        /// Changes what an emotion shows. What it leaves out is that of the usual face, so it only names what is different.
        /// </summary>
        public void SetName(EmotionImages images, string name, EmotionImages usual)
        {
            if (IsPair && !IsSet(images))
            {
                Other.SetName(images, Other.NameOrEmpty(usual));
            }
            SetName(images, name);
            if (IsSame(images, usual) && (!IsPair || Other.IsSame(images, usual)))
            {
                Unset(images);
            }
        }

        /// <summary>
        /// Whether it looks like that of another emotion.
        /// </summary>
        public bool IsSame(EmotionImages images, EmotionImages other) => NameOrEmpty(images) == NameOrEmpty(other);

        private string NameOrEmpty(EmotionImages images) => GetName(images) ?? TalkingJSONData.EmptyPicture;

        private void Unset(EmotionImages images)
        {
            if (IsPair)
            {
                setPair(images, null);
            }
            else
            {
                images.faceSprite = null;
            }
        }
    }
}
