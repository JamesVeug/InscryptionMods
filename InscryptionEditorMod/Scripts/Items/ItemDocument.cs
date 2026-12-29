using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Items;
using InscryptionAPI.Items.Extensions;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using InscryptionEditorMod.Testing;
using UnityEngine;

namespace InscryptionEditorMod.Items
{
    /// <summary>
    /// The item that is being edited: one with an effect, or a card in a bottle.
    /// </summary>
    internal class ItemDocument : EffectDocument
    {
        public const string NameField = "rulebookName";
        public const string RulebookText = "rulebookDescription";
        public const string LeshysText = "description";
        public const string BottledCardField = "bottledCardName";
        public const string ModelField = "modelType";
        public const string PowerField = "powerLevel";
        public const string CategoryField = "rulebookCategory";
        public const string IconField = "icon";

        /// <summary>The sounds of the item, in the order in which they are heard.</summary>
        public static readonly string[] SoundFields = { "placedSoundId", "examineSoundId", "pickupSoundId" };

        private const string BlankName = "My Item";
        private const string BlankText = "Does nothing yet.";

        /// <summary>What an item with an effect has and a bottle does not.</summary>
        private static readonly string[] EffectFieldNames = { "abilityBehaviour", ModelField, "activationCost" };

        /// <summary>Of the icon in the rulebook and on the stone.</summary>
        public static readonly Vector2Int IconSize = new Vector2Int(100, 150);

        /// <summary>The name of the item that is in the game for the table or a test, or null. The same for all documents, because only one is open.</summary>
        private static string registered;

        public override EffectOwner Owner => EffectOwner.Item;

        public override string Folder => ItemStorage.Folder;

        /// <summary>Null if there is none, or if its file is missing.</summary>
        public EditorPicture Icon { get; private set; }

        public string Guid => EffectFiles.ToGuid(Tree.GetText("GUID"));

        /// <summary>The name in the rulebook.</summary>
        public string EnglishName => ItemStorage.GetName(Tree);

        /// <summary>What regions and saved runs call it.</summary>
        public override string Name => ItemStorage.ToId(Guid, EnglishName);

        /// <summary>The name of the card in the bottle, or null for an item with an effect.</summary>
        public string BottledCard => Tree.GetText(BottledCardField) is string card && card.Length > 0 ? card : null;

        /// <summary>The card that was in the bottle before it became an item with an effect.</summary>
        public string LastBottledCard { get; private set; } = "Squirrel";

        /// <summary>The item as the game has it now, or null.</summary>
        public ConsumableItemData InGame => ItemsUtil.GetConsumableByName(Name);

        /// <summary>The cards on the table when it is tried. They are not saved.</summary>
        public string YourCard { get; set; } = "Stoat";
        public string LeshysCard { get; set; } = "Stoat";

        private ItemDocument(Dictionary<string, object> tree) : base(tree)
        {
            // One to draw from: only cards to try would leave the item without any
            Test.Deck = TestDecks.All.First().name;
        }

        #region Opening

        public static ItemDocument CreateBlank(string id)
        {
            string guid = Plugin.ModPrefix;
            return new ItemDocument(new Dictionary<string, object>
            {
                ["GUID"] = guid,
                [NameField] = id == null ? ItemStorage.GetFreeName(BlankName, guid) : ItemStorage.ToValidName(id, guid),
                [RulebookText] = BlankText,
                [PowerField] = 1,
                ["abilityBehaviour"] = CreateEffect()
            });
        }

        /// <summary>Its one trigger is there from the start, because an item has no other.</summary>
        private static List<object> CreateEffect()
        {
            return new List<object> { new Dictionary<string, object> { ["trigger"] = new Dictionary<string, object> { ["triggerType"] = EffectTriggers.Activate } } };
        }

        /// <summary>
        /// One of the player's own items to continue with, or a copy of any other.
        /// </summary>
        /// <param name="copyId">The id for a copy. Null picks one.</param>
        public static ItemDocument Open(string id, string copyId = null)
        {
            EffectFile file = ItemStorage.GetFiles().Find(a => a.Id == id);
            ItemDocument document = file != null ? FromFile(file.Path) : FromGame(id);
            if (file != null && file.IsOwn && copyId == null)
            {
                document.FilePath = file.Path;
                return document;
            }

            string guid = Plugin.ModPrefix;
            string name = document.EnglishName;
            document.Source = id;
            document.Tree.Set("GUID", guid);
            document.Tree.Set(NameField, copyId != null ? ItemStorage.ToValidName(copyId, guid) : ItemStorage.GetFreeName(name, guid));
            return document;
        }

        private static ItemDocument FromFile(string path)
        {
            string folder = Path.GetDirectoryName(path);
            ItemDocument document = new ItemDocument(EffectFiles.Read(path));
            document.Icon = LoadPicture(document.Tree.GetText(IconField), folder);
            document.FindActionPictures(folder);
            return document;
        }

        /// <summary>
        /// An item that is made in code, by the game or by a mod. What it does can only be copied if that is giving a card.
        /// </summary>
        private static ItemDocument FromGame(string id)
        {
            ConsumableItemData item = ItemsUtil.GetConsumableByName(id) ?? throw new InvalidOperationException($"There is no item {id}");
            string card = JLPlugin.Data.ItemData.GetBottledCard(item);
            Dictionary<string, object> tree = new Dictionary<string, object>
            {
                ["GUID"] = Plugin.ModPrefix,
                [NameField] = string.IsNullOrEmpty(item.rulebookName) ? Names.Spaced(item.name) : item.rulebookName,
                [RulebookText] = item.rulebookDescription ?? string.Empty,
                [PowerField] = item.powerLevel,
                ["regionSpecific"] = item.regionSpecific,
                ["notRandomlyGiven"] = item.notRandomlyGiven,
                [CategoryField] = RegionSerializeInfo.EnumToString(item.rulebookCategory)
            };
            Dictionary<string, string> texts = new Dictionary<string, string>
            {
                [LeshysText] = item.description,
                [SoundFields[0]] = item.placedSoundId,
                [SoundFields[1]] = item.examineSoundId,
                [SoundFields[2]] = item.pickupSoundId
            };
            foreach (KeyValuePair<string, string> text in texts.Where(a => !string.IsNullOrEmpty(a.Value)))
            {
                tree[text.Key] = text.Value;
            }

            if (card != null)
            {
                tree[BottledCardField] = card;
            }
            else
            {
                tree["abilityBehaviour"] = CreateEffect();
                ConsumableItemManager.ModelType model = item.GetPrefabModelType();
                if (ItemModels.IsForEffect(model))
                {
                    tree[ModelField] = model.ToString();
                }
            }

            ItemDocument document = new ItemDocument(tree) { Icon = item.rulebookSprite == null ? null : new EditorPicture(Pictures.Copy(item.rulebookSprite)) };
            if (card == null)
            {
                document.Missing = $"What {document.EnglishName} does is made in code, and a file can't have that. This copy only has its name, texts, icon, sounds and numbers, on a stone. What it does has to be made on the page Effect.";
            }
            return document;
        }

        #endregion

        #region Changes

        public override void RememberInfo()
        {
            Dictionary<string, object> tree = JsonTree.Copy(Tree);
            EditorPicture icon = Icon;
            RememberUndo(() =>
            {
                Tree = tree;
                Icon = icon;
            });
        }

        /// <summary>
        /// Makes it a card in a bottle, or an item with an effect. The effect stays until it is saved, to go back to.
        /// </summary>
        /// <param name="card">Null for an effect.</param>
        public void SetBottledCard(string card)
        {
            Change(Refresh.Everything, () =>
            {
                string old = BottledCard;
                LastBottledCard = old ?? LastBottledCard;
                Tree.Set(BottledCardField, card);
                if (card == null && GetBehaviours().Count == 0)
                {
                    Tree.Set("abilityBehaviour", CreateEffect());
                }

                // The text goes along as long as the player has not written another one
                string text = Tree.GetText(RulebookText);
                if (string.IsNullOrEmpty(text) || text == BlankText || old != null && text == GetBottleText(old))
                {
                    Tree.Set(RulebookText, card == null ? BlankText : GetBottleText(card));
                }
            });
        }

        /// <summary>What the game writes about its own bottles. The last part shows what the card is.</summary>
        private static string GetBottleText(string card) => $"A {Names.OfCard(card)} is created in your hand. [define:{card}]";

        /// <param name="picture">Null for none.</param>
        public void SetIcon(EditorPicture picture)
        {
            Change(Refresh.Everything, () =>
            {
                Icon = picture;
                Tree.Set(IconField, null);
            });
        }

        /// <summary>
        /// Loads the icon again if it was saved in a paint program.
        /// </summary>
        /// <returns>Whether it was.</returns>
        public bool ReloadChanged()
        {
            EditorPicture icon = Icon?.Reload(a => EditorPicture.Load(a, IconSize));
            bool changed = icon != Icon;
            Icon = icon;
            return changed;
        }

        public override string ToValidName(string text) => ItemStorage.ToId(Guid, ItemStorage.ToValidName(text, Guid));

        public override string CheckNewName(string name) => ItemStorage.CheckNewName(ItemStorage.ToValidName(name, Guid), Guid);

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
            if (ItemStorage.GetFiles().Exists(a => a.Id == ItemStorage.ToId(guid, EnglishName)))
            {
                return $"There is already an item {ItemStorage.ToId(guid, EnglishName)}";
            }
            Set("GUID", guid);
            return null;
        }

        public override void SetName(string name) => Tree.Set(NameField, ItemStorage.ToValidName(name, Guid));

        #endregion

        #region In the game

        /// <summary>
        /// It is only in the game to be shown, so its name is still free if it is not saved.
        /// </summary>
        public static bool IsPreview(string name) => registered == name;

        /// <summary>
        /// Puts the item in the game as it is now, if it has changed. The file is the one that saving would write.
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

        /// <param name="translated">With the texts in other languages. JSONLoader keeps every one it gets, so they are left out when the item changes all the time.</param>
        public void Register(bool translated)
        {
            if (registered != null && registered != Name)
            {
                RestoreSaved();
            }

            registered = Name;
            Problem = null;
            try
            {
                Dictionary<string, object> tree = JsonTree.Copy(Tree);
                if (!translated)
                {
                    EffectFiles.RemoveTranslations(tree, NameField, RulebookText, LeshysText);
                }
                ItemStorage.Register(WriteTo(ItemStorage.TestFolder, tree));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                Problem = e.Message;
            }
        }

        /// <summary>
        /// Puts the saved item back in the game, or takes the item out if there is none.
        /// </summary>
        public void RestoreSaved()
        {
            if (registered == null)
            {
                return;
            }

            string name = registered;
            registered = null;
            EffectFile own = ItemStorage.FindOwn(name);
            if (own != null)
            {
                ItemStorage.Register(own.Path);
            }
            else
            {
                JLPlugin.Data.ItemData.Unregister(name);
            }
        }

        #endregion

        #region Saving

        public override void Save()
        {
            // A file that the player gave another name keeps it
            bool sameItem = FilePath != null && File.Exists(FilePath) && ItemStorage.FindOwn(Name)?.Path is string path && EditorStorage.IsSameFile(path, FilePath);
            FilePath = WriteTo(ItemStorage.Folder, Tree, sameItem ? FilePath : null);
            Source = null;
            Missing = null;
            HasUnsavedChanges = false;

            // From now on this is what the game has. A bottle can be saved while the mod with its card is away
            registered = null;
            Problem = null;
            try
            {
                ItemStorage.Register(FilePath);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"{Name} is saved, but can't be loaded now: {e.Message}");
                Problem = e.Message;
            }
        }

        /// <summary>
        /// Writes the item and its pictures. Values in the tree only change where a picture gets a name.
        /// </summary>
        /// <returns>The path of the item.</returns>
        private string WriteTo(string folder, Dictionary<string, object> tree, string path = null)
        {
            Directory.CreateDirectory(folder);
            path = path ?? ItemStorage.GetFilePath(folder, Name);
            WritePicture(folder, tree, IconField, Icon, $"{EditorStorage.ToFileName(Name)}_icon.png");

            Dictionary<string, object> written = JsonTree.Copy(tree);
            if (BottledCard != null)
            {
                foreach (string field in EffectFieldNames)
                {
                    written.Set(field, null);
                }
            }
            else
            {
                WriteActionPictures(folder);
            }
            File.WriteAllText(path, JsonTree.Write(written));
            return path;
        }

        #endregion
    }
}
