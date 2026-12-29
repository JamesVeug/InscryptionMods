using DiskCardGame;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// A page of the rulebook on the table: filled by the game, on paper of the same shape.
    /// </summary>
    internal class RulebookView
    {
        private static readonly Color PaperColor = new Color(0.62f, 0.5f, 0.34f);

        private readonly Transform holder;
        private readonly SpriteRenderer paper;
        private GameObject page;

        /// <summary>For when something else is in its place.</summary>
        public bool Shown { set => holder.gameObject.SetActive(value); }

        /// <param name="usedPart">Where the game has something on this kind of page. The rest of it is empty.</param>
        public RulebookView(Transform root, Vector3 position, float scale, Rect usedPart)
        {
            holder = new GameObject("Rulebook Page").transform;
            holder.SetParent(root, false);
            holder.localPosition = position;
            holder.localScale = Vector3.one * scale;

            paper = new GameObject("Paper").AddComponent<SpriteRenderer>();
            paper.transform.SetParent(holder, false);
            paper.transform.localPosition = new Vector3(usedPart.center.x, usedPart.center.y, 0.05f);
            paper.transform.localScale = new Vector3(usedPart.width, usedPart.height, 1f);
            paper.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            paper.color = PaperColor;
            paper.sortingOrder = -1;
            paper.gameObject.layer = root.gameObject.layer;
            paper.enabled = false;
        }

        /// <param name="content">What the game gives this kind of page to fill it.</param>
        public void Show(PageRangeType type, params object[] content)
        {
            Clear();
            RuleBookController rulebook = Singleton<RuleBookController>.Instance;
            if (rulebook == null)
            {
                return;
            }

            page = Object.Instantiate(rulebook.bookInfo.pageRanges.Find(a => a.type == type).rangePrefab, holder);
            page.GetComponent<RuleBookPage>().FillPage(string.Empty, content);

            // In the rulebook another camera draws it
            foreach (Transform part in page.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = holder.gameObject.layer;
            }
            paper.enabled = true;
        }

        /// <summary>
        /// Takes the page away, for something without one.
        /// </summary>
        public void Clear()
        {
            paper.enabled = false;
            if (page != null)
            {
                page.SetActive(false);
                Object.Destroy(page);
                page = null;
            }
        }
    }
}
