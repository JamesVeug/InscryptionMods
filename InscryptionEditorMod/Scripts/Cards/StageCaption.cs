using InscryptionEditorMod.Book;
using TMPro;
using UnityEngine;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// The words below something on the <see cref="CardStage"/>.
    /// </summary>
    public class StageCaption
    {
        private const float Size = 2.4f;

        // Three lines, for where the cards are close together
        private const float Height = 0.78f;

        // Smaller cards do not get smaller letters than this
        private const float MinScale = 0.8f;

        private readonly TextMeshPro text;
        private readonly string title;

        /// <param name="top">Where it starts, in the holder.</param>
        public StageCaption(Transform holder, string title, float top)
        {
            this.title = title;
            text = new GameObject("Caption").AddComponent<TextMeshPro>();
            text.transform.SetParent(holder, false);
            text.transform.localPosition = new Vector3(0f, top, 0f);
            text.rectTransform.pivot = new Vector2(0.5f, 1f);
            text.font = EditorBook.FindFont();
            text.alignment = TextAlignmentOptions.Top;
            text.color = new Color(0.9f, 0.68f, 0.42f);
            text.enableWordWrapping = true;
            text.enableAutoSizing = true;
        }

        /// <param name="scale">Of the holder.</param>
        /// <param name="width">How far it is to what lies next to it.</param>
        public void Place(float scale, float width)
        {
            float textScale = Mathf.Max(scale, MinScale) / scale;
            text.rectTransform.sizeDelta = new Vector2(width / scale * 0.95f, Height * textScale);
            text.fontSizeMax = Size * textScale;
            text.fontSizeMin = text.fontSizeMax * 0.5f;
        }

        /// <param name="remark">A second line, or null.</param>
        public void Show(string remark) => text.text = string.IsNullOrEmpty(remark) ? title : $"{title}\n<size=85%><alpha=#B0>{remark}";
    }
}
