using System;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Editing;
using JLPlugin.V2.Data;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// Values of a card that only work together.
    /// </summary>
    internal static class CardRules
    {
        private const string RareBackground = nameof(CardAppearanceBehaviour.Appearance.RareCardBackground);

        private static readonly string[] ChoiceCategories = { nameof(CardMetaCategory.ChoiceNode), nameof(CardMetaCategory.TraderOffer) };
        private static readonly string[] RareCategories = { nameof(CardMetaCategory.Rare) };

        private const string GiantTrait = nameof(Trait.Giant);
        private const string GiantAbility = nameof(SpecialTriggeredAbility.GiantCard);
        private const string GiantStyle = nameof(CardAppearanceBehaviour.Appearance.GiantAnimatedPortrait);

        // What The Moon and The Limoncello have too. Without Omni Strike a giant card only attacks the first slot
        private const string GiantSigil = nameof(Ability.AllStrike);
        private const string GiantProtection = nameof(Trait.Uncuttable);

        /// <summary>These play the animations of the one card that they were made for, and the battle stops without its portrait.</summary>
        private static readonly string[] AbilitiesOfPortraits = { nameof(SpecialTriggeredAbility.GiantMoon), nameof(SpecialTriggeredAbility.GiantShip) };

        private const int GiantParts = 3;

        public static readonly string[] PlaceNames = { "Nowhere", "Card choices", "Rare cards" };

        /// <summary>
        /// Which of <see cref="PlaceNames"/> the card is found in, or -1 for a mix that has no name.
        /// </summary>
        public static int GetPlace(CardSerializeInfo info)
        {
            string[] categories = info.metaCategories;
            return categories.Length == 0 ? 0
                : Matches(categories, ChoiceCategories) ? 1
                : Matches(categories, RareCategories) ? 2
                : -1;
        }

        /// <summary>
        /// A rare card also looks like one: the game only gives it the golden background if the card says so.
        /// </summary>
        public static void SetPlace(CardSerializeInfo info, int place)
        {
            info.metaCategories = place == 1 ? ChoiceCategories.ToArray() : place == 2 ? RareCategories.ToArray() : new string[0];
            info.appearanceBehaviour = info.appearanceBehaviour.Where(a => a != RareBackground).ToArray();
            if (place == 2)
            {
                info.appearanceBehaviour = info.appearanceBehaviour.Append(RareBackground).ToArray();
            }
        }

        /// <summary>
        /// A stat icon is only a picture. The number comes from a special ability.
        /// </summary>
        public static void AddAbilityOfStatIcon(CardSerializeInfo info)
        {
            string ability = GameLists.GetAbilityOfStatIcon(info.specialStatIcon);
            if (ability != null && !info.specialAbilities.Contains(ability))
            {
                info.specialAbilities = info.specialAbilities.Append(ability).ToArray();
            }
        }

        public static void SetStatIcon(CardSerializeInfo info, string statIcon)
        {
            string oldAbility = GameLists.GetAbilityOfStatIcon(info.specialStatIcon);
            info.specialAbilities = info.specialAbilities.Where(a => a != oldAbility).ToArray();
            info.specialStatIcon = statIcon;
            AddAbilityOfStatIcon(info);
        }

        #region Giant cards

        /// <summary>
        /// The game needs a trait for the size, a hidden ability for the slots and a style for the face.
        /// </summary>
        public static bool IsGiant(CardSerializeInfo info) => CountGiantParts(info) == GiantParts;

        /// <summary>
        /// It has some of what makes a card giant, but not all.
        /// </summary>
        public static bool IsPartlyGiant(CardSerializeInfo info) => CountGiantParts(info) > 0 && !IsGiant(info);

        public static void SetGiant(CardSerializeInfo info, bool giant)
        {
            info.traits = Set(Set(info.traits, GiantTrait, giant), GiantProtection, giant);
            info.specialAbilities = Set(info.specialAbilities, GiantAbility, giant);
            info.abilities = Set(info.abilities, GiantSigil, giant);
            if (giant)
            {
                // Only Leshy can play it
                SetPlace(info, 0);
            }
            else
            {
                info.specialAbilities = info.specialAbilities.Except(AbilitiesOfPortraits).ToArray();
                SetPlace(info, GetPlace(info) == 0 ? 1 : GetPlace(info));
            }
            info.appearanceBehaviour = Set(info.appearanceBehaviour, GiantStyle, giant);
        }

        /// <summary>
        /// Someone who picks or removes one of the parts gets or loses the others too.
        /// </summary>
        public static void KeepGiantTogether(CardSerializeInfo info, Action change)
        {
            int before = CountGiantParts(info);
            change();
            int after = CountGiantParts(info);
            if (after != before)
            {
                SetGiant(info, after > before);
            }
        }

        private static int CountGiantParts(CardSerializeInfo info)
        {
            return new[] { info.traits.Contains(GiantTrait), info.specialAbilities.Contains(GiantAbility), info.appearanceBehaviour.Contains(GiantStyle) }.Count(a => a);
        }

        #endregion

        /// <summary>
        /// The game hides the picture of a card that has a moving portrait.
        /// </summary>
        public static void RemoveMovingPortrait(CardSerializeInfo info)
        {
            if (string.IsNullOrEmpty(info.animatedPortrait))
            {
                return;
            }
            info.animatedPortrait = null;
            info.specialAbilities = info.specialAbilities.Except(AbilitiesOfPortraits).ToArray();
            info.appearanceBehaviour = info.appearanceBehaviour.Where(a => a != nameof(CardAppearanceBehaviour.Appearance.AnimatedPortrait)).ToArray();
        }

        private static string[] Set(string[] names, string name, bool has)
        {
            return names.Contains(name) == has ? names : has ? names.Append(name).ToArray() : names.Where(a => a != name).ToArray();
        }

        private static bool Matches(string[] a, string[] b) => a.Length == b.Length && !a.Except(b).Any();
    }
}
