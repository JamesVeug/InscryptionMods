using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// A card with the sigil on it, for the table and for tests.
    /// </summary>
    internal static class SigilTestCard
    {
        /// <summary>1 power, 6 health and no sigils, so it lives long enough to see something.</summary>
        public const string Usual = "Snapper";

        /// <summary>What it is called in the game.</summary>
        public static string Name => $"{Plugin.ModPrefix}_EditorSigilTest";

        private static CardInfo registered;

        /// <summary>
        /// A copy of the card that the player picked, with the sigil as it is in the game now.
        /// </summary>
        public static CardInfo Create(SigilDocument document)
        {
            CardInfo card = CardLoader.GetCardByName(CardManager.AllCardsCopy.Exists(a => a.name == document.TestCard) ? document.TestCard : Usual);
            card.name = Name;
            switch (document.Kind)
            {
                case SigilKind.Sigil:
                    card.abilities = card.abilities.ToList();
                    Ability ability = FindAbility(document);
                    if (ability != Ability.None)
                    {
                        card.abilities.Add(ability);
                    }
                    break;
                case SigilKind.Hidden:
                    card.specialAbilities = WithSpecialAbility(card, document);
                    break;
                case SigilKind.Number:
                    card.specialAbilities = WithSpecialAbility(card, document);
                    card.specialStatIcon = FindIcon(document)?.Id ?? SpecialStatIcon.None;
                    break;
            }
            return card;
        }

        /// <returns>None if it is not in the game, or if it is another kind.</returns>
        public static Ability FindAbility(SigilDocument document)
        {
            return AbilityManager.AllAbilities.Find(a => a.ModGUID == document.Guid && a.Info.rulebookName == document.EnglishName)?.Id ?? Ability.None;
        }

        /// <summary>The symbol, for a sigil that is a number.</summary>
        public static StatIconManager.FullStatIcon FindIcon(SigilDocument document)
        {
            SpecialTriggeredAbility? ability = FindSpecialAbility(document);
            return ability == null ? null : StatIconManager.AllStatIcons.Find(a => a.AbilityId == ability);
        }

        public static SpecialTriggeredAbility? FindSpecialAbility(SigilDocument document)
        {
            return SpecialTriggeredAbilityManager.AllSpecialTriggers.FirstOrDefault(a => a.ModGUID == document.Guid && a.AbilityName == document.EnglishName)?.Id;
        }

        private static List<SpecialTriggeredAbility> WithSpecialAbility(CardInfo card, SigilDocument document)
        {
            SpecialTriggeredAbility? ability = FindSpecialAbility(document);
            return ability == null ? card.specialAbilities : card.specialAbilities.Append(ability.Value).ToList();
        }

        /// <summary>
        /// Puts the card in the game, because the deck of a test battle finds it by its name.
        /// </summary>
        public static CardInfo Register(SigilDocument document)
        {
            Unregister();
            registered = Create(document);
            CardManager.Add(Plugin.ModPrefix, registered);
            CardManager.SyncCardList();
            return CardLoader.GetCardByName(registered.name);
        }

        public static void Unregister()
        {
            if (registered != null)
            {
                CardManager.Remove(registered);
                CardManager.SyncCardList();
                registered = null;
            }
        }
    }
}
