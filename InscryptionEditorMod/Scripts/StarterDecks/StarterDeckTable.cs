using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Cards;
using UnityEngine;

namespace InscryptionEditorMod.StarterDecks
{
    /// <summary>
    /// The deck on the empty table: the way the start screen shows it, and its cards as they are in the run.
    /// </summary>
    public class StarterDeckTable
    {
        // Of a card, with the space to the next one
        private const float CardWidth = 1.34f;
        private const float CardHeight = 2.02f;
        private const float MaxScale = 1.9f;

        private const float Margin = 0.35f;

        /// <summary>The book begins here.</summary>
        private const float Right = -0.35f;

        /// <summary>The height of the start screen, with its caption.</summary>
        private const float StartScreenHeight = 3.1f;

        /// <summary>The height of the cards while the icon is drawn above them.</summary>
        private const float RowHeight = 2.1f;

        /// <summary>The width next to the icon that is drawn.</summary>
        private const float SideWidth = 2.5f;

        private readonly CardStage stage = new CardStage();
        private readonly List<CardView> cards = new List<CardView>();
        private StartScreenView startScreen;
        private int shownCards;

        private bool drawing;
        private float aspect;

        public void Create()
        {
            stage.Create();
            CardStage.SetLampShown(false);
            startScreen = new StartScreenView(stage.Root);
            Arrange();
        }

        public void Clear()
        {
            stage.Clear();
            cards.Clear();
            startScreen = null;
            shownCards = 0;
        }

        /// <summary>
        /// Makes room for the icon while it is being drawn. How the game shows it stays in view.
        /// </summary>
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

        public void ShowIcon(StarterDeckDocument document) => startScreen.ShowIcon(document.Icon);

        public void ShowCards(StarterDeckDocument document)
        {
            List<CardInfo> infos = document.GetInstalledCards();
            startScreen.ShowCards(infos);
            while (cards.Count < infos.Count)
            {
                cards.Add(new CardView(stage.Root, null));
            }
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].Shown = i < infos.Count;
                if (i < infos.Count)
                {
                    cards[i].Show(infos[i]);
                }
            }
            shownCards = infos.Count;
            Arrange();
        }

        private void Arrange()
        {
            // The icon that is drawn is at the left edge of the screen, so everything goes along with that
            float left = -CardStage.HalfHeight * aspect + Margin;
            float top = CardStage.HalfHeight - Margin;
            float bottom = -CardStage.HalfHeight + Margin;
            if (drawing)
            {
                startScreen.Place(new Rect(Right - SideWidth, top - StartScreenHeight, SideWidth, StartScreenHeight), false);
                PlaceCards(Rect.MinMaxRect(left, bottom, Right, bottom + RowHeight));
            }
            else
            {
                startScreen.Place(Rect.MinMaxRect(left, top - StartScreenHeight, Right, top), true);
                PlaceCards(Rect.MinMaxRect(left, bottom, Right, top - StartScreenHeight - Margin));
            }
        }

        /// <summary>
        /// In as many rows as make them the largest.
        /// </summary>
        private void PlaceCards(Rect space)
        {
            if (shownCards == 0)
            {
                return;
            }

            int rows = Enumerable.Range(1, shownCards).OrderByDescending(a => GetScale(space, a)).First();
            int columns = Mathf.CeilToInt(shownCards / (float)rows);
            float scale = GetScale(space, rows);
            for (int i = 0; i < shownCards; i++)
            {
                int row = i / columns;
                int inRow = Mathf.Min(columns, shownCards - row * columns);
                float x = space.center.x + (i % columns - (inRow - 1) * 0.5f) * CardWidth * scale;
                float y = space.center.y - (row - (rows - 1) * 0.5f) * CardHeight * scale;
                CardStage.Place(cards[i], new Vector2(x, y), scale, CardWidth);
            }
        }

        private float GetScale(Rect space, int rows)
        {
            int columns = Mathf.CeilToInt(shownCards / (float)rows);
            return Mathf.Min(MaxScale, space.width / (columns * CardWidth), space.height / (rows * CardHeight));
        }
    }
}
