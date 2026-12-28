using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;

namespace InscryptionEditorMod.Tribes
{
    /// <summary>
    /// What a tribe is tried with, next to the usual things for a battle.
    /// </summary>
    public class TribeTest
    {
        /// <summary>What the totem gives to the cards of the tribe.</summary>
        public string Sigil = nameof(Ability.Sharp);

        /// <summary>Cards of the game or of mods that get the tribe for the test only, so it can be tried before there are cards for it.</summary>
        public List<string> BorrowedCards = new List<string> { "Opossum", "Otter", "Skunk" };

        /// <summary>
        /// Every card that has the tribe in the test, the player's own first.
        /// </summary>
        public List<string> GetCards(TribeDocument document)
        {
            return document.Cards.Union(BorrowedCards).Where(a => CardManager.AllCardsCopy.Exists(b => b.name == a)).ToList();
        }
    }
}
