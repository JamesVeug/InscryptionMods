using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.Helpers;
using InscryptionAPI.TalkingCards.Animation;
using InscryptionEditorMod.Cards.Talking;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Testing;
using JLPlugin.V2.Data;
using JSONLoader.Data.TalkingCards;
using TinyJson;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// The card that is being edited, in the same form as the file it is saved to.
    /// Sigils and cards of mods that are not installed stay in there by name, so opening and saving a card does not lose them.
    /// </summary>
    public class CardDocument : EditorDocument
    {
        private const string BlankName = "MyCard";
        private const string BlankTitle = "My Card";
        private const string MovingPortraits = "Prefabs/Cards/AnimatedPortraits/";

        /// <summary>The game looks up the face and the lines of a card by its name, and there can be older ones of this card.</summary>
        private const string TalkingPreviewSuffix = " (editor)";

        // Sprites of a preview keep their glow by themselves, so they are only made again when a picture has changed
        private Sprite portrait;
        private Sprite altPortrait;
        private GameObject face;

        /// <summary>The talking part as it is in the file. Null if there is none.</summary>
        private CardTalk savedTalk;

        public CardSerializeInfo Info { get; private set; }

        public override string Name => Info.name;
        public override object Values => Info;

        public CardPictures Pictures { get; private set; } = new CardPictures();

        /// <summary>What it says and with what face. Null for a card that does not talk.</summary>
        public CardTalk Talk { get; private set; }

        /// <summary>What the table shows. It is made from <see cref="Info"/>.</summary>
        public CardInfo Preview { get; private set; }

        /// <summary>The size of the card, for its pictures.</summary>
        public CardShape Shape => CardShape.Of(Info);

        /// <summary>The game puts a face only on usual cards.</summary>
        public bool ShowsFace => Talk != null && !CardRules.IsGiant(Info);

        // Leshy has to place it in his first slot
        public override TestPlace? OnlyTestPlace => CardRules.IsGiant(Info) ? TestPlace.LeshysBoard : (TestPlace?)null;

        /// <summary>What a copy could not take from the card, to tell the player. Null if nothing is missing.</summary>
        public string Missing { get; private set; }

        private CardDocument(CardSerializeInfo info)
        {
            Info = info;
            Complete(info);
        }

        #region Opening

        public static CardDocument CreateBlank(string name)
        {
            CardSerializeInfo info = new CardSerializeInfo
            {
                name = name ?? CardStorage.GetFreeName(BlankName, Plugin.ModPrefix),
                modPrefix = Plugin.ModPrefix,
                baseAttack = 1,
                baseHealth = 1,
                bloodCost = 1,
                metaCategories = new[] { nameof(CardMetaCategory.ChoiceNode), nameof(CardMetaCategory.TraderOffer) }
            };
            info.displayedName.Initialize(name == null ? BlankTitle : Names.Spaced(name.Substring(Plugin.ModPrefix.Length + 1)));
            return new CardDocument(info);
        }

        /// <summary>
        /// One of the player's own cards to continue with, or a copy of any other card.
        /// </summary>
        /// <param name="copyName">The name for a copy. Null picks one.</param>
        public static CardDocument Open(string cardName, string copyName = null)
        {
            if (CardStorage.IsOwnCard(cardName) && copyName == null)
            {
                return FromFile(CardStorage.GetFilePath(cardName));
            }

            CardInfo card = CardManager.AllCardsCopy.First(a => a.name == cardName);
            string withoutPrefix = cardName.Substring(cardName.IndexOf('_') + 1);
            return CopyOf(card, copyName ?? CardStorage.GetFreeName(withoutPrefix, Plugin.ModPrefix));
        }

        /// <summary>
        /// A copy of any card in the game, under a new name. The original is never changed.
        /// </summary>
        private static CardDocument CopyOf(CardInfo card, string newName)
        {
            CardSerializeInfo info = CardSerializeInfo.FromCard(card);
            info.name = newName;
            info.modPrefix = Plugin.ModPrefix;

            // Some cards of the game have other sigils in Kaycee's Mod
            info.abilities = card.DefaultAbilities.Select(RegionSerializeInfo.EnumToString).ToArray();

            CardDocument document = new CardDocument(info) { Source = card.name };
            document.CopyPicture(CardPictureSlot.Portrait, card.portraitTex);
            document.CopyPicture(CardPictureSlot.Emission, card.portraitTex.GetEmissionSprite());
            document.CopyPicture(CardPictureSlot.Alt, card.alternatePortrait);
            document.CopyPicture(CardPictureSlot.AltEmission, card.alternatePortrait.GetEmissionSprite());
            document.CopyPicture(CardPictureSlot.Pixel, card.pixelPortrait);
            document.CopyPicture(CardPictureSlot.TailLost, card.tailParams?.tailLostPortrait);
            if (card.titleGraphic != null)
            {
                document.Pictures[CardPictureSlot.Title] = new EditorPicture(Editing.Pictures.Copy(card.titleGraphic));
            }
            document.Pictures.Decals.AddRange(card.decals.Where(a => a != null).Select(a => new EditorPicture(Editing.Pictures.Copy(a))));

            if (TalkCopy.CanCopy(card))
            {
                document.Talk = TalkCopy.Create(card, info);
                return document;
            }

            string moving = card.AnimatedPortrait == null ? null : MovingPortraits + card.AnimatedPortrait.name;
            if (moving != null && Resources.Load<GameObject>(moving) == card.AnimatedPortrait)
            {
                info.animatedPortrait = moving;
            }
            else if (moving != null)
            {
                document.Missing = $"The portrait of {card.name} moves. A file can only have a picture, so this copy needs one of its own.";
            }
            return document;
        }

        private void CopyPicture(CardPictureSlot slot, Sprite sprite)
        {
            if (sprite != null)
            {
                Pictures[slot] = new EditorPicture(Editing.Pictures.Copy(sprite));
            }
        }

        private static CardDocument FromFile(string path)
        {
            CardSerializeInfo info = CardSerializeInfo.FromFile(path);
            info.modPrefix = string.IsNullOrEmpty(info.modPrefix) ? Plugin.ModPrefix : info.modPrefix;
            info.name = info.GetFullName();

            CardDocument document = new CardDocument(info) { FilePath = path };
            string directory = Path.GetDirectoryName(path);
            foreach (CardPictureSlot slot in CardPictureSlot.All)
            {
                document.Pictures[slot] = LoadPicture(directory, slot.GetFile(info));
            }
            document.Pictures.Decals.AddRange(info.decals.Select(a => LoadPicture(directory, a)).Where(a => a != null));

            string talkPath = CardStorage.FindTalkFiles(directory, info.name).FirstOrDefault();
            if (talkPath != null)
            {
                document.Talk = CardTalk.Load(talkPath);
                document.savedTalk = document.Talk.Copy();
            }
            return document;
        }

        private static EditorPicture LoadPicture(string directory, string file)
        {
            string path = string.IsNullOrEmpty(file) ? null : Path.Combine(directory, file);
            if (path == null)
            {
                return null;
            }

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
        private static void Complete(CardSerializeInfo info)
        {
            info.decals ??= new string[0];
            info.gemsCost ??= new string[0];
            info.abilities ??= new string[0];
            info.specialAbilities ??= new string[0];
            info.metaCategories ??= new string[0];
            info.appearanceBehaviour ??= new string[0];
            info.tribes ??= new string[0];
            info.traits ??= new string[0];
            info.extensionProperties ??= new Dictionary<string, string>();
            info.baseAttack ??= 0;
            info.baseHealth ??= 1;
            info.bloodCost ??= 0;
            info.bonesCost ??= 0;
            info.energyCost ??= 0;
            info.evolveTurns = Mathf.Max(1, info.evolveTurns ?? 1);
            info.cardComplexity = string.IsNullOrEmpty(info.cardComplexity) ? nameof(CardComplexity.Simple) : info.cardComplexity;
            info.temple = string.IsNullOrEmpty(info.temple) ? nameof(CardTemple.Nature) : info.temple;

            // Where the file is on this computer is nothing for other players
            info.filePath = null;
        }

        #endregion

        #region Changes

        public static string GetText(LocalizableField field) => field.rows.TryGetValue(field.englishFieldName, out string text) ? text ?? string.Empty : string.Empty;

        public static void SetText(LocalizableField field, string text) => field.Initialize(text);

        /// <summary>
        /// The pictures and the talking part count as part of the values, so one undo takes back all of them.
        /// </summary>
        public override void RememberInfo()
        {
            string before = JSONParser.ToJSON(Info);
            CardPictures pictures = new CardPictures(Pictures);
            CardTalk talk = Talk?.Copy();
            RememberUndo(() =>
            {
                Info = before.FromJson<CardSerializeInfo>();
                Complete(Info);
                Pictures = pictures;
                Talk = talk;
            });
        }

        /// <summary>
        /// Puts a picture on the card, or takes it off.
        /// </summary>
        /// <param name="picture">Null for none.</param>
        public void SetPicture(CardPictureSlot slot, EditorPicture picture)
        {
            Change(Refresh.Everything, () =>
            {
                Pictures[slot] = picture;
                slot.SetFile(Info, null);
                if (slot == CardPictureSlot.Portrait && picture != null)
                {
                    CardRules.RemoveMovingPortrait(Info);
                }
            });
        }

        /// <summary>
        /// Takes over what another menu has changed in the file of this card. That is nothing to undo or to save here.
        /// </summary>
        public void SetTribe(string tribe, bool has)
        {
            Info.tribes = Info.tribes.Where(a => a != tribe).Concat(has ? new[] { tribe } : new string[0]).ToArray();
            RefreshAll();
        }

        public override string ToValidName(string text) => CardStorage.ToValidName(text, Info.modPrefix);

        public override string CheckNewName(string name) => CardStorage.CheckNewName(name, Info.modPrefix);

        public override void SetName(string name)
        {
            Info.name = name;
            if (Talk != null)
            {
                Talk.CardName = name;
            }
        }

        /// <summary>
        /// Loads pictures again that were saved in a paint program.
        /// </summary>
        public bool ReloadChangedPictures()
        {
            bool changed = Pictures.ReloadChanged(Shape);
            return (Talk?.ReloadChanged() ?? false) || changed;
        }

        #endregion

        #region Talking

        /// <summary>
        /// Makes it a talking card. The portrait it has becomes its face, so it looks the same at first.
        /// </summary>
        public void StartTalking()
        {
            Change(Refresh.Everything, () =>
            {
                CardRules.RemoveMovingPortrait(Info);
                Talk = CardTalk.Create(Name);
                AddToFace(TalkPart.Face, CardPictureSlot.Portrait);
                AddToFace(TalkPart.EmissionOpen, CardPictureSlot.Emission);
                AddToFace(TalkPart.EmissionClosed, CardPictureSlot.Emission);
            });
        }

        public void StopTalking() => Change(Refresh.Everything, () => Talk = null);

        /// <param name="picture">Null for nothing in this place.</param>
        public void SetTalkPicture(string emotion, TalkPart part, EditorPicture picture) => Change(Refresh.Everything, () => Talk.SetPicture(emotion, part, picture));

        private void AddToFace(TalkPart part, CardPictureSlot slot)
        {
            EditorPicture picture = Pictures[slot];
            if (picture == null)
            {
                return;
            }

            // The game draws a portrait as black ink, but a face in its own colors
            PixelCanvas canvas = new PixelCanvas();
            canvas.Load(picture.Texture, TalkPart.Size.x, TalkPart.Size.y);
            Texture2D texture = canvas.Copy(part.Label);
            if (!part.IsEmission)
            {
                texture.SetPixels32(texture.GetPixels32().Select(a => new Color32(0, 0, 0, a.a)).ToArray());
                texture.Apply();
            }
            Talk.SetPicture(CardTalk.Neutral, part, new EditorPicture(texture) { Drawn = true });
        }

        /// <summary>
        /// Puts the face on the preview, and lets it talk.
        /// </summary>
        private void ShowFace(bool changed)
        {
            if (changed || face == null)
            {
                Object.Destroy(face);
                face = Talk.CreatePortrait();
            }
            Talk.ApplyNumbers(face.GetComponent<CharacterFace>());

            Preview.name = Name + TalkingPreviewSuffix;
            Preview.animatedPortrait = face;
            Preview.specialAbilities.Add(GeneratePortrait.DialogueDummy);
            Preview.appearanceBehaviour.Add(CardAppearanceBehaviour.Appearance.AnimatedPortrait);
        }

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

            if ((refresh & Refresh.Textures) != 0)
            {
                portrait = GetSprite(CardPictureSlot.Portrait, CardPictureSlot.Emission);
                altPortrait = GetSprite(CardPictureSlot.Alt, CardPictureSlot.AltEmission);
            }

            // Without the pictures, which are here already, and without translations, because those are remembered at every change
            CardSerializeInfo info = Copy(Info);
            foreach (CardPictureSlot slot in CardPictureSlot.All.Where(a => Pictures[a] != null))
            {
                slot.SetFile(info, null);
            }
            info.decals = new string[0];
            info.displayedName = InEnglish(Info.displayedName);
            info.description = InEnglish(Info.description);

            Object.Destroy(Preview);
            Preview = ScriptableObject.CreateInstance<CardInfo>();
            Preview.name = Name;
            info.ApplyTo(Preview, CardStorage.Folder);
            Preview.name = Name;

            Preview.portraitTex = portrait != null ? portrait : Preview.portraitTex;
            Preview.alternatePortrait = altPortrait != null ? altPortrait : Preview.alternatePortrait;
            Preview.pixelPortrait = Pictures[CardPictureSlot.Pixel]?.Sprite ?? Preview.pixelPortrait;
            Preview.titleGraphic = Pictures[CardPictureSlot.Title]?.Texture ?? Preview.titleGraphic;
            Preview.decals = Pictures.Decals.Select(a => (Texture)a.Texture).ToList();
            if (ShowsFace)
            {
                ShowFace((refresh & Refresh.Textures) != 0);
            }
            return true;
        }

        private Sprite GetSprite(CardPictureSlot slot, CardPictureSlot glow)
        {
            EditorPicture picture = Pictures[slot];
            if (picture == null)
            {
                return null;
            }

            // A sprite of its own, because the API remembers the glow for the sprite
            Sprite sprite = picture.Texture.ConvertTexture();
            sprite.name = $"{Name}_{slot.Id}";
            if (Pictures[glow] != null)
            {
                sprite.RegisterEmissionForSprite(Pictures[glow].Texture.ConvertTexture());
            }
            return sprite;
        }

        private static LocalizableField InEnglish(LocalizableField field)
        {
            LocalizableField english = new LocalizableField(field.englishFieldName);
            english.Initialize(GetText(field));
            return english;
        }

        private static CardSerializeInfo Copy(CardSerializeInfo info)
        {
            CardSerializeInfo copy = JSONParser.ToJSON(info).FromJson<CardSerializeInfo>();
            Complete(copy);
            return copy;
        }

        #region Saving

        public override void Save()
        {
            CardSerializeInfo saved = WriteTo(CardStorage.Folder);
            foreach (CardPictureSlot slot in CardPictureSlot.All)
            {
                slot.SetFile(Info, slot.GetFile(saved));
            }
            Info.decals = saved.decals;
            SaveTalk();

            FilePath = CardStorage.GetFilePath(Name);
            Source = null;
            Missing = null;
            HasUnsavedChanges = false;
            Register(FilePath);
        }

        /// <summary>
        /// Puts the card in the game as it is now, without saving it. The files are the ones that saving would write, so the test is of what players get.
        /// </summary>
        public CardInfo RegisterForTest()
        {
            if (Directory.Exists(CardStorage.TestFolder))
            {
                Directory.Delete(CardStorage.TestFolder, true);
            }
            WriteTo(CardStorage.TestFolder);
            Talk?.SaveTo(CardStorage.GetTalkFilePath(CardStorage.TestFolder, Name), false);
            CardInfo card = Register(CardStorage.GetFilePath(CardStorage.TestFolder, Name));

            // The first lines come first in every test
            foreach (string id in Talk?.EventIds ?? Enumerable.Empty<string>())
            {
                DialogueEventsData.ResetEventRepeatCount(id);
            }
            return card;
        }

        /// <summary>
        /// Puts the saved card back in the game, or takes the card out if there is none.
        /// </summary>
        public void UnregisterTest()
        {
            if (CardStorage.IsOwnCard(Name))
            {
                Register(CardStorage.GetFilePath(Name));
            }
            else
            {
                TalkingJSONData.Unregister(Name);
                CardSerializeInfo.Unregister(Name);
            }
        }

        /// <summary>
        /// Puts the card of a file in the game, and makes it talk if there is a file for that next to it.
        /// </summary>
        private static CardInfo Register(string path)
        {
            string directory = Path.GetDirectoryName(path);
            CardSerializeInfo info = CardSerializeInfo.FromFile(path);
            TalkingJSONData.Unregister(info.GetFullName());
            CardInfo card = CardSerializeInfo.Register(info, directory);

            foreach (string talkPath in CardStorage.FindTalkFiles(directory, card.name).Take(1))
            {
                TalkingJSONData.Register(TalkingJSONData.FromFile(talkPath), directory);
                CardManager.SyncCardList();
            }
            return card;
        }

        /// <summary>
        /// Leaves a file alone in which nothing has changed, so what the editor does not know about stays in there.
        /// </summary>
        private void SaveTalk()
        {
            List<string> files = CardStorage.FindTalkFiles(CardStorage.Folder, Name);
            if (Talk == null)
            {
                // Only what was opened or saved here
                if (savedTalk?.CardName == Name)
                {
                    files.ForEach(File.Delete);
                }
            }
            else if (files.Count == 0 || savedTalk == null || !Talk.IsSameAs(savedTalk))
            {
                Talk = Talk.SaveTo(files.FirstOrDefault() ?? CardStorage.GetFreeTalkFilePath(Name), savedTalk?.CardName == Name);
            }
            savedTalk = Talk?.Copy();
        }

        /// <returns>What is in the file.</returns>
        private CardSerializeInfo WriteTo(string folder)
        {
            Directory.CreateDirectory(folder);
            CardSerializeInfo info = Copy(Info);
            foreach (CardPictureSlot slot in CardPictureSlot.All)
            {
                if (Pictures[slot] != null)
                {
                    slot.SetFile(info, WritePicture(folder, slot.Id, Pictures[slot]));
                }
            }
            info.decals = Pictures.Decals.Select((a, i) => WritePicture(folder, "decal" + (i + 1), a)).ToArray();
            File.WriteAllText(CardStorage.GetFilePath(folder, Name), info.ToJSON());
            return info;
        }

        private string WritePicture(string folder, string id, EditorPicture picture)
        {
            string file = $"{Name}_{id}.png";
            picture.Save(Path.Combine(folder, file));
            return file;
        }

        #endregion
    }
}
