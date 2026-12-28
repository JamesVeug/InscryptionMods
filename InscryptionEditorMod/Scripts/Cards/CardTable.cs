using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Cards.Talking;
using InscryptionEditorMod.Drawing;
using UnityEngine;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// Where the cards are on the table.
    /// </summary>
    public enum CardTableLayout
    {
        Usual,

        /// <summary>In a row below the portrait that is being drawn.</summary>
        Below,

        /// <summary>In two columns next to a picture over the whole card.</summary>
        Beside
    }

    /// <summary>
    /// The card that is being edited, large on the empty table. Next to it how else it can look, and the cards it turns into.
    /// Those are always there, so it is plain what the game does when nothing has been picked.
    /// </summary>
    public class CardTable
    {
        private const string DefaultInside = "Opossum";

        /// <summary>A slider changes the card every frame, so the other cards wait until it rests.</summary>
        private const float OthersDelay = 0.2f;

        private readonly CardStage stage = new CardStage();
        private CardView large;
        private CardView withSigil;
        private CardView withoutTail;
        private CardView second;
        private CardView evolved;
        private CardView tail;
        private CardView inside;
        private CardView[] others;

        private CardDocument document;
        private float? othersTime;
        private IReadOnlyList<string> nextLines;
        private CardTableLayout layout;
        private bool withLayers;
        private float aspect;

        /// <summary>The card without its portrait, for drawing on it.</summary>
        public CardLayers Layers { get; private set; }

        /// <summary>For a card that talks.</summary>
        public FacePose Pose { get; set; }

        /// <summary>The card is saying something.</summary>
        public bool IsSpeaking => nextLines != null || large != null && large.IsSpeaking;

        public void Create()
        {
            stage.Create();
            Transform root = stage.Root;
            large = new CardView(root, "This card");
            withSigil = new CardView(root, "With a sigil");
            withoutTail = new CardView(root, "Without tail");
            second = new CardView(root, "Second portrait");
            evolved = new CardView(root, "Evolves into");
            tail = new CardView(root, "Its tail");
            inside = new CardView(root, "Inside");
            others = new[] { withSigil, evolved, withoutTail, tail, second, inside };

            // Behind the camera
            Layers = new CardLayers(root, new Vector3(0f, 0f, -CardStage.Distance));
            Arrange();
        }

        public void Clear()
        {
            stage.Clear();
            Layers?.Clear();
            Layers = null;
            large = null;
            document = null;
            nextLines = null;
            othersTime = null;
        }

        #region Places

        /// <summary>
        /// Makes room for a picture that is being drawn. The cards stay in view, because only they show how it really looks.
        /// </summary>
        /// <param name="layers">Also keep <see cref="Layers"/> up to date.</param>
        public void SetLayout(CardTableLayout newLayout, bool layers)
        {
            float newAspect = Screen.width / (float)Screen.height;
            if (layout != newLayout || aspect != newAspect)
            {
                layout = newLayout;
                aspect = newAspect;
                Arrange();
            }
            if (withLayers != layers)
            {
                withLayers = layers;
                ShowLayers();
            }
        }

        private void Arrange()
        {
            // It hangs in front of the upper half of a giant card
            CardStage.SetLampShown(!large.IsGiant);

            // The picture that is drawn is at the left edge of the screen, so the cards go along with that
            float left = -CardStage.HalfHeight * aspect;
            switch (layout)
            {
                case CardTableLayout.Usual when large.IsGiant:
                    CardStage.Place(large, new Vector2(-4.1f, 2.45f), 2f, 6f);
                    PlaceOthers(new Vector2(-6.8f, -1.1f), 0, 3, new Vector2(2.7f, 2.1f), 0.62f);
                    break;
                case CardTableLayout.Below when large.IsGiant:
                    CardStage.Place(large, new Vector2(left + 1.07f, -0.72f), 0.66f, 2f);
                    PlaceOthers(new Vector2(left + 1.07f, -0.72f), 1, 4, new Vector2(2f, 2.35f), 0.66f);
                    break;
                case CardTableLayout.Usual:
                    CardStage.Place(large, new Vector2(-5.2f, 0.95f), 1.95f, 3f);
                    PlaceOthers(new Vector2(-2.86f, 2.95f), 0, 2, new Vector2(1.82f, 2.65f), 1f);
                    break;
                case CardTableLayout.Below:
                    CardStage.Place(large, new Vector2(left + 0.66f, -3f), 0.86f, 1.144f);
                    PlaceOthers(new Vector2(left + 0.66f, -3f), 1, others.Length + 1, new Vector2(1.144f, 0f), 0.86f);
                    break;
                case CardTableLayout.Beside:
                    CardStage.Place(large, new Vector2(left + 6.68f, 3.72f), 0.76f, 1.06f);
                    PlaceOthers(new Vector2(left + 6.68f, 3.72f), 1, 2, new Vector2(1.06f, 2.15f), 0.76f);
                    break;
            }
        }

        /// <param name="skip">How many places are taken already.</param>
        private void PlaceOthers(Vector2 first, int skip, int columns, Vector2 gap, float scale)
        {
            for (int i = 0; i < others.Length; i++)
            {
                int place = i + skip;
                CardStage.Place(others[i], first + new Vector2(place % columns * gap.x, -(place / columns) * gap.y), scale, gap.x);
            }
        }

        #endregion

        #region Cards

        public void Show(CardDocument shown)
        {
            // The first time everything has to be there at once
            othersTime = document == shown ? Time.unscaledTime + OthersDelay : 0f;
            document = shown;
            bool wasGiant = large.IsGiant;
            large.Show(document.Preview);
            if (large.IsGiant != wasGiant)
            {
                Arrange();
            }
            ShowLayers();
        }

        /// <summary>
        /// Called every frame.
        /// </summary>
        public void Update()
        {
            if (othersTime != null && Time.unscaledTime >= othersTime)
            {
                othersTime = null;
                ShowOthers();
            }
            if (nextLines != null)
            {
                large.Say(nextLines);
                nextLines = null;
            }
            foreach (CardView view in new[] { large, withSigil, withoutTail, second })
            {
                view.SetPose(Pose);
            }
            Layers.Update();
        }

        /// <summary>
        /// Lets the card say lines one after the other. A change of its face just before this is on the table first.
        /// </summary>
        public void SayNext(IReadOnlyList<string> lines) => nextLines = lines;

        public void StopSpeaking()
        {
            nextLines = null;
            large?.StopSpeaking();
        }

        private void ShowLayers()
        {
            if (document != null && withLayers)
            {
                Layers.Show(document.Preview, document.Shape);
            }
        }

        /// <summary>
        /// The color of the card that the ray hits, or null.
        /// </summary>
        public Color32? GetColor(Ray ray) => others.Append(large).Select(a => a.GetColor(ray)).FirstOrDefault(a => a != null);

        private void ShowOthers()
        {
            CardInfo card = document.Preview;
            bool glows = document.ShowsFace ? document.Talk.HasOwn(CardTalk.Neutral, TalkPart.EmissionOpen) : document.Pictures[CardPictureSlot.Emission] != null;
            withSigil.Show(card, glows ? null : "no emission", a => a.forceEmissivePortrait = true);

            EditorPicture tailLost = document.Pictures[CardPictureSlot.TailLost];
            withoutTail.Show(card, GetMissingSigil(Ability.TailOnHit) ?? (tailLost == null ? "same portrait" : null), a => a.portraitOverride = tailLost?.Sprite);

            second.Show(card, card.alternatePortrait == null ? "none" : null, a =>
            {
                a.portraitOverride = card.alternatePortrait != null ? card.alternatePortrait : CardLayers.NoPortrait;
            });

            ShowCard(evolved, document.Info.evolveIntoName, Ability.Evolve, EvolveParams.GetDefaultEvolution(card));
            ShowCard(tail, document.Info.tailName, Ability.TailOnHit, TailParams.GetDefaultTail(card));
            ShowCard(inside, document.Info.iceCubeName, Ability.IceCube, CardLoader.GetCardByName(DefaultInside));
        }

        /// <param name="usual">What the game takes when no card has been picked.</param>
        private void ShowCard(CardView view, string name, Ability sigil, CardInfo usual)
        {
            bool picked = !string.IsNullOrEmpty(name);
            CardInfo card = picked ? CardManager.AllCardsCopy.Find(a => a.name == name) : usual;
            view.Show(card ?? usual, card == null ? "card is missing" : GetMissingSigil(sigil) ?? (picked ? null : "default"));
        }

        private string GetMissingSigil(Ability sigil) => CardSigils.Has(document.Info, sigil) ? null : $"needs <nobr>{CardSigils.GetName(sigil)}</nobr>";

        #endregion
    }
}
