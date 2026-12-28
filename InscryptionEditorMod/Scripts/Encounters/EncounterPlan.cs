using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using UnityEngine;

namespace InscryptionEditorMod.Encounters
{
    /// <summary>
    /// What Leshy plays of an encounter at a difficulty, and how strong that is.
    /// </summary>
    internal static class EncounterPlan
    {
        /// <summary>How far the game's own encounters may be from what it expects.</summary>
        public const int Balanced = 4;

        /// <summary>
        /// The cards of each turn, from the code of the game. With the same seed and stage, a test battle has the same ones.
        /// </summary>
        public static List<List<CardInfo>> Build(EncounterDocument document)
        {
            SaveFile save = SaveManager.SaveFile;
            int randomSeed = save.randomSeed;
            int runSeed = AscensionSaveData.Data.currentRunSeed;
            int tier = RunState.Run.regionTier;
            try
            {
                document.Test.ApplyLuck();
                return EncounterBuilder.BuildOpponentTurnPlan(document.Preview, document.Difficulty);
            }
            finally
            {
                save.randomSeed = randomSeed;
                AscensionSaveData.Data.currentRunSeed = runSeed;
                RunState.Run.regionTier = tier;
            }
        }

        /// <summary>What the game's makers aimed for.</summary>
        public static int GetExpectedPower(int difficulty) => 5 + difficulty * 3;

        /// <summary>
        /// The power of all cards together. A card that can become another one counts for the average of what it can be.
        /// The game has the power of a card and what it expects of an encounter, but not how it adds them up.
        /// </summary>
        public static float GetPower(EncounterBlueprintData encounter, int difficulty)
        {
            float randomPower = encounter.randomReplacementCards.Count == 0 ? 0f : (float)encounter.randomReplacementCards.Average(a => a.PowerLevel);
            float power = 0f;
            foreach (EncounterBlueprintData.CardBlueprint blueprint in encounter.turns.SelectMany(a => a))
            {
                CardInfo card = GetCard(blueprint, difficulty);
                if (card != null)
                {
                    float chance = encounter.randomReplacementCards.Count == 0 ? 0f : Mathf.Clamp01(blueprint.randomReplaceChance * 0.01f);
                    power += Mathf.Lerp(card.PowerLevel, randomPower, chance);
                }
            }
            return power;
        }

        private static CardInfo GetCard(EncounterBlueprintData.CardBlueprint card, int difficulty)
        {
            Vector2 range = card.DifficultyRange;
            return difficulty < range.x || difficulty > range.y ? null
                : card.difficultyReplace && difficulty >= card.difficultyReq ? card.replacement
                : card.card;
        }

        public static bool IsBalanced(float power, int difficulty) => Mathf.Abs(power - GetExpectedPower(difficulty)) <= Balanced;

        public static string Describe(float power, int difficulty)
        {
            return IsBalanced(power, difficulty) ? "balanced" : power < GetExpectedPower(difficulty) ? "weak" : "strong";
        }
    }
}
