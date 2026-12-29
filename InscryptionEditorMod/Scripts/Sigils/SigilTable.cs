using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Effects;
using UnityEngine;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// The sigil on a card, how it looks when a card gets it during a run, and its page of the rulebook.
    /// </summary>
    internal class SigilTable
    {
        private const float PageScale = 0.93f;

        // Where the game has the text and the icon on its page. The rest of the page is empty
        private static readonly Rect UsedPart = new Rect(-4.1f, 0.75f, 8.2f, 2.5f);

        private static readonly Vector3 PagePosition = new Vector3(-4.1f, -3.95f, CardStage.Distance);

        // The three cards are above the whole width of the page
        private static readonly Vector2 CardPosition = new Vector2(-6.6f, 2.1f);
        private const float CardGap = 2.5f;
        private const float CardScale = 1.6f;
        private const float DrawingGap = 1.2f;
        private const float DrawingScale = 0.85f;

        private readonly CardStage stage = new CardStage();

        private CardView card;
        private CardView stones;
        private CardView totem;
        private CardView[] cards;
        private RulebookView page;
        private float aspect;
        private bool drawing;

        public void Create()
        {
            stage.Create();
            CardStage.SetLampShown(false);
            card = new CardView(stage.Root, "With this sigil");
            stones = new CardView(stage.Root, "From the stones");
            totem = new CardView(stage.Root, "From a totem");
            cards = new[] { card, stones, totem };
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
            float left = -CardStage.HalfHeight * aspect;
            for (int i = 0; i < cards.Length; i++)
            {
                if (drawing)
                {
                    CardStage.Place(cards[i], new Vector2(left + 1.1f + i * DrawingGap, -2.95f), DrawingScale, DrawingGap);
                }
                else
                {
                    CardStage.Place(cards[i], CardPosition + new Vector2(i * CardGap, 0f), CardScale, CardGap);
                }
            }
            page.Shown = !drawing;
        }

        public void Show(SigilDocument document)
        {
            card.Show(SigilTestCard.Create(document), document.Problem == null ? null : "it can't be loaded now");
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
            totem.Shown = ability != Ability.None;
            if (ability == Ability.None)
            {
                return;
            }

            stones.Show(SigilTestCard.CreateWithout(document, new CardModificationInfo(ability) { fromCardMerge = true }));
            bool onTotems = AbilitiesUtil.GetInfo(ability).metaCategories.Contains(AbilityMetaCategory.Part1Modular);
            totem.Show(SigilTestCard.CreateWithout(document, new CardModificationInfo(ability) { fromTotem = true }), onTotems ? null : "not on random cards");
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
