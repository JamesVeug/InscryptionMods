using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Cards;
using UnityEngine;
using Object = UnityEngine.Object;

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
        private static readonly Color PaperColor = new Color(0.62f, 0.5f, 0.34f);

        // The card is a little larger than the ones next to it
        private static readonly Vector2 CardPosition = new Vector2(-6.85f, 2.1f);
        private const float CardScale = 1.6f;
        private const float MergedLeft = -4.9f;
        private const float MergedGap = 1.76f;
        private const float MergedScale = 1.25f;
        private const float DrawingGap = 1.2f;
        private const float DrawingScale = 0.85f;

        private readonly CardStage stage = new CardStage();

        private CardView card;
        private CardView stones;
        private CardView totem;
        private CardView mycologists;
        private CardView[] merged;
        private CardModificationInfo mycologistsChange;
        private Transform pageRoot;
        private Sprite paper;
        private float aspect;
        private bool drawing;

        public void Create()
        {
            stage.Create();
            CardStage.SetLampShown(false);
            card = new CardView(stage.Root, "With this sigil");
            stones = new CardView(stage.Root, "From the stones");
            totem = new CardView(stage.Root, "From a totem");
            mycologists = new CardView(stage.Root, "From the Mycologists");
            merged = new[] { stones, totem, mycologists };

            // Every time the game makes one it has other blood
            mycologistsChange = null;
            aspect = 0f;
        }

        public void Clear()
        {
            stage.Clear();
            pageRoot = null;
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
            Vector2 drawingPosition = new Vector2(left + 1.1f, -2.95f);
            CardStage.Place(card, drawing ? drawingPosition : CardPosition, drawing ? DrawingScale : CardScale, drawing ? DrawingGap : 2.1f);
            for (int i = 0; i < merged.Length; i++)
            {
                Vector2 position = drawing ? drawingPosition + new Vector2((i + 1) * DrawingGap, 0f) : new Vector2(MergedLeft + i * MergedGap, CardPosition.y);
                CardStage.Place(merged[i], position, drawing ? DrawingScale : MergedScale, drawing ? DrawingGap : MergedGap);
            }
            if (pageRoot != null)
            {
                pageRoot.gameObject.SetActive(!drawing);
            }
        }

        public void Show(SigilDocument document)
        {
            card.Show(SigilTestCard.Create(document), document.Problem == null ? null : "it can't be loaded now");
            ShowMerged(document);
            ShowPage(document);
        }

        /// <summary>
        /// The three ways in which a card gets a sigil or changes during a run, made the way the game does.
        /// Only what is an icon on the card can move to another one.
        /// </summary>
        private void ShowMerged(SigilDocument document)
        {
            Ability ability = SigilTestCard.FindAbility(document);
            foreach (CardView view in merged)
            {
                view.Shown = ability != Ability.None;
            }
            if (ability == Ability.None)
            {
                return;
            }

            stones.Show(SigilTestCard.CreateWithout(document, new CardModificationInfo(ability) { fromCardMerge = true }));
            bool onTotems = AbilitiesUtil.GetInfo(ability).metaCategories.Contains(AbilityMetaCategory.Part1Modular);
            totem.Show(SigilTestCard.CreateWithout(document, new CardModificationInfo(ability) { fromTotem = true }), onTotems ? null : "not on random cards");

            // They put two of the same card together
            CardInfo both = SigilTestCard.Create(document);
            mycologistsChange = mycologistsChange ?? DuplicateMergeSequencer.GetDuplicateMod(both.Attack, both.Health);
            mycologistsChange.attackAdjustment = both.Attack;
            mycologistsChange.healthAdjustment = both.Health;
            both.Mods.Add(mycologistsChange);
            mycologists.Show(both);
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
