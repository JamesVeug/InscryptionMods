using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Cards;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// The sigil on a card, and its page of the rulebook next to it.
    /// </summary>
    internal class SigilTable
    {
        private const float PageHeight = 5.2f;

        private static readonly Color PaperColor = new Color(0.8f, 0.68f, 0.5f);

        private readonly CardStage stage = new CardStage();

        private CardView card;
        private Transform pageRoot;
        private float aspect;
        private bool drawing;

        public void Create()
        {
            stage.Create();
            card = new CardView(stage.Root, "With this sigil");
            aspect = 0f;
        }

        public void Clear()
        {
            stage.Clear();
            pageRoot = null;
        }

        /// <param name="nowDrawing">A picture is being drawn at the left, so the card goes below it.</param>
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
            CardStage.Place(card, drawing ? new Vector2(left + 1.1f, -2.9f) : new Vector2(-5.9f, 0.6f), drawing ? 0.95f : 1.95f, 3f);
            if (pageRoot != null)
            {
                pageRoot.gameObject.SetActive(!drawing);
            }
        }

        public void Show(SigilDocument document)
        {
            card.Show(SigilTestCard.Create(document), document.Problem == null ? null : "it can't be loaded now");
            ShowPage(document);
        }

        /// <summary>
        /// The page as the game fills it, on paper of the same shape.
        /// </summary>
        private void ShowPage(SigilDocument document)
        {
            if (pageRoot != null)
            {
                pageRoot.gameObject.SetActive(false);
                Object.Destroy(pageRoot.gameObject);
                pageRoot = null;
            }

            RuleBookController rulebook = Singleton<RuleBookController>.Instance;
            StatIconManager.FullStatIcon icon = document.Kind == SigilKind.Number ? SigilTestCard.FindIcon(document) : null;
            Ability ability = SigilTestCard.FindAbility(document);
            if (rulebook == null || document.Kind != SigilKind.Sigil && icon == null || document.Kind == SigilKind.Sigil && ability == Ability.None)
            {
                return;
            }

            pageRoot = new GameObject("Rulebook Page").transform;
            pageRoot.SetParent(stage.Root, false);
            PageRangeType type = icon == null ? PageRangeType.Abilities : PageRangeType.StatIcons;
            GameObject page = Object.Instantiate(rulebook.bookInfo.pageRanges.Find(a => a.type == type).rangePrefab, pageRoot);
            RuleBookPage content = page.GetComponent<RuleBookPage>();
            if (icon == null)
            {
                content.FillPage(string.Empty, ability);
            }
            else
            {
                content.FillPage(string.Empty, icon.Id.ToString());
            }
            pageRoot.gameObject.SetActive(!drawing);
        }
    }
}
