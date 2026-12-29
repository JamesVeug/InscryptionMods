using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.TalkingCards.Create;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Testing;
using JLPlugin.Data;
using TinyJson;
using UnityEngine;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// The boss that is being edited, in the same form as the file it is saved to.
    /// Encounters, masks and cards of mods that are not installed stay in there by name, so opening and saving it does not lose them.
    /// </summary>
    public class BossDocument : EditorDocument
    {
        /// <summary>On each side of the board.</summary>
        public const int Slots = 4;

        private const string BlankName = "MyBoss";

        // Pictures and sounds that come with the boss: the name in its file, and where the file is now. Nothing is taken out, so undo finds it again
        private readonly Dictionary<string, string> files = new Dictionary<string, string>();

        public BossData Info { get; private set; }

        public override string Name => Info.name;
        public override object Values => Info;

        // Leshy plays it, so the player's deck is only there to play against it
        public override TestPlace? OnlyTestPlace => TestPlace.LeshysBoard;

        /// <summary>The phase that the table and the pages show, from 0.</summary>
        public int PickedPhase { get; private set; }

        public BossPhase Phase => Info.phases[PickedPhase];

        private BossDocument(BossData info)
        {
            Info = info;
            Complete();
            Test.Difficulty = GetDifficulty(Test.Stage);
        }

        /// <summary>
        /// What the game gives the place of the boss on the map, which is the last one of a region.
        /// </summary>
        /// <param name="stage">From 1.</param>
        public static int GetDifficulty(int stage) => Mathf.Min(stage * 6 - 3, TestSetup.MaxDifficulty);

        #region Opening

        public static BossDocument CreateBlank(string name)
        {
            return new BossDocument(new BossData
            {
                name = name ?? BossStorage.GetFreeName(BlankName),
                phases = new List<BossPhase> { new BossPhase { music = BossTemplates.UsualMusic, ambience = BossTemplates.UsualAmbience }, new BossPhase() }
            });
        }

        /// <summary>
        /// One of the player's own to continue with, or a copy of any other under a new name. The original is never changed.
        /// </summary>
        /// <param name="id">As in the list of bosses.</param>
        /// <param name="copyName">The name for a copy. Null picks one.</param>
        public static BossDocument Open(string id, string copyName = null)
        {
            if (BossStorage.IsOwnBoss(id) && copyName == null)
            {
                string path = BossStorage.GetFilePath(id);
                BossDocument own = new BossDocument(BossData.FromFile(path)) { FilePath = path };
                own.FindFiles(BossStorage.Folder);
                return own;
            }

            BossData template = BossTemplates.Create(id);
            BossData original = template ?? BossCatalog.GetLoaded().First(a => a.name == id);
            string directory = template == null ? BossData.GetDirectory(BossCatalog.FindType(id).Value) : null;

            BossData info = original.ToJSON().FromJson<BossData>();
            info.name = copyName ?? BossStorage.GetFreeName(Names.WithoutGuid(id));
            BossDocument copy = new BossDocument(info) { Source = BossCatalog.GetName(id) };
            copy.FindFiles(directory);
            return copy;
        }

        /// <summary>
        /// Finds the pictures and sounds that the file names. One that is missing stays as it is.
        /// </summary>
        private void FindFiles(string directory)
        {
            foreach (string file in GetUsedFiles().Where(a => directory != null))
            {
                string path = Path.Combine(directory, file);
                if (File.Exists(path))
                {
                    files[file] = path;
                }
            }
        }

        /// <summary>
        /// A file can leave out anything, and what agents send too.
        /// </summary>
        public void Complete()
        {
            Info.mapIcon = Info.mapIcon?.FindAll(a => !string.IsNullOrWhiteSpace(a)) ?? new List<string>();

            Info.phases = Info.phases?.Where(a => a != null).Take(BossData.MaxPhases).ToList() ?? new List<BossPhase>();
            if (Info.phases.Count == 0)
            {
                Info.phases.Add(new BossPhase());
            }
            foreach (BossPhase phase in Info.phases)
            {
                phase.encounter = OrNull(phase.encounter);
                phase.mask = OrNull(phase.mask);
                phase.music = OrNull(phase.music);
                phase.ambience = OrNull(phase.ambience);
                phase.scenery = OrNull(phase.scenery);
                phase.boardLightColor = OrNull(phase.boardLightColor);
                phase.cardsLightColor = OrNull(phase.cardsLightColor);
                phase.glowColor = OrNull(phase.glowColor);
                phase.slotColor = OrNull(phase.slotColor);
                phase.changes = phase.changes?.FindAll(a => a != null) ?? new List<BossChange>();
                phase.changes.ForEach(BossChanges.Complete);
            }

            Info.startingCards ??= new BossCards();
            Info.startingCards.queue = ToSlots(Info.startingCards.queue);
            Info.startingCards.opponent = ToSlots(Info.startingCards.opponent);
            Info.startingCards.player = ToSlots(Info.startingCards.player);

            Info.dialogueEvents = Info.dialogueEvents?.Where(a => a != null).ToArray() ?? new DialogueEventStrings[0];
            foreach (DialogueEventStrings lines in Info.dialogueEvents)
            {
                lines.mainLines ??= new string[0];
                lines.repeatLines = lines.repeatLines?.Select(a => a ?? new string[0]).ToArray() ?? new string[0][];
            }
            PickPhase(PickedPhase);
        }

        private static string OrNull(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

        /// <summary>
        /// One name for every slot, which is empty for a free one.
        /// </summary>
        internal static List<string> ToSlots(List<string> cards)
        {
            List<string> slots = (cards ?? new List<string>()).Select(a => a?.Trim() ?? string.Empty).Take(Slots).ToList();
            slots.AddRange(Enumerable.Repeat(string.Empty, Slots - slots.Count));
            return slots;
        }

        #endregion

        #region Changes

        public void PickPhase(int index) => PickedPhase = Mathf.Clamp(index, 0, Info.phases.Count - 1);

        public void SetPhaseCount(int count)
        {
            Change(Refresh.Contents, () =>
            {
                Info.phases = Info.phases.Take(count).ToList();
                while (Info.phases.Count < count)
                {
                    Info.phases.Add(new BossPhase { changes = new List<BossChange>() });
                }
            });
            PickPhase(PickedPhase);
        }

        /// <summary>
        /// How the picked phase looks and sounds, with everything it keeps of the ones before.
        /// </summary>
        public BossPhase GetLook() => GetLook(PickedPhase);

        /// <summary>
        /// The same for any phase. The table of the region if it is before the first one.
        /// </summary>
        public BossPhase GetLook(int phase) => phase < 0 ? new BossPhase() : Info.GetLook(phase);

        public override void RememberInfo()
        {
            string before = Info.ToJSON();
            RememberUndo(() =>
            {
                Info = before.FromJson<BossData>();
                Complete();
            });
        }

        public override string ToValidName(string text) => BossStorage.ToValidName(text);

        public override string CheckNewName(string name) => BossStorage.CheckNewName(name);

        public override void SetName(string name) => Info.name = name;

        /// <returns>What has changed since the last call.</returns>
        public Refresh TakeRefresh()
        {
            Refresh refresh = PendingRefresh;
            PendingRefresh = Refresh.None;
            return refresh;
        }

        #endregion

        #region Lines

        /// <summary>
        /// What the boss says at a moment.
        /// </summary>
        /// <param name="fight">0 for the first fight against the boss, 1 for the next.</param>
        public string[] GetLines(string moment, int fight)
        {
            DialogueEventStrings lines = FindLines(moment);
            return lines == null ? new string[0] : fight == 0 ? lines.mainLines : fight <= lines.repeatLines.Length ? lines.repeatLines[fight - 1] : new string[0];
        }

        /// <summary>
        /// Call it in a change of the document.
        /// </summary>
        public void SetLines(string moment, int fight, string[] texts)
        {
            DialogueEventStrings lines = FindLines(moment);
            if (lines == null)
            {
                lines = new DialogueEventStrings(moment, new string[0], new string[0][]);
                Info.dialogueEvents = Info.dialogueEvents.Append(lines).ToArray();
            }
            if (fight == 0)
            {
                lines.mainLines = texts;
                return;
            }

            // The fights in between go on as they are: they repeat the first one
            List<string[]> later = lines.repeatLines.ToList();
            while (later.Count < fight)
            {
                later.Add(lines.mainLines);
            }
            later[fight - 1] = texts;
            while (later.Count > 0 && later.Last().Length == 0)
            {
                later.RemoveAt(later.Count - 1);
            }
            lines.repeatLines = later.ToArray();
        }

        /// <summary>How many fights have lines of their own.</summary>
        public int CountFights() => 1 + Info.dialogueEvents.Select(a => a.repeatLines.Length).DefaultIfEmpty(0).Max();

        private DialogueEventStrings FindLines(string moment) => Info.dialogueEvents.FirstOrDefault(a => a.eventName == moment);

        #endregion

        #region Files

        /// <summary>
        /// Takes over a picture or a sound. It is copied next to the boss when that is saved.
        /// </summary>
        /// <returns>What the file of the boss calls it.</returns>
        public string AddFile(string path)
        {
            string start = Names.WithPrefix(Path.GetFileNameWithoutExtension(path), Plugin.ModPrefix);
            string extension = Path.GetExtension(path).ToLowerInvariant();
            string file = start + extension;
            for (int i = 2; IsTaken(file, path); i++)
            {
                file = start + i + extension;
            }
            files[file] = path;
            return file;
        }

        /// <summary>
        /// Where a picture or sound of the boss is now. The name itself if it is not a file of the boss.
        /// </summary>
        public string GetPath(string file) => file != null && files.TryGetValue(file, out string path) ? path : file;

        /// <summary>
        /// Another file of this boss or of another one has the name. The same file once more can keep it.
        /// </summary>
        private bool IsTaken(string file, string path)
        {
            string other = files.TryGetValue(file, out string known) ? known : Path.Combine(BossStorage.Folder, file);
            return File.Exists(other) && !EditorStorage.IsSameFile(other, path) && !File.ReadAllBytes(other).SequenceEqual(File.ReadAllBytes(path));
        }

        private IEnumerable<string> GetUsedFiles()
        {
            return Info.mapIcon.Concat(Info.phases.SelectMany(a => new[] { a.music, a.ambience })).Where(a => a != null).Distinct();
        }

        #endregion

        #region Saving

        public override void Save()
        {
            foreach (string file in Write(BossStorage.Folder))
            {
                files[file] = Path.Combine(BossStorage.Folder, file);
            }
            FilePath = BossStorage.GetFilePath(Name);
            Source = null;
            HasUnsavedChanges = false;
            Register(FilePath);
        }

        /// <summary>
        /// Puts the boss in the game as it is now, without saving it. The file is the one that saving would write, so the test is of what players get.
        /// </summary>
        public Opponent.Type RegisterForTest()
        {
            if (Directory.Exists(BossStorage.TestFolder))
            {
                Directory.Delete(BossStorage.TestFolder, true);
            }
            Write(BossStorage.TestFolder);
            return Register(BossStorage.GetFilePath(BossStorage.TestFolder, Name));
        }

        /// <summary>
        /// Puts the saved boss back in the game, or takes it out if there is none.
        /// </summary>
        public void UnregisterTest()
        {
            if (BossStorage.IsOwnBoss(Name))
            {
                Register(BossStorage.GetFilePath(Name));
            }
            else
            {
                BossData.Unregister(Name);
            }
        }

        private static Opponent.Type Register(string path) => BossData.Register(BossData.FromFile(path), Path.GetDirectoryName(path));

        /// <returns>The pictures and sounds that are in the folder now.</returns>
        private List<string> Write(string folder)
        {
            Directory.CreateDirectory(folder);
            List<string> written = new List<string>();
            foreach (string file in GetUsedFiles())
            {
                string target = Path.Combine(folder, file);
                if (files.TryGetValue(file, out string source) && File.Exists(source))
                {
                    if (!EditorStorage.IsSameFile(source, target))
                    {
                        File.Copy(source, target, true);
                    }
                    written.Add(file);
                }
            }
            File.WriteAllText(BossStorage.GetFilePath(folder, Name), WithoutBlanks().ToJSON());
            return written;
        }

        /// <summary>
        /// A copy without the empty lists that are only there to be filled in.
        /// </summary>
        private BossData WithoutBlanks()
        {
            BossData info = Info.ToJSON().FromJson<BossData>();
            info.mapIcon = info.mapIcon?.Count > 0 ? info.mapIcon : null;
            foreach (BossPhase phase in info.phases)
            {
                phase.changes = phase.changes?.Count > 0 ? phase.changes : null;
                phase.changes?.ForEach(BossChanges.RemoveUnused);
            }

            BossCards cards = info.startingCards;
            cards.queue = HasCards(cards.queue) ? cards.queue : null;
            cards.opponent = HasCards(cards.opponent) ? cards.opponent : null;
            cards.player = HasCards(cards.player) ? cards.player : null;
            info.startingCards = cards.queue == null && cards.opponent == null && cards.player == null ? null : cards;

            DialogueEventStrings[] lines = info.dialogueEvents?.Where(a => a.mainLines?.Length > 0 || a.repeatLines?.Length > 0).ToArray();
            info.dialogueEvents = lines?.Length > 0 ? lines : null;
            return info;
        }

        private static bool HasCards(List<string> slots) => slots != null && slots.Exists(a => !string.IsNullOrEmpty(a));

        #endregion
    }
}
