using System.Collections.Generic;
using System.Linq;

namespace InscryptionEditorMod.Testing
{
    /// <summary>
    /// A deck that grows from region to region. The names are the ones of JSONLoader's files.
    /// </summary>
    public class TestDeck
    {
        public string name;
        public string description;

        /// <summary>Region 1, 2, 3 and the final boss. Each adds to the one before it.</summary>
        public List<TestDeckStage> stages = new List<TestDeckStage>();

        /// <summary>
        /// Files may have fewer stages and leave out lists.
        /// </summary>
        internal void Complete()
        {
            stages ??= new List<TestDeckStage>();
            while (stages.Count < TestSetup.MaxStage)
            {
                stages.Add(new TestDeckStage());
            }
            foreach (TestDeckStage stage in stages)
            {
                stage.add ??= new List<string>();
                stage.remove ??= new List<string>();
                stage.change ??= new List<TestCardChange>();
                stage.items ??= new List<string>();
                foreach (TestCardChange change in stage.change)
                {
                    change.sigils ??= new List<string>();
                }
            }
        }
    }

    public class TestDeckStage
    {
        public List<string> add = new List<string>();
        public List<string> remove = new List<string>();
        public List<TestCardChange> change = new List<TestCardChange>();

        /// <summary>A totem that gives the sigil to every card of the tribe. Empty to keep the one from before.</summary>
        public string totemTribe;
        public string totemSigil;

        /// <summary>What is in the pack. Empty for what a player usually has at that point.</summary>
        public List<string> items = new List<string>();

        // Not public, because then it would be written to the file
        internal bool HasTotem => !string.IsNullOrEmpty(totemTribe) && !string.IsNullOrEmpty(totemSigil);
    }

    /// <summary>
    /// What the stones and the campfire did to a card.
    /// </summary>
    public class TestCardChange
    {
        public string card;
        public List<string> sigils = new List<string>();
        public int attack;
        public int health;
    }
}
