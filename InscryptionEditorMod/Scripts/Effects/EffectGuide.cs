using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JLPlugin;
using JLPlugin.Data;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// How a field reads on the page.
    /// </summary>
    internal class EffectFieldGuide
    {
        public string Label;
        public string Hint;

        /// <summary>What it means that the field is left out.</summary>
        public string Empty = "-";

        public EffectPreset[] Presets;

        /// <summary>Names to pick from after the presets.</summary>
        public Func<List<PickerOption>> Names;

        /// <summary>Puts a name in the form that the field has, if that is not just the name.</summary>
        public Func<string, object> FromName;

        /// <summary>A picture of the player's own.</summary>
        public bool IsPicture;
    }

    /// <summary>
    /// An action of JSONLoader, in the words of a player.
    /// </summary>
    internal class EffectActionGuide
    {
        public string Label;
        public string Details;

        /// <summary>What a new one starts with.</summary>
        public Func<Dictionary<string, object>> Create = () => new Dictionary<string, object>();

        /// <summary>It needs a target when there is no card that has the effect. Null if it always knows what it is about.</summary>
        public Action<Dictionary<string, object>, HashSet<string>> SetTarget;

        /// <summary>Says in a few words what it does.</summary>
        public Func<Dictionary<string, object>, string> Summarize;
    }

    /// <summary>
    /// Explains what JSONLoader's actions and fields do. One that is not in here still works in the editor, under its own name.
    /// Some mean something else, or nothing, for an effect that is not on a card.
    /// </summary>
    internal class EffectGuide
    {
        private const string Condition = "runOnCondition";
        private const string NotPicked = "Not picked yet";

        /// <summary>These change what the card itself does all the time.</summary>
        private static readonly string[] ActionsOfACard = { "extraAttacks", "getStatValues" };

        /// <summary>These take something from the card itself, or change its icon.</summary>
        private static readonly string[] FieldsOfACard = { "card.retainMods", "strafeData.flipSigil" };

        private readonly bool hasCard;
        private readonly Dictionary<string, EffectActionGuide> actionGuides;
        private readonly Dictionary<string, EffectFieldGuide> fieldGuides;

        private readonly EffectFieldGuide slotField;
        private readonly EffectFieldGuide cardField;

        /// <summary>For fields that are about the card with the effect when they are left out.</summary>
        private readonly string thisCard;

        private readonly EffectPreset[] slots;
        private readonly EffectPreset[] tableCards;
        private readonly EffectPreset[] numbers;

        /// <param name="hasCard">Whether there is a card that has the effect.</param>
        public EffectGuide(bool hasCard)
        {
            this.hasCard = hasCard;
            thisCard = hasCard ? "This card" : NotPicked;
            slots = hasCard ? EffectPresets.Slots : CardlessPresets.Slots;
            tableCards = hasCard ? EffectPresets.TableCards : CardlessPresets.TableCards;
            numbers = hasCard ? EffectPresets.Numbers : CardlessPresets.Numbers;
            slotField = new EffectFieldGuide
            {
                Label = "Where", Empty = NotPicked, Presets = slots, Hint = "Which slot. Click for its number and side, or on ... for ready-made ones"
            };
            cardField = new EffectFieldGuide
            {
                Label = "Which card", Empty = NotPicked, Presets = hasCard ? EffectPresets.NewCards : CardlessPresets.NewCards, Names = GameLists.GetCards, FromName = a => EffectPresets.Node("name", a),
                Hint = "Click on ... for a list of all cards. Click here for copies and random ones"
            };
            actionGuides = CreateActions();
            fieldGuides = CreateFields();
        }

        #region Actions

        private Dictionary<string, EffectActionGuide> CreateActions() => new Dictionary<string, EffectActionGuide>
        {
            ["buffCards"] = new EffectActionGuide
            {
                Label = "Change power, health or sigils", Details = (hasCard ? "Of this card or any other on the table." : "Of any card on the table.") + " It can also heal, and give or take sigils. A card whose health becomes 0 dies.",
                Create = () => EffectPresets.Node("addStats", "1/0"), SetTarget = SetTargetCard, Summarize = DescribeBuff
            },
            ["drawCards"] = new EffectActionGuide
            {
                Label = "Give a card to your hand", Details = "Any card, a copy, or a random one.",
                Create = () => With("card", EffectPresets.Node("name", "Squirrel")), Summarize = a => $"Give {DescribeCard(a)}"
            },
            ["placeCards"] = new EffectActionGuide
            {
                Label = "Put a card on the board", Details = "In any slot, on either side. In a slot that is taken it does nothing, unless the card there may be replaced.",
                Create = () => With("card", EffectPresets.Node("name", "Squirrel"), "slot", GetSlot(hasCard ? "The slot to its right" : "A random empty slot of yours")),
                SetTarget = (a, variables) => SetSlot(a, "slot", variables, "The slot the player picked", null), Summarize = a => $"Put {DescribeCard(a)}: {DescribeSlot(a, "slot", "no slot")}"
            },
            ["transformCards"] = new EffectActionGuide
            {
                Label = "Turn a card into another", Details = "It keeps its place on the table and the damage it has taken.",
                Create = () => With("card", EffectPresets.Node("name", "Wolf")), SetTarget = SetTargetCard, Summarize = a => $"Turn {DescribeTarget(a)} into {DescribeCard(a)}"
            },
            ["damageSlots"] = new EffectActionGuide
            {
                Label = "Damage a slot", Details = "Hurts the card there. If the slot is empty, the damage goes to the scale.",
                Create = () => With("slot", GetSlot(hasCard ? "The slot across from it" : "A random card of Leshy's"), "damage", "1"),
                SetTarget = (a, variables) => SetSlot(a, "slot", variables, "The slot the player picked", "The slot of each card"),
                Summarize = a => $"{DescribeValue(numbers, a.GetText("damage"), "No")} damage: {DescribeSlot(a, "slot", hasCard ? "its own slot" : "no slot")}"
            },
            ["attackSlots"] = new EffectActionGuide
            {
                Label = "Attack right now", Details = hasCard ? "One attack outside of its turn, by this card or by the card in another slot." : "One attack by the card in a slot, outside of its turn.",
                Create = () => hasCard ? With("victimSlot", GetSlot("The slot across from it")) : new Dictionary<string, object>(),
                SetTarget = (a, variables) =>
                {
                    SetSlot(a, "attackerSlot", variables, "The slot the player picked", "The slot of each card");
                    SetSlot(a, "victimSlot", variables, "The slot across from the picked one", "The slot across from each card");
                },
                Summarize = a => $"Attack: {DescribeSlot(a, "victimSlot", "no slot")}"
            },
            ["extraAttacks"] = new EffectActionGuide
            {
                Label = "Attack other slots each turn", Details = "The slots it attacks instead of the one across. Works all the time, whatever is picked after When.",
                Create = () => With("slotsToAttack", new List<object> { GetSlot("Across, to the left"), GetSlot("Across, to the right") }),
                Summarize = a => "Attacks: " + string.Join(", ", (a.GetList("slotsToAttack") ?? new List<object>()).Select(b => DescribeSlot(b as Dictionary<string, object>, "no slot")).DefaultIfEmpty("no slot"))
            },
            ["dealScaleDamage"] = new EffectActionGuide
            {
                Label = "Put damage on the scale", Details = "On Leshy's side. A number below 0 puts it on yours.",
                Create = () => EffectPresets.Node("damage", "1"), Summarize = a => $"{DescribeValue(numbers, a.GetText("damage"), "No")} damage on the scale"
            },
            ["moveCards"] = new EffectActionGuide
            {
                Label = "Move a card", Details = "To any slot, also on the other side, or one step along the board like the sigil Sprinter.",
                Create = () => With("strafe", EffectPresets.Node("direction", hasCard ? "normal" : "right")),
                SetTarget = (a, variables) => SetSlot(a, "moveFromSlot", variables, "The slot the player picked", "The slot of each card"), Summarize = DescribeMove
            },
            ["gainCurrency"] = new EffectActionGuide
            {
                Label = "Give bones, energy or teeth", Details = "A number below 0 takes them away.",
                Create = () => EffectPresets.Node("bones", "1"), Summarize = DescribeCurrency
            },
            ["showMessage"] = new EffectActionGuide
            {
                Label = "Let Leshy say something", Details = "A line at the bottom of the screen, by Leshy or another character.",
                Create = () => EffectPresets.Node("message", "How interesting."), Summarize = a => $"Say: {a.GetText("message") ?? "nothing"}"
            },
            ["chooseSlots"] = new EffectActionGuide
            {
                Label = "Let the player pick a slot", Details = "Comes before everything else, so the other actions can use the slot and the card in it.",
                Create = () => EffectPresets.Node("slotChooseableOnCondition", "([ChooseableSlot.Card] != null)"),
                Summarize = a => $"The player picks: {DescribeValue(EffectPresets.ChooseableSlots, a.GetText("slotChooseableOnCondition"), "any slot")}"
            },
            ["changeAppearance"] = new EffectActionGuide
            {
                Label = "Change how a card looks", Details = "Another portrait, another name, or a decal on top of it.", SetTarget = SetTargetCard, Summarize = a => $"Change the look of {DescribeTarget(a)}"
            },
            ["getStatValues"] = new EffectActionGuide
            {
                Label = "The number", Details = "What the symbol stands for, for power and for health.",
                Create = () => EffectPresets.Node("attack", "1"),
                Summarize = a => string.Join(", ", new[] { ("Power", a.GetText("attack")), ("Health", a.GetText("health")) }.Where(b => b.Item2 != null).Select(b => $"{b.Item1}: {DescribeValue(numbers, b.Item2, "0")}").DefaultIfEmpty("No number"))
            },
            ["customActions"] = new EffectActionGuide
            {
                Label = "Something of another mod", Details = "Actions that other mods have added to JSONLoader. They only work with that mod.", Summarize = a => "From another mod: " + string.Join(", ", a.Keys)
            }
        };

        /// <summary>What can happen, by its fields in the file.</summary>
        public IEnumerable<EffectField> Actions => EffectFields.Actions.Where(a => hasCard || !ActionsOfACard.Contains(a.Name));

        public EffectActionGuide GetAction(string action)
        {
            return actionGuides.TryGetValue(EffectFields.FindAction(action)?.Name ?? action, out EffectActionGuide guide) ? guide : new EffectActionGuide { Label = Names.Spaced(action) };
        }

        /// <summary>
        /// What a new action starts with. Without a card that has the effect, it is about what the player picks if there is such a thing.
        /// </summary>
        /// <param name="variables">What expressions can use there.</param>
        public Dictionary<string, object> CreateAction(string action, HashSet<string> variables)
        {
            EffectActionGuide guide = GetAction(action);
            Dictionary<string, object> node = guide.Create();
            if (!hasCard)
            {
                guide.SetTarget?.Invoke(node, variables);
            }
            return node;
        }

        private void SetTargetCard(Dictionary<string, object> node, HashSet<string> variables)
        {
            EffectPreset preset = tableCards.FirstOrDefault(a => a.Needs != null && variables.Contains(a.Needs));
            if (preset != null)
            {
                node.Set("targetCard", preset.GetValue());
            }
        }

        private void SetSlot(Dictionary<string, object> node, string field, HashSet<string> variables, string picked, string each)
        {
            string label = variables.Contains("ChosenSlot(1)") ? picked : variables.Contains("TriggerCard") ? each : null;
            if (label != null)
            {
                node.Set(field, GetSlot(label));
            }
        }

        /// <summary>
        /// Says what one action does, and when it does not.
        /// </summary>
        public string Summarize(string action, Dictionary<string, object> node)
        {
            EffectActionGuide guide = GetAction(action);
            string text = guide.Summarize == null ? guide.Label : guide.Summarize(node);
            return string.IsNullOrEmpty(node.GetText(Condition)) ? text : text + " (only if...)";
        }

        #endregion

        #region Fields

        /// <summary>By the class and the name of a field, or only by its name if it means the same everywhere.</summary>
        private Dictionary<string, EffectFieldGuide> CreateFields()
        {
            EffectFieldGuide targetField = new EffectFieldGuide { Label = "Which card", Empty = thisCard, Presets = tableCards, Hint = "The one that changes" };
            EffectFieldGuide targetSlotField = new EffectFieldGuide { Label = "Or the card in", Presets = slots, Hint = "A slot, in place of the card above. Nothing happens if it is empty" };
            return new Dictionary<string, EffectFieldGuide>
            {
                [Condition] = new EffectFieldGuide { Label = "Only if", Empty = "Always", Presets = hasCard ? EffectPresets.Conditions : CardlessPresets.Conditions, Hint = "What has to be true for this. It is skipped otherwise" },
                ["slot"] = slotField,
                ["card"] = cardField,
                ["damage"] = new EffectFieldGuide { Label = "Damage", Empty = "None", Presets = numbers, Hint = "A number" },

                ["slotData.index"] = new EffectFieldGuide { Label = "Number", Presets = hasCard ? EffectPresets.SlotNumbers : CardlessPresets.SlotNumbers, Hint = "Slots go from 0 at the left to 3 at the right" },
                ["slotData.isOpponentSlot"] = new EffectFieldGuide { Label = "Side", Empty = "Your side", Presets = hasCard ? EffectPresets.Sides : CardlessPresets.Sides, Hint = "true for Leshy's side" },
                ["slotData." + EffectPresets.RandomSlotField] = new EffectFieldGuide { Label = "Random, if", Empty = "Not random", Presets = hasCard ? EffectPresets.RandomSlots : CardlessPresets.RandomSlots, Hint = "Takes a random slot for which this is true. [RandomSlot] is that slot" },

                ["card.name"] = new EffectFieldGuide { Label = "Card", Names = GameLists.GetCards, Hint = "The name of the card, as in its file. (Random('Wolf', 'Bear')) picks one of these" },
                ["card.randomCardOnCondition"] = new EffectFieldGuide { Label = "Random, if", Empty = "Not random", Presets = EffectPresets.RandomCards, Hint = "Any card that the Trader has and for which this is true. [RandomCardInfo] is that card" },
                ["card.targetCard"] = new EffectFieldGuide { Label = "A copy of", Empty = "None", Presets = hasCard ? EffectPresets.CopiedCards : CardlessPresets.CopiedCards, Hint = "A card on the table" },
                ["card.retainMods"] = new EffectFieldGuide { Label = "With changes", Empty = "No", Presets = EffectPresets.NoOrYes, Hint = "It also gets what this card has got at the campfire and from sacrifices" },

                ["placeCards.replace"] = new EffectFieldGuide { Label = "Replace a card", Empty = "No", Presets = EffectPresets.NoOrYes, Hint = "Takes away the card that is in the slot. It does not die" },

                ["buffCards.targetCard"] = targetField,
                ["buffCards.slot"] = targetSlotField,
                ["buffCards.addStats"] = new EffectFieldGuide { Label = "Gets", Empty = "Nothing", Presets = hasCard ? EffectPresets.AddedStats : CardlessPresets.AddedStats, Hint = "Power / health, for example 1/2 or -1/0" },
                ["buffCards.setStats"] = new EffectFieldGuide { Label = "Becomes", Empty = "Not changed", Presets = EffectPresets.ExactStats, Hint = "Power / health, whatever they were. A ? stays as it is" },
                ["buffCards.heal"] = new EffectFieldGuide { Label = "Heals", Empty = "Nothing", Presets = hasCard ? EffectPresets.HealedHealth : CardlessPresets.HealedHealth, Hint = "Takes back damage, never more than the card has lost" },
                ["buffCards.addAbilities"] = new EffectFieldGuide { Label = "Give sigils", Hint = "Sigils that the card gets" },
                ["buffCards.removeAbilities"] = new EffectFieldGuide { Label = "Take sigils", Hint = "Sigils that the card loses" },
                ["buffCards.isPermanent"] = new EffectFieldGuide { Label = "Forever", Empty = "No, for this battle", Presets = new[] { new EffectPreset("No, for this battle", null), new EffectPreset("Yes, for the whole run", "true") }, Hint = "Whether the card in the deck changes too" },

                ["addAbilityData.name"] = new EffectFieldGuide { Label = "Sigil", Names = GameLists.GetSigils, Hint = "(Random('Flying', 'Sharp')) picks one of these" },
                ["addAbilityData.infused"] = new EffectFieldGuide { Label = "As a patch", Empty = "No", Presets = EffectPresets.NoOrYes, Hint = "Shown like a sigil from the sacrifice stones, and the portrait glows" },
                ["addAbilityData.list"] = new EffectFieldGuide { Label = "Or a list", Empty = "None", Presets = hasCard ? EffectPresets.SigilLists : CardlessPresets.SigilLists, Hint = "More sigils at once" },
                ["removeAbilityData.name"] = new EffectFieldGuide { Label = "Sigil", Names = GameLists.GetSigils, Hint = "The sigil it loses" },
                ["removeAbilityData.all"] = new EffectFieldGuide { Label = "Every one of it", Empty = "No, only one", Presets = new[] { new EffectPreset("No, only one", null), new EffectPreset("Yes", "true") }, Hint = "For a card that has the sigil more than once" },
                ["removeAbilityData.list"] = new EffectFieldGuide { Label = "Or a list", Empty = "None", Presets = hasCard ? EffectPresets.SigilLists : CardlessPresets.SigilLists, Hint = "More sigils at once" },

                ["transformCards.targetCard"] = targetField,
                ["transformCards.slot"] = targetSlotField,
                ["transformCards.card"] = new EffectFieldGuide { Label = "Into", Empty = cardField.Empty, Presets = cardField.Presets, Names = cardField.Names, FromName = cardField.FromName, Hint = cardField.Hint },
                ["transformCards.noRetainDamage"] = new EffectFieldGuide { Label = "Heals it", Empty = "No", Presets = EffectPresets.NoOrYes, Hint = "Whether the new card has all of its health" },

                ["damageSlots.slot"] = new EffectFieldGuide { Label = "Where", Empty = hasCard ? "Its own slot" : NotPicked, Presets = slots, Hint = slotField.Hint },
                ["damageSlots.damageSource"] = new EffectFieldGuide { Label = "Dealt by", Empty = hasCard ? "This card" : "No card", Presets = hasCard ? EffectPresets.DamageSources : CardlessPresets.DamageSources, Hint = "Sigils that react to a hit, like Sharp Quills, look at this card" },

                ["attackSlots.attackerSlot"] = new EffectFieldGuide { Label = "Who attacks", Empty = thisCard, Presets = slots, Hint = "The slot of the card that attacks" },
                ["attackSlots.victimSlot"] = new EffectFieldGuide { Label = "Attacks", Empty = slotField.Empty, Presets = slots, Hint = slotField.Hint },
                ["extraAttacks.attackingSlot"] = new EffectFieldGuide { Label = "Who attacks", Empty = thisCard, Presets = slots, Hint = "The slot of the card that attacks" },
                ["extraAttacks.slotsToAttack"] = new EffectFieldGuide { Label = "Attacked slots", Presets = slots, Hint = "All slots it attacks. Add the one across to keep it" },

                ["moveCards.moveFromSlot"] = new EffectFieldGuide { Label = "Which card", Empty = thisCard, Presets = slots, Hint = "The slot of the card that moves" },
                ["moveCards.moveToSlot"] = new EffectFieldGuide { Label = "To", Empty = "Nowhere", Presets = slots, Hint = "The slot it moves to" },
                ["moveCards.replace"] = new EffectFieldGuide { Label = "Replace a card", Empty = "Yes", Presets = EffectPresets.YesOrNo, Hint = "Whether a card in that slot is taken away. If not, nothing moves" },
                ["moveCards.strafe"] = new EffectFieldGuide { Label = "Walk", Empty = "Does not walk", Presets = EffectPresets.Walks, Hint = "One step along the board" },
                ["strafeData.direction"] = new EffectFieldGuide { Label = "Direction", Empty = "To the right, or left if it can't", Presets = EffectPresets.WalkDirections, Hint = "right, left, or normal for back and forth" },
                ["strafeData.flipSigil"] = new EffectFieldGuide { Label = "Turn the icon", Empty = "Yes", Presets = EffectPresets.YesOrNo, Hint = "The icon shows which way it goes" },
                ["strafeData.movingLeft"] = new EffectFieldGuide { Label = "First to the left", Hint = "For a card that goes back and forth" },

                ["gainCurrency.bones"] = new EffectFieldGuide { Label = "Bones", Empty = "None", Presets = numbers, Hint = "Below 0 takes them away" },
                ["gainCurrency.energy"] = new EffectFieldGuide { Label = "Energy", Empty = "None", Presets = numbers, Hint = "Never more than there is room for" },
                ["gainCurrency.maxEnergy"] = new EffectFieldGuide { Label = "Room for energy", Empty = "None", Presets = numbers, Hint = "How much energy fits, up to 6. Below 0 takes room away" },
                ["gainCurrency.foils"] = new EffectFieldGuide { Label = "Teeth", Empty = "None", Presets = numbers, Hint = "Money for the Trapper. Below 0 takes them away" },

                ["messageData.message"] = new EffectFieldGuide { Label = "Text", Empty = "Nothing", Hint = "Can have expressions in it, like: " + (hasCard ? "That did ([DamageAmount]) damage" : "You have ([BoneAmount]) bones") },
                ["messageData.length"] = new EffectFieldGuide { Label = "Seconds", Empty = "2", Presets = new[] { "1", "2", "3", "5" }.Select(a => new EffectPreset(a, a)).ToArray(), Hint = "How long it stays" },
                ["messageData.emotion"] = Choice("Emotion", "Neutral", SigilDicts.Emotion.Keys, "Leshy's face and voice"),
                ["messageData.letterAnimation"] = Choice("Letters", "Jitter", SigilDicts.LetterAnimation.Keys, "How the letters move"),
                ["messageData.speaker"] = Choice("Who", "Single", SigilDicts.Speaker.Keys.Where(a => a != "NUM_SPEAKERS"), "Single is Leshy, or whoever speaks in the battle"),

                ["changeAppearance.targetCard"] = targetField,
                ["changeAppearance.slot"] = targetSlotField,
                ["changeAppearance.changePortrait"] = new EffectFieldGuide { Label = "Portrait", Empty = "The same", IsPicture = true, Hint = "A picture of 114 x 94" },
                ["changeAppearance.changeName"] = new EffectFieldGuide { Label = "Name", Empty = "The same", Hint = "Shown on the card" },
                ["changeAppearance.addDecals"] = new EffectFieldGuide { Label = "Add decals", IsPicture = true, Hint = "Pictures of 125 x 190 over the card" },
                ["changeAppearance.removeDecals"] = new EffectFieldGuide { Label = "Remove decals", IsPicture = true, Hint = hasCard ? "Decals that this sigil has added before" : "Decals that an item has added before" },

                ["chooseSlot.slotChooseableOnCondition"] = new EffectFieldGuide { Label = "Which slots", Empty = "Any slot", Presets = EffectPresets.ChooseableSlots, Hint = "[ChooseableSlot] is the slot" },

                ["getStatValues.attack"] = new EffectFieldGuide { Label = "Power", Empty = "0", Presets = numbers, Hint = "If the symbol is in the place of the power" },
                ["getStatValues.health"] = new EffectFieldGuide { Label = "Health", Empty = "0", Presets = numbers, Hint = "If the symbol is in the place of the health" }
            };
        }

        /// <summary>Whether a field does anything. One that is in the file is always shown.</summary>
        public bool IsUsed(Type type, EffectField field) => hasCard || !FieldsOfACard.Contains($"{type.Name}.{field.Name}") && !(type == typeof(AbilityBehaviourData) && ActionsOfACard.Contains(field.Name));

        public EffectFieldGuide GetField(Type type, EffectField field)
        {
            return fieldGuides.TryGetValue($"{type.Name}.{field.Name}", out EffectFieldGuide guide) || fieldGuides.TryGetValue(field.Name, out guide)
                ? guide : new EffectFieldGuide { Label = Names.Spaced(field.Name), Hint = field.Name };
        }

        /// <summary>
        /// The fields that have ready-made values.
        /// </summary>
        public IEnumerable<(string Field, EffectPreset[] Presets)> GetPresets()
        {
            return fieldGuides.Where(a => a.Value.Presets != null && (hasCard || !FieldsOfACard.Contains(a.Key) && !Array.Exists(ActionsOfACard, b => a.Key.StartsWith(b))))
                .Select(a => (a.Key, a.Value.Presets)).Append(("activatesForCardsWithCondition", hasCard ? EffectPresets.Causes : CardlessPresets.Causes));
        }

        private static EffectFieldGuide Choice(string label, string usual, IEnumerable<string> names, string hint)
        {
            return new EffectFieldGuide { Label = label, Empty = Names.Spaced(usual), Presets = names.Select(a => new EffectPreset(Names.Spaced(a), a)).ToArray(), Hint = hint };
        }

        #endregion

        #region Saying what it does

        /// <summary>
        /// The words for a value, or the value itself if there are none for it.
        /// </summary>
        public string DescribeValue(EffectFieldGuide guide, object value)
        {
            string text = value is string words ? words : null;
            if (value == null || text == string.Empty)
            {
                return guide.Empty;
            }
            return EffectPresets.Describe(guide.Presets, value) ?? (
                value is Dictionary<string, object> node ? DescribeNode(node)
                : guide.Names != null && text != null && !IsExpression(text) ? DescribeName(guide, text)
                : JsonTree.ToText(value));
        }

        public static bool IsExpression(string text) => text.IndexOf('(') >= 0;

        private static string DescribeValue(IEnumerable<EffectPreset> presets, string text, string empty)
        {
            return string.IsNullOrEmpty(text) ? empty : EffectPresets.Describe(presets, text) ?? text;
        }

        private static string DescribeName(EffectFieldGuide guide, string name) => guide.Names().Find(a => a.Id == name)?.Label ?? $"{name} (missing)";

        /// <summary>For a slot or a card that is not a ready-made one.</summary>
        private string DescribeNode(Dictionary<string, object> node)
        {
            string name = node.GetText("name");
            string index = node.GetText("index");
            string copied = node.GetText("targetCard");
            return !string.IsNullOrEmpty(name) ? IsExpression(name) ? name : Names.OfCard(name)
                : !string.IsNullOrEmpty(node.GetText("randomCardOnCondition")) ? "A random card, if..."
                : !string.IsNullOrEmpty(copied) ? $"A copy of {copied}"
                : !string.IsNullOrEmpty(node.GetText(EffectPresets.RandomSlotField)) ? "A random slot, if..."
                : !string.IsNullOrEmpty(index) ? $"Slot {DescribeValue(hasCard ? EffectPresets.SlotNumbers : CardlessPresets.SlotNumbers, index, string.Empty)}"
                : "Not picked yet";
        }

        private string DescribeCard(Dictionary<string, object> action) => LowerFirst(DescribeValue(cardField, action.GetObject("card")));

        private string DescribeSlot(Dictionary<string, object> action, string field, string empty) => DescribeSlot(action.GetObject(field), empty);

        private string DescribeSlot(Dictionary<string, object> slot, string empty) => slot == null ? empty : LowerFirst(DescribeValue(slotField, slot));

        private string DescribeTarget(Dictionary<string, object> action)
        {
            return action.GetObject("slot") != null ? "the card in " + DescribeSlot(action, "slot", string.Empty) : LowerFirst(DescribeValue(tableCards, action.GetText("targetCard"), hasCard ? "This card" : "A card that is not picked yet"));
        }

        private string DescribeBuff(Dictionary<string, object> action)
        {
            List<string> parts = new List<string>();
            void Add(string start, string field, EffectPreset[] presets)
            {
                string value = action.GetText(field);
                if (!string.IsNullOrEmpty(value))
                {
                    parts.Add($"{start} {DescribeValue(presets, value, string.Empty)}");
                }
            }
            Add("gets", "addStats", hasCard ? EffectPresets.AddedStats : CardlessPresets.AddedStats);
            Add("becomes", "setStats", EffectPresets.ExactStats);
            Add("heals", "heal", hasCard ? EffectPresets.HealedHealth : CardlessPresets.HealedHealth);
            if (action.GetList("addAbilities")?.Count > 0)
            {
                parts.Add("gets sigils");
            }
            if (action.GetList("removeAbilities")?.Count > 0)
            {
                parts.Add("loses sigils");
            }
            string target = DescribeTarget(action);
            return $"{char.ToUpperInvariant(target[0])}{target.Substring(1)} {(parts.Count == 0 ? "does not change" : string.Join(", ", parts))}";
        }

        private string DescribeMove(Dictionary<string, object> action)
        {
            string who = action.GetObject("moveFromSlot") == null ? hasCard ? "This card" : "A card that is not picked yet" : "The card in " + DescribeSlot(action, "moveFromSlot", string.Empty);
            return action.GetObject("moveToSlot") != null ? $"{who} moves: {DescribeSlot(action, "moveToSlot", string.Empty)}"
                : action.GetObject("strafe") != null ? $"{who} walks: {LowerFirst(EffectPresets.Describe(EffectPresets.Walks, action.GetObject("strafe")) ?? "along the board")}" : $"{who} does not move";
        }

        private string DescribeCurrency(Dictionary<string, object> action)
        {
            IEnumerable<string> parts = new[] { ("bones", "bones"), ("energy", "energy"), ("maxEnergy", "room for energy"), ("foils", "teeth") }
                .Where(a => !string.IsNullOrEmpty(action.GetText(a.Item1))).Select(a => $"{DescribeValue(numbers, action.GetText(a.Item1), string.Empty)} {a.Item2}");
            return "Give " + string.Join(", ", parts.DefaultIfEmpty("nothing"));
        }

        private static string LowerFirst(string text)
        {
            // Names of cards keep their capital
            return text.StartsWith("The ") || text.StartsWith("A ") || text.StartsWith("Its ") || text.StartsWith("This ") || text.StartsWith("Any ") || text.StartsWith("Across,") || text.StartsWith("Back ") || text.StartsWith("To ") || text.StartsWith("Each ")
                ? char.ToLowerInvariant(text[0]) + text.Substring(1) : text;
        }

        private Dictionary<string, object> GetSlot(string label) => (Dictionary<string, object>)slots.First(a => a.Label == label).GetValue();

        private static Dictionary<string, object> With(params object[] namesAndValues)
        {
            Dictionary<string, object> node = new Dictionary<string, object>();
            for (int i = 0; i < namesAndValues.Length; i += 2)
            {
                node[(string)namesAndValues[i]] = namesAndValues[i + 1];
            }
            return node;
        }

        #endregion
    }
}
