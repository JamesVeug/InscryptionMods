using System.Collections.Generic;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;

namespace InscryptionEditorMod.Items.Pages
{
    /// <summary>
    /// Where the item is found in a run, how rare it is, and how it sounds.
    /// </summary>
    internal class ItemUsePage : BookPage<ItemDocument>
    {
        // The game rolls a number from 1 to 5, and an item can only be there if its own is not higher
        private const int MaxPower = 5;

        private static readonly (string Label, string Hint)[] SoundTexts =
        {
            ("Put down", "When it lands in the pack, or shakes because it can't be used"),
            ("Pointed at", "When the mouse is on it"),
            ("Picked up", "When it is used")
        };

        private Dictionary<string, object> Tree => Document.Tree;

        public override string Title => "Use";

        public override void Build(PageContent content)
        {
            content.Heading("Where it is found");
            content.Toggle("Only in some regions", () => Tree.GetFlag("regionSpecific") == true, a => Tree.Set("regionSpecific", a), Refresh.Contents, "A backpack only has it in regions that have it on their page Cards");
            content.WholeSlider("Rarity", GetPower, a => Tree.Set(ItemDocument.PowerField, a), 0, MaxPower, Refresh.Contents, "How good it is. The higher, the less often it is in a backpack", 99);
            content.Note(DescribePower(GetPower()));
            content.Toggle("Never a random gift", () => Tree.GetFlag("notRandomlyGiven") == true, a => Tree.Set("notRandomlyGiven", a), Refresh.Contents, "For what gives a random item, like the sigil Trinket Bearer. A backpack still has it");

            content.Heading("In the rulebook");
            int rulebook = ItemRulebooks.GetIndex(Tree.GetText(ItemDocument.CategoryField));
            if (rulebook >= 0)
            {
                content.Choice("Of", ItemRulebooks.Names, rulebook, a => Document.Set(ItemDocument.CategoryField, ItemRulebooks.Ids[a]), "Who has the page about it. Leshy is for Act 1 and Kaycee's Mod");
            }
            else
            {
                content.Value("Of", Tree.GetText(ItemDocument.CategoryField), "Click for the one of Leshy", () =>
                {
                    Document.Set(ItemDocument.CategoryField, ItemRulebooks.Ids[0]);
                    Book.Rebuild();
                });
            }

            content.Heading("How it sounds");
            for (int i = 0; i < SoundTexts.Length; i++)
            {
                AddSound(content, ItemDocument.SoundFields[i], SoundTexts[i].Label, SoundTexts[i].Hint);
            }
            content.Note("A sound plays when you pick it.");
        }

        private int GetPower() => Tree.GetNumber(ItemDocument.PowerField) ?? 1;

        private static string DescribePower(int power)
        {
            if (power > MaxPower)
            {
                return "Never in a backpack: the game only goes up to 5.";
            }
            return power <= 1
                ? "It can be each of the three items of a backpack."
                : $"The game rolls a number from 1 to 5 for each of the three items of a backpack. This one can only be there from {power} up: {MaxPower + 1 - power} of 5 times.";
        }

        private void AddSound(PageContent content, string field, string label, string hint)
        {
            string current = Tree.GetText(field);
            content.Value(label, string.IsNullOrEmpty(current) ? "As usual" : current, hint, () =>
            {
                List<PickerOption> options = ItemSounds.GetOptions();
                options.Insert(0, new PickerOption(string.Empty, "As usual", "The one of its model"));
                Book.Show(new Picker
                {
                    Title = label,
                    Options = options,
                    IsPicked = a => a == (current ?? string.Empty),
                    Pick = option =>
                    {
                        Document.Set(field, option.Id.Length == 0 ? null : option.Id);
                        if (option.Id.Length > 0)
                        {
                            ItemSounds.Play(option.Id);
                        }
                    }
                });
            });
        }
    }
}
