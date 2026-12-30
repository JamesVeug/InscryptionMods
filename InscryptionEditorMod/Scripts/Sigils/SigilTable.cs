using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Effects;
using UnityEngine;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// The sigil on a card, how it looks when a card gets it during a run, on a totem and in Act 2, and its page of the rulebook.
    /// </summary>
    internal class SigilTable
    {
        private const float PageScale = 0.93f;

        // Where the game has the text and the icon on its page. The rest of the page is empty
        private static readonly Rect UsedPart = new Rect(-4.1f, 0.75f, 8.2f, 2.5f);

        private static readonly Vector3 PagePosition = new Vector3(-4.1f, -5f, CardStage.Distance);

        // The four cards are in two rows above the page, with the totem next to both
        private const int Columns = 2;
        private static readonly Vector2 CardPosition = new Vector2(-6.75f, 3.2f);
        private static readonly Vector2 CardGap = new Vector2(2.35f, -3.15f);
        private const float CardScale = 1.25f;
        private static readonly Vector3 TotemPosition = new Vector3(-1.75f, 2.05f, CardStage.Distance);
        private const float TotemHeight = 4.6f;
        private const float TotemWidth = 2.6f;

        // All in one row
        private const float DrawingGap = 1.2f;
        private const float DrawingScale = 0.85f;
        private const float DrawingTop = -2.95f;
        private const float DrawingTotemHeight = 1.7f;

        private readonly CardStage stage = new CardStage();

        private CardView card;
        private CardView stones;
        private CardView fromTotem;
        private CardView[] cards;
        private PixelCardView pixelCard;
        private SigilTotemView totem;
        private RulebookView page;
        private float aspect;
        private bool drawing;

        public void Create()
        {
            stage.Create();
            CardStage.SetLampShown(false);
            card = new CardView(stage.Root, "With this sigil");
            stones = new CardView(stage.Root, "From the stones");
            fromTotem = new CardView(stage.Root, "From a totem");
            cards = new[] { card, stones, fromTotem };
            pixelCard = new PixelCardView(stage.Root, "In Act 2");
            totem = new SigilTotemView(stage.Root, "On a totem");
            page = new RulebookView(stage.Root, PagePosition, PageScale, UsedPart) { Shown = !drawing };
            aspect = 0f;
        }

        public void Clear()
        {
            stage.Clear();
        }

        /// <param name="nowDrawing">A picture is being drawn at the left, so the cards go below it.</param>
        public void Arrange(bool nowDrawing)
        {
            float newAspect = Screen.width / (float)Screen.height;
            if (drawing == nowDrawing && aspect == newAspect)
            {
                return;
            }

            drawing = nowDrawing;
            aspect = newAspect;
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].Place(GetPlace(i), Scale, Gap);
            }
            pixelCard.Place(GetPlace(cards.Length), Scale, Gap);
            if (drawing)
            {
                totem.Place(GetPlace(cards.Length + 1), DrawingTotemHeight, Scale, Gap);
            }
            else
            {
                totem.Place(TotemPosition, TotemHeight, Scale, TotemWidth);
            }
            page.Shown = !drawing;
        }

        private float Scale => drawing ? DrawingScale : CardScale;

        private float Gap => drawing ? DrawingGap : CardGap.x;

        private Vector3 GetPlace(int index)
        {
            Vector2 place = drawing
                ? new Vector2(-CardStage.HalfHeight * aspect + 1.1f + index * DrawingGap, DrawingTop)
                : CardPosition + new Vector2(index % Columns * CardGap.x, index / Columns * CardGap.y);
            return new Vector3(place.x, place.y, CardStage.Distance);
        }

        public void Show(SigilDocument document)
        {
            card.Show(SigilTestCard.Create(document), document.Problem == null ? null : "it can't be loaded now");
            pixelCard.Shown = document.Kind != SigilKind.Hidden;

            // JSONLoader does not give the small icon to a number
            pixelCard.Show(SigilTestCard.CreateForAct2(document), document.Kind == SigilKind.Number ? "no symbol there" : document.PixelIcon == null ? "no small icon yet" : null);
            ShowMerged(document);
            ShowPage(document);
        }

        /// <summary>
        /// The two ways in which a card gets the sigil during a run, made the way the game does. Only what is an icon on the card can move to another one.
        /// </summary>
        private void ShowMerged(SigilDocument document)
        {
            Ability ability = SigilTestCard.FindAbility(document);
            stones.Shown = ability != Ability.None;
            fromTotem.Shown = ability != Ability.None;
            totem.Shown = ability != Ability.None;
            if (ability == Ability.None)
            {
                return;
            }

            stones.Show(SigilTestCard.CreateWithout(document, new CardModificationInfo(ability) { fromCardMerge = true }));
            bool onTotems = AbilitiesUtil.GetInfo(ability).metaCategories.Contains(AbilityMetaCategory.Part1Modular);
            string remark = onTotems ? null : "not on random cards";
            fromTotem.Show(SigilTestCard.CreateWithout(document, new CardModificationInfo(ability) { fromTotem = true }), remark);
            totem.Show(ability, remark);
        }

        private void ShowPage(SigilDocument document)
        {
            StatIconManager.FullStatIcon icon = document.Kind == SigilKind.Number ? SigilTestCard.FindIcon(document) : null;
            Ability ability = SigilTestCard.FindAbility(document);
            if (icon != null)
            {
                page.Show(PageRangeType.StatIcons, icon.Id.ToString());
            }
            else if (document.Kind == SigilKind.Sigil && ability != Ability.None && !string.IsNullOrEmpty(AbilitiesUtil.GetInfo(ability).rulebookDescription))
            {
                // The game can't make a page without a text
                page.Show(PageRangeType.Abilities, ability);
            }
            else
            {
                page.Clear();
            }
        }
    }
}
