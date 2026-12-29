using System.Collections.Generic;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// What has the effect. A sigil is on a card and reacts to what happens to it. An item is not a card: the player uses it, and it can only do something to other cards.
    /// </summary>
    internal class EffectOwner
    {
        public static readonly EffectOwner Sigil = new EffectOwner("sigil", true, EffectTriggers.OfSigils);
        public static readonly EffectOwner Item = new EffectOwner("item", false, EffectTriggers.OfItems);

        /// <summary>What it is called in a sentence.</summary>
        public string Noun { get; }

        /// <summary>There is a card that has it, so "this card" means something.</summary>
        public bool HasCard { get; }

        /// <summary>What can set it off.</summary>
        public EffectTriggers Triggers { get; }

        public EffectGuide Guide { get; }

        private EffectOwner(string noun, bool hasCard, EffectTriggers triggers)
        {
            Noun = noun;
            HasCard = hasCard;
            Triggers = triggers;
            Guide = new EffectGuide(hasCard);
        }

        /// <summary>
        /// What expressions can use in one part of the effect.
        /// </summary>
        /// <param name="behaviour">An item of abilityBehaviour.</param>
        public HashSet<string> GetVariables(Dictionary<string, object> behaviour)
        {
            HashSet<string> variables = new HashSet<string>(Triggers.Find(EffectTriggers.GetTriggerType(behaviour))?.Variables ?? new string[0]);
            if (HasCard)
            {
                variables.Add("BaseCard");
            }

            // For an item a condition can also be about something else than cards
            string condition = behaviour.GetObject("trigger")?.GetText("activatesForCardsWithCondition");
            if (condition != null && (HasCard || condition.Contains("[TriggerCard")))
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
