using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// Something that can happen in a battle, which a sigil or an item can react to.
    /// </summary>
    internal class EffectTrigger
    {
        /// <summary>The triggerType in the file.</summary>
        public string Id;

        /// <summary>Reads on after "When".</summary>
        public string Label;
        public string Details;

        /// <summary>What an expression can use then, next to what is always there.</summary>
        public string[] Variables = new string[0];

        /// <summary>A number comes behind the name, between brackets.</summary>
        public bool HasNumber;

        /// <summary>Works out numbers instead of doing something, so it only has one kind of action. Null for the others.</summary>
        public string OnlyAction;

        /// <summary>It is only here to say what a file means that has it.</summary>
        public bool Hidden;
    }

    /// <summary>
    /// The triggers of JSONLoader, in the words of a player.
    /// </summary>
    internal class EffectTriggers
    {
        public const string Activate = "OnActivate";
        public const string Number = "GetStatValues";
        private const string Trigger = "trigger";
        private const string TriggerType = "triggerType";
        private const string HealthLevel = "OnHealthLevel";
        private const int UsualHealthLevel = 1;

        public static readonly EffectTriggers OfSigils = new EffectTriggers("JSONLoader has no such trigger",
            new EffectTrigger { Id = "OnResolveOnBoard", Label = "it comes on the board", Details = "After it has been played, or was put there by another card." },
            new EffectTrigger { Id = "OnAddedToHand", Label = "it is drawn", Details = "After it has come into your hand, from a deck or from another card." },
            new EffectTrigger { Id = Activate, Label = "you click the sigil", Details = "The sigil becomes a button on your own cards. The page Use has what a click costs." },
            new EffectTrigger { Id = "OnAttack", Label = "it attacks", Details = "Just before it hits, once for every slot it attacks.", Variables = new[] { "HitSlot" } },
            new EffectTrigger { Id = "OnDamage", Label = "it damages a card", Details = "After the damage. Not when it hits the player on the other side.", Variables = new[] { "VictimCard", "DamageAmount" } },
            new EffectTrigger { Id = "OnDamageDirectly", Label = "it damages a player", Details = "When there is no card in its way, so the damage goes to the scale.", Variables = new[] { "HitSlot", "DamageAmount" } },
            new EffectTrigger { Id = "OnStruck", Label = "it is hit", Details = "After a card has damaged it and it is still alive. Not when an item does.", Variables = new[] { "AttackerCard", "DamageAmount" } },
            new EffectTrigger { Id = HealthLevel, Label = "it is hit and has little health left", Details = "After it has taken damage, if it has this much health or less.", Variables = new[] { "AttackerCard" }, HasNumber = true },
            new EffectTrigger { Id = "OnPreDeath", Label = "it is about to die", Details = "It is still on the board, so its slot is not free yet.", Variables = new[] { "AttackerCard", "DeathSlot" } },
            new EffectTrigger { Id = "OnDie", Label = "it dies", Details = "It has left the board. Not when it is sacrificed.", Variables = new[] { "AttackerCard", "DeathSlot" } },
            new EffectTrigger { Id = "OnSacrifice", Label = "it is sacrificed", Details = "Before it leaves the board.", Variables = new[] { "SacrificeTargetCard" } },
            new EffectTrigger { Id = "OnPreKill", Label = "it is about to kill a card", Details = "The other card is still on the board.", Variables = new[] { "VictimCard", "DeathSlot" } },
            new EffectTrigger { Id = "OnKill", Label = "it kills a card", Details = "The other card has left the board.", Variables = new[] { "VictimCard", "DeathSlot" } },
            new EffectTrigger { Id = "OnMove", Label = "it moves to another slot", Details = "Not when it comes on the board.", Variables = new[] { "OldSlot" } },
            new EffectTrigger { Id = "OnDetect", Label = "a card comes across from it", Details = "When a card is played in, or moves to, the slot on the other side." },
            new EffectTrigger { Id = "OnStartOfTurn", Label = "its turn starts", Details = "The turn of the side it is on. The first time is the turn after it was played." },
            new EffectTrigger { Id = "OnEndOfTurn", Label = "its turn ends", Details = "The turn of the side it is on, after the attacks." },
            new EffectTrigger { Id = "OnPlayerStartOfTurn", Label = "your turn starts", Details = "Also when Leshy has the card." },
            new EffectTrigger { Id = "OnPlayerEndOfTurn", Label = "your turn ends", Details = "After the attacks. Also when Leshy has the card." },
            new EffectTrigger { Id = "OnOpponentStartOfTurn", Label = "Leshy's turn starts", Details = "Also when you have the card." },
            new EffectTrigger { Id = "OnOpponentEndOfTurn", Label = "Leshy's turn ends", Details = "After the attacks. Also when you have the card." },
            new EffectTrigger { Id = "OnCombatStart", Label = "you ring the bell", Details = "Before your cards attack. Also for a card in your hand, unless you add the condition that it is on the board." },
            new EffectTrigger { Id = "OnEnemyCombatStart", Label = "Leshy's cards are going to attack", Details = "Before the first one does. Also for a card in your hand, unless you add the condition that it is on the board." },
            new EffectTrigger { Id = "OnLoad", Label = "the card is made", Details = "When the card appears, also in your hand." },
            new EffectTrigger
            {
                Id = "Passive", Label = "it is on the board, all the time", OnlyAction = "buffCards",
                Details = "Gives power and health to the card in a slot for as long as this card is there. The game works it out again all the time, so only a slot, a condition and numbers work."
            },
            new EffectTrigger { Id = Number, Label = "its number is shown", OnlyAction = "getStatValues", Details = "Only for a symbol that takes the place of power or health. It gives the number, which is worked out all the time." });

        /// <summary>Nothing happens to an item, so all others never run for one.</summary>
        public static readonly EffectTriggers OfItems = new EffectTriggers("it never happens to an item",
            new EffectTrigger { Id = Activate, Label = "you use it", Details = "After a click on it in the pack, during your turn. Then it is gone." },
            new EffectTrigger { Id = "OnLoad", Label = "it is put on the table", Details = "Also at the start of every battle and each time the game loads.", Hidden = true });

        private readonly string unknown;

        public EffectTrigger[] All { get; }

        /// <param name="unknown">Why another trigger does nothing.</param>
        private EffectTriggers(string unknown, params EffectTrigger[] all)
        {
            this.unknown = unknown;
            All = all;
        }

        /// <summary>The trigger for a triggerType, also if that has a number behind it. Null if JSONLoader has no such trigger.</summary>
        public EffectTrigger Find(string triggerType)
        {
            return triggerType == null ? null : All.FirstOrDefault(a => a.HasNumber ? triggerType.StartsWith(a.Id, StringComparison.Ordinal) : a.Id == triggerType);
        }

        /// <returns>Why this trigger does nothing, or null.</returns>
        public string FindProblem(string triggerType) => Find(triggerType) == null ? unknown : null;

        public string Describe(string triggerType)
        {
            EffectTrigger trigger = Find(triggerType);
            return trigger == null ? string.IsNullOrEmpty(triggerType) ? "..." : $"{triggerType} ({unknown})"
                : trigger.HasNumber ? $"it is hit and has {GetNumber(triggerType)} health or less" : trigger.Label;
        }

        public static string GetNumber(string triggerType)
        {
            int start = triggerType.IndexOf('(') + 1;
            int end = triggerType.LastIndexOf(')');
            return start > 0 && end > start ? triggerType.Substring(start, end - start) : string.Empty;
        }

        public static string WithNumber(EffectTrigger trigger, int number) => $"{trigger.Id}({number})";

        /// <summary>What is in the file when it is picked.</summary>
        public static string ToType(EffectTrigger trigger) => trigger.HasNumber ? WithNumber(trigger, UsualHealthLevel) : trigger.Id;

        /// <param name="behaviour">An item of abilityBehaviour.</param>
        public static string GetTriggerType(Dictionary<string, object> behaviour) => behaviour.GetObject(Trigger)?.GetText(TriggerType);

        /// <summary>
        /// A new item of abilityBehaviour, in which nothing happens yet.
        /// </summary>
        public static Dictionary<string, object> CreateBehaviour(EffectTrigger trigger)
        {
            return new Dictionary<string, object> { [Trigger] = EffectPresets.Node(TriggerType, ToType(trigger)) };
        }
    }
}
