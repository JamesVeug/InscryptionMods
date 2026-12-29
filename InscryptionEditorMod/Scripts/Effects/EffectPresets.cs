using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// A ready-made value for a field, so nobody has to learn how expressions are written.
    /// </summary>
    internal class EffectPreset
    {
        /// <summary>Where a name goes that the player picks after this, like the tribe in "a card of this tribe".</summary>
        private const string Blank = "{0}";

        private static readonly Dictionary<string, Regex> patterns = new Dictionary<string, Regex>();

        private readonly string label;

        /// <summary>What goes in the file: a text, or an object with fields. Null takes the field out of it.</summary>
        private readonly object value;

        /// <summary>The variable it is about, which only some triggers have.</summary>
        public string Needs { get; }

        /// <summary>What can go in the blank. Null if there is none.</summary>
        public Func<List<PickerOption>> Names { get; }

        /// <summary>For a list to pick from.</summary>
        public string Label => string.Format(label, "...");

        /// <summary>The field is left out.</summary>
        public bool IsNothing => value == null;

        public EffectPreset(string label, object value, string needs = null, Func<List<PickerOption>> names = null)
        {
            this.label = label;
            this.value = value;
            Needs = needs;
            Names = names;
        }

        /// <param name="name">For the blank.</param>
        public object GetValue(string name = null) => Fill(value, name);

        /// <summary>The same for only one of its fields, for the page of that field.</summary>
        public EffectPreset Pick(string field) => new EffectPreset(label, ((Dictionary<string, object>)value).Get(field), Needs, Names);

        /// <summary>Whether there is an expression with this in it.</summary>
        public bool Mentions(string variable) => value != null && JsonTree.ToText(value).Contains("[" + variable);

        /// <returns>What the value means in words, or null if it is not this one.</returns>
        public string Describe(object other)
        {
            if (value == null || other == null)
            {
                return value == null && other == null ? label : null;
            }

            string name = null;
            if (!Matches(value, other, ref name))
            {
                return null;
            }
            return Names == null ? label : string.Format(label, Names().Find(a => a.Id == name)?.Label ?? name);
        }

        private static object Fill(object value, string name)
        {
            return value is Dictionary<string, object> node ? node.ToDictionary(a => a.Key, a => Fill(a.Value, name))
                : value is string text ? text.Replace(Blank, name) : value;
        }

        private static bool Matches(object value, object other, ref string name)
        {
            if (value is Dictionary<string, object> node)
            {
                if (!(other is Dictionary<string, object> otherNode))
                {
                    return false;
                }

                // A slot that is random can have a number too, which JSONLoader does not use
                bool random = node.ContainsKey(EffectPresets.RandomSlotField);
                foreach (string field in node.Keys.Concat(otherNode.Keys).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    object mine = node.Get(field);
                    object its = otherNode.Get(field);
                    bool ignored = random && field != EffectPresets.RandomSlotField || mine == null && JsonTree.ToText(its) == string.Empty;
                    if (!ignored && (mine == null || its == null || !Matches(mine, its, ref name)))
                    {
                        return false;
                    }
                }
                return true;
            }

            Match match = GetPattern((string)value).Match(JsonTree.ToText(other));
            if (match.Groups.Count > 1)
            {
                name = match.Groups[1].Value;
            }
            return match.Success;
        }

        /// <summary>
        /// Spaces and capitals mean nothing in an expression.
        /// </summary>
        private static Regex GetPattern(string text)
        {
            if (!patterns.TryGetValue(text, out Regex pattern))
            {
                const string Space = @"\s*";
                string blank = Regex.Escape(Blank);
                IEnumerable<string> parts = Regex.Split(text.Replace(" ", string.Empty), $"({blank}|.)").Where(a => a.Length > 0).Select(a => a == Blank ? "([^'\"]+?)" : Regex.Escape(a));
                patterns[text] = pattern = new Regex($"^{Space}{string.Join(Space, parts)}{Space}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }
            return pattern;
        }
    }

    /// <summary>
    /// All ready-made values. What JSONLoader does with them was read in its code, and each one was tried in the sandbox.
    /// </summary>
    internal static class EffectPresets
    {
        public const string RandomSlotField = "randomSlotOnCondition";

        private const string OnItsSide = "([BaseCard.OpponentCard])";
        private const string OnTheOtherSide = "(![BaseCard.OpponentCard])";
        private const string CardAcross = "GetSlot([BaseCard.Slot.Index], ![BaseCard.OpponentCard], 'Card')";
        private const string SameSide = "[TriggerCard.OpponentCard] = [BaseCard.OpponentCard]";

        public static readonly Func<List<PickerOption>> Counts = () => Enumerable.Range(0, 11).Select(a => new PickerOption(a.ToString())).ToList();

        public static readonly EffectPreset[] Conditions =
        {
            new EffectPreset("Always", null),
            new EffectPreset("The damage is {0} or more", "([DamageAmount] >= {0})", "DamageAmount", Counts),
            new EffectPreset("The attacker has the sigil {0}", "(HasAbility([AttackerCard], Ability('{0}')))", "AttackerCard", GameLists.GetSigils),
            new EffectPreset("The attacker is of the tribe {0}", "(HasTribe([AttackerCard], Tribe('{0}')))", "AttackerCard", GameLists.GetTribes),
            new EffectPreset("The other card has the sigil {0}", "(HasAbility([VictimCard], Ability('{0}')))", "VictimCard", GameLists.GetSigils),
            new EffectPreset("The other card is of the tribe {0}", "(HasTribe([VictimCard], Tribe('{0}')))", "VictimCard", GameLists.GetTribes),
            new EffectPreset("The other card is not a boulder or a tree", "(!HasTrait([VictimCard], Trait('Terrain')))", "VictimCard"),
            new EffectPreset("There is a card in the slot it attacks", "([HitSlot.Card] != null)", "HitSlot"),
            new EffectPreset("The slot it attacks is empty", "([HitSlot.Card] = null)", "HitSlot"),
            new EffectPreset("It is for a card that costs {0} blood or more", "([SacrificeTargetCard.Info.BloodCost] >= {0})", "SacrificeTargetCard", Counts),
            new EffectPreset("The card that caused it is of the tribe {0}", "(HasTribe([TriggerCard], Tribe('{0}')))", "TriggerCard", GameLists.GetTribes),
            new EffectPreset("The player has picked a slot with a card", "([ChosenSlot(1).Card] != null)", "ChosenSlot(1)"),
            new EffectPreset("Half of the time", "(Random(1, 2) = 1)"),
            new EffectPreset("One time in four", "(Random(1, 2, 3, 4) = 1)"),
            new EffectPreset("It is on the board", "([BaseCard.OnBoard])"),
            new EffectPreset("It is yours", OnTheOtherSide),
            new EffectPreset("It is Leshy's", OnItsSide),
            new EffectPreset("It has been hurt", "([BaseCard.Status.damageTaken] > 0)"),
            new EffectPreset("It has {0} health or less", "([BaseCard.Health] <= {0})", null, Counts),
            new EffectPreset("It has {0} power or more", "([BaseCard.Attack] >= {0})", null, Counts),
            new EffectPreset("There is a card across from it", $"({CardAcross} != null)"),
            new EffectPreset("There is no card across from it", $"({CardAcross} = null)"),
            new EffectPreset("It has been here for {0} turns or more", "([TurnsInPlay] >= {0})", null, Counts),
            new EffectPreset("You have {0} bones or more", "([BoneAmount] >= {0})", null, Counts),
            new EffectPreset("You have {0} energy or more", "([EnergyAmount] >= {0})", null, Counts),
            new EffectPreset("It is turn {0} or later", "([Turn] >= {0})", null, Counts),
            new EffectPreset("You are behind on the scale", "([ScaleBalance] < 0)"),
            new EffectPreset("You are ahead on the scale", "([ScaleBalance] > 0)")
        };

        /// <summary>Which cards set off a sigil.</summary>
        public static readonly EffectPreset[] Causes =
        {
            new EffectPreset("Only this card", null),
            new EffectPreset("Any card", "true"),
            new EffectPreset("Any other card", $"([TriggerCard.Slot.Index] != [BaseCard.Slot.Index] || [TriggerCard.OpponentCard] != [BaseCard.OpponentCard])"),
            new EffectPreset("Any card on its side", $"({SameSide})"),
            new EffectPreset("Another card on its side", $"({SameSide} && [TriggerCard.Slot.Index] != [BaseCard.Slot.Index])"),
            new EffectPreset("A card next to it", $"({SameSide} && ([TriggerCard.Slot.Index] = [BaseCard.Slot.Index] - 1 || [TriggerCard.Slot.Index] = [BaseCard.Slot.Index] + 1))"),
            new EffectPreset("Any card on the other side", "([TriggerCard.OpponentCard] != [BaseCard.OpponentCard])"),
            new EffectPreset("The card across from it", "([TriggerCard.Slot.Index] = [BaseCard.Slot.Index] && [TriggerCard.OpponentCard] != [BaseCard.OpponentCard])"),
            new EffectPreset("Any card of the tribe {0}", "(HasTribe([TriggerCard], Tribe('{0}')))", null, GameLists.GetTribes),
            new EffectPreset("Any card with the sigil {0}", "(HasAbility([TriggerCard], Ability('{0}')))", null, GameLists.GetSigils)
        };

        /// <summary>When a sigil can be clicked. There is no card that causes it then.</summary>
        public static readonly EffectPreset[] ActivateConditions = Conditions.Where(a => a.Needs == null).ToArray();

        /// <summary>Which slots the player can pick.</summary>
        public static readonly EffectPreset[] ChooseableSlots =
        {
            new EffectPreset("Any slot", "true"),
            new EffectPreset("A slot with a card", "([ChooseableSlot.Card] != null)"),
            new EffectPreset("An empty slot", "([ChooseableSlot.Card] = null)"),
            new EffectPreset("One of your cards", "([ChooseableSlot.IsPlayerSlot] && [ChooseableSlot.Card] != null)"),
            new EffectPreset("One of Leshy's cards", "(![ChooseableSlot.IsPlayerSlot] && [ChooseableSlot.Card] != null)"),
            new EffectPreset("An empty slot of yours", "([ChooseableSlot.IsPlayerSlot] && [ChooseableSlot.Card] = null)")
        };

        public static readonly EffectPreset[] Slots =
        {
            Slot("Its own slot", "([BaseCard.Slot.Index])", OnItsSide),
            Slot("The slot across from it", "([BaseCard.Slot.Index])", OnTheOtherSide),
            Slot("The slot to its left", "([BaseCard.Slot.Index] - 1)", OnItsSide),
            Slot("The slot to its right", "([BaseCard.Slot.Index] + 1)", OnItsSide),
            Slot("Across, to the left", "([BaseCard.Slot.Index] - 1)", OnTheOtherSide),
            Slot("Across, to the right", "([BaseCard.Slot.Index] + 1)", OnTheOtherSide),
            Slot("The slot the player picked", "([ChosenSlot(1).Index])", "(![ChosenSlot(1).IsPlayerSlot])", "ChosenSlot(1)"),
            Slot("The slot that was attacked", "([HitSlot.Index])", "(![HitSlot.IsPlayerSlot])", "HitSlot"),
            Slot("The slot where the card was", "([DeathSlot.Index])", "(![DeathSlot.IsPlayerSlot])", "DeathSlot"),
            Slot("The slot it came from", "([OldSlot.Index])", "(![OldSlot.IsPlayerSlot])", "OldSlot"),
            Slot("The slot of the attacker", "([AttackerCard.Slot.Index])", "([AttackerCard.OpponentCard])", "AttackerCard"),
            Slot("The slot of the other card", "([VictimCard.Slot.Index])", "([VictimCard.OpponentCard])", "VictimCard"),
            Slot("The slot of the card that caused it", "([TriggerCard.Slot.Index])", "([TriggerCard.OpponentCard])", "TriggerCard"),
            RandomSlot("A random empty slot on its side", "([RandomSlot.Card] = null && [RandomSlot.IsPlayerSlot] != [BaseCard.OpponentCard])"),
            RandomSlot("A random empty slot on the other side", "([RandomSlot.Card] = null && [RandomSlot.IsPlayerSlot] = [BaseCard.OpponentCard])"),
            RandomSlot("A random card on its side", "([RandomSlot.Card] != null && [RandomSlot.IsPlayerSlot] != [BaseCard.OpponentCard])"),
            RandomSlot("A random card on the other side", "([RandomSlot.Card] != null && [RandomSlot.IsPlayerSlot] = [BaseCard.OpponentCard])"),
            RandomSlot("Any random card", "([RandomSlot.Card] != null)")
        };

        public static readonly EffectPreset[] SlotNumbers =
        {
            new EffectPreset("The number of its own slot", "([BaseCard.Slot.Index])"),
            new EffectPreset("One to the left", "([BaseCard.Slot.Index] - 1)"),
            new EffectPreset("One to the right", "([BaseCard.Slot.Index] + 1)"),
            new EffectPreset("The first slot", "0"),
            new EffectPreset("The second slot", "1"),
            new EffectPreset("The third slot", "2"),
            new EffectPreset("The fourth slot", "3")
        };

        public static readonly EffectPreset[] Sides =
        {
            new EffectPreset("Your side", null),
            new EffectPreset("Leshy's side", "true"),
            new EffectPreset("The side it is on", OnItsSide),
            new EffectPreset("The other side", OnTheOtherSide)
        };

        public static readonly EffectPreset[] RandomSlots = PickField(Slots, RandomSlotField, "Not random");

        /// <summary>Cards on the table, for the fields that change one.</summary>
        public static readonly EffectPreset[] TableCards =
        {
            new EffectPreset("This card", null),
            new EffectPreset("The attacker", "([AttackerCard])", "AttackerCard"),
            new EffectPreset("The other card", "([VictimCard])", "VictimCard"),
            new EffectPreset("The card that caused it", "([TriggerCard])", "TriggerCard"),
            new EffectPreset("The card it is sacrificed for", "([SacrificeTargetCard])", "SacrificeTargetCard"),
            new EffectPreset("The card the player picked", "([ChosenSlot(1).Card])", "ChosenSlot(1)"),
            new EffectPreset("The card that this gave", "([LastDrawnCard])", "LastDrawnCard")
        };

        /// <summary>Cards that are made. A list of all cards comes after these.</summary>
        public static readonly EffectPreset[] NewCards =
        {
            CopyOf("A copy of this card", "([BaseCard])"),
            CopyOf("A copy of the attacker", "([AttackerCard])", "AttackerCard"),
            CopyOf("A copy of the other card", "([VictimCard])", "VictimCard"),
            CopyOf("A copy of the card that caused it", "([TriggerCard])", "TriggerCard"),
            CopyOf("A copy of the card the player picked", "([ChosenSlot(1).Card])", "ChosenSlot(1)"),
            RandomCard("A random card", "true"),
            RandomCard("A random card of the tribe {0}", "(ListContains([RandomCardInfo.tribes], Tribe('{0}')))", GameLists.GetTribes),
            RandomCard("A random card that costs {0} blood", "([RandomCardInfo.BloodCost] = {0})", Counts)
        };

        public static readonly EffectPreset[] RandomCards = PickField(NewCards, "randomCardOnCondition", "Not random");

        public static readonly EffectPreset[] CopiedCards = PickField(NewCards, "targetCard", "None");

        public static readonly EffectPreset[] Numbers =
        {
            new EffectPreset("1", "1"),
            new EffectPreset("2", "2"),
            new EffectPreset("3", "3"),
            new EffectPreset("As much as the damage", "([DamageAmount])", "DamageAmount"),
            new EffectPreset("As much as its power", "([BaseCard.Attack])"),
            new EffectPreset("As much as its health", "([BaseCard.Health])"),
            new EffectPreset("The turns it has been here", "([TurnsInPlay])"),
            new EffectPreset("The bones you have", "([BoneAmount])"),
            new EffectPreset("Randomly 1, 2 or 3", "(Random(1, 2, 3))")
        };

        public static readonly EffectPreset[] AddedStats =
        {
            new EffectPreset("Nothing", null),
            new EffectPreset("1 more power", "1/0"),
            new EffectPreset("1 more health", "0/1"),
            new EffectPreset("1 more power and health", "1/1"),
            new EffectPreset("2 more power", "2/0"),
            new EffectPreset("2 more health", "0/2"),
            new EffectPreset("1 less power", "-1/0"),
            new EffectPreset("1 less health", "0/-1"),
            new EffectPreset("As much power as the damage", "([DamageAmount])/0", "DamageAmount"),
            new EffectPreset("As much power as the turns it has been here", "([TurnsInPlay])/0")
        };

        public static readonly EffectPreset[] ExactStats =
        {
            new EffectPreset("Not changed", null),
            new EffectPreset("0 power", "0/?"),
            new EffectPreset("1 power", "1/?"),
            new EffectPreset("1 health", "?/1"),
            new EffectPreset("1 power and 1 health", "1/1")
        };

        public static readonly EffectPreset[] HealedHealth =
        {
            new EffectPreset("Nothing", null),
            new EffectPreset("1 health", "1"),
            new EffectPreset("2 health", "2"),
            new EffectPreset("As much as this card has lost", "([BaseCard.Status.damageTaken])")
        };

        public static readonly EffectPreset[] Walks =
        {
            new EffectPreset("Does not walk", null),
            new EffectPreset("Back and forth", Node("direction", "normal")),
            new EffectPreset("To the right, or left if it can't", Node("direction", "right")),
            new EffectPreset("To the left, or right if it can't", Node("direction", "left"))
        };

        public static readonly EffectPreset[] WalkDirections =
        {
            new EffectPreset("To the right, or left if it can't", null),
            new EffectPreset("To the left, or right if it can't", "left"),
            new EffectPreset("Back and forth", "normal")
        };

        public static readonly EffectPreset[] SigilLists =
        {
            new EffectPreset("None", null),
            new EffectPreset("All sigils of this card", "([BaseCard.AllAbilities])"),
            new EffectPreset("All sigils of the attacker", "([AttackerCard.AllAbilities])", "AttackerCard"),
            new EffectPreset("All sigils of the other card", "([VictimCard.AllAbilities])", "VictimCard"),
            new EffectPreset("All sigils of the card that caused it", "([TriggerCard.AllAbilities])", "TriggerCard"),
            new EffectPreset("What this card got during the battle", "([BaseCard.TemporaryAbilities])")
        };

        public static readonly EffectPreset[] DamageSources =
        {
            new EffectPreset("This card", null),
            new EffectPreset("No card", "null"),
            new EffectPreset("The attacker", "([AttackerCard])", "AttackerCard"),
            new EffectPreset("The other card", "([VictimCard])", "VictimCard"),
            new EffectPreset("The card that caused it", "([TriggerCard])", "TriggerCard")
        };

        /// <summary>For flags that are off when they are left out.</summary>
        public static readonly EffectPreset[] NoOrYes = { new EffectPreset("No", null), new EffectPreset("Yes", "true") };

        /// <summary>For flags that are on when they are left out.</summary>
        public static readonly EffectPreset[] YesOrNo = { new EffectPreset("Yes", null), new EffectPreset("No", "false") };

        /// <summary>
        /// What a value means in words. Null if it is not one of these.
        /// </summary>
        public static string Describe(IEnumerable<EffectPreset> presets, object value) => presets?.Select(a => a.Describe(value)).FirstOrDefault(a => a != null);

        public static EffectPreset[] PickField(EffectPreset[] presets, string field, string nothing)
        {
            return presets.Select(a => a.Pick(field)).Where(a => !a.IsNothing).Prepend(new EffectPreset(nothing, null)).ToArray();
        }

        public static EffectPreset Slot(string label, string index, string side, string needs = null) => new EffectPreset(label, Node("index", index, "isOpponentSlot", side), needs);

        // Older versions of JSONLoader only look at the condition if there is a number too
        public static EffectPreset RandomSlot(string label, string condition) => new EffectPreset(label, Node("index", "0", RandomSlotField, condition));

        public static EffectPreset CopyOf(string label, string card, string needs = null) => new EffectPreset(label, Node("targetCard", card), needs);

        private static EffectPreset RandomCard(string label, string condition, Func<List<PickerOption>> names = null) => new EffectPreset(label, Node("randomCardOnCondition", condition), null, names);

        public static Dictionary<string, object> Node(params string[] namesAndValues)
        {
            Dictionary<string, object> node = new Dictionary<string, object>();
            for (int i = 0; i < namesAndValues.Length; i += 2)
            {
                node[namesAndValues[i]] = namesAndValues[i + 1];
            }
            return node;
        }
    }
}
