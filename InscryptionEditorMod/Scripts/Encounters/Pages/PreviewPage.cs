using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using TMPro;
using UnityEngine;

namespace InscryptionEditorMod.Encounters.Pages
{
    /// <summary>
    /// What Leshy plays at each difficulty, and whether that is as strong as the game expects. The table shows the cards.
    /// </summary>
    public class PreviewPage : BookPage<EncounterDocument>
    {
        private const float ChartHeight = 8f;
        private const float AxisWidth = 1.3f;
        private const int PowerStep = 20;

        // Read on the paper: what is expected behind, the encounter in front
        private static readonly Color ExpectedColor = new Color(0.1f, 0.05f, 0.03f, 0.2f);
        private static readonly Color BalancedColor = new Color(0.2f, 0.42f, 0.22f);
        private static readonly Color OffColor = new Color(0.72f, 0.3f, 0.12f);
        private static readonly Color PickedColor = new Color(0.86f, 0.55f, 0.27f, 0.45f);

        private static int First => EncounterDocument.MinDifficulty;
        private static int Count => EncounterDocument.MaxDifficulty - First + 1;

        public override string Title => "Preview";

        public override void Build(PageContent content)
        {
            Document.UpdatePreview();
            Document.RefreshAll();
            List<float> powers = Enumerable.Range(First, Count).Select(a => EncounterPlan.GetPower(Document.Preview, a)).ToList();

            content.Heading("Power at each difficulty");
            content.Add(ChartHeight + 1.1f, (page, y) => DrawChart(page, y, powers));
            content.Note("Bars: this encounter, green when it is balanced. Grey: what the game expects; many of its own are above it from 10 on. Click on a difficulty to see its cards on the table.");

            int difficulty = Document.Difficulty;
            float power = powers[difficulty - First];
            content.Heading($"At difficulty {difficulty}");
            content.Slider("Difficulty", () => Document.Difficulty, a => Document.Difficulty = Mathf.RoundToInt(a), First, EncounterDocument.MaxDifficulty, 1f, null,
                "About 1 to 4 in the first region, 6 to 10 in the second, 12 to 16 in the third. Challenges add 1 or 2");
            content.Value("Power", $"{Format(power)}: {EncounterPlan.Describe(power, difficulty)}", "All its cards together: twice the power of a card, its health and the power of its sigils. Random cards count with their average");
            content.Value("The game expects", $"{EncounterPlan.GetExpectedPower(difficulty)}, give or take {EncounterPlan.Balanced}");

            content.Heading("What Leshy plays");
            List<List<CardInfo>> turns = EncounterPlan.Build(Document);
            for (int i = 0; i < turns.Count; i++)
            {
                content.Value($"Turn {i + 1}", turns[i].Count == 0 ? "nothing" : string.Join(", ", turns[i].Select(GameLists.GetCardName)));
            }
            if (Document.Info.turns.Exists(a => a.cardInfo.Exists(b => b.randomReplaceChance > 0)) && Document.Info.randomReplacementCards.Count > 0)
            {
                content.Button("Other random cards", () =>
                {
                    Document.Test.Seed = Testing.TestSetup.GetRandomSeed();
                    Book.Rebuild();
                }, "Another run. A test battle with the same seed has the same cards");
            }
        }

        private void DrawChart(PageSurface page, float y, List<float> powers)
        {
            float highest = Mathf.Max(powers.Max(), EncounterPlan.GetExpectedPower(EncounterDocument.MaxDifficulty) + EncounterPlan.Balanced);
            Rect chart = new Rect(PageContent.Left + AxisWidth, y + 0.2f, PageContent.Width - AxisWidth, ChartHeight);
            float GetY(float power) => chart.yMax - Mathf.Max(0f, power) / highest * chart.height;

            for (int power = 0; power <= highest; power += PowerStep)
            {
                page.Box(new Rect(chart.x, GetY(power) - 0.02f, chart.width, 0.04f), PageSurface.Line);
                page.Text(power.ToString(), new Rect(PageContent.Left, GetY(power) - 0.5f, AxisWidth - 0.2f, 1f), 0.55f, TextAlignmentOptions.Right);
            }

            float width = chart.width / powers.Count;
            for (int i = 0; i < powers.Count; i++)
            {
                int difficulty = First + i;
                float x = chart.x + i * width;
                int expected = EncounterPlan.GetExpectedPower(difficulty);
                if (difficulty == Document.Difficulty)
                {
                    page.Box(new Rect(x, chart.y, width, chart.height + 0.8f), PickedColor, 0);
                }
                float from = GetY(expected + EncounterPlan.Balanced);
                page.Box(new Rect(x, from, width, GetY(expected - EncounterPlan.Balanced) - from), ExpectedColor);
                float top = GetY(powers[i]);
                page.Box(new Rect(x + width * 0.25f, top, width * 0.5f, chart.yMax - top), EncounterPlan.IsBalanced(powers[i], difficulty) ? BalancedColor : OffColor, 3);
                page.Text(difficulty.ToString(), new Rect(x, chart.yMax, width, 0.8f), 0.5f, TextAlignmentOptions.Center);
                page.Area(new Rect(x, chart.y, width, chart.height + 0.8f), $"Difficulty {difficulty}: power {Format(powers[i])}, the game expects {expected}", () =>
                {
                    Document.Difficulty = difficulty;
                    Book.Rebuild();
                });
            }
        }

        private static string Format(float value) => value.ToString("0.#", CultureInfo.InvariantCulture);
    }
}
