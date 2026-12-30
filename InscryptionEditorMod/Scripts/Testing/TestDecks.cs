using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Testing
{
    /// <summary>
    /// The decks to test with: the ones that come with the editor, and the player's own.
    /// </summary>
    internal static class TestDecks
    {
        private const string BuiltInFile = "InscryptionEditorMod.Scripts.Testing.Decks.json";
        private const string FileSuffix = "_testdeck.json";
        private const string BlankName = "MyDeck";

        private static readonly string[] UsualItems = { "SquirrelBottle", "Pliers", "FishHook" };

        private static List<TestDeck> builtIn;

        public static readonly string[] StageNames = { "Region 1", "Region 2", "Region 3", "Final boss" };

        // JSONLoader leaves these alone, because it only reads .jldr2 files
        private static string Folder => Path.Combine(Plugin.ModFolder, "TestDecks");

        private static List<TestDeck> BuiltIn => builtIn ??= LoadBuiltIn();

        public static IEnumerable<TestDeck> All => BuiltIn.Concat(LoadOwn());

        public static TestDeck Get(string name) => All.FirstOrDefault(a => a.name == name) ?? throw new InvalidOperationException($"There is no deck {name}");

        public static bool IsBuiltIn(TestDeck deck) => BuiltIn.Exists(a => a.name == deck.name);

        public static List<PickerOption> GetOptions()
        {
            List<PickerOption> options = All.Select(a => new PickerOption(a.name, IsBuiltIn(a) ? a.name : a.name + " (yours)", a.description)).ToList();
            options.Insert(0, new PickerOption(TestSetup.OnlyThisCard, "Only this card", "Four of it, to draw nothing else"));
            return options;
        }

        public static string GetLabel(string name) => name == TestSetup.OnlyThisCard ? "Only this card" : name;

        /// <summary>
        /// Puts the deck in the run as it is at that stage, with its totem and items.
        /// </summary>
        /// <param name="stage">From 1.</param>
        public static void AddTo(RunState run, TestDeck deck, int stage)
        {
            foreach (TestDeckStage current in deck.stages.Take(stage))
            {
                foreach (string card in current.remove)
                {
                    CardInfo found = FindCard(run, card);
                    if (found != null)
                    {
                        run.playerDeck.RemoveCard(found);
                    }
                }
                foreach (string card in current.add)
                {
                    // The card can be from a mod that is not installed
                    if (CardManager.AllCardsCopy.Exists(a => a.name == card))
                    {
                        run.playerDeck.AddCard(CardLoader.GetCardByName(card));
                    }
                    else
                    {
                        Plugin.Log.LogWarning($"Test deck {deck.name} has no card {card}. Is a mod missing?");
                    }
                }
                foreach (TestCardChange change in current.change)
                {
                    CardInfo found = FindCard(run, change.card);
                    if (found != null)
                    {
                        run.playerDeck.ModifyCard(found, ToMod(change));
                    }
                }
                if (current.HasTotem)
                {
                    run.totems = new List<TotemDefinition>
                    {
                        new TotemDefinition { tribe = Parse<Tribe>(current.totemTribe), ability = Parse<Ability>(current.totemSigil) }
                    };
                }
            }
        }

        public static List<string> GetItems(TestDeck deck, int stage)
        {
            List<string> items = deck?.stages[stage - 1].items;
            return items?.Count > 0 ? items.Take(UsualItems.Length).ToList() : UsualItems.Take(stage + 1).ToList();
        }

        /// <summary>
        /// The last one that was added, because that is the one a stage means when there are more.
        /// </summary>
        private static CardInfo FindCard(RunState run, string name) => run.playerDeck.Cards.LastOrDefault(a => a.name == name);

        private static CardModificationInfo ToMod(TestCardChange change)
        {
            return new CardModificationInfo(change.attack, change.health)
            {
                abilities = change.sigils.Select(Parse<Ability>).ToList(),
                fromCardMerge = change.sigils.Count > 0
            };
        }

        private static T Parse<T>(string name) where T : unmanaged, Enum => ImportExportUtils.ParseEnum<T>(name);

        #region Own decks

        /// <summary>
        /// A deck of the player's own that starts as this one.
        /// </summary>
        public static TestDeck Copy(TestDeck deck)
        {
            TestDeck copy = JsonFile.Copy(deck);
            copy.Complete();
            copy.name = GetFreeName(deck.name + " copy");
            Save(copy);
            return copy;
        }

        public static TestDeck CreateNew()
        {
            TestDeck deck = new TestDeck { name = GetFreeName(BlankName), description = "Your own deck" };
            deck.Complete();
            Save(deck);
            return deck;
        }

        public static void Save(TestDeck deck)
        {
            Directory.CreateDirectory(Folder);
            JsonFile.Write(GetPath(deck.name), deck);
        }

        public static void Delete(TestDeck deck) => File.Delete(GetPath(deck.name));

        /// <returns>What is wrong with the name, or null if the deck has it now.</returns>
        public static string Rename(TestDeck deck, string text)
        {
            string name = EditorStorage.ToFileName(text);
            if (name.Length == 0 || All.Any(a => string.Equals(a.name, name, StringComparison.OrdinalIgnoreCase)))
            {
                return name.Length == 0 ? "A deck needs a name" : $"There is already a deck called {name}";
            }
            Delete(deck);
            deck.name = name;
            Save(deck);
            return null;
        }

        private static string GetFreeName(string wanted)
        {
            string name = wanted;
            for (int i = 2; All.Any(a => string.Equals(a.name, name, StringComparison.OrdinalIgnoreCase)); i++)
            {
                name = wanted + " " + i;
            }
            return name;
        }

        private static string GetPath(string name) => Path.Combine(Folder, name + FileSuffix);

        private static List<TestDeck> LoadOwn()
        {
            List<TestDeck> decks = new List<TestDeck>();
            if (!Directory.Exists(Folder))
            {
                return decks;
            }

            foreach (string path in Directory.GetFiles(Folder, "*" + FileSuffix))
            {
                TestDeck deck;
                try
                {
                    deck = JsonFile.Read<TestDeck>(path);
                }
                catch (FormatException e)
                {
                    Plugin.Log.LogWarning($"Could not read test deck {path}: {e.Message}");
                    continue;
                }

                // Its file decides, so a copied file is a deck of its own
                string file = Path.GetFileName(path);
                deck.name = file.Substring(0, file.Length - FileSuffix.Length);
                deck.Complete();
                decks.Add(deck);
            }
            return decks;
        }

        private static List<TestDeck> LoadBuiltIn()
        {
            using Stream stream = typeof(TestDecks).Assembly.GetManifestResourceStream(BuiltInFile);
            using StreamReader reader = new StreamReader(stream);
            List<TestDeck> decks = JsonFile.FromTree<List<TestDeck>>(JsonTree.Read(reader.ReadToEnd()));
            decks.ForEach(a => a.Complete());
            return decks;
        }

        #endregion
    }
}
