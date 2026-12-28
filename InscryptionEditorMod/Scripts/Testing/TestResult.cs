using System.Collections.Generic;

namespace InscryptionEditorMod.Testing
{
    public enum TestOutcome
    {
        Won,
        Lost,
        Stopped,

        /// <summary>For an event, which can't be won or lost.</summary>
        Done
    }

    /// <summary>
    /// How a test battle went.
    /// </summary>
    public class TestResult
    {
        public TestOutcome Outcome;

        /// <summary>What came out of an event. Null for a battle.</summary>
        public string Event;
        public string Deck;
        public string Opponent;
        public int Turns;
        public int DamageDealt;
        public int DamageTaken;

        /// <summary>The player's cards that died, without squirrels and sacrifices.</summary>
        public List<string> Died = new List<string>();

        /// <summary>How often a card that is tried was played.</summary>
        public int TimesPlayed;
    }
}
