using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using JLPlugin.V2.Data;

namespace InscryptionEditorMod.Sigils.Pages
{
    /// <summary>
    /// Where the sigil appears in the game, and what a click on it costs.
    /// </summary>
    internal class UsePage : BookPage<SigilDocument>
    {
        private const string Categories = "metaCategories";
        private const string Cost = "activationCost";
        private const string Gems = "gemsCost";

        // The range that the game's own sigils have
        private const int MinPower = -3;
        private const int MaxPower = 5;

        /// <summary>What JSONLoader takes if the file has no list, or an empty one.</summary>
        private static readonly string[] UsualCategories = { nameof(AbilityMetaCategory.Part1Rulebook), nameof(AbilityMetaCategory.Part1Modular) };

        private static readonly Dictionary<string, (string Label, string Details)> CategoryTexts = new Dictionary<string, (string, string)>
        {
            [nameof(AbilityMetaCategory.Part1Rulebook)] = ("In Leshy's rulebook", "A page in the rulebook of Act 1 and Kaycee's Mod."),
            [nameof(AbilityMetaCategory.Part1Modular)] = ("On random cards", "The game can put it on any card in Act 1 and Kaycee's Mod: at card choices with an extra sigil, on totem bottoms, and on cards of the Trader."),
            [nameof(AbilityMetaCategory.Part3Rulebook)] = ("In P03's rulebook", "Act 3."),
            [nameof(AbilityMetaCategory.Part3Modular)] = ("On random cards of P03", "Act 3: for upgrades and the cards of bounty hunters."),
            [nameof(AbilityMetaCategory.Part3BuildACard)] = ("For Build-a-Card", "Act 3: one of the sigils to pick when you make your own card."),
            [nameof(AbilityMetaCategory.BountyHunter)] = ("For bounty hunters", "Act 3."),
            [nameof(AbilityMetaCategory.GrimoraRulebook)] = ("In Grimora's rulebook", "The finale, and mods that add her act."),
            [nameof(AbilityMetaCategory.MagnificusRulebook)] = ("In Magnificus's rulebook", "The finale, and mods that add his act."),
            [nameof(AbilityMetaCategory.AscensionUnlocked)] = ("When it is unlocked", "In the rulebook of Kaycee's Mod after its challenge level is reached. Only for sigils of the game.")
        };

        private Dictionary<string, object> Tree => Document.Tree;

        public override string Title => "Use";

        public override void Build(PageContent content)
        {
            content.Heading("Where it appears");
            AddCategory(content, nameof(AbilityMetaCategory.Part1Rulebook));
            AddCategory(content, nameof(AbilityMetaCategory.Part1Modular));
            foreach (string category in GetCategories().Except(UsualCategories).ToList())
            {
                content.Item(Describe(category).Label, () => ToggleCategory(category), Describe(category).Details);
            }
            content.Button("Another place...", ShowCategories, "For other acts and other mods");

            content.Heading("How the game uses it");
            content.WholeSlider("Power level", () => Tree.GetNumber("powerLevel") ?? 0, a => Tree.Set("powerLevel", a), MinPower, MaxPower, Refresh.Contents, "How good it is. The game looks at it when it makes random cards. Below 0 is bad for the card", 10);
            AddFlag(content, Document, "Leshy may use it", "opponentUsable", false, "On the cards of his totems and on his random cards");
            AddFlag(content, Document, "Twice on a card", "canStack", false, "It works once for each time the card has it, and shows how often that is");
            if (Tree.Get("priority") != null)
            {
                content.TextField("Priority", () => Tree.GetText("priority"), a => Document.Set("priority", int.TryParse(a, out int number) ? number : (object)null), "The file has this, but JSONLoader does not use it");
            }

            content.Heading("The first time it is seen");
            content.LongTextField(() => Tree.GetText("abilityLearnedDialogue") ?? string.Empty, SetDialogue, null, "Click to type what Leshy says. Empty: nothing");

            if (Document.IsButton || Tree.Get(Cost) != null)
            {
                AddCost(content);
            }
        }

        public static void AddFlag(PageContent content, SigilDocument document, string label, string field, bool usual, string hint)
        {
            content.Toggle(label, () => document.Tree.GetFlag(field) ?? usual, a => document.Tree.Set(field, a), Refresh.Contents, hint);
        }

        private void SetDialogue(string text)
        {
            if (text != (Tree.GetText("abilityLearnedDialogue") ?? string.Empty))
            {
                Document.Set("abilityLearnedDialogue", text.Length == 0 ? null : text);
            }
        }

        #region Categories

        private List<string> GetCategories()
        {
            List<object> list = Tree.GetList(Categories);
            return (list == null || list.Count == 0 ? UsualCategories : list.Select(JsonTree.ToText)).ToList();
        }

        private void AddCategory(PageContent content, string category)
        {
            content.Value(Describe(category).Label, GetCategories().Contains(category) ? "Yes" : "No", Describe(category).Details, () => ToggleCategory(category));
        }

        private void ToggleCategory(string category)
        {
            List<string> categories = GetCategories();
            if (!categories.Remove(category))
            {
                categories.Add(category);
            }
            if (categories.Count == 0)
            {
                Book.Notify("It needs at least one place. JSONLoader puts a sigil without any in the rulebook and on random cards");
                return;
            }
            Document.Set(Categories, categories.Cast<object>().ToList());
            Book.Rebuild();
        }

        private static (string Label, string Details) Describe(string category)
        {
            return CategoryTexts.TryGetValue(category, out (string, string) texts) ? texts : (Names.Spaced(Names.WithoutGuid(category)), category);
        }

        private void ShowCategories()
        {
            // The ones of mods are only known from the sigils that have them
            IEnumerable<string> known = Enum.GetNames(typeof(AbilityMetaCategory)).Except(new[] { nameof(AbilityMetaCategory.NUM_CATEGORIES) })
                .Append(RegionSerializeInfo.EnumToString(AbilityManager.Part2Modular))
                .Concat(AbilityManager.AllAbilities.SelectMany(a => a.Info.metaCategories).Select(a => RegionSerializeInfo.EnumToString(a)));
            Book.Show(new Picker
            {
                Title = "Where it appears",
                Options = known.Distinct().Select(a => new PickerOption(a, Describe(a).Label) { Details = Describe(a).Details }).ToList(),
                Multiple = true,
                IsPicked = a => GetCategories().Contains(a),
                Pick = option => ToggleCategory(option.Id)
            });
        }

        #endregion

        #region Cost

        private void AddCost(PageContent content)
        {
            content.Heading("What a click costs");
            if (!Document.IsButton)
            {
                content.Note("Only a sigil that you click has a cost. This one has no part on the page Effect that starts with a click.");
            }
            AddCostSlider(content, "Bones", "bonesCost", 13);
            AddCostSlider(content, "Energy", "energyCost", 6);
            AddCostSlider(content, "Blood", "bloodCost", 4);

            List<string> gems = GetGems();
            foreach (GemType gem in Enum.GetValues(typeof(GemType)))
            {
                string name = gem.ToString();
                int count = gems.Count(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
                content.ToolToggle($"{name} gem", count > 0, _ => SetGem(name, count == 0), "You need to have this gem. It is not used up");
            }
        }

        private void AddCostSlider(PageContent content, string label, string field, int max)
        {
            content.WholeSlider(label, () => Tree.GetObject(Cost)?.GetNumber(field) ?? 0, a => SetCost(field, a == 0 ? null : (object)a), 0, max, Refresh.Contents);
        }

        private void SetCost(string field, object value)
        {
            Dictionary<string, object> cost = Tree.GetObject(Cost);
            if (cost == null)
            {
                Tree.Set(Cost, cost = new Dictionary<string, object>());
            }
            cost.Set(field, value);
            if (cost.Count == 0)
            {
                Tree.Set(Cost, null);
            }
        }

        private List<string> GetGems() => Tree.GetObject(Cost)?.GetList(Gems)?.Select(JsonTree.ToText).ToList() ?? new List<string>();

        private void SetGem(string name, bool needed)
        {
            Document.Change(Refresh.Contents, () =>
            {
                List<string> gems = GetGems();
                gems.RemoveAll(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
                if (needed)
                {
                    gems.Add(name);
                }
                SetCost(Gems, gems.Count == 0 ? null : gems.Cast<object>().ToList());
            });
        }

        #endregion
    }
}
