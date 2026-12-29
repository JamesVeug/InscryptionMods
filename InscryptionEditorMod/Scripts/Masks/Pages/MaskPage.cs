using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Pages;
using JSONLoader.V2Code;

namespace InscryptionEditorMod.Masks.Pages
{
    /// <summary>
    /// Opening, saving and naming the mask, and when Leshy wears it.
    /// </summary>
    public class MaskPage : DocumentPage<MaskDocument>
    {
        private static readonly string[] Types = { nameof(MaskData.AdditionType.Override), nameof(MaskData.AdditionType.Random), nameof(MaskData.AdditionType.Add) };
        private static readonly string[] TypeNames = { "Always", "Sometimes", "Only from code" };

        public override string Title => "Mask";
        protected override string Noun => "mask";
        protected override string NewHint => "Starts with a plain face";

        public override void Build(PageContent content)
        {
            AddName(content, "Name", () => Document.Name, "Players don't see it. Click to type");
            AddButtons(content);

            content.Heading("When Leshy wears it");
            int type = Array.IndexOf(Types, Document.Info.type);
            content.Choice("How often", TypeNames, Math.Max(type, 0), SetType, "Always, now and then, or only when a mod with code says so. Click for the next one");
            if (Document.IsNew)
            {
                content.Note("A new mask, next to those of the game. Nothing in the game puts it on, and no file for JSONLoader can: that takes a mod with code (see the README).");
                return;
            }

            content.Value("Instead of", MaskCatalog.GetTitle(Document.Info.maskType), "Whose mask it is", ShowWorn);
            if (string.IsNullOrEmpty(Document.Info.maskType))
            {
                content.Note("Choose whose mask it replaces. Without that the game leaves this one out.");
                return;
            }
            content.Note(MaskCatalog.GetWhere(Document.Info.maskType));
            content.Note(type == 1
                ? "Each time he picks one of: the mask of the game, this one, and all others that are worn sometimes. They all have the same chance."
                : "The mask of the game is not seen anymore.");
            AddOthers(content, type == 1);
        }

        private void AddOthers(PageContent content, bool sometimes)
        {
            List<string> others = MaskCatalog.GetReplacing(Document);
            if (others.Count > 0)
            {
                string names = string.Join(" and ", others);
                content.Note(sometimes
                    ? $"{names} always {(others.Count == 1 ? "replaces" : "replace")} the same mask, so Leshy never picks this one."
                    : $"{names} also {(others.Count == 1 ? "replaces" : "replace")} the same mask. Only the one that the game loads last is seen.");
            }
        }

        private void SetType(int index)
        {
            Document.Change(Refresh.Contents, () =>
            {
                Document.Info.type = Types[index];
                if (!Document.IsNew && string.IsNullOrEmpty(Document.Info.maskType))
                {
                    Document.Info.maskType = MaskCatalog.GetWorn().First().Id;
                }
            });
            Book.Rebuild();
        }

        private void ShowWorn()
        {
            Book.Show(new Picker
            {
                Title = "Instead of",
                Options = MaskCatalog.GetWorn(),
                IsPicked = a => a == Document.Info.maskType,
                Pick = option => Document.Change(Refresh.Contents, () => Document.Info.maskType = option.Id)
            });
        }
    }
}
