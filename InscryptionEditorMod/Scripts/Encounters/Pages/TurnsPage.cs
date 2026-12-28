using System;
using System.Collections.Generic;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using TMPro;
using UnityEngine;
using EncounterData = JLPlugin.Data.EncounterData;

namespace InscryptionEditorMod.Encounters.Pages
{
    /// <summary>
    /// The plan as a grid: a line for every turn, with its cards next to each other. A click on one opens what can happen to it.
    /// </summary>
    public class TurnsPage : BookPage<EncounterDocument>
    {
        private const int CellsPerLine = 5;
        private const float LabelWidth = 1.5f;
        private const float CellWidth = (PageContent.Width - LabelWidth) / CellsPerLine;
        private const float LineHeight = 2.55f;
        private const float PortraitHeight = 1.7f;
        private const float NameSize = 0.5f;

        private static readonly Color PickedColor = new Color(0.86f, 0.55f, 0.27f, 0.55f);

        private static readonly string[] LaterChoices = { "It stays", "It is replaced", "It is left out" };

        private List<EncounterData.TurnInfo> Turns => Document.Info.turns;

        public override string Title => "Turns";

        public override void Build(PageContent content)
        {
            content.Heading("What Leshy plays");
            content.Note("Turn 1 is there before you start. Leshy puts the cards of a turn in free places, at most four; what does not fit is not played.");
            for (int i = 0; i < Turns.Count; i++)
            {
                AddTurn(content, i);
                if (Document.PickedTurn == i && Document.PickedCard >= 0)
                {
                    AddCardDetails(content, i, Document.PickedCard);
                }
                else if (Document.PickedTurn == i)
                {
                    AddTurnDetails(content, i);
                }
            }
            content.Space(0.2f);
            content.Button("Add a turn", () => Do(() => Document.AddTurn(Turns.Count)));
        }

        /// <summary>
        /// Changes the document and shows the page again.
        /// </summary>
        private void Do(Action action)
        {
            action();
            Book.Rebuild();
        }

        #region Grid

        private void AddTurn(PageContent content, int turn)
        {
            List<EncounterData.TurnCardInfo> cards = Turns[turn].cardInfo;

            // One more cell to add a card
            int lines = cards.Count / CellsPerLine + 1;
            content.Add(lines * LineHeight, (page, y) =>
            {
                Rect label = new Rect(PageContent.Left, y + 0.1f, LabelWidth - 0.1f, LineHeight - 0.2f);
                if (Document.PickedTurn == turn && Document.PickedCard < 0)
                {
                    page.Box(label, PickedColor, 0);
                }
                page.Text($"{turn + 1}", label, 1.1f, TextAlignmentOptions.Center);
                page.Area(label, $"Turn {turn + 1}: move or remove it", () => Do(() => Document.Pick(Document.PickedTurn == turn && Document.PickedCard < 0 ? -1 : turn, -1)));

                for (int i = 0; i < cards.Count; i++)
                {
                    DrawCard(page, GetCell(y, i), turn, i);
                }

                Rect add = GetCell(y, cards.Count);
                page.Text("+", add, 1.1f, TextAlignmentOptions.Center, PageSurface.FadedInk);
                page.Area(add, "Add a card to this turn", () => ShowCards("Add a card", null, id => Document.AddCard(turn, new EncounterData.TurnCardInfo { card = id })));
                page.Box(new Rect(PageContent.Left, y + lines * LineHeight - 0.05f, PageContent.Width, 0.05f), PageSurface.Line);
            }, Document.PickedTurn == turn);
        }

        private static Rect GetCell(float y, int index)
        {
            return new Rect(PageContent.Left + LabelWidth + index % CellsPerLine * CellWidth, y + index / CellsPerLine * LineHeight + 0.1f, CellWidth - 0.1f, LineHeight - 0.2f);
        }

        private void DrawCard(PageSurface page, Rect cell, int turn, int index)
        {
            EncounterData.TurnCardInfo card = Turns[turn].cardInfo[index];
            bool picked = Document.PickedTurn == turn && Document.PickedCard == index;
            if (picked)
            {
                page.Box(cell, PickedColor, 0);
            }

            string id = card.card.Length > 0 ? card.card : card.difficultyReplacement;
            CardInfo info = CardManager.AllCardsCopy.CardByName(id);
            page.Icon(info == null ? null : info.portraitTex, new Rect(cell.x + 0.1f, cell.y, cell.width - 0.2f, PortraitHeight));
            page.Text(GetName(id), new Rect(cell.x, cell.y + PortraitHeight, cell.width, cell.height - PortraitHeight), NameSize, TextAlignmentOptions.Center);
            if (CardTexts.Describe(card).Length > 0)
            {
                // Something can happen to it
                page.Text("*", new Rect(cell.xMax - 0.5f, cell.y, 0.4f, 0.7f), 0.9f, TextAlignmentOptions.Center);
            }

            string texts = CardTexts.Describe(card).Replace("\n", ", ");
            page.Area(cell, texts.Length == 0 ? "Always comes. Click to change it" : texts, () => Do(() => Document.Pick(picked ? -1 : turn, picked ? -1 : index)));
        }

        #endregion

        #region Details

        private void AddTurnDetails(PageContent content, int turn)
        {
            content.Buttons(
                new PageButton("Earlier", () => Do(() => Document.MoveTurn(turn, turn - 1))),
                new PageButton("Later", () => Do(() => Document.MoveTurn(turn, turn + 1))),
                new PageButton("Remove", () => Do(() => Document.RemoveTurn(turn)), "Take this turn out of the plan"));
            content.Button("Insert a turn before it", () => Do(() => Document.AddTurn(turn)), "A turn without cards gives the player time");
            content.Space(0.3f);
        }

        private void AddCardDetails(PageContent content, int turn, int index)
        {
            EncounterData.TurnCardInfo card = Turns[turn].cardInfo[index];
            content.Value("Card", card.card.Length == 0 ? "None at first" : GetName(card.card), "Click to pick another one", () => ShowCards("Card", card.card, id => SetCard(card, id)));

            content.WholeSlider("From difficulty", () => card.minDifficulty.Value, a => card.minDifficulty = a, 0, EncounterDocument.MaxDifficulty, Refresh.Contents, "It is left out below this");
            content.WholeSlider("Up to difficulty", () => card.maxDifficulty.Value, a => card.maxDifficulty = Math.Max(1, a), 1, EncounterDocument.MaxDifficulty, Refresh.Contents, "It is left out above this");
            content.WholeSlider("Random card %", () => card.randomReplaceChance.Value, a => card.randomReplaceChance = a, 0, 100, Refresh.Contents, "The chance that it is one of the random cards instead");
            if (card.randomReplaceChance > 0 && Document.Info.randomReplacementCards.Count == 0)
            {
                content.Note("There are no random cards yet. Add some on the page Random.");
            }

            int later = card.difficultyReplacement.Length > 0 ? 1 : card.difficultyReq > 0 ? 2 : 0;
            content.Choice("When it gets harder", LaterChoices, later, a => SetLater(card, a), "What happens to it at a higher difficulty. Click for the next one");
            if (later == 1)
            {
                content.Value("Replaced by", GetName(card.difficultyReplacement), "Click to pick another one", () => ShowReplacements(card));
            }
            if (later > 0)
            {
                content.WholeSlider("At difficulty", () => card.difficultyReq.Value, a => card.difficultyReq = a, later == 1 ? 0 : 1, EncounterDocument.MaxDifficulty, Refresh.Contents);
            }

            content.Buttons(
                new PageButton("Turn earlier", () => Do(() => Document.MoveCard(turn, index, turn - 1))),
                new PageButton("Turn later", () => Do(() => Document.MoveCard(turn, index, turn + 1))));
            content.Buttons(
                new PageButton("Copy", () => Do(() => Document.AddCard(turn, new EncounterData.TurnCardInfo
                {
                    card = card.card,
                    minDifficulty = card.minDifficulty,
                    maxDifficulty = card.maxDifficulty,
                    randomReplaceChance = card.randomReplaceChance,
                    difficultyReq = card.difficultyReq,
                    difficultyReplacement = card.difficultyReplacement
                })), "The same card once more in this turn"),
                new PageButton("Remove", () => Do(() => Document.RemoveCard(turn, index))));
            content.Space(0.3f);
        }

        private void SetCard(EncounterData.TurnCardInfo card, string id) => Document.Change(Refresh.Contents, () => card.card = id);

        private void SetLater(EncounterData.TurnCardInfo card, int choice)
        {
            if (choice == 1)
            {
                // It is only replaced once there is something to replace it with
                ShowReplacements(card);
                return;
            }
            Document.Change(Refresh.Contents, () =>
            {
                card.difficultyReplacement = string.Empty;
                card.difficultyReq = choice == 0 ? 0 : Math.Max(card.difficultyReq.Value, 1);
            });
        }

        private void ShowReplacements(EncounterData.TurnCardInfo card)
        {
            ShowCards("Replaced by", card.difficultyReplacement, id => Document.Change(Refresh.Contents, () =>
            {
                card.difficultyReplacement = id;
                card.difficultyReq = card.difficultyReq > 0 ? card.difficultyReq : Document.Difficulty;
            }));
        }

        private void ShowCards(string title, string picked, Action<string> pick)
        {
            Book.Show(new Picker
            {
                Title = title,
                Options = GameLists.GetCards(),
                IsPicked = a => a == picked,
                Pick = option => pick(option.Id)
            });
        }

        private static string GetName(string id) => id.Length == 0 ? "None" : Names.OfCard(id);

        #endregion
    }
}
