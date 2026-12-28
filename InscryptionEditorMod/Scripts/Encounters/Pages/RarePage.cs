using System;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using EncounterData = JLPlugin.Data.EncounterData;

namespace InscryptionEditorMod.Encounters.Pages
{
    /// <summary>
    /// What the game hardly uses, but a copy of an encounter can have.
    /// </summary>
    public class RarePage : BookPage<EncounterDocument>
    {
        private EncounterData.EncounterInfo Info => Document.Info;

        public override string Title => "Rarely used";
        public override string Tab => "Rare";

        public override void Build(PageContent content)
        {
            content.Heading("Only when unlocked");
            EncounterLists.Add(content, Book, "Only when unlocked", "Leshy always can use it. With cards here, only when the player has unlocked all of them.", "Add or remove cards...",
                GameLists.GetCards, () => Info.unlockedCardPrerequisites);

            content.Heading("Difficulty of the encounter");
            content.WholeSlider("From", () => Info.minDifficulty.Value, a => Info.minDifficulty = a, 0, EncounterDocument.MaxDifficulty, Refresh.Contents, typedMax: 99);
            content.WholeSlider("Up to", () => Info.maxDifficulty.Value, a => Info.maxDifficulty = a, 0, EncounterDocument.MaxDifficulty, Refresh.Contents, typedMax: 99);
            content.Note("The game has these two numbers but never looks at them. Use the difficulty of the cards, on the page Turns.");

            content.Heading("Overclocked turns");
            content.Note("Only for Act 3: from a difficulty on, all cards of a turn are overclocked.");
            for (int i = 0; i < Info.turnMods.Count; i++)
            {
                AddTurnMod(content, i);
            }
            content.Button("Overclock a turn", () => Change(() => Info.turnMods.Add(new EncounterData.TurnModInfo { turn = 0, applyAtDifficulty = 0, overclockCards = true })));
        }

        private void AddTurnMod(PageContent content, int index)
        {
            EncounterData.TurnModInfo mod = Info.turnMods[index];
            content.Item($"Turn {mod.turn + 1} from difficulty {mod.applyAtDifficulty}", () => Change(() => Info.turnMods.RemoveAt(index)));
            content.WholeSlider("   Turn", () => mod.turn.Value + 1, a => mod.turn = a - 1, 1, Math.Max(Info.turns.Count, mod.turn.Value + 1), Refresh.Contents);
            content.WholeSlider("   Difficulty", () => mod.applyAtDifficulty.Value, a => mod.applyAtDifficulty = a, 0, EncounterDocument.MaxDifficulty, Refresh.Contents);
            content.Toggle("   Overclocked", () => mod.overclockCards == true, a => mod.overclockCards = a, Refresh.Contents);
        }

        private void Change(Action change)
        {
            Document.Change(Refresh.Contents, change);
            Book.Rebuild();
        }
    }
}
