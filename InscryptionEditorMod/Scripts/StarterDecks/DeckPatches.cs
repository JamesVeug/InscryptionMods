using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using HarmonyLib;
using InscryptionAPI.Ascension;
using InscryptionAPI.Card;

namespace InscryptionEditorMod.StarterDecks
{
    [HarmonyPatch]
    internal static class DeckPatches
    {
        /// <summary>
        /// Whenever a deck changes, the API makes new copies of all decks, and those with a card that is missing look for it each time the cards change.
        /// The old copies would keep looking too, so every save would make the next ones slower.
        /// </summary>
        [HarmonyPatch(typeof(StarterDeckManager), nameof(StarterDeckManager.SyncDeckList))]
        [HarmonyPrefix]
        private static void ForgetOldDecks()
        {
            Delegate listeners = (Delegate)AccessTools.Field(typeof(CardManager), nameof(CardManager.ModifyCardList)).GetValue(null);
            foreach (Delegate listener in (listeners?.GetInvocationList() ?? new Delegate[0]).Where(a => a.Method.Name.Contains("TryAddMissingCards")))
            {
                CardManager.ModifyCardList -= (Func<List<CardInfo>, List<CardInfo>>)listener;
            }
        }
    }
}
