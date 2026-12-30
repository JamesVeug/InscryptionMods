using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DiskCardGame;
using InscryptionAPI.Card;
using UnityEngine;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// A card with the sigil on it, for the table and for tests.
    /// </summary>
    internal static class SigilTestCard
    {
        /// <summary>1 power, 6 health and no sigils, so it lives long enough to see something.</summary>
        public const string Usual = "Snapper";

        /// <summary>For Act 2, where most cards of Act 1 have no picture. It has no sigils either.</summary>
        private const string UsualOfAct2 = "Stoat";

        /// <summary>What it is called in the game.</summary>
        public static string Name => $"{Plugin.ModPrefix}_EditorSigilTest";

        private static CardInfo registered;

        private static CardInfo GetTestCard(SigilDocument document) => CardLoader.GetCardByName(CardManager.AllCardsCopy.Exists(a => a.name == document.TestCard) ? document.TestCard : Usual);

        /// <summary>
        /// A copy of the card that the player picked, with the sigil as it is in the game now.
        /// </summary>
        public static CardInfo Create(SigilDocument document) => AddSigil(GetTestCard(document), document);

        /// <summary>
        /// The same for Act 2: another card if the one that the player picked has no picture there.
        /// </summary>
        public static CardInfo CreateForAct2(SigilDocument document)
        {
            CardInfo card = GetTestCard(document);
            return AddSigil(card.pixelPortrait == null ? CardLoader.GetCardByName(UsualOfAct2) : card, document);
        }

        private static CardInfo AddSigil(CardInfo card, SigilDocument document)
        {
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

        /// <summary>
        /// The same card without the sigil of its own: it comes from what the game does to a card in a run.
        /// </summary>
        public static CardInfo CreateWithout(SigilDocument document, CardModificationInfo change)
        {
            CardInfo card = GetTestCard(document);
            card.Mods.Add(change);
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

            registered = CopyToOwnObject(Create(document));
            registered.name = Name;
            CardManager.Add(Plugin.ModPrefix, registered);
            CardManager.SyncCardList();
            return CardLoader.GetCardByName(registered.name);
        }

        /// <summary>
        /// The name belongs to Unity's object, which every copy of a card that the game makes shares with the original. So another name needs another object.
        /// Unity's own way to copy one would take the values of the original.
        /// </summary>
        private static CardInfo CopyToOwnObject(CardInfo card)
        {
            CardInfo copy = ScriptableObject.CreateInstance<CardInfo>();
            foreach (FieldInfo field in typeof(CardInfo).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                field.SetValue(copy, field.GetValue(card));
            }
            return copy;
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
