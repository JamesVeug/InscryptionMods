using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Testing;
using Mask = DiskCardGame.LeshyAnimationController.Mask;

namespace InscryptionEditorMod.Masks
{
    /// <summary>
    /// A part of the game in which Leshy wears a mask, to play with the one that is being edited.
    /// </summary>
    public class MaskScene
    {
        /// <summary>For <see cref="TestSetup.Event"/>: the event of the map. Null is the fight.</summary>
        public const string EventId = "event";

        /// <summary>Enough for one of each pelt.</summary>
        private const int Teeth = 20;

        private static readonly Dictionary<Mask, MaskScene[]> Scenes = new Dictionary<Mask, MaskScene[]>
        {
            [Mask.Prospector] = new[]
            {
                CreateFight(Opponent.Type.ProspectorBoss, "The Prospector", "Fight the Prospector"),
                CreateEvent("Choose a boulder", "The event where one of them has gold in it", () => new BoulderChoiceNodeData())
            },
            [Mask.Angler] = new[] { CreateFight(Opponent.Type.AnglerBoss, "The Angler", "Fight the Angler") },
            [Mask.Trapper] = new[]
            {
                CreateFight(Opponent.Type.TrapperTraderBoss, "The Trapper and the Trader", "Fight the Trapper"),
                CreateEvent("Buy pelts", "With enough teeth for all of them", () => new BuyPeltsNodeData())
            },
            [Mask.Trader] = new[]
            {
                CreateFight(Opponent.Type.TrapperTraderBoss, "The Trapper and the Trader", "Fight the Trader", "It begins with the Trapper. Win the first half to see your mask"),
                CreateEvent("Trade pelts", "With one of each pelt in your deck", () => new TradePeltsNodeData(), "PeltHare", "PeltWolf", "PeltGolden")
            },
            [Mask.Woodcarver] = new[] { CreateEvent("Build a totem", "The event with the totem pieces", () => new BuildTotemNodeData()) },
            [Mask.Doctor] = new[] { CreateEvent("Join two cards", "The event with the mushrooms, with two Stoats in your deck", () => new DuplicateMergeNodeData(), "Stoat", "Stoat") }
        };

        /// <summary>Null for the fight.</summary>
        public string Id { get; private set; }

        public string Label { get; private set; }
        public string Hint { get; private set; }

        private Action<TestBattle> prepare;

        /// <summary>
        /// Where the game uses a mask. None for one of a mod.
        /// </summary>
        public static IReadOnlyList<MaskScene> Get(Mask? mask) => mask != null && Scenes.TryGetValue(mask.Value, out MaskScene[] found) ? found : new MaskScene[0];

        /// <param name="id">The one that was asked for. A mask that has no fight always gets its event.</param>
        public static MaskScene Find(Mask? mask, string id) => Get(mask).FirstOrDefault(a => a.Id == id) ?? (id == null ? Get(mask).FirstOrDefault() : null);

        public void Prepare(TestBattle battle) => prepare(battle);

        private static MaskScene CreateFight(Opponent.Type boss, string name, string label, string hint = "From the start, with the deck below")
        {
            return new MaskScene { Label = label, Hint = hint, prepare = battle => (battle.Boss, battle.BossName) = (boss, name) };
        }

        /// <param name="cards">What the event needs in the deck.</param>
        private static MaskScene CreateEvent(string label, string hint, Func<SpecialNodeData> create, params string[] cards)
        {
            return new MaskScene
            {
                Id = EventId,
                Label = label,
                Hint = hint,
                prepare = battle =>
                {
                    battle.Event = create();
                    battle.Cards = cards.Select(CardLoader.GetCardByName).ToList();
                    battle.Teeth = Teeth;
                }
            };
        }
    }
}
