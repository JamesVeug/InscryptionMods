using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using JLPlugin.Data;
using UnityEngine;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// What tribes and traits do. The rulebook has no pages about them, so these texts come from what the game does with them.
    /// </summary>
    internal static class KindTexts
    {
        private const int Examples = 3;
        private const string UnusedTrait = "Nothing in the game reacts to it. A mod still can.";

        private static readonly Dictionary<Trait, string> Traits = new Dictionary<Trait, string>
        {
            [Trait.Ant] = "Counts as an ant: cards whose power is the number of ants count it.",
            [Trait.Terrain] = "Can't be sacrificed, unless it has Worthy Sacrifice, and can't be made stronger at a campfire. Regions put cards with this trait on the board as obstacles.",
            [Trait.Pelt] = "Can't be sacrificed, unless it has Worthy Sacrifice, and can't be made stronger at a campfire. The Trader takes it for other cards. The Bone Lord gives no boon for it.",
            [Trait.Uncuttable] = "The Scissors and the Fish Hook can't take it.",
            [Trait.SatisfiesRingTrial] = "Passes the trial of the ring.",
            [Trait.Giant] = "One huge card over the whole side of the board, like the Moon. Made for bosses, not for a deck.",
            [Trait.Gem] = "Counts as a gem for cards that need gems, protect them or make them stronger.",
            [Trait.Fused] = "Drawn with stitches in Act 2.",
            [Trait.KillsSurvivors] = "The survivors at the campfire die when they eat it.",
            [Trait.Goat] = "The Bone Lord gives a greater boon when it is sacrificed to him.",
            [Trait.DeathcardCreationNonOption] = "Is never offered when a deathcard is made.",
            [Trait.Lice] = "Comes to the board from the hand and the deck when a card with the hidden ability Spawn Lice is played."
        };

        public static string Describe(Trait trait, bool modded)
        {
            string text = Traits.TryGetValue(trait, out string known) ? known : modded ? "From a mod, which does not say what it does." : UnusedTrait;
            return AddCards(text, a => a.HasTrait(trait));
        }

        public static string Describe(Tribe tribe, bool modded)
        {
            TribeList.TribeInfo info = TribeList.FromTribe(tribe);
            string text = (info.appearInTotemChoices == false ? "Its totem top is never offered. " : "Totems for this tribe give the card their sigil. ")
                + (info.appearInTribeChoices ? "The card can also come from a choice between tribes." : "A choice between tribes never offers this one.")
                + (tribe == Tribe.Insect ? " The boulders of the Prospector hide insects." : string.Empty);
            return AddCards(text, a => a.IsOfTribe(tribe));
        }

        public static string GetName(Tribe tribe, bool modded)
        {
            string name = modded ? FindInfo(tribe)?.displayedName : null;
            return string.IsNullOrEmpty(name) ? Names.WithoutGuid(RegionSerializeInfo.EnumToString(tribe)) : name;
        }

        public static Sprite GetIcon(Tribe tribe, bool modded)
        {
            return modded ? FindInfo(tribe)?.icon : ResourceBank.Get<Sprite>("Art/Cards/TribeIcons/tribeicon_" + tribe.ToString().ToLowerInvariant());
        }

        private static TribeInfo FindInfo(Tribe tribe) => TribeManager.AllModdedTribes.FirstOrDefault(a => a.tribe == tribe);

        private static string AddCards(string text, Predicate<CardInfo> has)
        {
            List<string> names = CardManager.AllCardsCopy.FindAll(has).Select(GameLists.GetCardName).Distinct().ToList();
            string cards = names.Count == 0 ? "No card has it." : $"Cards with it: {string.Join(", ", names.Take(Examples))}{(names.Count > Examples ? $" and {names.Count - Examples} more" : string.Empty)}.";
            return $"{text}\n{cards}";
        }
    }
}
