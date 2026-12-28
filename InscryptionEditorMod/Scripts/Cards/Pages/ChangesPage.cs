using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JLPlugin.V2.Data;

namespace InscryptionEditorMod.Cards.Pages
{
    /// <summary>
    /// The other cards that this one turns into, leaves behind or has inside.
    /// </summary>
    public class ChangesPage : BookPage<CardDocument>
    {
        private const int MaxTurns = 5;

        private CardSerializeInfo Info => Document.Info;

        public override string Title => "Changes";

        public override void Build(PageContent content)
        {
            content.Heading("Evolve");
            AddCard(content, "Into", () => Info.evolveIntoName, a => Info.evolveIntoName = a, Ability.Evolve, "Without a card it becomes a stronger version of itself");
            if (!string.IsNullOrEmpty(Info.evolveIntoName))
            {
                content.WholeSlider("After turns", () => Info.evolveTurns.Value, a => Info.evolveTurns = a, 1, MaxTurns, Refresh.Contents, typedMax: 99);
            }
            else
            {
                content.TextField("Name when evolved", () => Info.defaultEvolutionName ?? string.Empty,
                    a => Document.Change(Refresh.Contents, () => Info.defaultEvolutionName = a), "Of the stronger version. Empty for \"Elder\" and its name");
            }
            AddMissingSigil(content, Ability.Evolve, Info.evolveIntoName, "it never evolves");

            content.Heading("Loses its tail");
            AddCard(content, "Tail", () => Info.tailName, a => Info.tailName = a, Ability.TailOnHit, "The card that stays behind when it is hit");
            PicturesPage.AddSlot(content, Book, Document, CardPictureSlot.TailLost);
            AddMissingSigil(content, Ability.TailOnHit, Info.tailName, "it never leaves its tail behind");

            content.Heading("Has something inside");
            AddCard(content, "Card", () => Info.iceCubeName, a => Info.iceCubeName = a, Ability.IceCube,
                "Comes out when this card dies, but not when it is sacrificed. With the sigil and no card it is an Opossum");
            AddMissingSigil(content, Ability.IceCube, Info.iceCubeName, "nothing comes out");
        }

        /// <summary>
        /// The card alone does nothing: a sigil starts the change. So picking one adds the sigil.
        /// </summary>
        private void AddCard(PageContent content, string label, Func<string> get, Action<string> set, Ability sigil, string hint)
        {
            string name = get();
            content.Value(label, string.IsNullOrEmpty(name) ? "None" : Names.OfCard(name), hint, () =>
            {
                List<PickerOption> options = GameLists.GetCards();
                options.Insert(0, new PickerOption(string.Empty, "None"));
                Book.Show(new Picker
                {
                    Title = "Which card?",
                    Options = options,
                    IsPicked = a => a == (get() ?? string.Empty),
                    Pick = option => Document.Change(Refresh.Contents, () =>
                    {
                        set(option.Id);
                        if (option.Id.Length > 0 && !CardSigils.Has(Info, sigil))
                        {
                            CardSigils.Set(Info, sigil, true);
                        }
                    })
                });
            });
        }

        /// <summary>
        /// Says so when a card is picked, but the sigil that makes it happen was taken off.
        /// </summary>
        private void AddMissingSigil(PageContent content, Ability sigil, string cardName, string without)
        {
            if (!string.IsNullOrEmpty(cardName) && !CardSigils.Has(Info, sigil))
            {
                content.Note($"Without the sigil {CardSigils.GetName(sigil)} {without}. A totem or a stone can still give it to the card in a run.");
            }
        }
    }
}
