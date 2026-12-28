using System.Collections.Generic;

namespace InscryptionEditorMod.Testing
{
    public enum TestOutcome
    {
        Won,
        Lost,
        Stopped
    }

    /// <summary>
    /// How a test battle went.
    /// </summary>
    public class TestResult
    {
        public TestOutcome Outcome;
        public string Deck;
        public string Opponent;
        public int Turns;
        public int DamageDealt;
        public int DamageTaken;

        /// <summary>The player's cards that died, without squirrels and sacrifices.</summary>
        public List<string> Died = new List<string>();

        /// <summary>How often the card that is tried was played.</summary>
        public int TimesPlayed;
    }
}
