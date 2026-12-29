using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using HarmonyLib;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using InscryptionEditorMod.Effects.Testing;
using JLPlugin.Data;
using UnityEngine;

namespace InscryptionEditorMod.Items.Testing
{
    /// <summary>
    /// The panel next to a battle with the item in the pack. The item comes back after it was used, from the pack itself or with a button.
    /// </summary>
    [HarmonyPatch]
    internal class ItemSandbox : EffectSandbox
    {
        /// <summary>For agents, who want to know them before there is a sandbox.</summary>
        public static readonly string[] Ids = { "use", "yourCard", "leshysCard", "resources", "clear" };

        // What other mods do before an item is used takes a moment
        private const float StartTimeout = 5f;

        private string item;
        private string bottledCard;
        private string yourCard;
        private string leshysCard;

        private bool wasActivating;
        private int linesBeforeUse;
        private int balanceBeforeUse;

        private IReadOnlyList<List<SandboxCause>> groups;

        protected override IReadOnlyList<List<SandboxCause>> Groups => groups;

        public override bool Busy => base.Busy || Activating;

        // The pack is at the right of the table, and the bell has to stay in sight at the left
        protected override float PanelPart => 0.24f;

        protected override bool PanelOnLeft => true;

        /// <summary>Every slot has to be in reach when one has to be picked.</summary>
        protected override bool PanelHidden => Activating && Singleton<ViewManager>.Instance.CurrentView == View.Board;

        private static ItemsManager Pack => Singleton<ItemsManager>.Instance;

        /// <summary>It is being used, which takes until the player has picked every slot.</summary>
        private static bool Activating => Pack != null && Pack.ActivatingItem;

        public static void Begin(ItemDocument document)
        {
            SigilDicts.ConsumableItemList.TryGetValue(document.Name, out JLPlugin.Data.ItemData data);
            ItemSandbox sandbox = Create<ItemSandbox>(EffectOwner.Item, document.EnglishName, document.BottledCard == null ? data?.abilityBehaviour : null);
            sandbox.item = document.Name;
            sandbox.bottledCard = document.BottledCard;
            sandbox.yourCard = document.YourCard;
            sandbox.leshysCard = document.LeshysCard;
            sandbox.groups = new[]
            {
                new List<SandboxCause> { new SandboxCause("use", "Use the item", sandbox.Use) },
                new List<SandboxCause>
                {
                    new SandboxCause("yourCard", "Card on your side", () => sandbox.PlaceCard(true)) { IsForEffect = false },
                    new SandboxCause("leshysCard", "Card on Leshy's side", () => sandbox.PlaceCard(false)) { IsForEffect = false },
                    SandboxTable.GiveResourcesCause,
                    SandboxTable.ClearCause
                }
            };
        }

        #region Using it

        protected override void Update()
        {
            base.Update();
            if (Pack == null)
            {
                return;
            }

            bool activating = Activating;
            if (activating && !wasActivating)
            {
                // The button has written it already
                if (!base.Busy)
                {
                    Log.AddCause("Use the item");
                }
                linesBeforeUse = Log.Count;
                balanceBeforeUse = Singleton<LifeManager>.Instance.Balance;
            }
            else if (!activating && wasActivating)
            {
                Finish();
            }
            wasActivating = activating;

            if (!Busy && Singleton<TurnManager>.Instance.IsPlayerMainPhase)
            {
                KeepBattleGoing();
                Refill();
            }
        }

        /// <summary>
        /// The game ends a battle in the middle of what an item does, as soon as the scale tips over. It is put back when the item is done, or after an attack.
        /// </summary>
        [HarmonyPatch(typeof(TurnManager), nameof(TurnManager.LifeLossConditionsMet))]
        [HarmonyPostfix]
        private static void LifeLossConditionsMet(ref bool __result) => __result &= !(Instance is ItemSandbox);

        private ConsumableItemSlot FindSlot() => Pack.consumableSlots.Find(a => a.Item != null && a.Item.Data.name == item);

        private IEnumerator Use()
        {
            ConsumableItemSlot slot = FindSlot();
            if (slot == null)
            {
                Log.AddProblem("It is not in the pack");
                yield break;
            }
            bool canActivate = slot.Consumable.CanActivate();
            if (!canActivate)
            {
                Log.AddProblem("  It can't be used now. Its first part does not happen for anything on the table, or there is no slot to pick");
            }

            // Without a reason to be used it shakes, as in a battle
            slot.OnCursorSelectStart();
            float end = Time.time + StartTimeout;
            while (canActivate && !Activating && Time.time < end)
            {
                yield return null;
            }
            while (Activating)
            {
                yield return null;
            }
        }

        private void Finish()
        {
            if (FindSlot() != null)
            {
                Log.AddRemark("  Put back in the pack, because no slot was picked");
            }
            else if (bottledCard != null && Singleton<PlayerHand>.Instance.CardsInHand.Exists(a => a.Info.name == bottledCard))
            {
                Log.AddRemark($"  {Names.OfCard(bottledCard)} is in your hand");
            }
            int balance = Singleton<LifeManager>.Instance.Balance;
            if (balance != balanceBeforeUse)
            {
                Log.AddRemark($"  The scale went from {balanceBeforeUse} to {balance}. Above 0 is good for you");
            }
            if (!base.Busy)
            {
                if (Log.Count == linesBeforeUse)
                {
                    Log.AddRemark("  The item did nothing");
                }
            }
        }

        /// <summary>
        /// Puts it in the pack again, if there is still a place.
        /// </summary>
        private void Refill()
        {
            if (FindSlot() == null && Pack.consumableSlots.Exists(a => a.Item == null))
            {
                List<string> items = RunState.Run.consumables;
                items.Remove(item);
                items.Add(item);
                Pack.UpdateItems();
            }
        }

        #endregion

        private IEnumerator PlaceCard(bool onYourSide)
        {
            List<CardSlot> slots = Singleton<BoardManager>.Instance.GetSlots(onYourSide);
            CardSlot free = SandboxTable.SlotOrder.Select(a => slots[a]).FirstOrDefault(a => a.Card == null);
            if (free == null)
            {
                Log.AddProblem("  There is no free slot. Clear the table first");
                yield break;
            }
            Singleton<ViewManager>.Instance.SwitchToView(View.Board);
            yield return Singleton<BoardManager>.Instance.CreateCardInSlot(CardLoader.GetCardByName(onYourSide ? yourCard : leshysCard), free);
            yield return new WaitForSeconds(0.2f);
        }

        public override Dictionary<string, object> Describe()
        {
            Dictionary<string, object> answer = base.Describe();
            answer["pack"] = RunState.Run.consumables.ToList();
            return answer;
        }
    }
}
