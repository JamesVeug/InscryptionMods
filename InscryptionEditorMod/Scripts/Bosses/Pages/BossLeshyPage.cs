using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Pages;
using JLPlugin.Data;

namespace InscryptionEditorMod.Bosses.Pages
{
    /// <summary>
    /// Everything that the boss says, in the order of a battle.
    /// </summary>
    public class BossLeshyPage : LeshyPage<BossDocument>
    {
        private static readonly string[] FightNames = { "The first one", "The second one", "The third one" };

        /// <summary>0 is the first fight against the boss.</summary>
        private int fight;

        public override void Build(PageContent content)
        {
            // Always one more than there is, to begin the lines of another fight
            int fights = System.Math.Max(Document.CountFights(), fight + 1) + 1;
            fight = System.Math.Min(fight, fights - 1);
            content.Choice("Fight", Enumerable.Range(0, fights).Select(a => a < FightNames.Length ? FightNames[a] : $"Number {a + 1}").ToArray(), fight, a => fight = a,
                "What the boss says the next time a player meets it, also in another run. Without lines of its own, a later fight repeats the first one. Click for the next");

            Add(content, "Before the mask", BossData.Arrival, "When the table is ready, before he puts on the mask");
            Add(content, "Introduction", BossData.Intro, "With the mask on, right before the battle");
            for (int i = 2; i <= Document.Info.phases.Count; i++)
            {
                Add(content, $"Candle {i - 1} is out", BossData.PhaseStart(i), "Before anything of the new phase changes");
                Add(content, $"Phase {i}", BossData.PhaseReady(i), "When everything of the new phase is there");
            }
            Add(content, "You lose", BossData.PlayerLost, "The last line stays while your candle goes out");
            Add(content, "You win", BossData.Defeated, "Before his last candle goes out");
        }

        private void Add(PageContent content, string name, string moment, string when)
        {
            AddLines(content, name, when, () => Document.GetLines(moment, fight), a => Document.SetLines(moment, fight, a));
        }
    }
}
