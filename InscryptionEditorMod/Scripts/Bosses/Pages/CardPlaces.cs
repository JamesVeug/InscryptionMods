using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using TMPro;
using UnityEngine;

namespace InscryptionEditorMod.Bosses.Pages
{
    /// <summary>
    /// Four places of the board next to each other, each with a card or free.
    /// </summary>
    internal static class CardPlaces
    {
        private const float CellWidth = PageContent.Width / BossDocument.Slots;
        private const float CellHeight = 2.7f;
        private const float PortraitHeight = 1.8f;
        private const float NameSize = 0.55f;

        private static readonly Color CellColor = new Color(1f, 0.95f, 0.8f, 0.16f);

        /// <param name="get">One name for each place, empty for a free one.</param>
        public static void Add(PageContent content, EditorBook book, Func<List<string>> get)
        {
            content.Add(CellHeight + 0.2f, (page, y) =>
            {
                for (int i = 0; i < BossDocument.Slots; i++)
                {
                    int index = i;
                    string id = get()[index];
                    Rect cell = new Rect(PageContent.Left + index * CellWidth, y + 0.1f, CellWidth - 0.2f, CellHeight);
                    page.Box(cell, CellColor);
                    if (id.Length == 0)
                    {
                        page.Text("+", cell, 1.1f, TextAlignmentOptions.Center, PageSurface.FadedInk);
                    }
                    else
                    {
                        CardInfo card = CardManager.AllCardsCopy.CardByName(id);
                        page.Icon(card == null ? null : card.portraitTex, new Rect(cell.x + 0.1f, cell.y, cell.width - 0.2f, PortraitHeight));
                        page.Text(Names.OfCard(id), new Rect(cell.x, cell.y + PortraitHeight, cell.width, cell.height - PortraitHeight), NameSize, TextAlignmentOptions.Center);
                    }
                    page.Area(cell, $"Place {index + 1} from the left. Click to pick a card", () => Show(book, get, index));
                }
            });
        }

        private static void Show(EditorBook book, Func<List<string>> get, int index)
        {
            List<PickerOption> options = GameLists.GetCards();
            options.Insert(0, new PickerOption(string.Empty, "No card"));
            book.Show(new Picker
            {
                Title = $"Place {index + 1}",
                Options = options,
                IsPicked = a => a == get()[index],
                Pick = option => book.Document.Change(Refresh.Contents, () => get()[index] = option.Id)
            });
        }
    }
}
