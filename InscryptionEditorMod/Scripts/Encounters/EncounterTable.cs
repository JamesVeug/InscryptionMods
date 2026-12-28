using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Editing;
using TMPro;
using UnityEngine;

namespace InscryptionEditorMod.Encounters
{
    /// <summary>
    /// A card of the plan, as the table shows it.
    /// </summary>
    internal class PlannedCard
    {
        /// <summary>Null if it is of a mod that is not installed.</summary>
        public CardInfo Card;

        /// <summary>What is written below it, or in its place.</summary>
        public string Caption;

        public bool Picked;
    }

    /// <summary>
    /// The plan of an encounter on the table: a column for every turn, with its cards below each other.
    /// </summary>
    internal class EncounterTable
    {
        private const int MaxBands = 3;
        private const float MaxScale = 1.35f;
        private const float PickedScale = 1.08f;

        // Of a card with scale 1, with what is written below it
        private const float CellWidth = 1.42f;
        private const float CellHeight = 2.55f;
        private const float CardHeight = 1.9f;

        private const float HeaderHeight = 0.42f;
        private const float HeaderSize = 2.6f;
        private const float CaptionSize = 2f;
        private const float MinCaptionScale = 0.7f;

        // From the left edge of the screen and from the book
        private const float Margin = 0.35f;
        private const float BookEdge = -0.4f;

        private static readonly Color TextColor = new Color(0.9f, 0.68f, 0.42f);
        private static readonly Color PickedColor = new Color(1f, 0.95f, 0.8f);

        /// <summary>
        /// A card that stays for the next plan, because making one is slow.
        /// </summary>
        private class Place
        {
            public GameObject Holder;
            public CardView View;
            public CardInfo Shown;
        }

        private readonly CardStage table = new CardStage();
        private readonly List<Place> places = new List<Place>();
        private readonly List<TextMeshPro> texts = new List<TextMeshPro>();

        private int usedPlaces;
        private int usedTexts;

        public void Create()
        {
            table.Create();
            CardStage.SetLampShown(false);
        }

        public void Clear()
        {
            table.Clear();
            places.Clear();
            texts.Clear();
        }

        /// <param name="turns">The cards of each turn.</param>
        public void Show(List<List<PlannedCard>> turns)
        {
            usedPlaces = 0;
            usedTexts = 0;

            float left = -CardStage.HalfHeight * Screen.width / Screen.height + Margin;
            Vector2 space = new Vector2(BookEdge - left, (CardStage.HalfHeight - Margin) * 2f);
            int bands = GetBestBands(turns, space, out float scale);
            int columns = GetColumns(turns.Count, bands);

            float top = CardStage.HalfHeight - Margin;
            for (int start = 0; start < turns.Count; start += columns)
            {
                List<List<PlannedCard>> band = turns.Skip(start).Take(columns).ToList();
                for (int i = 0; i < band.Count; i++)
                {
                    float x = left + (i + 0.5f) * CellWidth * scale;
                    AddText($"Turn {start + i + 1}", new Vector2(x, top), CellWidth * scale, HeaderSize * Mathf.Clamp(scale, MinCaptionScale, 1f), HeaderHeight, TextColor);
                    for (int row = 0; row < band[i].Count; row++)
                    {
                        AddCard(band[i][row], new Vector2(x, top - HeaderHeight - (row * CellHeight + CardHeight * 0.5f) * scale), scale);
                    }
                    if (band[i].Count == 0)
                    {
                        AddText("nothing", new Vector2(x, top - HeaderHeight), CellWidth * scale, CaptionSize, HeaderHeight, TextColor);
                    }
                }
                top -= HeaderHeight + GetRows(band) * CellHeight * scale;
            }

            for (int i = 0; i < places.Count; i++)
            {
                places[i].Holder.SetActive(i < usedPlaces);
            }
            for (int i = 0; i < texts.Count; i++)
            {
                texts[i].gameObject.SetActive(i < usedTexts);
            }
        }

        #region Places

        /// <summary>
        /// Many turns do not fit next to each other, so they can go on below. This finds what makes the cards largest.
        /// </summary>
        private static int GetBestBands(List<List<PlannedCard>> turns, Vector2 space, out float scale)
        {
            int best = 1;
            scale = 0f;
            for (int bands = 1; bands <= MaxBands; bands++)
            {
                int columns = GetColumns(turns.Count, bands);
                int rows = 0;
                for (int start = 0; start < turns.Count; start += columns)
                {
                    rows += GetRows(turns.Skip(start).Take(columns));
                }
                float fitting = Mathf.Min(space.x / (columns * CellWidth), (space.y - bands * HeaderHeight) / (Mathf.Max(1, rows) * CellHeight), MaxScale);
                if (fitting > scale)
                {
                    best = bands;
                    scale = fitting;
                }
            }
            return best;
        }

        private static int GetColumns(int turns, int bands) => Mathf.Max(1, Mathf.CeilToInt(turns / (float)bands));

        private static int GetRows(IEnumerable<List<PlannedCard>> turns) => Mathf.Max(1, turns.Max(a => a.Count));

        #endregion

        private void AddCard(PlannedCard planned, Vector2 position, float scale)
        {
            Color color = planned.Picked ? PickedColor : TextColor;
            float width = CellWidth * scale;
            float captionScale = Mathf.Clamp(scale, MinCaptionScale, 1f);
            float captionHeight = (CellHeight - CardHeight - 0.08f) * scale;
            if (planned.Card == null)
            {
                AddText(planned.Caption, position + new Vector2(0f, CardHeight * 0.3f * scale), width, CaptionSize * captionScale, CardHeight * scale, color);
                return;
            }

            if (usedPlaces == places.Count)
            {
                GameObject holder = new GameObject("Planned Card");
                holder.transform.SetParent(table.Root, false);
                places.Add(new Place { Holder = holder, View = new CardView(holder.transform, null) });
            }
            Place place = places[usedPlaces++];
            place.Holder.SetActive(true);
            place.View.Place(new Vector3(position.x, position.y, CardStage.Distance), scale * (planned.Picked ? PickedScale : 1f), width);
            if (place.Shown != planned.Card)
            {
                place.Shown = planned.Card;
                place.View.Show(planned.Card);
            }
            if (!string.IsNullOrEmpty(planned.Caption))
            {
                AddText(planned.Caption, position - new Vector2(0f, (CardHeight * 0.5f + 0.05f) * scale), width, CaptionSize * captionScale, captionHeight, color);
            }
        }

        /// <param name="top">The middle of its upper edge.</param>
        private void AddText(string content, Vector2 top, float width, float size, float height, Color color)
        {
            if (usedTexts == texts.Count)
            {
                TextMeshPro made = new GameObject("Text").AddComponent<TextMeshPro>();
                made.transform.SetParent(table.Root, false);
                made.rectTransform.pivot = new Vector2(0.5f, 1f);
                made.font = EditorBook.FindFont();
                made.alignment = TextAlignmentOptions.Top;
                made.enableWordWrapping = true;
                made.enableAutoSizing = true;
                made.richText = false;
                texts.Add(made);
            }

            TextMeshPro text = texts[usedTexts++];
            text.gameObject.SetActive(true);
            text.transform.localPosition = new Vector3(top.x, top.y, CardStage.Distance);
            text.rectTransform.sizeDelta = new Vector2(width * 0.95f, height);
            text.fontSizeMax = size;
            text.fontSizeMin = size * 0.5f;
            text.color = color;
            text.text = content;
        }
    }
}
