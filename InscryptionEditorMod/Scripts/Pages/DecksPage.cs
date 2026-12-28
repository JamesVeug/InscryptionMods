using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Testing;

namespace InscryptionEditorMod.Pages
{
    /// <summary>
    /// What is in the decks to test with, and making others. They are saved at once, because they are no part of the mod.
    /// </summary>
    public class DecksPage : BookPage
    {
        private const int MaxSigilsOfChange = 4;

        private TestDeck deck;

        public override string Title => "Test decks";
        public override string Tab => "Decks";

        public override void OnOpened()
        {
            string current = Document.Test.Deck;
            deck = TestDecks.All.FirstOrDefault(a => a.name == current) ?? TestDecks.All.FirstOrDefault(a => a.name == deck?.name) ?? TestDecks.All.First();
        }

        public override void Build(PageContent content)
        {
            bool own = !TestDecks.IsBuiltIn(deck);
            content.Value("Deck", deck.name, "Look at another one", ShowDecks);
            content.Note(deck.description);
            if (own)
            {
                content.TextField("Name", () => deck.name, Rename);
                content.Buttons(new PageButton("Use it", Use), new PageButton("Copy", Copy), new PageButton("Delete", AskToDelete));
            }
            else
            {
                content.Buttons(new PageButton("Use it", Use, "In the next battle"), new PageButton("Copy to change", Copy));
            }
            content.Button("New deck", () => Open(TestDecks.CreateNew()));

            for (int i = 0; i < deck.stages.Count; i++)
            {
                AddStage(content, deck.stages[i], i, own);
            }
        }

        private void AddStage(PageContent content, TestDeckStage stage, int index, bool own)
        {
            content.Heading(index == 0 ? TestDecks.StageNames[0] : "+ " + TestDecks.StageNames[index]);
            foreach (string card in stage.remove)
            {
                content.Item("Without " + Names.OfCard(card), own ? Change(() => stage.remove.Remove(card)) : null);
            }
            foreach (string card in stage.add)
            {
                content.Item(Names.OfCard(card), own ? Change(() => stage.add.Remove(card)) : null);
            }
            foreach (TestCardChange change in stage.change)
            {
                content.Item(Describe(change), own ? Change(() => stage.change.Remove(change)) : null);
            }
            if (stage.HasTotem)
            {
                content.Item($"Totem: {Names.WithoutGuid(stage.totemTribe)} with {SigilName(stage.totemSigil)}", own ? Change(() => stage.totemTribe = stage.totemSigil = null) : null);
            }
            if (own)
            {
                content.Buttons(
                    new PageButton("Card...", () => AddCards(stage)),
                    new PageButton("Sigil...", () => AddSigil(stage, index), "On one of the cards the deck has here"),
                    new PageButton("Totem...", () => PickTotem(stage)));
            }
            content.Note("In the pack: " + string.Join(", ", TestDecks.GetItems(deck, index + 1).Select(GameLists.GetItemName)));
        }

        private static string Describe(TestCardChange change)
        {
            List<string> parts = change.sigils.Select(SigilName).ToList();
            if (change.attack != 0)
            {
                parts.Add($"{change.attack:+0;-0} power");
            }
            if (change.health != 0)
            {
                parts.Add($"{change.health:+0;-0} health");
            }
            return $"{Names.OfCard(change.card)}: {string.Join(", ", parts)}";
        }

        private static string SigilName(string id) => GameLists.GetSigils().Find(a => a.Id == id)?.Label ?? $"{id} (missing)";

        #region Changing

        private Action Change(Action change)
        {
            return () =>
            {
                change();
                TestDecks.Save(deck);
                Book.Rebuild();
            };
        }

        private void AddCards(TestDeckStage stage)
        {
            Book.Show(new Picker
            {
                Title = "Add cards",
                Options = GameLists.GetDeckCards(),
                Multiple = true,
                IsPicked = stage.add.Contains,
                Pick = option => Change(() => stage.add.Add(option.Id))()
            });
        }

        private void AddSigil(TestDeckStage stage, int index)
        {
            List<string> cards = deck.stages.Take(index + 1).SelectMany(a => a.add).Distinct().ToList();
            Book.Show(new Picker
            {
                Title = "On which card?",
                Options = cards.Select(a => new PickerOption(a, Names.OfCard(a))).ToList(),
                EmptyText = "The deck has no cards yet",
                Pick = card => Book.Show(new Picker
                {
                    Title = "Which sigil?",
                    Options = GameLists.GetSigils(),
                    Pick = sigil => Change(() => AddSigil(stage, card.Id, sigil.Id))()
                })
            });
        }

        private static void AddSigil(TestDeckStage stage, string card, string sigil)
        {
            TestCardChange change = stage.change.Find(a => a.card == card);
            if (change == null)
            {
                change = new TestCardChange { card = card };
                stage.change.Add(change);
            }
            if (change.sigils.Count < MaxSigilsOfChange)
            {
                change.sigils.Add(sigil);
            }
        }

        private void PickTotem(TestDeckStage stage)
        {
            Book.Show(new Picker
            {
                Title = "Totem for which tribe?",
                Options = GameLists.GetTribes(),
                Pick = tribe => Book.Show(new Picker
                {
                    Title = "Which sigil?",
                    Options = GameLists.GetSigils(),
                    Pick = sigil => Change(() =>
                    {
                        stage.totemTribe = tribe.Id;
                        stage.totemSigil = sigil.Id;
                    })()
                })
            });
        }

        #endregion

        #region Decks

        private void Open(TestDeck opened)
        {
            deck = opened;
            Book.Rebuild();
        }

        private void Copy() => Open(TestDecks.Copy(deck));

        private void Use()
        {
            Document.Test.Deck = deck.name;
            Book.Notify($"The next battle is played with {deck.name}");
        }

        private void Rename(string text)
        {
            string before = deck.name;
            if (text == before)
            {
                return;
            }

            string problem = TestDecks.Rename(deck, text);
            if (problem != null)
            {
                Book.Notify(problem);
            }
            else if (Document.Test.Deck == before)
            {
                Document.Test.Deck = deck.name;
            }
        }

        private void AskToDelete()
        {
            Book.Ask($"Delete {deck.name}?", "Yes, delete this test deck", "No, go back", () =>
            {
                TestDecks.Delete(deck);
                if (Document.Test.Deck == deck.name)
                {
                    Document.Test.Deck = TestSetup.OnlyThisCard;
                }
                Open(TestDecks.All.First());
            });
        }

        private void ShowDecks()
        {
            Book.Show(new Picker
            {
                Title = "Test decks",
                Options = TestDecks.GetOptions().FindAll(a => a.Id != TestSetup.OnlyThisCard),
                IsPicked = a => a == deck.name,
                Pick = option => Open(TestDecks.Get(option.Id))
            });
        }

        #endregion
    }
}
