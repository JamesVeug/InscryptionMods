using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.TalkingCards.Create;
using InscryptionEditorMod.Drawing;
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
        private const string IconName = "icon";
        private const string PropName = "prop";

        /// <summary>From left to right it is the first of these that is free, seen from the middle of the table.</summary>
        private static readonly float[] UsualPlaces = { -4f, 4f, -8f, 8f };

        /// <summary>From this width on a prop is meant to go around the table.</summary>
        private const float WideProp = 9f;

        private const float CopyDistance = 2f;

        // Sounds that come with the boss: the name in its file, and where the file is now. Nothing is taken out, so undo finds it again
        private readonly Dictionary<string, string> files = new Dictionary<string, string>();

        // The pictures of the icon on the map and of the props, by what the boss calls them. They get the names of their files on saving
        private Dictionary<string, EditorPicture> pictures = new Dictionary<string, EditorPicture>();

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
                BossDocument own = new BossDocument(OldProps.Convert(BossData.FromFile(path), path, out bool converted)) { FilePath = path, HasUnsavedChanges = converted };
                own.FindFiles(BossStorage.Folder);
                own.LoadPictures(BossStorage.Folder);
                return own;
            }

            BossData template = BossTemplates.Create(id);
            BossData original = template ?? BossCatalog.GetLoaded().First(a => a.name == id);
            string directory = template == null ? BossData.GetDirectory(BossCatalog.FindType(id).Value) : null;

            BossData info = original.ToJSON().FromJson<BossData>();
            info.name = copyName ?? BossStorage.GetFreeName(Names.WithoutGuid(id));
            BossDocument copy = new BossDocument(info) { Source = BossCatalog.GetName(id) };
            copy.FindFiles(directory);
            copy.LoadPictures(directory);
            return copy;
        }

        /// <summary>
        /// Finds the sounds that the file names. One that is missing stays as it is.
        /// </summary>
        private void FindFiles(string directory)
        {
            foreach (string file in GetSounds().Where(a => directory != null))
            {
                string path = Path.Combine(directory, file);
                if (File.Exists(path))
                {
                    files[file] = path;
                }
            }
        }

        /// <summary>
        /// Loads the pictures that the file names, as they are. One that is missing keeps its name.
        /// </summary>
        private void LoadPictures(string directory)
        {
            List<string> icons = Info.mapIcon;
            Info.mapIcon = new List<string>();
            foreach (string file in icons)
            {
                Info.mapIcon.Add(LoadPicture(directory, file, GetFreePictureName(IconName)) ?? file);
            }

            // Props with the same picture keep sharing it, or a later phase would not know which ones stay where they are
            Dictionary<string, string> names = new Dictionary<string, string>();
            foreach (BossProp prop in GetAllProps().Where(a => a.image != null))
            {
                if (!names.TryGetValue(prop.image, out string name))
                {
                    names[prop.image] = name = LoadPicture(directory, prop.image, GetFreePictureName(PropName)) ?? prop.image;
                }
                prop.image = name;
            }
        }

        /// <returns>The name it has here, or null if there is no such picture.</returns>
        private string LoadPicture(string directory, string file, string name)
        {
            string path = directory == null ? null : Path.Combine(directory, file);
            EditorPicture picture = File.Exists(path) ? EditorPicture.Load(path) : null;
            if (picture == null)
            {
                Plugin.Log.LogWarning($"Could not load picture {file} of boss {Name}");
                return null;
            }
            pictures[name] = picture;
            return name;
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
                phase.props = phase.props?.FindAll(a => a != null);
                phase.props?.ForEach(Complete);
                phase.boardLightColor = OrNull(phase.boardLightColor);
                phase.cardsLightColor = OrNull(phase.cardsLightColor);
                phase.glowColor = OrNull(phase.glowColor);
                phase.slotColor = OrNull(phase.slotColor);
                phase.changes = phase.changes?.FindAll(a => a != null) ?? new List<BossChange>();
                phase.changes.ForEach(BossChanges.Complete);
            }

            Info.phases[0].props ??= new List<BossProp>();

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

        private static void Complete(BossProp prop)
        {
            prop.image = OrNull(prop.image);
            prop.position ??= Vector3.zero;
            prop.rotation ??= Vector3.zero;
            prop.height ??= BossProp.DefaultHeight;
            prop.from = BossData.Parse<BossProp.Side>(prop.from).ToString();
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

        protected override Action TakeSnapshot()
        {
            string before = Info.ToJSON();
            Dictionary<string, EditorPicture> picturesBefore = new Dictionary<string, EditorPicture>(pictures);
            return () =>
            {
                Info = before.FromJson<BossData>();
                pictures = picturesBefore;
                Complete();
            };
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
        /// <param name="fight">Up to one more than has lines.</param>
        /// <param name="texts">Without any, the lines of the fights after it move up. The game skips a fight without lines too.</param>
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

            List<string[]> later = lines.repeatLines.ToList();
            if (fight <= later.Count)
            {
                later[fight - 1] = texts;
            }
            else
            {
                later.Add(texts);
            }
            lines.repeatLines = later.Where(a => a.Length > 0).ToArray();
        }

        /// <summary>How many times after the first fight have lines of their own at this moment.</summary>
        public int CountLaterFights(string moment) => FindLines(moment)?.repeatLines.Length ?? 0;

        private DialogueEventStrings FindLines(string moment) => Info.dialogueEvents.FirstOrDefault(a => a.eventName == moment);

        #endregion

        #region Pictures

        /// <summary>
        /// A picture of the icon or of a prop.
        /// </summary>
        /// <param name="name">As the boss calls it.</param>
        /// <returns>Null if there is none, also for one that is missing.</returns>
        public EditorPicture GetPicture(string name) => name != null && pictures.TryGetValue(name, out EditorPicture picture) ? picture : null;

        /// <summary>
        /// Puts one more picture in the icon on the map.
        /// </summary>
        /// <param name="index">Before which one it comes. Null for the last.</param>
        public void AddIcon(EditorPicture picture, int? index = null)
        {
            Change(Refresh.Contents, () =>
            {
                Info.mapIcon.Insert(index ?? Info.mapIcon.Count, AddPicture(IconName, picture));
            });
        }

        /// <param name="index">One more than there are adds one.</param>
        /// <param name="picture">Null for an empty one.</param>
        public void SetIcon(int index, EditorPicture picture)
        {
            if (index >= Info.mapIcon.Count)
            {
                if (picture != null)
                {
                    AddIcon(picture);
                }
                return;
            }
            picture ??= BossIcon.CreateEmpty();
            Change(Refresh.Contents, () => pictures[Info.mapIcon[index]] = picture);
        }

        public void RemoveIcon(int index) => Change(Refresh.Contents, () => Info.mapIcon.RemoveAt(index));

        /// <summary>
        /// Another icon instead of the one there is.
        /// </summary>
        /// <param name="newPictures">None for the usual icon.</param>
        public void SetIcons(IEnumerable<EditorPicture> newPictures)
        {
            Change(Refresh.Contents, () =>
            {
                Info.mapIcon = new List<string>();
                foreach (EditorPicture picture in newPictures)
                {
                    Info.mapIcon.Add(AddPicture(IconName, picture));
                }
            });
        }

        /// <summary>
        /// There is something to see in its icon. An empty one would make the boss invisible on the map, so it counts as none.
        /// </summary>
        public bool HasIcon() => Info.mapIcon.Exists(a => GetPicture(a)?.Texture.GetPixels32().Any(b => b.a > 0) ?? true);


        /// <summary>
        /// Takes over a picture. Call it in a change of the document.
        /// </summary>
        /// <returns>What the boss calls it.</returns>
        private string AddPicture(string start, EditorPicture picture)
        {
            string name = GetFreePictureName(start);
            pictures[name] = picture;
            return name;
        }

        private string GetFreePictureName(string start)
        {
            int number = 1;
            while (pictures.ContainsKey(start + number) || Info.mapIcon.Contains(start + number))
            {
                number++;
            }
            return start + number;
        }

        /// <summary>
        /// Loads the pictures again that another program has saved.
        /// </summary>
        /// <returns>Whether there was one.</returns>
        public bool ReloadChanged()
        {
            bool changed = false;
            foreach (string name in pictures.Keys.ToList())
            {
                EditorPicture picture = pictures[name].Reload(a => name.StartsWith(PropName) ? PropPicture.Load(a) : BossIcon.Load(a));
                changed |= picture != pictures[name];
                pictures[name] = picture;
            }
            return changed;
        }

        #endregion

        #region Props

        /// <summary>
        /// The props of the picked phase, also if it keeps those of a phase before.
        /// </summary>
        public List<BossProp> GetProps() => GetLook().props;

        /// <summary>The picked phase has a list of its own, which can be empty.</summary>
        public bool HasOwnProps => Phase.props != null;

        /// <summary>
        /// Lets a later phase go on with the props of the one before, or begin with a copy of them.
        /// </summary>
        public void SetOwnProps(bool own) => Change(Refresh.Look, () => Phase.props = own ? CopyProps() : null);

        /// <summary>
        /// Changes the list of the picked phase, which gets one of its own if it had none.
        /// </summary>
        public void ChangeProps(Action<List<BossProp>> change)
        {
            Change(Refresh.Look, () =>
            {
                Phase.props ??= CopyProps();
                change(Phase.props);
            });
        }

        /// <param name="index">Before which one it comes. Null for the last.</param>
        public void AddProp(EditorPicture picture, int? index = null)
        {
            ChangeProps(props => props.Insert(index ?? props.Count, CreateProp(AddPicture(PropName, picture), picture.Texture, props)));
        }

        /// <summary>
        /// Puts the same prop next to it. They share their picture until one of them is drawn on.
        /// </summary>
        public void CopyProp(int index)
        {
            ChangeProps(props =>
            {
                BossProp copy = Copy(props[index]);
                copy.position.x += CopyDistance;
                props.Insert(index + 1, copy);
            });
        }

        public void RemoveProp(int index) => ChangeProps(props => props.RemoveAt(index));

        public EditorPicture GetPropPicture(int index)
        {
            List<BossProp> props = GetProps();
            return index < props.Count ? GetPicture(props[index].image) : null;
        }

        /// <summary>
        /// Only for this prop, also if others have the same picture.
        /// </summary>
        /// <param name="index">One more than there are adds one.</param>
        /// <param name="picture">Null for an empty one.</param>
        /// <param name="height">How high the prop is now, if that changes.</param>
        public void SetPropPicture(int index, EditorPicture picture, float? height = null)
        {
            if (index >= GetProps().Count)
            {
                if (picture != null)
                {
                    AddProp(picture);
                }
                return;
            }
            picture ??= PropPicture.CreateEmpty(PropPicture.GetSheetSize(GetPropPicture(index)?.Texture));
            ChangeProps(props =>
            {
                BossProp prop = props[index];
                bool shared = GetAllProps().Count(a => a.image == prop.image) > 1;
                if (shared || GetPicture(prop.image) == null)
                {
                    prop.image = AddPicture(PropName, picture);
                }
                else
                {
                    pictures[prop.image] = picture;
                }
                prop.height = height ?? prop.height;
            });
        }

        /// <summary>
        /// Gives a prop another picture, for one that is not in the list of the picked phase. Call it in a change of the document.
        /// </summary>
        public void TakePicture(BossProp prop, EditorPicture picture) => prop.image = AddPicture(PropName, picture);

        private IEnumerable<BossProp> GetAllProps() => Info.phases.Where(a => a.props != null).SelectMany(a => a.props);

        /// <summary>
        /// At the first place that is still free. A wide picture goes in the middle, as wide as the player can see.
        /// </summary>
        private static BossProp CreateProp(string image, Texture2D picture, List<BossProp> others)
        {
            float shape = picture.width / (float)picture.height;
            bool wide = BossProp.DefaultHeight * shape > WideProp;
            float x = wide ? 0f : UsualPlaces.FirstOrDefault(a => !others.Exists(b => Mathf.Abs(b.position.x - a) < 1f));
            return new BossProp
            {
                image = image,
                position = new Vector3(x, 0f, 0f),
                rotation = Vector3.zero,
                height = wide ? Mathf.Min(BossTable.VisibleHeight, BossTable.VisibleWidth / shape) : BossProp.DefaultHeight,
                from = nameof(BossProp.Side.Below)
            };
        }

        private List<BossProp> CopyProps() => GetLook().props.ConvertAll(Copy);

        internal static BossProp Copy(BossProp prop)
        {
            return new BossProp { image = prop.image, position = (Vector3)prop.position, rotation = (Vector3)prop.rotation, height = prop.height, from = prop.from };
        }

        #endregion

        #region Files

        /// <summary>
        /// Takes over a sound. It is copied next to the boss when that is saved.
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
        /// Where a sound of the boss is now. The name itself if it is not a file of the boss.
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

        private IEnumerable<string> GetSounds() => Info.phases.SelectMany(a => new[] { a.music, a.ambience }).Where(a => a != null).Distinct();

        #endregion

        #region Saving

        public override void Save()
        {
            foreach (string file in Write(BossStorage.Folder))
            {
                files[file] = Path.Combine(BossStorage.Folder, file);
            }
            ForgetUnused();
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

        /// <summary>
        /// Lets go of pictures that nothing names anymore. Undo has its own list of them.
        /// </summary>
        private void ForgetUnused()
        {
            HashSet<string> used = new HashSet<string>(Info.mapIcon.Concat(GetAllProps().Select(a => a.image)));
            pictures = pictures.Where(a => used.Contains(a.Key)).ToDictionary(a => a.Key, a => a.Value);
        }

        /// <returns>The sounds that are in the folder now.</returns>
        private List<string> Write(string folder)
        {
            Directory.CreateDirectory(folder);
            List<string> written = new List<string>();
            foreach (string file in GetSounds())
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

            int number = 0;
            BossData info = WithoutBlanks();
            info.mapIcon = !HasIcon() ? null : info.mapIcon.Select((a, i) => WritePicture(folder, a, $"icon{i + 1}")).ToList();
            foreach (IGrouping<string, BossProp> props in info.phases.Where(a => a.props != null).SelectMany(a => a.props).Where(a => a.image != null).GroupBy(a => a.image).ToList())
            {
                string file = WritePicture(folder, props.Key, $"prop{++number}");
                props.ToList().ForEach(a => a.image = file);
            }
            File.WriteAllText(BossStorage.GetFilePath(folder, Name), info.ToJSON());
            return written;
        }

        /// <param name="name">As the boss calls it.</param>
        /// <param name="id">For the name of its file.</param>
        /// <returns>What the file of the boss calls it. The name itself if it is not a picture that is here.</returns>
        private string WritePicture(string folder, string name, string id)
        {
            EditorPicture picture = GetPicture(name);
            if (picture == null)
            {
                return name;
            }
            string file = $"{Name}_{id}.png";
            picture.Save(Path.Combine(folder, file));
            return file;
        }

        /// <summary>
        /// A copy without the empty lists that are only there to be filled in.
        /// </summary>
        private BossData WithoutBlanks()
        {
            BossData info = Info.ToJSON().FromJson<BossData>();
            info.mapIcon = info.mapIcon?.Count > 0 ? info.mapIcon : null;
            info.phases[0].props = info.phases[0].props?.Count > 0 ? info.phases[0].props : null;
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
