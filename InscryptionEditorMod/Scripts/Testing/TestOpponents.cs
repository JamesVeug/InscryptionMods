using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Encounters;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Testing
{
    /// <summary>
    /// What Leshy has in a test battle: one of a few dummies that each show something about a card, or an encounter.
    /// </summary>
    internal static class TestOpponents
    {
        public const string Wall = "Wall";
        public const string Nothing = "Nothing";

        // Enough for a battle that is played slowly
        private const int DummyTurns = 20;

        private class Dummy
        {
            public string Label;
            public string Hint;

            /// <summary>On Leshy's side from the start.</summary>
            public string[] Board = new string[0];

            /// <summary>Comes in pairs at first, then one every other turn.</summary>
            public string Attacker;
        }

        private static readonly Dictionary<string, Dummy> Dummies = new Dictionary<string, Dummy>
        {
            [Nothing] = new Dummy { Label = "Nothing", Hint = "Empty table: every attack hits Leshy" },
            [Wall] = new Dummy { Label = "A wall", Hint = "Four boulders that do not attack", Board = new[] { "Boulder", "Boulder", "Boulder", "Boulder" } },
            ["Attackers"] = new Dummy { Label = "Attackers", Hint = "Wolves, two at first", Attacker = "Wolf" },
            ["Fliers"] = new Dummy { Label = "Fliers", Hint = "Ravens, which attack over your cards", Attacker = "Raven" },
            ["Killers"] = new Dummy { Label = "Killers", Hint = "Adders, whose touch is deadly", Attacker = "Adder" }
        };

        public static List<PickerOption> GetOptions()
        {
            return Dummies.Select(a => new PickerOption(a.Key, a.Value.Label, a.Value.Hint)).Concat(GameLists.GetEncounters()).ToList();
        }

        public static string GetLabel(string id) => IsDummy(id) ? Dummies[id].Label : Names.Spaced(id);

        public static bool IsDummy(string id) => Dummies.ContainsKey(id);

        public static CardInfo[] GetBoard(string id) => IsDummy(id) ? Dummies[id].Board.Select(CardLoader.GetCardByName).ToArray() : new CardInfo[0];

        public static EncounterBlueprintData GetBlueprint(string id)
        {
            if (!IsDummy(id))
            {
                return EncounterManager.AllEncountersCopy.Find(a => a.name == id) ?? throw new InvalidOperationException($"There is no encounter {id}. Is a mod missing?");
            }

            EncounterBlueprintData blueprint = ScriptableObject.CreateInstance<EncounterBlueprintData>();
            blueprint.name = "Editor" + id;
            blueprint.dominantTribes = new List<Tribe>();
            blueprint.redundantAbilities = new List<Ability>();
            blueprint.randomReplacementCards = new List<CardInfo>();
            blueprint.turns = new List<List<EncounterBlueprintData.CardBlueprint>>();
            string attacker = Dummies[id].Attacker;
            for (int turn = 0; turn < DummyTurns; turn++)
            {
                int count = attacker == null ? 0 : turn == 0 ? 2 : turn % 2 == 0 ? 1 : 0;
                blueprint.turns.Add(Enumerable.Range(0, count)
                    .Select(_ => new EncounterBlueprintData.CardBlueprint { card = CardLoader.GetCardByName(attacker) }).ToList());
            }
            return blueprint;
        }
    }
}
