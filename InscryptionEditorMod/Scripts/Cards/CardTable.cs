using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Cards.Talking;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Regions;
using UnityEngine;
using UnityEngine.PostProcessing;
using Object = UnityEngine.Object;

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
        private const float LightIntensity = 0.75f;

        /// <summary>A slider changes the card every frame, so the other cards wait until it rests.</summary>
        private const float OthersDelay = 0.2f;

        private static readonly Color LightColor = new Color(1f, 0.93f, 0.82f);

        // Next to the book, and in the middle of the screen when it is put away
        private static readonly Vector3 CameraPosition = new Vector3(5f, 14.6f, -7.2f);
        private static readonly Vector3 CameraRotation = new Vector3(52.5f, 0f, 0f);
        private const float BookOffset = 3.2f;

        // From the camera. The cards lean towards it, so they can be read
        private const float Distance = 9f;

        /// <summary>From the middle of the screen to its upper edge, at that distance.</summary>
        private const float HalfHeight = 4.68f;

        private Transform root;
        private CardView large;
        private CardView withSigil;
        private CardView withoutTail;
        private CardView second;
        private CardView evolved;
        private CardView tail;
        private CardView inside;
        private CardView[] others;

        private PostProcessingBehaviour cameraLook;
        private PostProcessingProfile usualLook;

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

        public static void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation)
        {
            position = CameraPosition - (bookOpen ? Vector3.zero : new Vector3(BookOffset, 0f, 0f));
            rotation = Quaternion.Euler(CameraRotation);
        }

        public void Create()
        {
            MapPreview.SetVisible(false);
            MapPreview.PlayAmbientLoop(null);

            // The lamp of the cabin only lights the middle, so the cards get an even light of their own
            ExplorableAreaManager cabin = Singleton<ExplorableAreaManager>.Instance;
            cabin.SetHangingLightColors(cabin.MapZoneMainLightColor, Color.black);
            Singleton<CameraEffects>.Instance.SetFogEnabled(false);
            RemoveColorFringes();
            Singleton<TableVisualEffectsManager>.Instance.SetFogPlaneShown(false);

            root = new GameObject("Editor Cards").transform;
            root.position = Singleton<ViewManager>.Instance.CameraParent.parent == null ? CameraPosition : Singleton<ViewManager>.Instance.CameraParent.parent.TransformPoint(CameraPosition);
            root.rotation = Quaternion.Euler(CameraRotation);

            Light light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.type = LightType.Directional;
            light.cullingMask = cabin.hangingCardsLight.cullingMask;
            light.color = LightColor;
            light.intensity = LightIntensity;

            large = new CardView(root, "This card");
            withSigil = new CardView(root, "With a sigil");
            withoutTail = new CardView(root, "Without tail");
            second = new CardView(root, "Second portrait");
            evolved = new CardView(root, "Evolves into");
            tail = new CardView(root, "Its tail");
            inside = new CardView(root, "Inside");
            others = new[] { withSigil, evolved, withoutTail, tail, second, inside };

            // Behind the camera
            Layers = new CardLayers(root, new Vector3(0f, 0f, -Distance));
            Arrange();
        }

        public void Clear()
        {
            Singleton<ExplorableAreaManager>.Instance.ResetHangingLightsToZoneColors(0f);
            SetLampShown(true);
            if (cameraLook != null)
            {
                cameraLook.profile = usualLook;
            }
            if (root != null)
            {
                Object.Destroy(root.gameObject);
            }
            Layers?.Clear();
            Layers = null;
            large = null;
            document = null;
            nextLines = null;
            othersTime = null;
        }

        /// <summary>
        /// The game splits the colors at the edges of the screen, which makes the cards there hard to read.
        /// </summary>
        private void RemoveColorFringes()
        {
            // The game shares its look between scenes, so only a copy of it can be changed
            cameraLook = Singleton<CameraEffects>.Instance.GetComponent<PostProcessingBehaviour>();
            usualLook = cameraLook.profile;
            cameraLook.profile = Object.Instantiate(usualLook);
            cameraLook.profile.chromaticAberration.enabled = false;
        }

        private static void SetLampShown(bool shown)
        {
            foreach (Renderer part in Singleton<ExplorableAreaManager>.Instance.HangingLight.transform.parent.GetComponentsInChildren<Renderer>(true))
            {
                part.enabled = shown;
            }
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
            SetLampShown(!large.IsGiant);

            // The picture that is drawn is at the left edge of the screen, so the cards go along with that
            float left = -HalfHeight * aspect;
            switch (layout)
            {
                case CardTableLayout.Usual when large.IsGiant:
                    Place(large, new Vector2(-4.1f, 2.45f), 2f, 6f);
                    PlaceOthers(new Vector2(-6.8f, -1.1f), 0, 3, new Vector2(2.7f, 2.1f), 0.62f);
                    break;
                case CardTableLayout.Below when large.IsGiant:
                    Place(large, new Vector2(left + 1.07f, -0.72f), 0.66f, 2f);
                    PlaceOthers(new Vector2(left + 1.07f, -0.72f), 1, 4, new Vector2(2f, 2.35f), 0.66f);
                    break;
                case CardTableLayout.Usual:
                    Place(large, new Vector2(-5.2f, 0.95f), 1.95f, 3f);
                    PlaceOthers(new Vector2(-2.86f, 2.95f), 0, 2, new Vector2(1.82f, 2.65f), 1f);
                    break;
                case CardTableLayout.Below:
                    Place(large, new Vector2(left + 0.66f, -3f), 0.86f, 1.144f);
                    PlaceOthers(new Vector2(left + 0.66f, -3f), 1, others.Length + 1, new Vector2(1.144f, 0f), 0.86f);
                    break;
                case CardTableLayout.Beside:
                    Place(large, new Vector2(left + 6.68f, 3.72f), 0.76f, 1.06f);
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
                Place(others[i], first + new Vector2(place % columns * gap.x, -(place / columns) * gap.y), scale, gap.x);
            }
        }

        private static void Place(CardView view, Vector2 position, float scale, float width) => view.Place(new Vector3(position.x, position.y, Distance), scale, width);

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
