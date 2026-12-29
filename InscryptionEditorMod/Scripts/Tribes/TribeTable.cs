using System.Linq;
using DiskCardGame;
using HarmonyLib;
using InscryptionAPI.Card;
using InscryptionEditorMod.Cards;
using UnityEngine;

namespace InscryptionEditorMod.Tribes
{
    /// <summary>
    /// A card with the icon of the tribe and the back that stands for it in a choice, both large and in the size that they have in the game, and the top of its totem.
    /// </summary>
    public class TribeTable
    {
        private const string DefaultCard = "Opossum";

        /// <summary>As large on the screen as a card on the board, in the middle between the player's side and Leshy's.</summary>
        private const float GameScale = 1.15f;

        /// <summary>Where the camera does not see it.</summary>
        private static readonly Vector2 Away = new Vector2(0f, 50f);

        private readonly CardStage stage = new CardStage();
        private CardView large;
        private CardView largeBack;
        private CardView small;
        private CardView smallBack;
        private TotemTopView totem;

        private bool drawing;
        private float aspect;

        /// <summary>The card that the icon is shown on. Null for one of the player's own with the tribe, or an empty one of the game.</summary>
        public string PickedCard { get; set; }

        public string GetShownCard(TribeDocument document)
        {
            return new[] { PickedCard, document.Cards.FirstOrDefault() }.FirstOrDefault(a => CardManager.AllCardsCopy.Exists(b => b.name == a)) ?? DefaultCard;
        }

        public void Create()
        {
            stage.Create();
            CardStage.SetLampShown(false);
            large = new CardView(stage.Root, "On a card");
            largeBack = new CardView(stage.Root, "In a choice");
            small = new CardView(stage.Root, "Game size");
            smallBack = new CardView(stage.Root, "Game size");
            totem = new TotemTopView(stage.Root, "On a totem");
            Arrange();
        }

        public void Clear()
        {
            stage.Clear();
            PreviewIcon.Set(null, null);
        }

        /// <param name="isDrawing">Makes room for a picture that is being drawn.</param>
        public void SetLayout(bool isDrawing)
        {
            float newAspect = Screen.width / (float)Screen.height;
            if (drawing != isDrawing || aspect != newAspect)
            {
                drawing = isDrawing;
                aspect = newAspect;
                Arrange();
            }
        }

        private void Arrange()
        {
            if (drawing)
            {
                // The picture is at the left edge of the screen, so the cards go along with that. It is large itself, so only the size of the game is left to see
                float left = -CardStage.HalfHeight * aspect;
                CardStage.Place(small, new Vector2(left + 1.1f, -3.2f), GameScale * 0.95f, 1.7f);
                CardStage.Place(smallBack, new Vector2(left + 2.9f, -3.2f), GameScale * 0.95f, 1.7f);
                totem.Place(new Vector3(left + 4.6f, -3.03f, CardStage.Distance), 0.95f, 1.7f);
                CardStage.Place(large, Away, 1f, 1f);
                CardStage.Place(largeBack, Away, 1f, 1f);
            }
            else
            {
                CardStage.Place(large, new Vector2(-6.75f, 1.2f), 2f, 2.6f);
                CardStage.Place(largeBack, new Vector2(-4f, 1.2f), 2f, 2.6f);
                CardStage.Place(small, new Vector2(-1.65f, 2f), GameScale, 1.7f);
                CardStage.Place(smallBack, new Vector2(-1.65f, -1.1f), GameScale, 1.7f);
                totem.Place(new Vector3(-6.75f, -2.75f, CardStage.Distance), 1.25f, 2.6f);
            }
        }

        public void Show(TribeDocument document)
        {
            // Never destroy this one: a clone of the game still shares its object with the original
            CardInfo card = CardLoader.GetCardByName(GetShownCard(document));
            card.tribes = card.tribes.Where(a => RegionSerializeInfo.EnumToString(a) != document.Name).ToList();

            // The tribe may not be in the game yet, so the card gets its icon and not the tribe itself
            PreviewIcon.Set(card, document.Icon?.Sprite);
            string remark = document.Icon == null ? "no icon" : null;
            large.Show(card, remark);
            small.Show(card);

            Texture back = document.ShownBack.Texture;
            string madeFrom = document.Back != null ? null : document.Icon == null ? "empty" : "made from the icon";
            largeBack.ShowBack(card, back, document.Info.appearInTribeChoices ? madeFrom : "never offered");
            smallBack.ShowBack(card, back);

            totem.Show(document.Icon?.Texture, document.Info.appearInTotemChoices == true ? null : "never offered");
        }

        /// <summary>
        /// The color of the card that the ray hits, or null.
        /// </summary>
        public Color32? GetColor(Ray ray) => large.GetColor(ray) ?? small.GetColor(ray);
    }

    /// <summary>
    /// Draws the icon on the cards of the table.
    /// </summary>
    [HarmonyPatch(typeof(CardDisplayer3D), nameof(CardDisplayer3D.UpdateTribeIcon))]
    internal static class PreviewIcon
    {
        private static CardInfo card;
        private static Sprite icon;

        public static void Set(CardInfo newCard, Sprite newIcon)
        {
            card = newCard;
            icon = newIcon;
        }

        /// <summary>
        /// After the API, which has taken the first places for the tribes that the card really has.
        /// </summary>
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(CardDisplayer3D __instance, CardInfo info)
        {
            SpriteRenderer place = icon == null || !ReferenceEquals(info, card) ? null : __instance.tribeIconRenderers.Find(a => a.sprite == null);
            if (place != null)
            {
                place.sprite = icon;
            }
        }
    }
}
