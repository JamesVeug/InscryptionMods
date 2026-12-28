using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JLPlugin.V2.Data;

namespace InscryptionEditorMod.Cards.Pages
{
    /// <summary>
    /// Power, health and what the card costs.
    /// </summary>
    public class StatsPage : BookPage<CardDocument>
    {
        private const int MaxStat = 10;
        private const int MaxTypedStat = 99;
        private const int MaxBlood = 4;
        private const int MaxBones = 12;
        private const int MaxEnergy = 6;

        private static readonly GemType[] Gems = { GemType.Green, GemType.Orange, GemType.Blue };

        private CardSerializeInfo Info => Document.Info;

        public override string Title => "Stats";

        public override void Build(PageContent content)
        {
            content.Heading("Strength");
            content.WholeSlider("Power", () => Info.baseAttack.Value, a => Info.baseAttack = a, 0, MaxStat, Refresh.Contents, typedMax: MaxTypedStat);
            content.WholeSlider("Health", () => Info.baseHealth.Value, a => Info.baseHealth = a, 1, CardRules.IsGiant(Info) ? MaxTypedStat : MaxStat, Refresh.Contents, typedMax: MaxTypedStat);
            content.Value("Special number", GetStatIconName(), "A number that changes in the battle, like the one of the ants", ShowStatIcons);
            content.Toggle("Hide both numbers", () => Info.hideAttackAndHealth == true, a => Info.hideAttackAndHealth = a, Refresh.Contents);

            content.Heading("Cost");
            content.WholeSlider("Blood", () => Info.bloodCost.Value, a => Info.bloodCost = a, 0, MaxBlood, Refresh.Contents, "How many sacrifices");
            content.WholeSlider("Bones", () => Info.bonesCost.Value, a => Info.bonesCost = a, 0, MaxBones, Refresh.Contents, typedMax: MaxTypedStat);
            content.WholeSlider("Energy", () => Info.energyCost.Value, a => Info.energyCost = a, 0, MaxEnergy, Refresh.Contents, "From Act 3. In Kaycee's Mod only with a mod that gives energy");
            foreach (GemType gem in Gems)
            {
                string name = gem.ToString();
                content.Toggle($"{name} gem", () => Info.gemsCost.Contains(name), a => SetGem(name, a), Refresh.Contents, "From Act 2");
            }

            content.Space();
            content.Toggle("Only one per deck", () => Info.onePerDeck == true, a => Info.onePerDeck = a, Refresh.Contents, "It is not offered again to a player who has it");
        }

        private void SetGem(string gem, bool costs)
        {
            Info.gemsCost = costs ? Info.gemsCost.Append(gem).ToArray() : Info.gemsCost.Where(a => a != gem).ToArray();
        }

        private string GetStatIconName()
        {
            return string.IsNullOrEmpty(Info.specialStatIcon) || Info.specialStatIcon == nameof(SpecialStatIcon.None)
                ? "None"
                : GameLists.GetStatIcons().Find(a => a.Id == Info.specialStatIcon)?.Label ?? $"{Info.specialStatIcon} (missing)";
        }

        private void ShowStatIcons()
        {
            List<PickerOption> options = new List<PickerOption> { new PickerOption(string.Empty, "None") };
            options.AddRange(GameLists.GetStatIcons());
            Book.Show(new Picker
            {
                Title = "Special number",
                Options = options,
                IsPicked = a => a == (Info.specialStatIcon ?? string.Empty),
                Pick = option => Document.Change(Refresh.Contents, () => CardRules.SetStatIcon(Info, option.Id.Length == 0 ? null : option.Id))
            });
        }
    }
}
