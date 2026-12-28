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
        private const float PageScale = 0.93f;

        // Where the game has the text and the icon on its page. The rest of the page is empty
        private static readonly Rect UsedPart = new Rect(-4.1f, 0.75f, 8.2f, 2.5f);

        private static readonly Vector3 PagePosition = new Vector3(-4.1f, -3.95f, CardStage.Distance);
        private static readonly Color PaperColor = new Color(0.62f, 0.5f, 0.34f);

        private readonly CardStage stage = new CardStage();

        private CardView card;
        private Transform pageRoot;
        private Sprite paper;
        private float aspect;
        private bool drawing;

        public void Create()
        {
            stage.Create();
            CardStage.SetLampShown(false);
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
            CardStage.Place(card, drawing ? new Vector2(left + 1.1f, -2.95f) : new Vector2(PagePosition.x, 2f), drawing ? 0.85f : 1.6f, 4f);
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
            pageRoot.localPosition = PagePosition;
            pageRoot.localScale = Vector3.one * PageScale;
            AddPaper();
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

            // In the rulebook another camera draws it
            foreach (Transform part in pageRoot.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = stage.Root.gameObject.layer;
            }
            pageRoot.gameObject.SetActive(!drawing);
        }

        private void AddPaper()
        {
            if (paper == null)
            {
                paper = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            }
            SpriteRenderer renderer = new GameObject("Paper").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(pageRoot, false);
            renderer.transform.localPosition = new Vector3(UsedPart.center.x, UsedPart.center.y, 0.05f);
            renderer.transform.localScale = new Vector3(UsedPart.width, UsedPart.height, 1f);
            renderer.sprite = paper;
            renderer.color = PaperColor;
            renderer.sortingOrder = -1;
        }
    }
}
