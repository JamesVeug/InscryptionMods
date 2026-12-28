using System.Collections.Generic;
using InscryptionEditorMod.Editing;
using EncounterData = JLPlugin.Data.EncounterData;

namespace InscryptionEditorMod.Encounters
{
    /// <summary>
    /// What can happen to a card of the plan, in a few words.
    /// </summary>
    internal static class CardTexts
    {
        /// <returns>A line for each thing. Empty if the card always comes.</returns>
        public static string Describe(EncounterData.TurnCardInfo card)
        {
            List<string> lines = new List<string>();
            bool hasMinimum = card.minDifficulty > 0;
            bool hasMaximum = card.maxDifficulty < EncounterDocument.MaxDifficulty;
            if (hasMinimum || hasMaximum)
            {
                lines.Add(!hasMaximum ? $"from {card.minDifficulty}" : hasMinimum ? $"{card.minDifficulty} to {card.maxDifficulty}" : $"up to {card.maxDifficulty}");
            }
            if (card.difficultyReplacement.Length > 0)
            {
                lines.Add(card.card.Length > 0 ? $"{card.difficultyReq}+: {Names.OfCard(card.difficultyReplacement)}" : $"only {card.difficultyReq}+");
            }
            else if (card.difficultyReq > 0)
            {
                lines.Add($"leaves at {card.difficultyReq}");
            }
            if (card.randomReplaceChance > 0)
            {
                lines.Add($"{card.randomReplaceChance}% random");
            }
            return string.Join("\n", lines);
        }
    }
}
