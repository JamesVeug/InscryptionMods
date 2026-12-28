using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;
using JLPlugin.V2.Data;
using TinyJson;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Tribes
{
    /// <summary>
    /// The tribe that is being edited, in the same form as the file it is saved to.
    /// Cards know it by its GUID and name, so those stay the same once it is saved. What players and other mods read can always change.
    /// </summary>
    public class TribeDocument : EditorDocument
    {
        public const string BlankTitle = "My Tribe";

        /// <summary>The sizes that the game's own pictures have.</summary>
        public static readonly Vector2Int IconSize = new Vector2Int(109, 149);
        public static readonly Vector2Int BackSize = new Vector2Int(125, 190);

        /// <summary>Where the animals of the game are on their icons, from the upper left corner. Left of it is the edge of the card, which covers and cuts off what is there.</summary>
        public static readonly RectInt IconArea = new RectInt(18, 4, 88, 142);

        private Texture2D backFromIcon;
        private EditorPicture backIcon;

        /// <summary>The cards that had the tribe when this was last compared with their files.</summary>
        private List<string> knownCards = new List<string>();

        public TribeList.TribeInfo Info { get; private set; }

        public override string Name => TribeStorage.GetId(Info.guid, Info.name);
        public override object Values => Info;

        /// <summary>What lies on every card of the tribe, or null.</summary>
        public EditorPicture Icon { get; private set; }

        /// <summary>It does not fit on a card and on the back as those of the game do.</summary>
        public bool IsIconTooWide => Icon != null && TribeBack.GetInk(Icon.Texture).width > IconArea.width;

        /// <summary>The back of the card that stands for the tribe in a choice. Null for one that is made from the icon, also after another icon.</summary>
        public EditorPicture Back { get; private set; }

        /// <summary>The player's own cards that have the tribe. Their files change when the tribe is saved.</summary>
        public List<string> Cards { get; private set; } = new List<string>();

        /// <summary>What it is tried with. It is not saved.</summary>
        public TribeTest TribeTest { get; } = new TribeTest();

        /// <summary>The tribe has been saved, so there can be cards and runs that know it.</summary>
        public bool HasFixedName => FilePath != null;

        private TribeDocument(TribeList.TribeInfo info)
        {
            Info = info;
            Complete(info);
        }

        #region Opening

        public static TribeDocument CreateBlank(string id)
        {
            string name = id ?? TribeStorage.GetFreeId(BlankTitle, Plugin.ModPrefix);
            return new TribeDocument(new TribeList.TribeInfo
            {
                guid = Plugin.ModPrefix,
                name = GetShortName(name, Plugin.ModPrefix),
                displayedName = id == null ? BlankTitle : Names.Spaced(GetShortName(name, Plugin.ModPrefix)),
                appearInTribeChoices = true,
                appearInTotemChoices = true
            });
        }

        /// <summary>
        /// One of the player's own tribes to continue with, or a copy of any other tribe.
        /// </summary>
        /// <param name="copyId">The id for a copy. Null picks one.</param>
        public static TribeDocument Open(string id, string copyId = null)
        {
            if (TribeStorage.IsOwnTribe(id) && copyId == null)
            {
                return FromFile(id);
            }

            Tribe tribe = ImportExportUtils.ParseEnum<Tribe>(id);
            TribeInfo modded = TribeManager.AllModdedTribes.FirstOrDefault(a => a.tribe == tribe);
            TribeList.TribeInfo info = TribeList.FromTribe(tribe);
            info.guid = Plugin.ModPrefix;
            info.name = GetShortName(copyId ?? TribeStorage.GetFreeId(info.name, Plugin.ModPrefix), Plugin.ModPrefix);

            Sprite icon = KindTexts.GetIcon(tribe, modded != null);
            Texture back = modded != null ? modded.cardback : ResourceBank.Get<Texture>("Art/Cards/RewardBacks/card_rewardback_" + tribe.ToString().ToLowerInvariant());
            return new TribeDocument(info)
            {
                Source = id,
                Icon = icon == null ? null : new EditorPicture(Pictures.Copy(icon)),
                Back = back == null ? null : new EditorPicture(Pictures.Copy(back))
            };
        }

        private static TribeDocument FromFile(string id)
        {
            string path = TribeStorage.GetFilePath(id);
            TribeList.TribeInfo[] tribes = TribeList.FromFile(path)?.tribes;
            if (tribes?.Length != 1)
            {
                // Saving would lose the others
                throw new InvalidDataException("the editor only opens files with one tribe");
            }

            TribeDocument document = new TribeDocument(tribes[0])
            {
                FilePath = path,
                Icon = LoadPicture(tribes[0].tribeIcon),
                Back = LoadPicture(tribes[0].choiceCardBackTexture)
            };
            if (document.Back != null && document.Icon != null && TribeBack.IsSame(document.Back.Texture, document.GetBackFromIcon()))
            {
                document.Back = null;
                document.Info.choiceCardBackTexture = null;
            }
            document.UpdateCards();
            return document;
        }

        private static EditorPicture LoadPicture(string file)
        {
            if (string.IsNullOrEmpty(file))
            {
                return null;
            }

            string path = Path.Combine(TribeStorage.Folder, file);
            EditorPicture picture = File.Exists(path) ? EditorPicture.Load(path) : null;
            if (picture == null)
            {
                Plugin.Log.LogWarning($"Could not load picture {file}");
            }
            return picture;
        }

        /// <summary>
        /// A file can leave out anything.
        /// </summary>
        private static void Complete(TribeList.TribeInfo info)
        {
            info.displayedName = string.IsNullOrEmpty(info.displayedName) ? info.name : info.displayedName;
            info.description ??= string.Empty;
            info.appearInTotemChoices ??= info.appearInTribeChoices;
        }

        private static string GetShortName(string id, string prefix) => id.Substring(prefix.Length + 1);

        #endregion

        #region Changes

        /// <summary>
        /// The pictures and the cards count as part of the values, so one undo takes back all of them.
        /// </summary>
        public override void RememberInfo()
        {
            string before = JSONParser.ToJSON(Info);
            EditorPicture icon = Icon;
            EditorPicture back = Back;
            List<string> cards = Cards.ToList();
            RememberUndo(() =>
            {
                // A name that has been saved in the meantime stays
                (string guid, string name) = (Info.guid, Info.name);
                Info = before.FromJson<TribeList.TribeInfo>();
                Complete(Info);
                if (HasFixedName)
                {
                    (Info.guid, Info.name) = (guid, name);
                }
                Icon = icon;
                Back = back;
                Cards = cards;
            });
        }

        /// <param name="picture">Null for none.</param>
        public void SetIcon(EditorPicture picture)
        {
            Change(Refresh.Everything, () =>
            {
                Icon = picture;
                Info.tribeIcon = null;
            });
        }

        /// <param name="picture">Null for one that is made from the icon.</param>
        public void SetBack(EditorPicture picture)
        {
            Change(Refresh.Everything, () =>
            {
                Back = picture;
                Info.choiceCardBackTexture = null;
            });
        }

        /// <summary>
        /// Goes on with the back that would be made from the icon, to draw on it.
        /// </summary>
        public void SetBackFromIcon() => SetBack(new EditorPicture(Pictures.Copy(GetBackFromIcon())) { Drawn = true });

        /// <summary>
        /// Changes what players read. Until the tribe is saved its id goes along with that.
        /// </summary>
        public void SetTitle(string title)
        {
            Change(Refresh.Contents, () =>
            {
                Info.displayedName = title;
                string id = ToValidName(title);
                if (!HasFixedName && CheckNewName(id) == null)
                {
                    SetName(id);
                }
            });
        }

        /// <summary>
        /// Takes over what the menu for cards has changed. What was changed here and is not saved yet stays.
        /// </summary>
        public void UpdateCards()
        {
            if (HasFixedName)
            {
                List<string> now = OwnCards.GetWithTribe(Name);
                Cards = now.Except(knownCards.Except(Cards)).Union(Cards.Except(knownCards)).ToList();
                knownCards = now;
            }
        }

        public override string Rename(string text)
        {
            return HasFixedName && ToValidName(text) != Name
                ? $"Cards know this tribe as {Name}, so that stays. Change the name that players see instead"
                : base.Rename(text);
        }

        public override string ToValidName(string text) => TribeStorage.ToValidId(text, Info.guid);

        public override string CheckNewName(string name) => TribeStorage.CheckNewId(name, Info.guid);

        public override void SetName(string name) => Info.name = GetShortName(name, Info.guid);

        /// <summary>
        /// Loads pictures again that were saved in a paint program.
        /// </summary>
        /// <returns>Whether there was one.</returns>
        public bool ReloadChanged()
        {
            EditorPicture icon = Icon?.Reload(a => EditorPicture.Load(a, IconSize));
            EditorPicture back = Back?.Reload(a => EditorPicture.Load(a, BackSize));
            bool changed = icon != Icon || back != Back;
            Icon = icon;
            Back = back;
            return changed;
        }

        #endregion

        /// <summary>
        /// What has changed since the last time this was asked.
        /// </summary>
        public Refresh TakeRefresh()
        {
            Refresh refresh = PendingRefresh;
            PendingRefresh = Refresh.None;
            return refresh;
        }

        /// <summary>
        /// The back that the game shows in a choice.
        /// </summary>
        public Texture GetShownBack() => Back != null ? Back.Texture : GetBackFromIcon();

        /// <summary>
        /// The back that is saved when there is no other.
        /// </summary>
        public Texture2D GetBackFromIcon()
        {
            if (backFromIcon == null || backIcon != Icon)
            {
                Object.Destroy(backFromIcon);
                backFromIcon = TribeBack.Create(Icon?.Texture);
                backIcon = Icon;
            }
            return backFromIcon;
        }

        #region Saving

        public override void Save()
        {
            TribeList.TribeInfo saved = WriteTo(TribeStorage.Folder);
            Info.tribeIcon = saved.tribeIcon;
            Info.choiceCardBackTexture = Back == null ? Info.choiceCardBackTexture : saved.choiceCardBackTexture;
            FilePath = TribeStorage.GetFilePath(Name);
            Source = null;
            TribeList.Register(saved, TribeStorage.Folder);

            UpdateCards();
            OwnCards.ChangeTribe(Name, Cards.Except(knownCards), knownCards.Except(Cards));
            knownCards = Cards.ToList();
            HasUnsavedChanges = false;
        }

        /// <summary>
        /// Puts the tribe in the game as it is now, without saving it. The files are the ones that saving would write, so the test is of what players get.
        /// </summary>
        public Tribe RegisterForTest()
        {
            if (Directory.Exists(CardStorage.TestFolder))
            {
                Directory.Delete(CardStorage.TestFolder, true);
            }
            WriteTo(CardStorage.TestFolder);
            return Register(CardStorage.TestFolder);
        }

        /// <summary>
        /// Puts the saved tribe back in the game, or takes the tribe out if there is none.
        /// </summary>
        public void UnregisterTest()
        {
            if (TribeStorage.IsOwnTribe(Name))
            {
                Register(TribeStorage.Folder);
            }
            else
            {
                TribeManager.Remove(ImportExportUtils.ParseEnum<Tribe>(Name));
            }
        }

        private Tribe Register(string folder) => TribeList.Register(TribeList.FromFile(TribeStorage.GetFilePath(folder, Name)).tribes[0], folder);

        /// <returns>What is in the file.</returns>
        private TribeList.TribeInfo WriteTo(string folder)
        {
            Directory.CreateDirectory(folder);
            TribeList.TribeInfo info = JSONParser.ToJSON(Info).FromJson<TribeList.TribeInfo>();
            Complete(info);
            info.tribeIcon = WritePicture(folder, "icon", Icon) ?? info.tribeIcon;
            info.choiceCardBackTexture = (Back == null ? WriteBackFromIcon(folder) : WritePicture(folder, "back", Back)) ?? info.choiceCardBackTexture;
            File.WriteAllText(TribeStorage.GetFilePath(folder, Name), new TribeList { tribes = new[] { info } }.ToJSON());
            return info;
        }

        /// <returns>Null for a tribe without an icon, and to keep the name of a file that is missing.</returns>
        private string WriteBackFromIcon(string folder)
        {
            if (Icon == null || !string.IsNullOrEmpty(Info.choiceCardBackTexture))
            {
                return null;
            }

            // Not the one that is on the table, because a picture of the editor does not repeat
            EditorPicture back = new EditorPicture(TribeBack.Create(Icon.Texture));
            string file = WritePicture(folder, "back", back);
            Object.Destroy(back.Texture);
            return file;
        }

        private string WritePicture(string folder, string id, EditorPicture picture)
        {
            if (picture == null)
            {
                return null;
            }
            string file = $"{Name}_{id}.png";
            picture.Save(Path.Combine(folder, file));
            return file;
        }

        #endregion
    }
}
