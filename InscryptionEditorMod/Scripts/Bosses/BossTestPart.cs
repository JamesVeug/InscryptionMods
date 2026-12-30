using System.Collections.Generic;
using InscryptionEditorMod.Testing;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// What a test of a boss plays: the battle from any phase, or only the introduction or one change.
    /// </summary>
    public class BossTestPart
    {
        // For TestSetup.Event. Without one it is a battle
        public const string Intro = "intro";
        public const string PhaseChange = "phaseChange";

        public string Event { get; private set; }

        /// <summary>The phase it starts with or changes to, from 1.</summary>
        public int Phase { get; private set; }

        public string Label { get; private set; }
        public string Hint { get; private set; }

        public string Id => $"{Event} {Phase}";

        public bool IsWhole => Event == null && Phase == 1;

        public static List<BossTestPart> GetAll(int phases)
        {
            List<BossTestPart> parts = new List<BossTestPart> { new BossTestPart { Phase = 1, Label = "The whole battle", Hint = "From the start to the last candle" } };
            for (int i = 2; i <= phases; i++)
            {
                parts.Add(new BossTestPart { Phase = i, Label = $"From phase {i}", Hint = "With some cards on the table, as after a few turns. It starts with the change to this phase" });
            }
            parts.Add(new BossTestPart { Event = Intro, Phase = 1, Label = "Only the introduction", Hint = "Up to where you would draw your cards" });
            for (int i = 2; i <= phases; i++)
            {
                parts.Add(new BossTestPart { Event = PhaseChange, Phase = i, Label = $"Only the change to phase {i}", Hint = "With some cards on the table, as after a few turns" });
            }
            return parts;
        }

        /// <summary>
        /// The part that is set. The whole battle if the boss does not have that phase.
        /// </summary>
        public static BossTestPart Find(TestSetup setup, int phases)
        {
            List<BossTestPart> parts = GetAll(phases);
            return parts.Find(a => a.Event == setup.Event && a.Phase == setup.Phase) ?? parts.Find(a => a.Event == setup.Event && a.Event == Intro) ?? parts[0];
        }
    }
}
