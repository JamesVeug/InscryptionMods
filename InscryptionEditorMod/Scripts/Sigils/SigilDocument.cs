using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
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
    /// The sigil that is being edited: the file itself, as a tree of values.
    /// JSONLoader's own class is not used for it, because that would lose what it does not know and fill in what was left out.
    /// </summary>
    internal class SigilDocument : EditorDocument
    {
        private const string Behaviours = "abilityBehaviour";
        private const string BlankName = "My Sigil";
        private const string BlankDescription = "Does nothing yet for [creature].";
        private const string Texture = "texture";
        private const string PixelTexture = "pixelTexture";
        private const string Appearance = "changeAppearance";
        private const string InlinePicture = "base64:";

        /// <summary>Of the icon on a card and in the rulebook.</summary>
        public static readonly Vector2Int IconSize = new Vector2Int(49, 49);

        private static readonly Vector2Int UsualPixelSize = new Vector2Int(17, 17);
        private static readonly Vector2Int ButtonPixelSize = new Vector2Int(22, 10);

        /// <summary>Where the pictures are that actions use, by the name they have in the file.</summary>
        private readonly Dictionary<string, string> actionPictures = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>The sigil that is in the game for the table or a test, or null. The same for all documents, because only one is open.</summary>
        private static (string Guid, string Name)? registered;

        /// <summary>Everything in the file. It only changes through <see cref="EditorDocument.Change"/>.</summary>
        public Dictionary<string, object> Tree { get; private set; }

        /// <summary>Null if there is none, or if its file is missing.</summary>
        public EditorPicture Icon { get; private set; }

        /// <summary>For Act 2.</summary>
        public EditorPicture PixelIcon { get; private set; }

        public string Guid => SigilStorage.ToGuid(Tree.GetText("GUID"));

        /// <summary>The name in the rulebook.</summary>
        public string EnglishName => Tree.GetText("name") ?? string.Empty;

        /// <summary>What cards call it in their files.</summary>
        public override string Name => SigilStorage.ToId(Guid, EnglishName);

        public override object Values => Tree;

        public SigilKind Kind => Tree.GetFlag("isSpecialAbility") == true ? SigilKind.Hidden : Tree.GetFlag("isPowerStat") == true ? SigilKind.Number : SigilKind.Sigil;

        /// <summary>It is a button that the player clicks.</summary>
        public bool IsButton => GetBehaviours().Exists(a => GetTriggerType(a) == SigilTriggers.Activate);

        public Vector2Int PixelSize => IsButton ? ButtonPixelSize : UsualPixelSize;

        /// <summary>The card that shows the sigil on the table and in tests. It is not saved.</summary>
        public string TestCard { get; private set; } = SigilTestCard.Usual;

        /// <summary>The card across from it in the sandbox. It is not saved.</summary>
        public string OtherCard { get; set; } = SigilTestCard.Usual;

        /// <summary>What a copy could not take over, to tell the player. Null if nothing is missing.</summary>
        public string Missing { get; private set; }

        /// <summary>Why JSONLoader can't load it as it is now, or null.</summary>
        public string Problem { get; private set; }

        private SigilDocument(Dictionary<string, object> tree)
        {
            Tree = tree;
        }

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
            SigilFile file = SigilStorage.GetFiles().Find(a => a.Id == id);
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
            SigilDocument document = new SigilDocument(SigilStorage.Read(path));
            document.Icon = LoadPicture(document.Tree.GetText(Texture), folder);
            document.PixelIcon = LoadPicture(document.Tree.GetText(PixelTexture), folder);
            foreach (string picture in document.GetActionPictures())
            {
                string found = SigilStorage.FindPicture(picture, folder);
                if (found != null)
                {
                    document.actionPictures[picture] = found;
                }
            }
            return document;
        }

        /// <summary>
        /// A sigil that is made in code, by the game or by a mod. Only what it looks like can be copied.
        /// </summary>
        private static SigilDocument FromGame(string id)
        {
            AbilityManager.FullAbility ability = AbilityManager.AllAbilities.Find(a => RegionSerializeInfo.EnumToString(a.Id) == id) ?? throw new InvalidOperationException($"There is no sigil {id}");
            AbilityInfo info = ability.Info;
            SigilDocument document = new SigilDocument(new Dictionary<string, object>
            {
                ["GUID"] = Plugin.ModPrefix,
                ["name"] = string.IsNullOrEmpty(info.rulebookName) ? Names.Spaced(info.name) : info.rulebookName,
                ["description"] = string.IsNullOrEmpty(ability.BaseRulebookDescription) ? BlankDescription : ability.BaseRulebookDescription,
                ["metaCategories"] = info.metaCategories.Select(a => (object)RegionSerializeInfo.EnumToString(a)).ToList(),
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

        private static EditorPicture LoadPicture(string file, string folder)
        {
            if (string.IsNullOrEmpty(file))
            {
                return null;
            }
            if (file.StartsWith(InlinePicture, StringComparison.Ordinal))
            {
                Texture2D texture = new Texture2D(1, 1);
                return texture.LoadImage(Convert.FromBase64String(file.Substring(InlinePicture.Length))) ? new EditorPicture(texture) : null;
            }

            string path = SigilStorage.FindPicture(file, folder);
            EditorPicture picture = path == null ? null : EditorPicture.Load(path);
            if (picture == null)
            {
                Plugin.Log.LogWarning($"Could not load picture {file}");
            }
            return picture;
        }

        #endregion

        #region Reading

        /// <summary>The parts of the effect: what happens when.</summary>
        public List<Dictionary<string, object>> GetBehaviours()
        {
            return (Tree.GetList(Behaviours) ?? new List<object>()).OfType<Dictionary<string, object>>().ToList();
        }

        public static string GetTriggerType(Dictionary<string, object> behaviour) => behaviour.GetObject("trigger")?.GetText("triggerType");

        /// <summary>The names of the pictures that actions put on cards.</summary>
        private List<string> GetActionPictures()
        {
            return GetBehaviours().SelectMany(a => a.GetList(Appearance) ?? new List<object>()).OfType<Dictionary<string, object>>()
                .SelectMany(a => (a.GetList("addDecals") ?? new List<object>()).Append(a.Get("changePortrait")))
                .Select(JsonTree.ToText).Where(a => !string.IsNullOrEmpty(a) && !a.StartsWith(InlinePicture, StringComparison.Ordinal)).Distinct().ToList();
        }

        #endregion

        #region Changes

        public override void RememberInfo()
        {
            Dictionary<string, object> tree = JsonTree.Copy(Tree);
            EditorPicture icon = Icon;
            EditorPicture pixelIcon = PixelIcon;
            RememberUndo(() =>
            {
                Tree = tree;
                Icon = icon;
                PixelIcon = pixelIcon;
            });
        }

        /// <summary>
        /// Changes one value at the top of the file, as one step to undo.
        /// </summary>
        public void Set(string name, object value) => Change(Refresh.Everything, () => Tree.Set(name, value));

        /// <summary>Adds a part to the effect. For use in <see cref="EditorDocument.Change"/>.</summary>
        public void AddBehaviour(Dictionary<string, object> behaviour)
        {
            List<object> list = Tree.GetList(Behaviours);
            if (list == null)
            {
                Tree.Set(Behaviours, list = new List<object>());
            }
            list.Add(behaviour);
        }

        /// <summary>Takes a part out of the effect. For use in <see cref="EditorDocument.Change"/>.</summary>
        public void RemoveBehaviour(Dictionary<string, object> behaviour) => Tree.GetList(Behaviours).Remove(behaviour);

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

        /// <summary>
        /// Makes a picture of the player's own known, so an action can use it. Saving puts it next to the sigil.
        /// </summary>
        /// <returns>What it is called in the file.</returns>
        public string AddActionPicture(string path)
        {
            string file = Path.GetFileName(path);
            actionPictures[file] = path;
            return file;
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
        public string SetGuid(string guid)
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
                foreach (string translation in translated ? new List<string>() : tree.Keys.Where(IsTranslation).ToList())
                {
                    tree.Set(translation, null);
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
            SigilFile own = SigilStorage.FindOwn(SigilStorage.ToId(guid, name));
            if (own != null)
            {
                SigilStorage.Register(own.Path);
            }
            else
            {
                SigilData.Unregister(guid, name);
                GameLists.ForgetSigils();
            }
        }

        /// <summary>"name_es" and "description_ko".</summary>
        private static bool IsTranslation(string field)
        {
            return field.StartsWith("name_", StringComparison.OrdinalIgnoreCase) || field.StartsWith("description_", StringComparison.OrdinalIgnoreCase);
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
            File.WriteAllText(path, JsonTree.Write(tree));
            return path;
        }

        private static void WritePicture(string folder, Dictionary<string, object> tree, string field, EditorPicture picture, string file)
        {
            // Without a picture the file keeps the name of one that is missing. One that has not changed stays as it is
            string current = tree.GetText(field);
            if (picture == null || current != null && picture.File != null && !picture.Drawn && EditorStorage.IsSameFile(picture.File, Path.Combine(folder, current)))
            {
                return;
            }
            picture.Save(Path.Combine(folder, file));
            tree.Set(field, file);
        }

        private void WriteActionPictures(string folder)
        {
            foreach (string file in GetActionPictures().Where(actionPictures.ContainsKey))
            {
                string target = Path.Combine(folder, file);
                if (!EditorStorage.IsSameFile(actionPictures[file], target))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(actionPictures[file], target, true);
                }
            }
        }

        #endregion
    }
}
