using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;
using ChangeType = JLPlugin.Data.BossData.ChangeType;
using Place = JLPlugin.Data.BossData.Place;
using Side = JLPlugin.Data.BossData.Side;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// The fixed list of what can happen between two phases, in words.
    /// </summary>
    internal static class BossChanges
    {
        private const int UsualDamage = 2;

        private static readonly Dictionary<ChangeType, (string Title, string Hint)> Types = new Dictionary<ChangeType, (string, string)>
        {
            [ChangeType.ClearBoard] = ("Clear the board", "Takes the cards of one side or both off the table. They do not die, so nobody gets bones"),
            [ChangeType.ClearQueue] = ("Clear what comes next", "Takes away the cards that Leshy has ready behind his own"),
            [ChangeType.ReplaceCards] = ("Replace cards", "Turns cards on the table into others, like the Prospector does with gold"),
            [ChangeType.AddCards] = ("Add cards", "Puts cards on the table, behind it or in your hand, like the bait of the Angler"),
            [ChangeType.ChangeScales] = ("Change the scales", "Puts teeth on one side. Never enough to end the battle")
        };

        private static readonly Dictionary<Place, (string Title, string Hint)> Places = new Dictionary<Place, (string, string)>
        {
            [Place.Slots] = ("Places that you pick", "A card for each place. One that is taken stays as it is"),
            [Place.OppositeCards] = ("Across from every card", "In each free place that has a card across from it"),
            [Place.FreeSlots] = ("Any free place", "Each card in a free place by chance"),
            [Place.Queue] = ("Behind his cards", "They move onto the table in Leshy's next turn"),
            [Place.Hand] = ("Your hand", "You draw them")
        };

        public static readonly string[] SideNames = { "Leshy's side", "Your side", "Both sides" };

        private static readonly string[] SidesInText = { "Leshy's side", "your side", "both sides" };

        public static ChangeType GetChangeType(BossChange change) => BossData.Parse<ChangeType>(change.type);

        public static Side GetSide(BossChange change) => BossData.Parse<Side>(change.side);

        public static Place GetPlace(BossChange change) => BossData.Parse<Place>(change.place);

        public static string GetTitle(ChangeType type) => Types[type].Title;

        public static string GetTitle(Place place) => Places[place].Title;

        public static string GetHint(Place place) => Places[place].Hint;

        public static List<PickerOption> GetTypes() => Types.Select(a => new PickerOption(a.Key.ToString(), a.Value.Title, a.Value.Hint)).ToList();

        public static List<PickerOption> GetPlaces() => Places.Select(a => new PickerOption(a.Key.ToString(), a.Value.Title, a.Value.Hint)).ToList();

        /// <summary>Only one side of the table is not enough to say where these go.</summary>
        public static bool HasSide(Place place) => place != Place.Queue && place != Place.Hand;

        public static BossChange Create(string type)
        {
            BossChange change = new BossChange { type = type };
            Complete(change);
            return change;
        }

        public static void Complete(BossChange change)
        {
            change.cards ??= new List<string>();
            change.from = string.IsNullOrWhiteSpace(change.from) ? null : change.from.Trim();
            switch (GetChangeType(change))
            {
                case ChangeType.ReplaceCards:
                    change.side ??= Side.Player.ToString();
                    break;
                case ChangeType.AddCards when GetPlace(change) == Place.Slots:
                    change.cards = BossDocument.ToSlots(change.cards);
                    break;
                case ChangeType.ChangeScales:
                    change.side ??= Side.Player.ToString();
                    change.amount ??= UsualDamage;
                    break;
            }
        }

        /// <summary>
        /// Another place for the same cards.
        /// </summary>
        public static void SetPlace(BossChange change, string place)
        {
            change.place = place;
            change.cards.RemoveAll(string.IsNullOrEmpty);
            Complete(change);
        }

        /// <summary>
        /// Takes out what this type does not look at.
        /// </summary>
        public static void RemoveUnused(BossChange change)
        {
            ChangeType type = GetChangeType(change);
            bool hasCards = type == ChangeType.ReplaceCards || type == ChangeType.AddCards;
            change.cards = hasCards ? change.cards : null;
            change.from = type == ChangeType.ReplaceCards ? change.from : null;
            change.place = type == ChangeType.AddCards ? change.place : null;
            change.amount = type == ChangeType.ChangeScales ? change.amount : null;
            change.side = type == ChangeType.ClearQueue || type == ChangeType.AddCards && !HasSide(GetPlace(change)) ? null : change.side;
        }

        /// <summary>
        /// The whole change in one line.
        /// </summary>
        public static string Describe(BossChange change)
        {
            if (!Enum.TryParse(change.type, true, out ChangeType type))
            {
                return $"{change.type} (unknown)";
            }

            string side = SideNames[(int)GetSide(change)];
            string cards = string.Join(", ", change.cards.Where(a => a.Length > 0).Select(Names.OfCard));
            cards = cards.Length == 0 ? "no cards yet" : cards;
            switch (type)
            {
                case ChangeType.ClearBoard:
                    return $"Clear: {SidesInText[(int)GetSide(change)]}";
                case ChangeType.ReplaceCards:
                    return $"{(change.from == null ? side : Names.OfCard(change.from))} becomes: {cards}";
                case ChangeType.AddCards:
                    return $"Add: {cards}";
                case ChangeType.ChangeScales:
                    return $"Scales: {change.amount} for {(GetSide(change) == Side.Player ? "you" : "Leshy")}";
                default:
                    return GetTitle(type);
            }
        }
    }
}
