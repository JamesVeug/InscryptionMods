using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using GBC;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Drawing;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.StarterDecks
{
    /// <summary>
    /// The deck as the player picks it for a run: the icon and the small cards of that screen, made of its own objects.
    /// </summary>
    public class StartScreenView
    {
        private const string ScreenPrefab = "prefabs/ui/ascension/AscensionStarterDeckScreen";

        // Sizes on that screen
        private static readonly Vector2 IconSize = new Vector2(0.65f, 0.44f);
        private static readonly Vector2 CardSize = new Vector2(0.42f, 0.56f);
        private const float CardGap = 0.5f;
        private const float CloseCardGap = 0.425f;

        /// <summary>With more cards the screen puts them closer together.</summary>
        private const int MaxWideCards = 8;

        /// <summary>The cards further from the middle than this are not on the screen.</summary>
        private const float MaxCardOffset = 2.5f;

        private const float Gap = 0.25f;
        private const float CaptionHeight = 0.45f;

        // Behind the sprites, which all have an order of 0 or higher
        private const int BackOrder = -100;

        private static readonly Color BackColor = new Color(0.02f, 0.015f, 0.01f);

        private static AscensionChooseStarterDeckScreen screenPrefab;

        private readonly Transform holder;
        private readonly SpriteRenderer back;
        private readonly TextMeshPro caption;
        private readonly Transform icon;
        private readonly SpriteMask iconMask;
        private readonly Transform row;
        private readonly List<PixelSelectableCard> cards = new List<PixelSelectableCard>();

        private Rect space;
        private bool withCards;
        private int shownCards;

        private static AscensionChooseStarterDeckScreen Screen => screenPrefab != null ? screenPrefab
            : screenPrefab = Resources.Load<GameObject>(ScreenPrefab).GetComponentInChildren<AscensionChooseStarterDeckScreen>(true);

        /// <summary>What is less visible than this is not on the start screen at all.</summary>
        public static float SmallestOpacity => Screen.deckIcons[0].iconRenderer.alphaCutoff;

        public StartScreenView(Transform root)
        {
            holder = new GameObject("Start Screen").transform;
            holder.SetParent(root, false);

            back = new GameObject("Back").AddComponent<SpriteRenderer>();
            back.transform.SetParent(holder, false);
            back.sprite = PageSurface.ToSprite(Texture2D.whiteTexture);
            back.color = BackColor;
            back.sortingOrder = BackOrder;

            caption = new GameObject("Caption").AddComponent<TextMeshPro>();
            caption.transform.SetParent(holder, false);
            caption.font = EditorBook.FindFont();
            caption.alignment = TextAlignmentOptions.Center;
            caption.color = new Color(0.9f, 0.68f, 0.42f);
            caption.fontSize = 2.4f;
            caption.text = "On the start screen";

            // Its scripts belong to the menu. The colored picture and the mask that cuts the icon out of it are enough
            GameObject inactive = new GameObject("Icon");
            inactive.SetActive(false);
            GameObject copy = Object.Instantiate(Screen.deckIcons[0].gameObject, inactive.transform);
            iconMask = copy.GetComponent<AscensionStarterDeckIcon>().iconRenderer;
            copy.GetComponent<AscensionStarterDeckIcon>().conqueredRenderer.enabled = false;
            foreach (MonoBehaviour script in copy.GetComponentsInChildren<MonoBehaviour>(true))
            {
                Object.DestroyImmediate(script);
            }
            copy.SetActive(true);
            copy.transform.localPosition = Vector3.zero;
            icon = inactive.transform;
            icon.SetParent(holder, false);
            SetLayer(icon);
            icon.gameObject.SetActive(true);

            row = new GameObject("Cards").transform;
            row.SetParent(holder, false);
        }

        public void ShowIcon(EditorPicture picture) => iconMask.sprite = picture?.Sprite;

        public void ShowCards(List<CardInfo> infos)
        {
            while (cards.Count < infos.Count)
            {
                PixelSelectableCard card = Object.Instantiate(Screen.cards[0], row);
                HideLock(card);
                SetLayer(card.transform);
                cards.Add(card);
            }

            float gap = infos.Count > MaxWideCards ? CloseCardGap : CardGap;
            for (int i = 0; i < cards.Count; i++)
            {
                float offset = gap * (i - (infos.Count - 1) * 0.5f);
                cards[i].gameObject.SetActive(i < infos.Count && Mathf.Abs(offset) <= MaxCardOffset);
                cards[i].transform.localPosition = new Vector3(offset, 0f, 0f);
                if (cards[i].gameObject.activeSelf)
                {
                    cards[i].SetInfo(CardView.WithoutTalk(CardView.WithoutMissing(infos[i])));
                    cards[i].SetEnabled(false);
                }
            }
            shownCards = cards.Count(a => a.gameObject.activeSelf);
            Arrange();
        }

        /// <param name="newSpace">From the middle of the screen.</param>
        /// <param name="showCards">Otherwise only the icon.</param>
        public void Place(Rect newSpace, bool showCards)
        {
            space = newSpace;
            withCards = showCards;
            Arrange();
        }

        private void Arrange()
        {
            holder.localPosition = new Vector3(space.center.x, space.center.y, CardStage.Distance);
            PageSurface.SetSize(back, space.size);
            back.transform.localPosition = new Vector3(-space.width * 0.5f, space.height * 0.5f, 0f);
            caption.rectTransform.sizeDelta = new Vector2(space.width, CaptionHeight);
            caption.transform.localPosition = new Vector3(0f, -space.height * 0.5f + CaptionHeight * 0.6f, 0f);

            // The icon and the row of cards as large as fit next to each other
            Vector2 inside = new Vector2(space.width - Gap * 2f, space.height - CaptionHeight - Gap * 2f);
            float rowWidth = withCards && shownCards > 0 ? CardGap * (shownCards - 1) + CardSize.x : 0f;
            float width = IconSize.x + (rowWidth > 0f ? Gap + rowWidth : 0f);
            float height = rowWidth > 0f ? CardSize.y : IconSize.y;
            float scale = Mathf.Min(inside.x / width, inside.y / height);
            float y = CaptionHeight * 0.5f;

            icon.localScale = Vector3.one * scale;
            icon.localPosition = new Vector3((IconSize.x - width) * 0.5f * scale, y, 0f);
            row.gameObject.SetActive(rowWidth > 0f);
            row.localScale = Vector3.one * scale;
            row.localPosition = new Vector3((width - rowWidth) * 0.5f * scale, y, 0f);
        }

        /// <summary>
        /// The screen covers the cards of a deck that is not unlocked yet.
        /// </summary>
        private static void HideLock(PixelSelectableCard card)
        {
            Sprite locked = Screen.cardLockedSprites[0].sprite;
            foreach (SpriteRenderer part in card.GetComponentsInChildren<SpriteRenderer>(true).Where(a => a.sprite == locked))
            {
                part.enabled = false;
            }
        }

        private void SetLayer(Transform part)
        {
            foreach (Transform child in part.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = holder.gameObject.layer;
            }
        }
    }
}
