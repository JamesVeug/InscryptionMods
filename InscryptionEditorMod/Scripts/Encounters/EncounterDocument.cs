using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Encounters;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Testing;
using JLPlugin.Data;
using TinyJson;
using UnityEngine;
using EncounterData = JLPlugin.Data.EncounterData;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Encounters
{
    /// <summary>
    /// The encounter that is being edited, in the same form as the file it is saved to.
    /// Cards, tribes and regions of mods that are not installed stay in there by name, so opening and saving it does not lose them.
    /// </summary>
    public class EncounterDocument : EditorDocument
    {
        /// <summary>The game leaves out every card above this, so nothing can go higher.</summary>
        public const int MaxDifficulty = 20;

        private const string BlankName = "MyEncounter";

        public EncounterData.EncounterInfo Info { get; private set; }

        public override string Name => Info.name;
        public override object Values => Info;

        // Leshy has it, so the player's deck is only there to play against it
        public override TestPlace? OnlyTestPlace => TestPlace.LeshysBoard;

        /// <summary>The encounter as the game knows it, made from <see cref="Info"/>.</summary>
        public EncounterBlueprintData Preview { get; private set; }

        /// <summary>The turn and the card in it that the book shows more of, from 0. -1 for none.</summary>
        public int PickedTurn { get; private set; } = -1;
        public int PickedCard { get; private set; } = -1;

        /// <summary>
        /// The difficulty of the preview and the test, as the numbers of the encounter mean it: the game adds something to that of the place on the map.
        /// </summary>
        public int Difficulty
        {
            get => Mathf.Min(Test.Difficulty + RunState.Run.DifficultyModifier, MaxDifficulty);
            set => Test.Difficulty = Mathf.Clamp(value, MinDifficulty, MaxDifficulty) - RunState.Run.DifficultyModifier;
        }

        public static int MinDifficulty => RunState.Run.DifficultyModifier;

        private EncounterDocument(EncounterData.EncounterInfo info)
        {
            Info = info;
            Complete();
        }

        #region Opening

        public static EncounterDocument CreateBlank(string name)
        {
            return new EncounterDocument(new EncounterData.EncounterInfo
            {
                name = name ?? EncounterStorage.GetFreeName(BlankName),
                turns = new List<EncounterData.TurnInfo> { new EncounterData.TurnInfo() }
            });
        }

        /// <summary>
        /// One of the player's own to continue with, or a copy of any other under a new name. The original is never changed.
        /// </summary>
        /// <param name="copyName">The name for a copy. Null picks one.</param>
        public static EncounterDocument Open(string encounterName, string copyName = null)
        {
            if (EncounterStorage.IsOwnEncounter(encounterName) && copyName == null)
            {
                string path = EncounterStorage.GetFilePath(encounterName);
                return new EncounterDocument(EncounterData.FromFile(path)) { FilePath = path };
            }

            EncounterData.EncounterInfo info = EncounterData.FromEncounter(EncounterManager.AllEncountersCopy.First(a => a.name == encounterName));
            info.name = copyName ?? EncounterStorage.GetFreeName(encounterName);
            return new EncounterDocument(info) { Source = encounterName };
        }

        /// <summary>
        /// A file can leave out anything, and what agents send too.
        /// </summary>
        public void Complete()
        {
            Info.minDifficulty ??= 0;
            Info.maxDifficulty ??= MaxDifficulty;
            Info.regions = WithoutBlanks(Info.regions);
            Info.dominantTribes = WithoutBlanks(Info.dominantTribes);
            Info.randomReplacementCards = WithoutBlanks(Info.randomReplacementCards);
            Info.redundantAbilities = WithoutBlanks(Info.redundantAbilities);
            Info.unlockedCardPrerequisites = WithoutBlanks(Info.unlockedCardPrerequisites);

            Info.turnMods ??= new List<EncounterData.TurnModInfo>();
            Info.turnMods.RemoveAll(a => a == null);
            foreach (EncounterData.TurnModInfo mod in Info.turnMods)
            {
                mod.turn ??= 0;
                mod.applyAtDifficulty ??= 0;
                mod.overclockCards ??= true;
            }

            Info.turns ??= new List<EncounterData.TurnInfo>();
            for (int i = 0; i < Info.turns.Count; i++)
            {
                Info.turns[i] ??= new EncounterData.TurnInfo();
                Info.turns[i].cardInfo ??= new List<EncounterData.TurnCardInfo>();
                Info.turns[i].cardInfo.RemoveAll(a => a == null);
                Info.turns[i].cardInfo.ForEach(Complete);
            }
            Pick(PickedTurn, PickedCard);
        }

        private static void Complete(EncounterData.TurnCardInfo card)
        {
            card.card = (card.card ?? string.Empty).Trim();
            card.minDifficulty ??= 0;
            card.maxDifficulty = card.maxDifficulty > 0 ? card.maxDifficulty : MaxDifficulty;
            card.randomReplaceChance ??= 0;
            card.difficultyReq ??= 0;
            card.difficultyReplacement = (card.difficultyReplacement ?? string.Empty).Trim();
        }

        /// <summary>The empty names of a file that started as the example in JSONLoader's readme.</summary>
        private static List<string> WithoutBlanks(List<string> names) => names == null ? new List<string>() : names.FindAll(a => !string.IsNullOrWhiteSpace(a));

        #endregion

        #region Changes

        /// <summary>
        /// Shows more of a turn, or of one card in it.
        /// </summary>
        /// <param name="card">-1 for only the turn.</param>
        public void Pick(int turn, int card)
        {
            PickedTurn = turn >= 0 && turn < Info.turns.Count ? turn : -1;
            PickedCard = PickedTurn >= 0 && card >= 0 && card < Info.turns[PickedTurn].cardInfo.Count ? card : -1;
        }

        public void AddTurn(int index)
        {
            Change(Refresh.Contents, () => Info.turns.Insert(index, new EncounterData.TurnInfo { cardInfo = new List<EncounterData.TurnCardInfo>() }));
            Pick(index, -1);
        }

        public void RemoveTurn(int index)
        {
            Change(Refresh.Contents, () => Info.turns.RemoveAt(index));
            Pick(-1, -1);
        }

        public void MoveTurn(int index, int to)
        {
            if (to < 0 || to >= Info.turns.Count)
            {
                return;
            }
            Change(Refresh.Contents, () =>
            {
                EncounterData.TurnInfo turn = Info.turns[index];
                Info.turns.RemoveAt(index);
                Info.turns.Insert(to, turn);
            });
            Pick(to, -1);
        }

        public void AddCard(int turn, EncounterData.TurnCardInfo card)
        {
            Complete(card);
            Change(Refresh.Contents, () => Info.turns[turn].cardInfo.Add(card));
            Pick(turn, Info.turns[turn].cardInfo.Count - 1);
        }

        public void RemoveCard(int turn, int card)
        {
            Change(Refresh.Contents, () => Info.turns[turn].cardInfo.RemoveAt(card));
            Pick(turn, -1);
        }

        /// <summary>
        /// Puts a card in another turn. Going past the last one makes a new turn.
        /// </summary>
        public void MoveCard(int turn, int card, int to)
        {
            if (to < 0)
            {
                return;
            }
            Change(Refresh.Contents, () =>
            {
                EncounterData.TurnCardInfo moved = Info.turns[turn].cardInfo[card];
                Info.turns[turn].cardInfo.RemoveAt(card);
                if (to == Info.turns.Count)
                {
                    Info.turns.Add(new EncounterData.TurnInfo { cardInfo = new List<EncounterData.TurnCardInfo>() });
                }
                Info.turns[to].cardInfo.Add(moved);
            });
            Pick(to, Info.turns[to].cardInfo.Count - 1);
        }

        public override void RememberInfo()
        {
            string before = JSONParser.ToJSON(Info);
            RememberUndo(() =>
            {
                Info = before.FromJson<EncounterData.EncounterInfo>();
                Complete();
            });
        }

        public override string ToValidName(string text) => EncounterStorage.ToValidName(text);

        public override string CheckNewName(string name) => EncounterStorage.CheckNewName(name);

        public override void SetName(string name) => Info.name = name;

        #endregion

        /// <summary>
        /// Brings <see cref="Preview"/> up to date.
        /// </summary>
        /// <returns>Whether anything has changed.</returns>
        public bool UpdatePreview()
        {
            Refresh refresh = PendingRefresh;
            PendingRefresh = Refresh.None;
            if (refresh == Refresh.None && Preview != null)
            {
                return false;
            }

            Object.Destroy(Preview);
            Preview = ScriptableObject.CreateInstance<EncounterBlueprintData>();
            EncounterData.Process(Preview, Info, true, FilePath ?? Name);
            return true;
        }

        #region Saving

        public override void Save()
        {
            Write(EncounterStorage.Folder);
            FilePath = EncounterStorage.GetFilePath(Name);
            Source = null;
            HasUnsavedChanges = false;
            Register(FilePath);
        }

        /// <summary>
        /// Puts the encounter in the game as it is now, without saving it. The file is the one that saving would write, so the test is of what players get.
        /// </summary>
        public EncounterBlueprintData RegisterForTest()
        {
            if (Directory.Exists(EncounterStorage.TestFolder))
            {
                Directory.Delete(EncounterStorage.TestFolder, true);
            }
            Write(EncounterStorage.TestFolder);
            return Register(EncounterStorage.GetFilePath(EncounterStorage.TestFolder, Name));
        }

        /// <summary>
        /// Puts the saved encounter back in the game, or takes it out if there is none.
        /// </summary>
        public void UnregisterTest()
        {
            if (EncounterStorage.IsOwnEncounter(Name))
            {
                Register(EncounterStorage.GetFilePath(Name));
            }
            else
            {
                EncounterData.Unregister(Name);
            }
        }

        private static EncounterBlueprintData Register(string path) => EncounterData.Register(EncounterData.FromFile(path), path);

        private void Write(string folder)
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(EncounterStorage.GetFilePath(folder, Name), EncounterData.ToJSON(Info));
        }

        #endregion
    }
}
