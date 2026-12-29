using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using HarmonyLib;
using InscryptionEditorMod.Testing;
using JLPlugin.Data;
using UnityEngine;
using EncounterData = DiskCardGame.EncounterData;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// Lets a test of a boss start or stop at another place than the battle does. JSONLoader itself knows nothing about this.
    /// </summary>
    [HarmonyPatch]
    internal static class BossTest
    {
        /// <summary>The cards of the player that are on the table when it starts with a later phase, and where.</summary>
        private static readonly int[] PlayerPlaces = { 1, 2 };

        private const float EndTime = 1.5f;

        private static BossTestPart part;

        private static bool StartsLater => part != null && part.Phase > 1;

        public static void Begin(BossTestPart tested) => part = tested;

        public static void End() => part = null;

        /// <summary>
        /// A later phase has cards on the table, or its changes would have nothing to change.
        /// </summary>
        [HarmonyPatch(typeof(JSONBossSequencer), nameof(JSONBossSequencer.BuildCustomEncounter))]
        [HarmonyPostfix]
        private static void AddCards(EncounterData __result)
        {
            if (!StartsLater)
            {
                return;
            }

            EncounterData.StartCondition starting = __result.startConditions.Last();
            List<CardInfo> own = RunState.Run.playerDeck.Cards.FindAll(a => a.Attack > 0 && !a.HasTrait(Trait.Pelt));
            for (int i = 0; i < PlayerPlaces.Length && i < own.Count; i++)
            {
                starting.cardsInPlayerSlots[PlayerPlaces[i]] ??= own[i];
            }
            if (__result.opponentTurnPlan.Count > 0)
            {
                foreach (CardInfo card in __result.opponentTurnPlan[0])
                {
                    int slot = System.Array.IndexOf(starting.cardsInOpponentSlots, null);
                    if (slot >= 0)
                    {
                        starting.cardsInOpponentSlots[slot] = card;
                    }
                }
                __result.opponentTurnPlan.RemoveAt(0);
            }
        }

        [HarmonyPatch(typeof(JSONBossOpponent), nameof(JSONBossOpponent.IntroSequence))]
        [HarmonyPostfix]
        private static void PlayIntro(JSONBossOpponent __instance, ref IEnumerator __result)
        {
            if (StartsLater)
            {
                __result = SetUpPhase(__instance, part.Phase - 2);
            }
            else if (part?.Event == BossTestPart.Intro)
            {
                __result = PlayAndEnd(__result);
            }
        }

        [HarmonyPatch(typeof(JSONBossSequencer), nameof(JSONBossSequencer.PlayerUpkeep))]
        [HarmonyPostfix]
        private static void StartPhase(ref IEnumerator __result)
        {
            if (StartsLater && Singleton<TurnManager>.Instance.TurnNumber == 1)
            {
                __result = ChangePhase(__result, (JSONBossOpponent)Singleton<TurnManager>.Instance.Opponent);
            }
        }

        /// <summary>
        /// The end of a phase without its introduction.
        /// </summary>
        /// <param name="phase">From 0.</param>
        private static IEnumerator SetUpPhase(JSONBossOpponent boss, int phase)
        {
            RunState.CurrentMapRegion.FadeOutAmbientAudio();
            boss.NumLives = boss.StartingLives - phase;
            boss.bossSkull = Object.Instantiate(ResourceBank.Get<GameObject>("Prefabs/CardBattle/BossSkull"), boss.transform).GetComponent<BossSkull>();
            for (int i = boss.NumLives; i < boss.bossSkull.candleFlames.Count; i++)
            {
                boss.bossSkull.candleFlames[i].gameObject.SetActive(false);
            }
            if (boss.NumLives == BossData.MaxPhases)
            {
                boss.bossSkull.EnterHand();
            }

            yield return boss.ShowPhase(phase);
            Singleton<ViewManager>.Instance.SwitchToView(View.Default);
        }

        private static IEnumerator ChangePhase(IEnumerator upkeep, JSONBossOpponent boss)
        {
            yield return upkeep;
            yield return new WaitForSeconds(0.5f);
            Singleton<ViewManager>.Instance.SwitchToView(View.BossSkull, false, true);
            yield return new WaitForSeconds(0.75f);
            boss.NumLives--;
            boss.bossSkull.BlowOutCandle(boss.NumLives);
            yield return new WaitForSeconds(1f);
            yield return boss.StartPhase(boss.StartingLives - boss.NumLives);
            if (part?.Event == BossTestPart.PhaseChange)
            {
                yield return End(EndTime);
            }
        }

        private static IEnumerator PlayAndEnd(IEnumerator sequence)
        {
            yield return sequence;
            yield return End(EndTime);
        }

        private static IEnumerator End(float delay)
        {
            yield return new WaitForSeconds(delay);
            TestBench.End(TestOutcome.Done);
        }
    }
}
