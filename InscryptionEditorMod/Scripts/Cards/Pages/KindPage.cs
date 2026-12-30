using System;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JLPlugin.V2.Data;

namespace InscryptionEditorMod.Cards.Pages
{
    /// <summary>
    /// What kind of card it is: tribes, traits, and the act it belongs to.
    /// </summary>
    public class KindPage : BookPage<CardDocument>
    {
        private static readonly string[] Temples = GetNames<CardTemple>(nameof(CardTemple.NUM_TEMPLES));
        private static readonly string[] TempleNames = { "Leshy (beasts)", "Grimora (undead)", "P03 (tech)", "Magnificus (wizards)" };
        private static readonly string[] Complexities = GetNames<CardComplexity>();

        private CardSerializeInfo Info => Document.Info;

        public override string Title => "Kind";

        public override void Build(PageContent content)
        {
            content.Heading("Size");
            content.Toggle("Giant card", () => CardRules.IsGiant(Info), a => CardRules.SetGiant(Info, a), Refresh.Contents, "One card over Leshy's whole side of the board, like The Moon");
            if (CardRules.IsGiant(Info))
            {
                content.Note("Only Leshy can play it, in his first slot, so it is not offered and costs nothing. It has no place for tribes and decals. Without Omni Strike it only attacks the first slot. The game does not show its portrait yet: that needs a newer API. It is kept in the file.");
            }
            else if (CardRules.IsPartlyGiant(Info))
            {
                content.Note("It has only some of what the game needs for a giant card. Switch it on to add the rest.");
            }

            CardLists.Add(content, Book, Document, "Tribes", "No tribe, so no totem works on it.", "Add tribes...",
                GameLists.GetTribes, () => Info.tribes, a => Info.tribes = a);
            CardLists.Add(content, Book, Document, "Traits", "None. Traits are rules without a picture: terrain, ant, uncuttable...", "Add traits...",
                GameLists.GetTraits, () => Info.traits, a => Info.traits = a);

            content.Heading("Where it belongs");
            content.Choice("Scrybe", TempleNames, Array.IndexOf(Temples, Info.temple), a => Document.Change(Refresh.Contents, () => Info.temple = Temples[a]),
                "Only cards of Leshy are offered in Act 1 and in Kaycee's Mod");
            content.Choice("Complexity", Complexities, Array.IndexOf(Complexities, Info.cardComplexity), a => Document.Change(Refresh.Contents, () => Info.cardComplexity = Complexities[a]),
                "Intermediate and Advanced cards are only offered to players who know the game better");
        }

        private static string[] GetNames<T>(params string[] without) where T : Enum => Enum.GetNames(typeof(T)).Except(without).ToArray();
    }
}
