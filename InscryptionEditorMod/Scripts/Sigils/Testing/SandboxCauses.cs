using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.Triggers;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using InscryptionEditorMod.Effects.Testing;
using UnityEngine;

namespace InscryptionEditorMod.Sigils.Testing
{
    /// <summary>
    /// Something that can be made to happen in the sandbox.
    /// </summary>
    internal class SandboxCause
    {
        /// <summary>What agents call it.</summary>
        public string Id;
        public string Label;
        public Func<IEnumerator> Run;

        /// <summary>A sigil could react to it.</summary>
        public bool IsForSigil = true;

        public SandboxCause(string id, string label, Func<IEnumerator> run)
        {
            Id = id;
            Label = label;
            Run = run;
        }
    }

    /// <summary>
    /// What the buttons of the sandbox do. They call the same code of the game as a real battle, so sigils react the same way.
    /// </summary>
    internal class SandboxCauses
    {
        private const int GivenBones = 5;

        // The middle first, so there is a slot on both sides of it
        private static readonly int[] SlotOrder = { 1, 2, 0, 3 };

        /// <summary>For agents, who want to know them before there is a sandbox.</summary>
        public static readonly string[] Ids =
        {
            "draw", "play", "other", "move", "attack", "hit", "kill", "die", "sacrifice", "click", "startTurn", "endTurn", "startLeshysTurn", "endLeshysTurn", "bell", "leshyAttacks", "resources", "clear"
        };

        private readonly string cardName;
        private readonly string otherName;
        private readonly SandboxLog log;

        /// <summary>Leshy has the card with the sigil.</summary>
        public bool OnLeshysSide;

        public List<List<SandboxCause>> Groups { get; }

        private static BoardManager Board => Singleton<BoardManager>.Instance;
        private static PlayerHand Hand => Singleton<PlayerHand>.Instance;
        private static TurnManager Turns => Singleton<TurnManager>.Instance;

        public SandboxCauses(string cardName, string otherName, SandboxLog log)
        {
            this.cardName = cardName;
            this.otherName = otherName;
            this.log = log;
            Groups = new List<List<SandboxCause>>
            {
                new List<SandboxCause>
                {
                    new SandboxCause("draw", "Draw it", Draw),
                    new SandboxCause("play", "Play it", Play),
                    new SandboxCause("other", "Card across", PlaceOther),
                    new SandboxCause("move", "Move it", Move)
                },
                new List<SandboxCause>
                {
                    new SandboxCause("attack", "It attacks", Attack),
                    new SandboxCause("hit", "It is hit for 1", Hit),
                    new SandboxCause("kill", "It kills", Kill),
                    new SandboxCause("die", "It is killed", Die),
                    new SandboxCause("sacrifice", "Sacrifice it", Sacrifice),
                    new SandboxCause("click", "Click the sigil", Click)
                },
                new List<SandboxCause>
                {
                    new SandboxCause("startTurn", "Your turn starts", () => StartTurn(true)),
                    new SandboxCause("endTurn", "Your turn ends", () => EndTurn(true)),
                    new SandboxCause("startLeshysTurn", "Leshy's turn starts", () => StartTurn(false)),
                    new SandboxCause("endLeshysTurn", "Leshy's turn ends", () => EndTurn(false)),
                    new SandboxCause("bell", "Your cards attack", () => Turns.DoCombatPhase(true)),
                    new SandboxCause("leshyAttacks", "Leshy's cards attack", () => Turns.DoCombatPhase(false))
                },
                new List<SandboxCause>
                {
                    new SandboxCause("resources", "Bones and energy", GiveResources) { IsForSigil = false },
                    new SandboxCause("clear", "Clear the table", Clear) { IsForSigil = false }
                }
            };
        }

        public SandboxCause Find(string id) => Groups.SelectMany(a => a).FirstOrDefault(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase));

        #region Cards

        /// <summary>The card with the sigil that things happen to, or null.</summary>
        private PlayableCard Card
        {
            get => SlotOrder.Select(a => Board.GetSlots(!OnLeshysSide)[a].Card).FirstOrDefault(a => a != null && !a.Dead && a.Info.name == cardName);
        }

        private IEnumerator Draw()
        {
            Singleton<ViewManager>.Instance.SwitchToView(View.Default);
            yield return Singleton<CardSpawner>.Instance.SpawnCardToHand(CardLoader.GetCardByName(cardName));
        }

        private IEnumerator Play()
        {
            List<CardSlot> slots = Board.GetSlots(!OnLeshysSide);
            CardSlot free = SlotOrder.Select(a => slots[a]).FirstOrDefault(a => a.Card == null);
            if (free == null)
            {
                log.AddProblem("There is no free slot. Clear the table first");
                yield break;
            }

            Singleton<ViewManager>.Instance.SwitchToView(View.Board);
            if (OnLeshysSide)
            {
                yield return Board.CreateCardInSlot(CardLoader.GetCardByName(cardName), free);
                yield break;
            }

            PlayableCard card = Hand.CardsInHand.FirstOrDefault(a => a.Info.name == cardName);
            if (card == null)
            {
                yield return Draw();
                card = Hand.CardsInHand.FirstOrDefault(a => a.Info.name == cardName);
                if (card == null)
                {
                    log.AddProblem("The card did not stay in the hand");
                    yield break;
                }
                Singleton<ViewManager>.Instance.SwitchToView(View.Board);
            }
            yield return Hand.PlayCardOnSlot(card, free);
        }

        /// <summary>
        /// Everything that needs the card on the board plays it first.
        /// </summary>
        private IEnumerator WithCard(Func<PlayableCard, IEnumerator> run)
        {
            if (Card == null)
            {
                yield return Play();
            }
            Singleton<ViewManager>.Instance.SwitchToView(View.Board);
            PlayableCard card = Card;
            if (card != null)
            {
                yield return run(card);
            }
        }

        private IEnumerator WithOther(Func<PlayableCard, PlayableCard, IEnumerator> run)
        {
            return WithCard(card => WithOther(card, run));
        }

        private IEnumerator WithOther(PlayableCard card, Func<PlayableCard, PlayableCard, IEnumerator> run)
        {
            CardSlot across = card.Slot.opposingSlot;
            if (across.Card == null)
            {
                yield return Board.CreateCardInSlot(CardLoader.GetCardByName(otherName), across);
                yield return new WaitForSeconds(0.25f);
            }

            // It may have done something to one of them already
            if (card != null && !card.Dead && across.Card != null)
            {
                yield return run(card, across.Card);
            }
        }

        private IEnumerator PlaceOther()
        {
            return WithCard(card =>
            {
                if (card.Slot.opposingSlot.Card == null)
                {
                    return Board.CreateCardInSlot(CardLoader.GetCardByName(otherName), card.Slot.opposingSlot);
                }
                log.AddProblem("There is a card already");
                return Nothing();
            });
        }

        private IEnumerator Move()
        {
            return WithCard(card =>
            {
                CardSlot free = Board.GetAdjacentSlots(card.Slot).Find(a => a.Card == null);
                if (free != null)
                {
                    return Board.AssignCardToSlot(card, free);
                }
                log.AddProblem("Both slots next to it are taken");
                return Nothing();
            });
        }

        #endregion

        #region What happens to it

        private IEnumerator Attack()
        {
            return WithCard(AttackWith);
        }

        private IEnumerator AttackWith(PlayableCard card)
        {
            if (card.Attack == 0)
            {
                log.AddProblem("It has no power, so it does not attack");
                yield break;
            }

            bool toPlayer = card.OpponentCard;
            CombatPhaseManager combat = Turns.CombatPhaseManager;
            combat.DamageDealtThisPhase = 0;
            yield return combat.SlotAttackSequence(card.Slot);
            if (combat.DamageDealtThisPhase > 0)
            {
                yield return Singleton<LifeManager>.Instance.ShowDamageSequence(combat.DamageDealtThisPhase, combat.DamageDealtThisPhase, toPlayer);
            }
        }

        private IEnumerator Hit() => WithOther((card, other) => card.TakeDamage(1, other));

        private IEnumerator Kill() => WithOther((card, other) => other.Die(false, card));

        private IEnumerator Die() => WithOther((card, other) => card.Die(false, other));

        private IEnumerator Sacrifice()
        {
            if (OnLeshysSide)
            {
                log.AddProblem("Leshy does not sacrifice cards");
                return Nothing();
            }
            return WithCard(SacrificeFor);
        }

        /// <summary>
        /// Every sacrifice is for a card in the hand, and some sigils do something with that card.
        /// </summary>
        private IEnumerator SacrificeFor(PlayableCard card)
        {
            if (Hand.CardsInHand.Count == 0)
            {
                yield return Singleton<CardSpawner>.Instance.SpawnCardToHand(CardLoader.GetCardByName(otherName));
                Singleton<ViewManager>.Instance.SwitchToView(View.Board);
            }
            Board.currentSacrificeDemandingCard = Hand.CardsInHand.LastOrDefault();
            yield return card.Sacrifice();
            Board.currentSacrificeDemandingCard = null;
        }

        private IEnumerator Click()
        {
            return WithCard(card =>
            {
                ActivatedAbilityBehaviour button = card.GetComponents<JLPlugin.SigilCode.ConfigurableMain>()
                    .FirstOrDefault(a => JLPlugin.Data.SigilData.GetAbilityArguments(a.Ability).abilityBehaviour.Exists(b => b.trigger?.triggerType == EffectTriggers.Activate));
                if (button == null)
                {
                    log.AddProblem("Nothing in this sigil starts with a click");
                    return Nothing();
                }
                if (!button.CanAfford())
                {
                    log.AddProblem($"A click costs {button.BonesCost} bones and {button.EnergyCost} energy, and you have less");
                }
                return button.OnActivatedAbility();
            });
        }

        #endregion

        #region Turns

        private static IEnumerator StartTurn(bool yours) => Turns.DoUpkeepPhase(yours);

        private static IEnumerator EndTurn(bool yours) => Singleton<GlobalTriggerHandler>.Instance.TriggerCardsOnBoard(Trigger.TurnEnd, true, yours);

        #endregion

        #region The table

        private static IEnumerator GiveResources()
        {
            ResourcesManager resources = Singleton<ResourcesManager>.Instance;
            yield return resources.AddBones(GivenBones);
            yield return resources.AddMaxEnergy(ResourcesManager.MAX_ENERGY - resources.PlayerMaxEnergy);
            yield return resources.AddEnergy(resources.PlayerMaxEnergy - resources.PlayerEnergy);
        }

        private static IEnumerator Clear()
        {
            yield return Board.ClearBoard();
            Level();
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>
        /// Puts the scale back, because the battle would end when it tips over.
        /// </summary>
        public static void Level() => Singleton<LifeManager>.Instance.SetNumWeightsImmediate(0, 0);

        private static IEnumerator Nothing()
        {
            yield break;
        }

        #endregion
    }
}
