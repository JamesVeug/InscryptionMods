using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using JLPlugin.Data;
using JLPlugin.V2.Data;
using UnityEngine;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// What JSONLoader makes of the file.
    /// </summary>
    internal enum SigilKind
    {
        Sigil,

        /// <summary>A special ability: it works, but the card does not show it.</summary>
        Hidden,

        /// <summary>A symbol in the place of the power or the health, like that of the ants.</summary>
        Number
    }

    /// <summary>
    /// The sigil that is being edited.
    /// </summary>
    internal class SigilDocument : EffectDocument
    {
        private const string Behaviours = "abilityBehaviour";
        private const string BlankName = "My Sigil";
        private const string BlankDescription = "Does nothing yet for [creature].";
        private const string Texture = "texture";
        private const string PixelTexture = "pixelTexture";

        /// <summary>Of the icon on a card and in the rulebook.</summary>
        public static readonly Vector2Int IconSize = new Vector2Int(49, 49);

        private static readonly Vector2Int UsualPixelSize = new Vector2Int(17, 17);
        private static readonly Vector2Int ButtonPixelSize = new Vector2Int(22, 10);

        /// <summary>The sigil that is in the game for the table or a test, or null. The same for all documents, because only one is open.</summary>
        private static (string Guid, string Name)? registered;

        public override EffectOwner Owner => EffectOwner.Sigil;

        public override string Folder => SigilStorage.Folder;

        /// <summary>Null if there is none, or if its file is missing.</summary>
        public EditorPicture Icon { get; private set; }

        /// <summary>For Act 2.</summary>
        public EditorPicture PixelIcon { get; private set; }

        public string Guid => EffectFiles.ToGuid(Tree.GetText("GUID"));

        /// <summary>The name in the rulebook.</summary>
        public string EnglishName => Tree.GetText("name") ?? string.Empty;

        /// <summary>What cards call it in their files.</summary>
        public override string Name => SigilStorage.ToId(Guid, EnglishName);

        public SigilKind Kind => Tree.GetFlag("isSpecialAbility") == true ? SigilKind.Hidden : Tree.GetFlag("isPowerStat") == true ? SigilKind.Number : SigilKind.Sigil;

        /// <summary>It is a button that the player clicks.</summary>
        public bool IsButton => GetBehaviours().Exists(a => EffectTriggers.GetTriggerType(a) == EffectTriggers.Activate);

        public Vector2Int PixelSize => IsButton ? ButtonPixelSize : UsualPixelSize;

        /// <summary>The card that shows the sigil on the table and in tests. It is not saved.</summary>
        public string TestCard { get; private set; } = SigilTestCard.Usual;

        /// <summary>The card across from it in the sandbox. It is not saved.</summary>
        public string OtherCard { get; set; } = SigilTestCard.Usual;

        private SigilDocument(Dictionary<string, object> tree) : base(tree)
        {
        }

        public override IEnumerable<EffectTrigger> GetTriggers() => base.GetTriggers().Where(a => a.Id != EffectTriggers.Number || Kind == SigilKind.Number);

        #region Opening

        public static SigilDocument CreateBlank(string id)
        {
            string guid = Plugin.ModPrefix;
            return new SigilDocument(new Dictionary<string, object>
            {
                ["GUID"] = guid,
                ["name"] = id == null ? SigilStorage.GetFreeName(BlankName, guid) : SigilStorage.ToValidName(id, guid),
                ["description"] = BlankDescription,
                ["metaCategories"] = new List<object> { nameof(AbilityMetaCategory.Part1Rulebook), nameof(AbilityMetaCategory.Part1Modular) },
                ["powerLevel"] = 1,
                ["abilityBehaviour"] = new List<object>()
            });
        }

        /// <summary>
        /// One of the player's own sigils to continue with, or a copy of any other.
        /// </summary>
        /// <param name="copyId">The id for a copy. Null picks one.</param>
        public static SigilDocument Open(string id, string copyId = null)
        {
            EffectFile file = SigilStorage.GetFiles().Find(a => a.Id == id);
            SigilDocument document = file != null ? FromFile(file.Path) : FromGame(id);
            if (file != null && file.IsOwn && copyId == null)
            {
                document.FilePath = file.Path;
                return document;
            }

            string guid = Plugin.ModPrefix;
            document.Source = id;
            document.Tree.Set("GUID", guid);
            document.Tree.Set("name", copyId != null ? SigilStorage.ToValidName(copyId, guid) : SigilStorage.GetFreeName(document.EnglishName, guid));
            return document;
        }

        private static SigilDocument FromFile(string path)
        {
            string folder = Path.GetDirectoryName(path);
            Dictionary<string, object> tree = EffectFiles.Read(path);
            EffectWorkarounds.Remove(tree, EffectOwner.Sigil);
            SigilDocument document = new SigilDocument(tree);
            document.Icon = document.LoadPicture(document.Tree, Texture, folder);
            document.PixelIcon = ToLoadableSize(document.LoadPicture(document.Tree, PixelTexture, folder));
            document.FindActionPictures(folder);
            return document;
        }

        /// <summary>
        /// JSONLoader does not load a sigil with a smaller icon than this for Act 2, so the editor could not show it either.
        /// </summary>
        private static EditorPicture ToLoadableSize(EditorPicture picture)
        {
            if (picture == null)
            {
                return null;
            }
            // The API goes by the width too
            Vector2Int size = picture.Texture.width == ButtonPixelSize.x ? ButtonPixelSize : UsualPixelSize;
            bool isLargeEnough = picture.Texture.width >= size.x && picture.Texture.height >= size.y;
            return isLargeEnough ? picture : new EditorPicture(EditorPicture.Pad(EditorPicture.Fit(picture.Texture, size.x, size.y), size));
        }

        /// <summary>
        /// A sigil that is made in code, by the game or by a mod. Only what it looks like can be copied.
        /// </summary>
        private static SigilDocument FromGame(string id)
        {
            AbilityManager.FullAbility ability = AbilityManager.AllAbilities.Find(a => Names.OfEnum(a.Id) == id) ?? throw new InvalidOperationException($"There is no sigil {id}");
            AbilityInfo info = ability.Info;
            SigilDocument document = new SigilDocument(new Dictionary<string, object>
            {
                ["GUID"] = Plugin.ModPrefix,
                ["name"] = string.IsNullOrEmpty(info.rulebookName) ? Names.Spaced(info.name) : info.rulebookName,
                ["description"] = string.IsNullOrEmpty(ability.BaseRulebookDescription) ? BlankDescription : ability.BaseRulebookDescription,
                ["metaCategories"] = info.metaCategories.Select(a => (object)Names.OfEnum(a)).ToList(),
                ["powerLevel"] = info.powerLevel,
                ["canStack"] = info.canStack,
                ["opponentUsable"] = info.opponentUsable,
                ["abilityBehaviour"] = new List<object>()
            });
            Texture icon = AbilitiesUtil.LoadAbilityIcon(ability.Id.ToString());
            document.Icon = icon == null ? null : new EditorPicture(Pictures.Copy(icon));
            document.PixelIcon = info.pixelIcon == null ? null : new EditorPicture(Pictures.Copy(info.pixelIcon));
            document.Missing = $"What {document.EnglishName} does is made in code, and a file can't have that. This copy only has its text and its icons. What it does has to be made on the page Effect.";
            return document;
        }

        #endregion

        #region Changes

        protected override Action TakeSnapshot()
        {
            Dictionary<string, object> tree = JsonTree.Copy(Tree);
            EditorPicture icon = Icon;
            EditorPicture pixelIcon = PixelIcon;
            return () =>
            {
                Tree = tree;
                Icon = icon;
                PixelIcon = pixelIcon;
            };
        }

        public void SetKind(SigilKind kind)
        {
            Change(Refresh.Everything, () =>
            {
                Tree.Set("isSpecialAbility", kind == SigilKind.Hidden ? true : (object)null);
                Tree.Set("isPowerStat", kind == SigilKind.Number ? true : (object)null);
                if (kind == SigilKind.Number && Tree.GetFlag("appliesToAttack") != true && Tree.GetFlag("appliesToHealth") != true)
                {
                    Tree.Set("appliesToAttack", true);
                }
            });
        }

        /// <param name="picture">Null for none.</param>
        public void SetIcon(EditorPicture picture)
        {
            Change(Refresh.Everything, () =>
            {
                Icon = picture;
                Tree.Set(Texture, null);
            });
        }

        /// <param name="picture">Null for none.</param>
        public void SetPixelIcon(EditorPicture picture)
        {
            Change(Refresh.Everything, () =>
            {
                PixelIcon = picture;
                Tree.Set(PixelTexture, null);
            });
        }

        public void SetTestCard(string name)
        {
            TestCard = name;
            PendingRefresh |= Refresh.Contents;
        }

        /// <summary>
        /// Loads the icons again that were saved in a paint program.
        /// </summary>
        /// <returns>Whether there was one.</returns>
        public bool ReloadChanged()
        {
            EditorPicture icon = Icon?.Reload(a => EditorPicture.Load(a, IconSize));
            EditorPicture pixelIcon = PixelIcon?.Reload(a => EditorPicture.Load(a, PixelSize));
            bool changed = icon != Icon || pixelIcon != PixelIcon;
            Icon = icon;
            PixelIcon = pixelIcon;
            return changed;
        }

        public override string ToValidName(string text) => SigilStorage.ToId(Guid, SigilStorage.ToValidName(text, Guid));

        public override string CheckNewName(string name) => SigilStorage.CheckNewName(SigilStorage.ToValidName(name, Guid), Guid);

        /// <summary>
        /// Changes the other half of what cards call it.
        /// </summary>
        /// <returns>What is wrong with it, or null.</returns>
        public override string SetGuid(string guid)
        {
            guid = guid.Trim();
            if (guid == Guid)
            {
                return null;
            }
            if (EditorStorage.ToFileName(guid) != guid || guid.Length == 0)
            {
                return "This can only have what the name of a file can have";
            }
            if (SigilStorage.GetFiles().Exists(a => a.Id == SigilStorage.ToId(guid, EnglishName)))
            {
                return $"There is already a sigil {SigilStorage.ToId(guid, EnglishName)}";
            }
            Set("GUID", guid);
            return null;
        }

        public override void SetName(string name) => Tree.Set("name", SigilStorage.ToValidName(name, Guid));

        #endregion

        #region In the game

        /// <summary>
        /// It is only in the game to be shown, so its name is still free if it is not saved.
        /// </summary>
        public static bool IsPreview(string guid, string name) => registered == (guid, name);

        /// <summary>
        /// Puts the sigil in the game as it is now, if it has changed. The file is the one that saving would write.
        /// </summary>
        /// <returns>Whether anything has changed.</returns>
        public bool UpdatePreview()
        {
            if (PendingRefresh == Refresh.None)
            {
                return false;
            }

            PendingRefresh = Refresh.None;
            Register(false);
            return true;
        }

        /// <param name="translated">With the texts in other languages. JSONLoader keeps every one it gets, so they are left out when the sigil changes all the time.</param>
        public void Register(bool translated)
        {
            if (registered != null && registered != (Guid, EnglishName))
            {
                RestoreSaved();
            }

            registered = (Guid, EnglishName);
            Problem = null;
            try
            {
                Dictionary<string, object> tree = JsonTree.Copy(Tree);
                if (!translated)
                {
                    EffectFiles.RemoveTranslations(tree, "name", "description");
                }
                SigilStorage.Register(WriteTo(SigilStorage.TestFolder, tree));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                Problem = e.Message;
            }
        }

        /// <summary>
        /// Puts the saved sigil back in the game, or takes the sigil out if there is none.
        /// </summary>
        public void RestoreSaved()
        {
            if (registered == null)
            {
                return;
            }

            (string guid, string name) = registered.Value;
            registered = null;
            EffectFile own = SigilStorage.FindOwn(SigilStorage.ToId(guid, name));
            if (own != null)
            {
                SigilStorage.Register(own.Path);
            }
            else
            {
                SigilLoading.Unregister(guid, name);
                GameLists.ForgetSigils();
            }
        }

        #endregion

        #region Saving

        public override void Save()
        {
            // A file that the player gave another name keeps it
            bool sameSigil = FilePath != null && File.Exists(FilePath) && SigilStorage.FindOwn(Name)?.Path is string path && EditorStorage.IsSameFile(path, FilePath);
            FilePath = WriteTo(SigilStorage.Folder, Tree, sameSigil ? FilePath : null);
            Source = null;
            Missing = null;
            HasUnsavedChanges = false;

            // From now on this is what the game has
            registered = null;
            SigilStorage.Register(FilePath);
        }

        /// <summary>
        /// Writes the sigil and its pictures. Values in the tree only change where a picture gets a name.
        /// </summary>
        /// <returns>The path of the sigil.</returns>
        private string WriteTo(string folder, Dictionary<string, object> tree, string path = null)
        {
            Directory.CreateDirectory(folder);
            path = path ?? SigilStorage.GetFilePath(folder, Name);
            string start = EditorStorage.ToFileName(Name);
            WritePicture(folder, tree, Texture, Icon, $"{start}_icon.png");
            WritePicture(folder, tree, PixelTexture, PixelIcon, $"{start}_pixel.png");
            WriteActionPictures(folder);

            // Without these JSONLoader takes a random picture and the word "description"
            Dictionary<string, object> written = JsonFile.Fit(tree, typeof(SigilData));
            WriteBlankPicture(folder, written, Texture, IconSize, $"{start}_icon.png");
            WriteBlankPicture(folder, written, PixelTexture, PixelSize, $"{start}_pixel.png");
            written.Set("description", written.GetText("description") ?? string.Empty);
            EffectWorkarounds.Add(written, EffectOwner.Sigil);
            File.WriteAllText(path, JsonTree.Write(written));
            return path;
        }

        #endregion
    }
}
