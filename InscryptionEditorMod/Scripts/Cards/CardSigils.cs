using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JLPlugin.V2.Data;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// The sigils that make a card evolve, lose its tail or let something out. Without them the cards for it do nothing.
    /// </summary>
    internal static class CardSigils
    {
        public static bool Has(CardSerializeInfo info, Ability sigil) => info.abilities.Any(a => Is(a, sigil));

        public static void Set(CardSerializeInfo info, Ability sigil, bool has)
        {
            IEnumerable<string> others = info.abilities.Where(a => !Is(a, sigil));
            info.abilities = (has ? others.Append(sigil.ToString()) : others).ToArray();
        }

        public static string GetName(Ability sigil) => GameLists.GetSigils().Find(a => a.Id == sigil.ToString())?.Label ?? sigil.ToString();

        // The machines of Act 3 change with a sigil of their own
        private static bool Is(string name, Ability sigil) => name == sigil.ToString() || sigil == Ability.Evolve && name == nameof(Ability.Transformer);
    }
}
