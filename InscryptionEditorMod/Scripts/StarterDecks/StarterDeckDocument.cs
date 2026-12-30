using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Ascension;
using InscryptionAPI.Card;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;
using UnityEngine;
using Object = UnityEngine.Object;
using StarterDeckData = JLPlugin.Data.StarterDeckList.StarterDeckInfo;

namespace InscryptionEditorMod.StarterDecks
{
    /// <summary>
    /// The starter deck that is being edited, in the same form as in the file it is saved to.
    /// Cards of mods that are not installed stay in there by name, so opening and saving a deck does not lose them.
    /// </summary>
    public class StarterDeckDocument : EditorDocument
    {
        public static readonly Vector2Int IconSize = new Vector2Int(35, 44);

        private const string BlankName = "MyDeck";

        /// <summary>A file can have more decks, when somebody else made it. Those are only kept.</summary>
        private StarterDeckData[] others = new StarterDeckData[0];

        public StarterDeckData Info { get; private set; }

        public override string Name => Info.name;
        public override object Values => Info;

        /// <summary>Null for none.</summary>
        public EditorPicture Icon { get; private set; }

        /// <summary>How many runs were given up in the first region before the one that is tried: the game gives another start then. It is not saved.</summary>
        public int RunsGivenUp { get; set; }

        private StarterDeckDocument(StarterDeckData info)
        {
            Info = info;
            Complete(info);
            Test.Opponent = NewRun.GetRandomFight(Test);
        }

        #region Opening

        /// <param name="name">Null picks one.</param>
        public static StarterDeckDocument CreateBlank(string name)
        {
            return new StarterDeckDocument(new StarterDeckData
            {
                name = name ?? StarterDeckStorage.GetFreeName(BlankName)
            });
        }

        /// <summary>
        /// One of the player's own decks to continue with, or a copy of any other deck.
        /// </summary>
        /// <param name="copyName">The name for a copy. Null picks one.</param>
        public static StarterDeckDocument Open(string deckName, string copyName = null)
        {
            if (StarterDeckStorage.IsOwnDeck(deckName) && copyName == null)
            {
                return FromFile(StarterDeckStorage.GetFilePath(deckName));
            }

            // Only cards and an icon that the game has now can be copied
            StarterDeckManager.FullStarterDeck deck = StarterDeckStorage.Find(deckName) ?? throw new FileNotFoundException($"The game has no deck {deckName}");
            string title = StarterDeckStorage.GetTitle(deck);
            StarterDeckData info = DeckLoading.FromDeck(deck, copyName ?? StarterDeckStorage.GetFreeName(title));
            Sprite icon = deck.Info.iconSprite;
            return new StarterDeckDocument(info)
            {
                Source = title,
                Icon = icon == null ? null : new EditorPicture(ToIconSize(Pictures.Copy(icon)))
            };
        }

        private static StarterDeckDocument FromFile(string path)
        {
            StarterDeckData[] decks = DeckLoading.FromFile(path);
            if (decks.Length == 0)
            {
                throw new InvalidDataException("The file has no deck in it");
            }

            StarterDeckDocument document = new StarterDeckDocument(decks[0]) { FilePath = path, others = decks.Skip(1).ToArray() };
            string icon = string.IsNullOrEmpty(document.Info.iconTexture) ? null : Path.Combine(StarterDeckStorage.Folder, document.Info.iconTexture);
            document.Icon = icon != null && File.Exists(icon) ? LoadIcon(icon) : null;
            if (document.Icon?.IsBlank == true)
            {
                // It is only there because the game needs one
                document.Icon = null;
                document.Info.iconTexture = null;
                return document;
            }
            if (icon != null && document.Icon == null)
            {
                Plugin.Log.LogWarning($"Could not load picture {document.Info.iconTexture}");
            }
            return document;
        }

        /// <summary>
        /// A file can leave out anything.
        /// </summary>
        private static void Complete(StarterDeckData info)
        {
            info.cards ??= new string[0];
            info.unlockLevel = Mathf.Max(0, info.unlockLevel);
        }

        #endregion

        #region The icon

        /// <returns>Null if the file is not an image.</returns>
        public static EditorPicture LoadIcon(string path)
        {
            EditorPicture picture = EditorPicture.Load(path, IconSize);
            return picture == null ? null : new EditorPicture(ToIconSize(picture.Texture), path);
        }

        /// <summary>
        /// The game cuts exactly this much out of a picture, so a smaller one gets an empty border.
        /// </summary>
        private static Texture2D ToIconSize(Texture2D texture)
        {
            PixelCanvas canvas = new PixelCanvas();
            canvas.Load(texture, IconSize.x, IconSize.y);
            Texture2D icon = canvas.Copy(texture.name);
            Object.Destroy(canvas.Texture);
            return icon;
        }

        /// <param name="picture">Null for none.</param>
        public void SetIcon(EditorPicture picture)
        {
            Change(Refresh.Textures, () =>
            {
                Icon = picture;
                Info.iconTexture = null;
            });
        }

        /// <summary>
        /// Takes the icon of another deck.
        /// </summary>
        public void CopyIcon(StarterDeckManager.FullStarterDeck deck) => SetIcon(new EditorPicture(ToIconSize(Pictures.Copy(deck.Info.iconSprite))));

        /// <summary>
        /// Loads the icon again if it was saved in a paint program.
        /// </summary>
        /// <returns>Whether it was.</returns>
        public bool ReloadIcon()
        {
            EditorPicture picture = Icon?.Reload(LoadIcon);
            if (picture == Icon)
            {
                return false;
            }
            Icon = picture;
            Changed(Refresh.Textures);
            return true;
        }

        #endregion

        #region Changes

        /// <summary>The cards that players get: those of the deck that are installed.</summary>
        public List<CardInfo> GetInstalledCards() => Info.cards.Select(a => CardManager.AllCardsCopy.Find(b => b.name == a)).Where(a => a != null).ToList();

        public List<string> GetMissingCards() => Info.cards.Where(a => !CardManager.AllCardsCopy.Exists(b => b.name == a)).Distinct().ToList();

        public void SetCards(IEnumerable<string> cards) => Change(Refresh.Contents, () => Info.cards = cards.ToArray());

        /// <summary>
        /// The icon counts as part of the values, so one undo takes back both.
        /// </summary>
        protected override Action TakeSnapshot()
        {
            StarterDeckData before = Copy(Info);
            EditorPicture icon = Icon;
            return () =>
            {
                Info = Copy(before);
                Icon = icon;
            };
        }

        private static StarterDeckData Copy(StarterDeckData info)
        {
            return new StarterDeckData
            {
                name = info.name,
                cards = info.cards.ToArray(),
                iconTexture = info.iconTexture,
                unlockLevel = info.unlockLevel
            };
        }

        public override string ToValidName(string text) => Names.WithPrefix(text, Plugin.ModPrefix);

        public override string CheckNewName(string name) => StarterDeckStorage.CheckNewName(name);

        public override void SetName(string name) => Info.name = name;

        /// <returns>What the table has to show again.</returns>
        public Refresh TakeRefresh()
        {
            Refresh refresh = PendingRefresh;
            PendingRefresh = Refresh.None;
            return refresh;
        }

        #endregion

        public override void Save()
        {
            Directory.CreateDirectory(StarterDeckStorage.Folder);
            string file = $"{Name}_icon.png";
            StarterDeckData written = Copy(Info);
            if (Icon != null || string.IsNullOrEmpty(Info.iconTexture))
            {
                // JSONLoader can't load a deck without an icon
                (Icon ?? EditorPicture.CreateBlank(IconSize)).Save(Path.Combine(StarterDeckStorage.Folder, file));
                written.iconTexture = file;
                Info.iconTexture = Icon == null ? null : file;
            }

            string path = StarterDeckStorage.GetFilePath(Name);
            JsonFile.Write(path, new StarterDeckList { decks = others.Prepend(written).ToArray() });

            FilePath = path;
            Source = null;
            HasUnsavedChanges = false;

            // What players get, so it is on the start screen after the editor
            DeckLoading.Register(path);
        }
    }
}
