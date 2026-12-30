using System;
using System.Collections.Generic;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;
using ChangeType = JLPlugin.Data.BossData.ChangeType;
using Place = JLPlugin.Data.BossData.Place;
using Side = JLPlugin.Data.BossData.Side;

namespace InscryptionEditorMod.Bosses.Pages
{
    /// <summary>
    /// The candles, what Leshy plays with each of them, and what happens in between.
    /// </summary>
    public class BossPhasesPage : BookPage<BossDocument>
    {
        private const int MaxDamage = 4;

        private static readonly string[] CandleNames = { "One", "Two", "Three" };

        // The change that is open, and the list it is in: undo and another phase have another list
        private int openChange = -1;
        private List<BossChange> openList;

        private BossPhase Phase => Document.Phase;

        private List<BossChange> Changes => Phase.changes;

        public override string Title => "Phases";

        public override void Build(PageContent content)
        {
            content.Choice("Candles", CandleNames, Document.Info.phases.Count - 1, a => Document.SetPhaseCount(a + 1), "Each candle is a phase. The bosses of the game have two, and Leshy has three. Click for the next choice");
            PhaseButtons.Add(content, Book, Document);

            content.Heading($"Phase {Document.PickedPhase + 1}");
            bool first = Document.PickedPhase == 0;
            content.Value("Encounter", Phase.encounter == null ? GetEmptyName() : Names.Spaced(Phase.encounter) + (BossData.FindEncounter(Phase.encounter) == null ? " (missing)" : ""),
                first ? "What Leshy plays. The menu Encounters makes your own" : "What Leshy plays from here on", ShowEncounters);
            if (first)
            {
                return;
            }

            if (openList != Changes)
            {
                openChange = -1;
                openList = Changes;
            }
            content.Heading("When it starts");
            for (int i = 0; i < Changes.Count; i++)
            {
                AddChange(content, i);
            }
            content.Button("Add a change...", ShowTypes, "They happen from top to bottom, before Leshy says that the phase begins");
        }

        #region Encounter

        private string GetEmptyName() => Document.PickedPhase == 0 ? "Any of the region" : "Goes on as before";

        private void ShowEncounters()
        {
            List<PickerOption> options = GameLists.GetEncounters();
            options.Insert(0, new PickerOption(string.Empty, GetEmptyName(), Document.PickedPhase == 0 ? "One of the encounters of the region, as in its other battles" : "The encounter of the phase before is played on"));
            Book.Show(new Picker
            {
                Title = "Encounter",
                Options = options,
                IsPicked = a => a == (Phase.encounter ?? string.Empty),
                Pick = option => Document.Change(Refresh.Contents, () => Phase.encounter = option.Id.Length == 0 ? null : option.Id)
            });
        }

        #endregion

        #region Changes

        private void ShowTypes()
        {
            Book.Show(new Picker
            {
                Title = "Add a change",
                Options = BossChanges.GetTypes(),
                Pick = option =>
                {
                    Document.Change(Refresh.Contents, () => Changes.Add(BossChanges.Create(option.Id)));
                    Open(Changes.Count - 1);
                }
            });
        }

        /// <summary>
        /// Shows the rows of a change.
        /// </summary>
        /// <param name="index">From 0. -1 for none.</param>
        public void Open(int index)
        {
            openChange = index;
            openList = Changes;
        }

        private void AddChange(PageContent content, int index)
        {
            BossChange change = Changes[index];
            bool open = index == openChange;
            content.Item($"{index + 1}. {BossChanges.Describe(change)}", () => Do(() => Changes.RemoveAt(index), -1), open ? "Click to close it" : "Click to change it", () =>
            {
                Open(open ? -1 : index);
                Book.Rebuild();
            }, keepWithNext: open);
            if (open)
            {
                AddDetails(content, change, index);
            }
        }

        private void AddDetails(PageContent content, BossChange change, int index)
        {
            switch (BossChanges.GetChangeType(change))
            {
                case ChangeType.ClearBoard:
                    AddSide(content, change, BossChanges.SideNames);
                    break;
                case ChangeType.ReplaceCards:
                    AddSide(content, change, BossChanges.SideNames);
                    content.Value("   Which cards", change.from == null ? "All of them" : Names.OfCard(change.from), "All cards of that side, or only one kind",
                        () => ShowCards("Which cards", "All of them", change.from, a => change.from = a.Length == 0 ? null : a));
                    AddCards(content, change, "   Into", "More than one take turns, from left to right");
                    break;
                case ChangeType.AddCards:
                    AddPlace(content, change);
                    break;
                case ChangeType.ChangeScales:
                    content.Choice("   Teeth for", new[] { "Leshy", "You" }, (int)BossChanges.GetSide(change) == 1 ? 1 : 0, a => Do(() => change.side = (a == 1 ? Side.Player : Side.Opponent).ToString(), index), "Whose side of the scales goes down");
                    content.WholeSlider("   How many", () => change.amount ?? 1, a => change.amount = a, 1, MaxDamage, Refresh.Contents);
                    break;
            }

            content.Buttons(
                new PageButton("Earlier", () => Move(index, index - 1)),
                new PageButton("Later", () => Move(index, index + 1)));
            content.Space(0.3f);
        }

        private void AddSide(PageContent content, BossChange change, string[] names)
        {
            content.Choice("   Side", names, (int)BossChanges.GetSide(change), a => Document.Change(Refresh.Contents, () => change.side = ((Side)a).ToString()));
        }

        private void AddPlace(PageContent content, BossChange change)
        {
            Place place = BossChanges.GetPlace(change);
            content.Value("   Where", BossChanges.GetTitle(place), BossChanges.GetHint(place), () => Book.Show(new Picker
            {
                Title = "Where",
                Options = BossChanges.GetPlaces(),
                IsPicked = a => a == place.ToString(),
                Pick = option => Document.Change(Refresh.Contents, () => BossChanges.SetPlace(change, option.Id))
            }));
            if (BossChanges.HasSide(place))
            {
                AddSide(content, change, new[] { BossChanges.SideNames[0], BossChanges.SideNames[1] });
            }
            if (place == Place.Slots)
            {
                CardPlaces.Add(content, Book, () => change.cards);
                return;
            }
            AddCards(content, change, "   Cards", place == Place.OppositeCards ? "More than one take turns, from left to right" : null);
        }

        private void AddCards(PageContent content, BossChange change, string label, string hint)
        {
            content.Value(label, change.cards.Count == 0 ? "None yet" : string.Empty, hint);
            List<PickerOption> known = change.cards.Count == 0 ? new List<PickerOption>() : GameLists.GetCards();
            for (int i = 0; i < change.cards.Count; i++)
            {
                int index = i;
                PickerOption option = known.Find(a => a.Id == change.cards[index]);
                content.Item(Names.OfCard(change.cards[index]), () => Do(() => change.cards.RemoveAt(index), openChange), icon: () => option?.Preview?.Invoke());
            }
            content.Button("Add a card...", () => ShowCards("Add a card", null, null, change.cards.Add));
        }

        /// <param name="empty">What it is called to have none. Null if one has to be picked.</param>
        private void ShowCards(string title, string empty, string picked, Action<string> pick)
        {
            List<PickerOption> options = GameLists.GetCards();
            if (empty != null)
            {
                options.Insert(0, new PickerOption(string.Empty, empty));
            }
            Book.Show(new Picker
            {
                Title = title,
                Options = options,
                IsPicked = a => a == picked,
                Pick = option => Document.Change(Refresh.Contents, () => pick(option.Id))
            });
        }

        private void Move(int index, int to)
        {
            if (to < 0 || to >= Changes.Count)
            {
                return;
            }
            Do(() =>
            {
                BossChange moved = Changes[index];
                Changes.RemoveAt(index);
                Changes.Insert(to, moved);
            }, to);
        }

        /// <param name="open">The change that is open afterwards, or -1.</param>
        private void Do(Action change, int open)
        {
            Document.Change(Refresh.Contents, change);
            Open(open);
            Book.Rebuild();
        }

        #endregion
    }
}
