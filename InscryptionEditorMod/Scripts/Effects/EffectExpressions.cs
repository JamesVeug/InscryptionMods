using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// The list of what an expression can use, with examples to copy.
    /// </summary>
    internal static class EffectExpressions
    {
        private static readonly (string Text, string Label, string Details)[] All =
        {
            ("[BaseCard]", "This card", "The card with the sigil. After a dot comes something about it, like [BaseCard.Attack]."),
            ("[TriggerCard]", "The card that caused it", "Only if something is picked after For. The card that attacked, died, was played..."),
            ("[AttackerCard]", "The attacker", "When it is hit, or dies."),
            ("[VictimCard]", "The card that is hit", "When it damages or kills a card."),
            ("[SacrificeTargetCard]", "The card it is sacrificed for", "When it is sacrificed."),
            ("[LastDrawnCard]", "The card that this gave", "After a card was given to the hand."),
            ("[HitSlot]", "The slot that is attacked", "When it attacks, or damages a player."),
            ("[DeathSlot]", "The slot where a card died", "When it dies or kills."),
            ("[OldSlot]", "The slot it came from", "When it moves."),
            ("[ChosenSlot(1)]", "The slot the player picked", "The number says which one, if the player picks more. [ChosenSlot(1).Card] is the card there."),
            ("[ChooseableSlot]", "A slot that may be picked", "Only in: Let the player pick a slot."),
            ("[RandomSlot]", "A slot that may be the random one", "Only in: Random, if."),
            ("[RandomCardInfo]", "A card that may be the random one", "Only in: Random, if."),

            ("([BaseCard.Attack])", "Its power", "Works for every card."),
            ("([BaseCard.Health])", "Its health", "What is left of it. [BaseCard.MaxHealth] is all of it."),
            ("([BaseCard.Status.damageTaken])", "The health it has lost", "Works for every card."),
            ("([BaseCard.OpponentCard])", "Whether it is Leshy's", "true or false."),
            ("([BaseCard.OnBoard])", "Whether it is on the board", "true or false."),
            ("([BaseCard.InHand])", "Whether it is in the hand", "true or false."),
            ("([BaseCard.Slot.Index])", "The number of its slot", "0 is at the left, 3 at the right."),
            ("([BaseCard.Info.name])", "Its name in files", "Works for every card."),
            ("([BaseCard.Info.displayedName])", "Its name on the card", "Works for every card."),
            ("([BaseCard.Info.BloodCost])", "Its cost in blood", "Also BonesCost and EnergyCost."),
            ("([BaseCard.AllAbilities])", "All its sigils", "For: give or take a list of sigils."),
            ("([BaseCard.TemporaryAbilities])", "The sigils it got", "Only those from this battle."),
            ("([HitSlot.Card])", "The card in a slot", "null if it is empty. Works for every slot."),
            ("([HitSlot.IsPlayerSlot])", "Whether a slot is yours", "true or false. Works for every slot."),

            ("([DamageAmount])", "The damage", "When something is hit."),
            ("([TurnsInPlay])", "The turns it has been here", "How many turns this card has been on the board."),
            ("([Turn])", "The number of the turn", "From 1."),
            ("([BoneAmount])", "Your bones", "How many you have now."),
            ("([EnergyAmount])", "Your energy", "How much you have now."),
            ("([ScaleBalance])", "The scale", "Above 0 you are winning, below 0 Leshy is."),

            ("(1 + 2 * 3)", "Calculate", "+, -, *, / and % for what is left after a division."),
            ("([DamageAmount] >= 2 && [Turn] < 5)", "Compare", "=, !=, <, >, <= and >=. && is and, || is or, ! in front is not."),
            ("(if([DamageAmount] > 2, 2, 1))", "One or the other", "The first value if it is true, otherwise the second."),
            ("(Random('Wolf', 'Bear', 'Squirrel'))", "One of a few", "A random one of these. Numbers go without quotes."),
            ("(HasAbility([BaseCard], Ability('Flying')))", "Has a sigil", "true or false. The names are those in the files of cards."),
            ("(HasTribe([BaseCard], Tribe('Canine')))", "Is of a tribe", "true or false."),
            ("(HasTrait([BaseCard], Trait('Terrain')))", "Has a trait", "true or false."),
            ("(HasSpecialAbility([BaseCard], SpecialAbility('Ouroboros')))", "Has a hidden ability", "true or false."),
            ("(ListContains([RandomCardInfo.tribes], Tribe('Canine')))", "Is in a list", "true or false."),
            ("(GetSlot(0, true, 'Card') != null)", "Something about any slot", "The number of the slot, true for Leshy's side, and what to know about it. 'Card.Attack' is the power of the card there."),
            ("(SetVar('count', 1))", "Remember something", "Afterwards ([count]) gives it, in what the card does at this moment, also the next time."),
            ("(Max(1, 2))", "Calculate more", "Also Min, Abs, Round, Floor, Ceiling, Pow and Sqrt.")
        };

        /// <summary>What only a card that has the effect can give, or something that happens to it.</summary>
        private static readonly string[] OfTheCard =
        {
            "[BaseCard]", "[TriggerCard]", "[AttackerCard]", "[VictimCard]", "[SacrificeTargetCard]", "[HitSlot]", "[DeathSlot]", "[OldSlot]", "[ChosenSlot(1)]", "[ChooseableSlot]", "([HitSlot.Card])", "([HitSlot.IsPlayerSlot])", "([DamageAmount])", "([TurnsInPlay])", "([BaseCard.TemporaryAbilities])"
        };

        private static readonly (string Text, string Label, string Details)[] OfItems = new[]
        {
            ("[TriggerCard]", "Each card that it happens for", "Only if something is picked after Happens. After a dot comes something about the card, like [TriggerCard.Attack].")
        }.Concat(All.Where(a => !OfTheCard.Contains(a.Text)).Select(a => (ForItem(a.Text), a.Label, ForItem(a.Details)))).ToArray();

        /// <summary>
        /// The examples are about the card that has the effect. For an item they are about another card.
        /// </summary>
        private static string ForItem(string text)
        {
            return text.Replace("[BaseCard", "[TriggerCard").Replace("[DamageAmount]", "[BoneAmount]").Replace("in what the card does", "in what the item does");
        }

        public static List<PickerOption> GetOptions(EffectOwner owner)
        {
            List<PickerOption> options = new List<PickerOption>();
            foreach ((string text, string label, string details) in owner.HasCard ? All : OfItems)
            {
                options.Add(new PickerOption(text, label) { Details = $"{text}\n\n{details}" });
            }
            return options;
        }
    }
}
