using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// The ready-made values for the effect of an item. There is no card that has it, so everything about "this card" is left out,
    /// and what is about a card or a slot starts from the one that the player picks, or from each card that the effect happens for.
    /// </summary>
    internal static class CardlessPresets
    {
        private const string Picked = "ChosenSlot(1)";
        private const string Each = "TriggerCard";
        private const string PickedSide = "(![ChosenSlot(1).IsPlayerSlot])";
        private const string PickedOtherSide = "([ChosenSlot(1).IsPlayerSlot])";
        private const string EachSide = "([TriggerCard.OpponentCard])";
        private const string EachOtherSide = "(![TriggerCard.OpponentCard])";

        /// <summary>Only a card or a turn that an item does not have can give these.</summary>
        private static readonly string[] OfTheCard = { "BaseCard", "TurnsInPlay" };

        /// <summary>What there can be when an item is used. The rest comes from what happens to cards, like the one that attacks.</summary>
        private static readonly string[] Available = { null, Picked, Each, "LastDrawnCard" };

        public static readonly EffectPreset[] Conditions = WithoutCard(EffectPresets.Conditions).Where(a => a.Needs != Each).Concat(new[]
        {
            new EffectPreset("The card has the sigil {0}", "(HasAbility([TriggerCard], Ability('{0}')))", Each, GameLists.GetSigils),
            new EffectPreset("The card is of the tribe {0}", "(HasTribe([TriggerCard], Tribe('{0}')))", Each, GameLists.GetTribes)
        }).ToArray();

        /// <summary>
        /// Once, or for each of some cards. JSONLoader goes through the cards if anything in this part of the effect is about the TriggerCard.
        /// The game asks all the time whether an item can be used, so there is nothing random in here.
        /// </summary>
        public static readonly EffectPreset[] Causes =
        {
            new EffectPreset("Once", null),
            new EffectPreset("For each of your cards", EachOtherSide),
            new EffectPreset("For each of Leshy's cards", EachSide),
            new EffectPreset("For each card on the table", "([TriggerCard] != null)"),
            new EffectPreset("For each card of the tribe {0}", "(HasTribe([TriggerCard], Tribe('{0}')))", null, GameLists.GetTribes),
            new EffectPreset("For each card with the sigil {0}", "(HasAbility([TriggerCard], Ability('{0}')))", null, GameLists.GetSigils),
            new EffectPreset("Once, if you have {0} bones or more", "([BoneAmount] >= {0})", null, EffectPresets.Counts),
            new EffectPreset("Once, if you have {0} energy or more", "([EnergyAmount] >= {0})", null, EffectPresets.Counts),
            new EffectPreset("Once, if it is turn {0} or later", "([Turn] >= {0})", null, EffectPresets.Counts),
            new EffectPreset("Once, if you are behind on the scale", "([ScaleBalance] < 0)"),
            new EffectPreset("Once, if you are ahead on the scale", "([ScaleBalance] > 0)")
        };

        public static readonly EffectPreset[] Slots =
        {
            EffectPresets.Slot("The slot the player picked", "([ChosenSlot(1).Index])", PickedSide, Picked),
            EffectPresets.Slot("The slot across from the picked one", "([ChosenSlot(1).Index])", PickedOtherSide, Picked),
            EffectPresets.Slot("The slot to the left of the picked one", "([ChosenSlot(1).Index] - 1)", PickedSide, Picked),
            EffectPresets.Slot("The slot to the right of the picked one", "([ChosenSlot(1).Index] + 1)", PickedSide, Picked),
            EffectPresets.Slot("The slot of each card", "([TriggerCard.Slot.Index])", EachSide, Each),
            EffectPresets.Slot("The slot across from each card", "([TriggerCard.Slot.Index])", EachOtherSide, Each),
            EffectPresets.RandomSlot("A random empty slot of yours", "([RandomSlot.Card] = null && [RandomSlot.IsPlayerSlot])"),
            EffectPresets.RandomSlot("A random empty slot of Leshy's", "([RandomSlot.Card] = null && ![RandomSlot.IsPlayerSlot])"),
            EffectPresets.RandomSlot("A random card of yours", "([RandomSlot.Card] != null && [RandomSlot.IsPlayerSlot])"),
            EffectPresets.RandomSlot("A random card of Leshy's", "([RandomSlot.Card] != null && ![RandomSlot.IsPlayerSlot])"),
            EffectPresets.RandomSlot("Any random card", "([RandomSlot.Card] != null)")
        };

        public static readonly EffectPreset[] SlotNumbers = new[]
        {
            new EffectPreset("The number of the picked slot", "([ChosenSlot(1).Index])", Picked),
            new EffectPreset("The number of the slot of each card", "([TriggerCard.Slot.Index])", Each)
        }.Concat(WithoutCard(EffectPresets.SlotNumbers)).ToArray();

        public static readonly EffectPreset[] Sides = WithoutCard(EffectPresets.Sides).Concat(new[]
        {
            new EffectPreset("The side of the picked slot", PickedSide, Picked),
            new EffectPreset("The side across from the picked slot", PickedOtherSide, Picked)
        }).ToArray();

        public static readonly EffectPreset[] RandomSlots = EffectPresets.PickField(Slots, EffectPresets.RandomSlotField, "Not random");

        public static readonly EffectPreset[] TableCards =
        {
            new EffectPreset("The card the player picked", "([ChosenSlot(1).Card])", Picked),
            new EffectPreset("Each card that it happens for", "([TriggerCard])", Each),
            new EffectPreset("The card that this gave", "([LastDrawnCard])", "LastDrawnCard")
        };

        public static readonly EffectPreset[] NewCards = new[]
        {
            EffectPresets.CopyOf("A copy of the card the player picked", "([ChosenSlot(1).Card])", Picked),
            EffectPresets.CopyOf("A copy of each card that it happens for", "([TriggerCard])", Each)
        }.Concat(EffectPresets.NewCards.Where(a => ((Dictionary<string, object>)a.GetValue(string.Empty)).ContainsKey("randomCardOnCondition"))).ToArray();

        public static readonly EffectPreset[] CopiedCards = EffectPresets.PickField(NewCards, "targetCard", "None");

        public static readonly EffectPreset[] Numbers = WithoutCard(EffectPresets.Numbers).Concat(new[]
        {
            new EffectPreset("The power of the picked card", "([ChosenSlot(1).Card.Attack])", Picked),
            new EffectPreset("The health of the picked card", "([ChosenSlot(1).Card.Health])", Picked),
            new EffectPreset("The power of each card", "([TriggerCard.Attack])", Each)
        }).ToArray();

        public static readonly EffectPreset[] AddedStats = WithoutCard(EffectPresets.AddedStats);

        public static readonly EffectPreset[] HealedHealth = WithoutCard(EffectPresets.HealedHealth).Append(new EffectPreset("All it has lost", "99")).ToArray();

        public static readonly EffectPreset[] SigilLists =
        {
            new EffectPreset("None", null),
            new EffectPreset("All sigils of the card the player picked", "([ChosenSlot(1).Card.AllAbilities])", Picked),
            new EffectPreset("All sigils of each card", "([TriggerCard.AllAbilities])", Each)
        };

        public static readonly EffectPreset[] DamageSources =
        {
            new EffectPreset("No card", null),
            new EffectPreset("The card the player picked", "([ChosenSlot(1).Card])", Picked)
        };

        /// <summary>
        /// The ones that work without a card.
        /// </summary>
        private static EffectPreset[] WithoutCard(EffectPreset[] presets) => presets.Where(a => Available.Contains(a.Needs) && !Array.Exists(OfTheCard, a.Mentions)).ToArray();
    }
}
