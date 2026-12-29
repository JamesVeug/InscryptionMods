using System;
using System.Collections.Generic;
using System.Linq;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// Something that can happen in a battle, which a sigil can react to.
    /// </summary>
    internal class SigilTrigger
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
    }

    /// <summary>
    /// The triggers of JSONLoader, in the words of a player.
    /// </summary>
    internal static class SigilTriggers
    {
        public const string Activate = "OnActivate";
        public const string Number = "GetStatValues";
        private const string Trigger = "trigger";
        private const string TriggerType = "triggerType";
        private const string HealthLevel = "OnHealthLevel";
        private const int UsualHealthLevel = 1;

        public static readonly SigilTrigger[] All =
        {
            new SigilTrigger { Id = "OnResolveOnBoard", Label = "it comes on the board", Details = "After it has been played, or was put there by another card." },
            new SigilTrigger { Id = "OnAddedToHand", Label = "it is drawn", Details = "After it has come into your hand, from a deck or from another card." },
            new SigilTrigger { Id = Activate, Label = "you click the sigil", Details = "The sigil becomes a button on your own cards. The page Use has what a click costs." },
            new SigilTrigger { Id = "OnAttack", Label = "it attacks", Details = "Just before it hits, once for every slot it attacks.", Variables = new[] { "HitSlot" } },
            new SigilTrigger { Id = "OnDamage", Label = "it damages a card", Details = "After the damage. Not when it hits the player on the other side.", Variables = new[] { "VictimCard", "DamageAmount" } },
            new SigilTrigger { Id = "OnDamageDirectly", Label = "it damages a player", Details = "When there is no card in its way, so the damage goes to the scale.", Variables = new[] { "HitSlot", "DamageAmount" } },
            new SigilTrigger { Id = "OnStruck", Label = "it is hit", Details = "After it has taken damage and is still alive.", Variables = new[] { "AttackerCard", "DamageAmount" } },
            new SigilTrigger { Id = HealthLevel, Label = "it is hit and has little health left", Details = "After it has taken damage, if it has this much health or less.", Variables = new[] { "AttackerCard" }, HasNumber = true },
            new SigilTrigger { Id = "OnPreDeath", Label = "it is about to die", Details = "It is still on the board, so its slot is not free yet.", Variables = new[] { "AttackerCard", "DeathSlot" } },
            new SigilTrigger { Id = "OnDie", Label = "it dies", Details = "It has left the board. Not when it is sacrificed.", Variables = new[] { "AttackerCard", "DeathSlot" } },
            new SigilTrigger { Id = "OnSacrifice", Label = "it is sacrificed", Details = "Before it leaves the board.", Variables = new[] { "SacrificeTargetCard" } },
            new SigilTrigger { Id = "OnPreKill", Label = "it is about to kill a card", Details = "The other card is still on the board.", Variables = new[] { "VictimCard", "DeathSlot" } },
            new SigilTrigger { Id = "OnKill", Label = "it kills a card", Details = "The other card has left the board.", Variables = new[] { "VictimCard", "DeathSlot" } },
            new SigilTrigger { Id = "OnMove", Label = "it moves to another slot", Details = "Not when it comes on the board.", Variables = new[] { "OldSlot" } },
            new SigilTrigger { Id = "OnDetect", Label = "a card comes across from it", Details = "When a card is played in, or moves to, the slot on the other side." },
            new SigilTrigger { Id = "OnStartOfTurn", Label = "its turn starts", Details = "The turn of the side it is on. The first time is the turn after it was played." },
            new SigilTrigger { Id = "OnEndOfTurn", Label = "its turn ends", Details = "The turn of the side it is on, after the attacks." },
            new SigilTrigger { Id = "OnPlayerStartOfTurn", Label = "your turn starts", Details = "Also when Leshy has the card." },
            new SigilTrigger { Id = "OnPlayerEndOfTurn", Label = "your turn ends", Details = "After the attacks. Also when Leshy has the card." },
            new SigilTrigger { Id = "OnOpponentStartOfTurn", Label = "Leshy's turn starts", Details = "Also when you have the card." },
            new SigilTrigger { Id = "OnOpponentEndOfTurn", Label = "Leshy's turn ends", Details = "After the attacks. Also when you have the card." },
            new SigilTrigger { Id = "OnCombatStart", Label = "you ring the bell", Details = "Before your cards attack." },
            new SigilTrigger { Id = "OnEnemyCombatStart", Label = "Leshy's cards are going to attack", Details = "Before the first one does." },
            new SigilTrigger { Id = "OnLoad", Label = "the card is made", Details = "When the card appears, also in your hand." },
            new SigilTrigger
            {
                Id = "Passive", Label = "it is on the board, all the time", OnlyAction = "buffCards",
                Details = "Gives power and health to the card in a slot for as long as this card is there. The game works it out again all the time, so only a slot, a condition and numbers work."
            },
            new SigilTrigger { Id = Number, Label = "its number is shown", OnlyAction = "getStatValues", Details = "Only for a symbol that takes the place of power or health. It gives the number, which is worked out all the time." }
        };

        /// <summary>The trigger for a triggerType, also if that has a number behind it. Null if JSONLoader has no such trigger.</summary>
        public static SigilTrigger Find(string triggerType)
        {
            return triggerType == null ? null : All.FirstOrDefault(a => a.HasNumber ? triggerType.StartsWith(a.Id, StringComparison.Ordinal) : a.Id == triggerType);
        }

        public static string Describe(string triggerType)
        {
            SigilTrigger trigger = Find(triggerType);
            return trigger == null ? string.IsNullOrEmpty(triggerType) ? "..." : $"{triggerType} (JSONLoader has no such trigger)"
                : trigger.HasNumber ? $"it is hit and has {GetNumber(triggerType)} health or less" : trigger.Label;
        }

        public static string GetNumber(string triggerType)
        {
            int start = triggerType.IndexOf('(') + 1;
            int end = triggerType.LastIndexOf(')');
            return start > 0 && end > start ? triggerType.Substring(start, end - start) : string.Empty;
        }

        public static string WithNumber(SigilTrigger trigger, int number) => $"{trigger.Id}({number})";

        /// <summary>What is in the file when it is picked.</summary>
        public static string ToType(SigilTrigger trigger) => trigger.HasNumber ? WithNumber(trigger, UsualHealthLevel) : trigger.Id;

        /// <summary>
        /// A new item of abilityBehaviour, in which nothing happens yet.
        /// </summary>
        public static Dictionary<string, object> CreateBehaviour(SigilTrigger trigger)
        {
            return new Dictionary<string, object> { [Trigger] = SigilPresets.Node(TriggerType, ToType(trigger)) };
        }

        /// <summary>
        /// What expressions can use in one part of a sigil.
        /// </summary>
        /// <param name="behaviour">An item of abilityBehaviour.</param>
        public static HashSet<string> GetVariables(Dictionary<string, object> behaviour)
        {
            Dictionary<string, object> node = behaviour.GetObject(Trigger);
            HashSet<string> variables = new HashSet<string>(Find(node?.GetText(TriggerType))?.Variables ?? new string[0]) { "BaseCard" };
            if (node?.GetText("activatesForCardsWithCondition") != null)
            {
                variables.Add("TriggerCard");
            }
            if (behaviour.GetList("chooseSlots")?.Count > 0)
            {
                variables.Add("ChosenSlot(1)");
            }
            if (behaviour.GetList("drawCards")?.Count > 0)
            {
                variables.Add("LastDrawnCard");
            }
            return variables;
        }
    }
}
