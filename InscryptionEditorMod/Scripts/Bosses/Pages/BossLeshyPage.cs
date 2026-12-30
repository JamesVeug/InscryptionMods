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
        private static readonly string[] FightNames = { "The first one", "Later ones" };

        /// <summary>The page shows what he says when a player meets the boss again.</summary>
        private bool later;

        public override void Build(PageContent content)
        {
            content.Choice("Fight", FightNames, later ? 1 : 0, a => later = a == 1,
                "Later ones are when a player meets the boss again, also in another run: fight 2, then 3 and so on. After the last one that has lines it is one of those at random. Without any he repeats the first fight");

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

        /// <summary>
        /// A moment in the first fight, or in all later ones with an empty one after them to go on.
        /// </summary>
        private void Add(PageContent content, string name, string moment, string when)
        {
            if (!later)
            {
                AddLines(content, name, when, () => Document.GetLines(moment, 0), a => Document.SetLines(moment, 0, a));
                return;
            }
            for (int i = 1; i <= Document.CountLaterFights(moment) + 1; i++)
            {
                int fight = i;
                AddLines(content, $"{name}, fight {fight + 1}", when, () => Document.GetLines(moment, fight), a => Document.SetLines(moment, fight, a));
            }
        }
    }
}
