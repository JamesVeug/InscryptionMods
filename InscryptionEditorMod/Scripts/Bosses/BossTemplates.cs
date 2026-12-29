using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using DiskCardGame;
using InscryptionAPI.TalkingCards.Create;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;
using UnityEngine;
using ChangeType = JLPlugin.Data.BossData.ChangeType;
using Place = JLPlugin.Data.BossData.Place;
using Side = JLPlugin.Data.BossData.Side;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// The bosses of the game that can be put together from the building blocks. They are code in the game, so tricks like the hook of the Angler are not in a copy.
    /// Their colors and words come from the game itself.
    /// </summary>
    internal static class BossTemplates
    {
        public const string UsualMusic = "boss_prospector_base";
        public const string UsualAmbience = "boss_prospector_ambient";

        /// <summary>The game says these when you lose against a boss, without a name for them.</summary>
        private static string GetLastWords<T>() where T : Part1BossOpponent => ((T)FormatterServices.GetUninitializedObject(typeof(T))).DefeatedPlayerDialogue;

        private static GameColors Colors => GameColors.Instance;

        /// <returns>Null if it is not one of these.</returns>
        public static BossData Create(string id)
        {
            switch (id)
            {
                case nameof(Opponent.Type.ProspectorBoss):
                    return CreateProspector();
                case nameof(Opponent.Type.AnglerBoss):
                    return CreateAngler();
                case nameof(Opponent.Type.TrapperTraderBoss):
                    return CreateTrapper();
                default:
                    return null;
            }
        }

        /// <summary>What a copy of it does not have.</summary>
        public static string GetMissing(string id)
        {
            switch (id)
            {
                case nameof(Opponent.Type.ProspectorBoss):
                    return "A copy has everything but the pickaxe";
                case nameof(Opponent.Type.AnglerBoss):
                    return "A copy has everything but the hook, and the sharks in the bait";
                case nameof(Opponent.Type.TrapperTraderBoss):
                    return "A copy has everything but the trade: you get pelts, but can't buy with them";
                default:
                    return null;
            }
        }

        private static BossData CreateProspector()
        {
            BossPhase first = CreatePhase("Prospector", "ProspectorBossP1", "ForestTableEffects", "prospector", Colors.seafoam, Colors.limeGreen, Colors.glowSeafoam, Colors.darkSeafoam);
            first.fogAlpha = 0.3f;
            return new BossData
            {
                name = "Prospector",
                phases = new List<BossPhase>
                {
                    first,
                    new BossPhase
                    {
                        encounter = "ProspectorBossP2",
                        changes = new List<BossChange>
                        {
                            new BossChange { type = ChangeType.ReplaceCards.ToString(), side = Side.Player.ToString(), cards = new List<string> { "GoldNugget" } },
                            new BossChange { type = ChangeType.ClearQueue.ToString() }
                        }
                    }
                },
                startingCards = new BossCards { player = new List<string> { "", "", "", "Boulder" } },
                dialogueEvents = CreateLines("ProspectorPreIntro", "ProspectorIntro", null, null, GetLastWords<ProspectorBossOpponent>())
            };
        }

        private static BossData CreateAngler()
        {
            BossPhase first = CreatePhase("Angler", "AnglerBossP1", "HookedFishTableEffects", "angler", Colors.darkBlue, Colors.marigold, Colors.brightBlue, Colors.darkBlue);
            first.underwater = true;
            return new BossData
            {
                name = "Angler",
                phases = new List<BossPhase>
                {
                    first,
                    new BossPhase
                    {
                        encounter = "AnglerBossP2",
                        changes = new List<BossChange>
                        {
                            new BossChange { type = ChangeType.ClearBoard.ToString(), side = Side.Opponent.ToString() },
                            new BossChange { type = ChangeType.ClearQueue.ToString() },
                            new BossChange { type = ChangeType.AddCards.ToString(), side = Side.Opponent.ToString(), place = Place.OppositeCards.ToString(), cards = new List<string> { "BaitBucket" } }
                        }
                    }
                },
                dialogueEvents = CreateLines("AnglerPreIntro", "AnglerIntro", null, null, GetLastWords<AnglerBossOpponent>())
            };
        }

        private static BossData CreateTrapper()
        {
            return new BossData
            {
                name = "TrapperTrader",
                phases = new List<BossPhase>
                {
                    CreatePhase("Trapper", "TrapperTraderBossP1", "KnivesTableEffects", "trappertrader", Colors.darkGold, Colors.gold, Colors.lightBrown, Colors.brown),
                    new BossPhase
                    {
                        mask = "Trader",
                        scenery = "CratesTableEffects",
                        changes = new List<BossChange>
                        {
                            new BossChange { type = ChangeType.ClearBoard.ToString(), side = Side.Opponent.ToString() },
                            new BossChange { type = ChangeType.ClearQueue.ToString() },
                            new BossChange { type = ChangeType.AddCards.ToString(), place = Place.Hand.ToString(), cards = new List<string> { "PeltHare", "PeltWolf" } }
                        }
                    }
                },
                startingCards = new BossCards { opponent = new List<string> { "TrapFrog", "", "TrapFrog", "Trap" } },
                dialogueEvents = CreateLines("TrapperTraderPreIntro", "TrapperTraderIntro", "TrapperTraderPrePhase2", "TrapperTraderPhase2", GetLastWords<TrapperTraderBossOpponent>())
            };
        }

        private static BossPhase CreatePhase(string mask, string encounter, string scenery, string sound, Color board, Color cards, Color glow, Color slot)
        {
            return new BossPhase
            {
                mask = mask,
                encounter = encounter,
                scenery = scenery,
                music = $"boss_{sound}_base",
                ambience = $"boss_{sound}_ambient",
                boardLightColor = ColorText.ToText(board),
                cardsLightColor = ColorText.ToText(cards),
                glowColor = ColorText.ToText(glow),
                slotColor = ColorText.ToText(slot)
            };
        }

        /// <param name="lost">A line. The others are the ids of dialogue of the game, or null.</param>
        private static DialogueEventStrings[] CreateLines(string arrival, string intro, string phaseStart, string phaseReady, string lost)
        {
            return new[]
            {
                CreateLines(BossData.Arrival, arrival),
                CreateLines(BossData.Intro, intro),
                CreateLines(BossData.PhaseStart(2), phaseStart),
                CreateLines(BossData.PhaseReady(2), phaseReady),
                new DialogueEventStrings(BossData.PlayerLost, new[] { lost }, new string[0][])
            }.Where(a => a != null).ToArray();
        }

        private static DialogueEventStrings CreateLines(string moment, string id)
        {
            DialogueEvent lines = id == null ? null : DialogueDataUtil.Data.GetEvent(id);
            return lines == null ? null : new DialogueEventStrings(moment, ToTexts(lines.mainLines), lines.repeatLines.Select(ToTexts).ToArray());
        }

        private static string[] ToTexts(DialogueEvent.LineSet lines) => lines.lines.Select(a => a.text).ToArray();
    }
}
