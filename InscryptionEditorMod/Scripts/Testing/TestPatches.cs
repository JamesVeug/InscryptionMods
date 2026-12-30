using System.Collections;
using DiskCardGame;
using HarmonyLib;

namespace InscryptionEditorMod.Testing
{
    /// <summary>
    /// Ends a test battle before the game goes on with the run, and counts what happens in it.
    /// </summary>
    [HarmonyPatch]
    internal static class TestPatches
    {
        /// <summary>
        /// After a battle the game would show the map.
        /// </summary>
        [HarmonyPatch(typeof(TurnManager), nameof(TurnManager.TransitionToNextGameState))]
        [HarmonyPrefix]
        private static bool TransitionToNextGameState(TurnManager __instance, ref IEnumerator __result)
        {
            if (!TestBench.Playing)
            {
                return true;
            }
            TestBench.Finish(__instance.PlayerWon ? TestOutcome.Won : TestOutcome.Lost);
            __result = Nothing();
            return false;
        }

        /// <summary>
        /// The same after an event of the map.
        /// </summary>
        [HarmonyPatch(typeof(GameFlowManager), nameof(GameFlowManager.TransitionToGameState))]
        [HarmonyPrefix]
        private static bool TransitionToGameState(GameState gameState)
        {
            if (!TestBench.Playing || gameState != GameState.Map)
            {
                return true;
            }
            TestBench.Finish(TestOutcome.Done);
            return false;
        }

        /// <summary>
        /// Losing blows out a candle, and the last one ends the run.
        /// </summary>
        [HarmonyPatch(typeof(Part1GameFlowManager), nameof(Part1GameFlowManager.PlayerLostBattleSequence))]
        [HarmonyPrefix]
        private static bool PlayerLostBattleSequence(ref IEnumerator __result)
        {
            __result = Nothing();
            return !TestBench.Playing;
        }

        /// <summary>
        /// Leshy gives up when he has no cards left, which a dummy never has.
        /// </summary>
        [HarmonyPatch(typeof(Opponent), nameof(Opponent.TryOfferSurrender))]
        [HarmonyPrefix]
        private static bool TryOfferSurrender(ref IEnumerator __result)
        {
            __result = Nothing();
            return !TestBench.AgainstDummies;
        }

        /// <summary>
        /// The region of the final boss has no boulders or trees, because only a boss is fought there. The game stops with an error when it wants to place one.
        /// </summary>
        [HarmonyPatch(typeof(EncounterBuilder), nameof(EncounterBuilder.BuildTerrainCondition))]
        [HarmonyPrefix]
        private static bool BuildTerrainCondition(ref EncounterData.StartCondition __result)
        {
            if (!TestBench.Playing || RunState.CurrentMapRegion.terrainCards.Exists(a => a.HasTrait(Trait.Terrain)))
            {
                return true;
            }
            __result = new EncounterData.StartCondition();
            return false;
        }

        [HarmonyPatch(typeof(LifeManager), nameof(LifeManager.ShowDamageSequence))]
        [HarmonyPrefix]
        private static void ShowDamageSequence(int damage, bool toPlayer) => TestBench.CountDamage(damage, toPlayer);

        [HarmonyPatch(typeof(PlayableCard), nameof(PlayableCard.Die))]
        [HarmonyPrefix]
        private static void Die(PlayableCard __instance, bool wasSacrifice) => TestBench.CountDeath(__instance, wasSacrifice);

        [HarmonyPatch(typeof(PlayableCard), nameof(PlayableCard.OnPlayed))]
        [HarmonyPrefix]
        private static void OnPlayed(PlayableCard __instance) => TestBench.CountPlayed(__instance);

        private static IEnumerator Nothing()
        {
            yield break;
        }
    }
}
