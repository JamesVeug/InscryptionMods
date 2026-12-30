using System;
using System.Collections.Generic;
using System.IO;
using DiskCardGame;
using InscryptionAPI.Helpers;
using InscryptionAPI.Masks;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Testing;
using JSONLoader.V2Code;
using TinyJson;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Masks
{
    /// <summary>
    /// The mask that is being edited, in the same form as the file it is saved to.
    /// Its picture is the one that was opened or imported, with what has been drawn on the front of the mask since then.
    /// </summary>
    public class MaskDocument : EditorDocument
    {
        public const string BlankName = "Mask";
        public const string FlatModel = nameof(MaskManager.ModelType.FlatMask);

        /// <summary>Larger pictures are made to fit. On the mask nobody can see more.</summary>
        public static readonly Vector2Int MaxSize = new Vector2Int(2048, 2048);

        /// <summary>The pictures of the other models, for going back to one. A picture only fits the model it was made for.</summary>
        private Dictionary<string, (EditorPicture Picture, EditorPicture Paint)> otherLooks = new Dictionary<string, (EditorPicture, EditorPicture)>();

        /// <summary>The sheet that is made of <see cref="Picture"/>, and what it was made of.</summary>
        private EditorPicture sheet;
        private EditorPicture sheetPicture;
        private string sheetModel;

        /// <summary>The picture with the paint on it, and what it was made of.</summary>
        private EditorPicture result;
        private (EditorPicture, EditorPicture, string) resultOf;
        private bool madeResult;

        public MaskData Info { get; private set; }

        public override string Name => Info.maskName;
        public override object Values => Info;

        /// <summary>Leshy has the masks, so no card of the player starts anywhere.</summary>
        public override TestPlace? OnlyTestPlace => TestPlace.LeshysBoard;

        /// <summary>The name of the model as in the file.</summary>
        public string Model => string.IsNullOrEmpty(Info.modelType) ? FlatModel : Info.modelType;

        public MaskShape Shape => MaskShape.Get(Model);

        /// <summary>The picture that was opened or imported. Null for the look that the model has itself.</summary>
        public EditorPicture Picture { get; private set; }

        /// <summary>The sheet as it has been drawn since then, or null.</summary>
        public EditorPicture Paint { get; private set; }

        /// <summary>The front of the mask to draw on. Null for an empty one.</summary>
        public EditorPicture Sheet => Paint ?? (Picture == null ? null : GetSheet());

        /// <summary>A new mask that only a mod with code can put on.</summary>
        public bool IsNew => Info.type == nameof(MaskData.AdditionType.Add);

        /// <summary>What Leshy puts on when this mask is meant, or null if that is of a mod that is not installed.</summary>
        public LeshyAnimationController.Mask? Worn => IsNew
            ? InscryptionAPI.Guid.GuidManager.GetEnumValue<LeshyAnimationController.Mask>(JLPlugin.Plugin.PluginGuid, Name)
            : MaskData.FindMask(Info.maskType);

        private MaskDocument(MaskData info)
        {
            Info = info;
            Complete(info);
        }

        #region Opening

        public static MaskDocument CreateBlank(string name)
        {
            return new MaskDocument(new MaskData
            {
                maskName = name ?? MaskStorage.GetFreeName(BlankName),
                type = nameof(MaskData.AdditionType.Override),
                maskType = nameof(LeshyAnimationController.Mask.Prospector),
                modelType = FlatModel
            })
            {
                Picture = MaskStart.Create()
            };
        }

        /// <summary>
        /// One of the player's own masks to continue with, or a copy of any other mask.
        /// </summary>
        /// <param name="copyName">The name for a copy. Null picks one.</param>
        public static MaskDocument Open(string id, string copyName = null)
        {
            if (MaskStorage.IsOwnMask(id) && copyName == null)
            {
                return FromFile(id);
            }

            MaskData info;
            EditorPicture picture;
            if (MaskStorage.IsOwnMask(id))
            {
                MaskDocument own = FromFile(id);
                (info, picture) = (own.Info, own.Picture);
            }
            else
            {
                CustomMask mask = MaskCatalog.Find(id) ?? throw new FileNotFoundException("there is no such mask");
                Texture2D texture = MaskCatalog.GetPicture(mask);
                info = MaskData.FromMask(mask);
                picture = texture == null ? null : new EditorPicture(Pictures.Copy(texture));
                if (info.maskType == null || MaskManager.BaseMasks.Contains(mask))
                {
                    // A copy is of no use next to the original, so it takes its place
                    info.type = nameof(MaskData.AdditionType.Override);
                    info.maskType = id;
                }
            }

            info.maskName = copyName ?? MaskStorage.GetFreeName(info.maskName);
            info.texturePath = null;
            return new MaskDocument(info) { Source = id, Picture = picture };
        }

        private static MaskDocument FromFile(string name)
        {
            string path = MaskStorage.GetFilePath(name);
            MaskData info = MaskData.FromFile(path) ?? throw new InvalidDataException("the file is empty");

            // The file is what the mask is known by here
            info.maskName = name;
            return new MaskDocument(info) { FilePath = path, Picture = LoadPicture(info.texturePath) };
        }

        private static EditorPicture LoadPicture(string file)
        {
            if (string.IsNullOrEmpty(file))
            {
                return null;
            }

            string path = Path.Combine(MaskStorage.Folder, file);
            EditorPicture picture = File.Exists(path) ? EditorPicture.Load(path, MaxSize) : null;
            if (picture == null)
            {
                Plugin.Log.LogWarning($"Could not load picture {file}");
            }
            return picture;
        }

        /// <summary>
        /// A file can leave out the model.
        /// </summary>
        private static void Complete(MaskData info)
        {
            info.modelType = string.IsNullOrEmpty(info.modelType) ? FlatModel : info.modelType;
            info.type = string.IsNullOrEmpty(info.type) ? nameof(MaskData.AdditionType.Override) : info.type;
        }

        #endregion

        #region Changes

        /// <summary>
        /// The pictures count as part of the values, so one undo takes back all of them.
        /// </summary>
        protected override Action TakeSnapshot()
        {
            string before = Info.ToJSON();
            (EditorPicture picture, EditorPicture paint) = (Picture, Paint);
            Dictionary<string, (EditorPicture, EditorPicture)> looks = new Dictionary<string, (EditorPicture, EditorPicture)>(otherLooks);
            return () =>
            {
                Info = before.FromJson<MaskData>();
                Complete(Info);
                (Picture, Paint) = (picture, paint);
                otherLooks = looks;
            };
        }

        /// <param name="picture">For the whole model, as it is in the file. Null for the look that the model has itself, or for an empty flat mask.</param>
        public void SetPicture(EditorPicture picture)
        {
            Change(Refresh.Everything, () =>
            {
                Picture = picture;
                Paint = null;
                Info.texturePath = null;
            });
        }

        /// <param name="paint">The front of the mask. Null takes everything off.</param>
        public void SetPaint(EditorPicture paint)
        {
            if (paint == null)
            {
                SetPicture(null);
                return;
            }

            Vector2Int size = Shape.SheetSize;
            if (paint.Texture.width != size.x || paint.Texture.height != size.y)
            {
                PixelCanvas canvas = new PixelCanvas();
                canvas.Load(paint.Texture, size.x, size.y);
                paint = new EditorPicture(canvas.Copy(paint.Texture.name)) { Drawn = true };
            }
            Texture2D finished = Shape.Finish(paint.Texture, Sheet?.Texture);
            paint = finished == paint.Texture ? paint : new EditorPicture(finished) { Drawn = true };
            Change(Refresh.Everything, () =>
            {
                Paint = paint;
                Info.texturePath = null;
            });
        }

        public void SetModel(string model)
        {
            if (model != Model)
            {
                Change(Refresh.Everything, () =>
                {
                    SwitchLook(model);
                    Info.modelType = model;
                });
            }
        }

        /// <summary>
        /// Puts the picture away and takes the one of another model, as part of a change.
        /// </summary>
        internal void SwitchLook(string model)
        {
            if (model == Model)
            {
                return;
            }
            otherLooks[Model] = (Picture, Paint);
            (Picture, Paint) = otherLooks.TryGetValue(model, out (EditorPicture, EditorPicture) look) ? look
                : MaskShape.Get(model).IsFlat ? (MaskStart.Create(), null) : ((EditorPicture)null, (EditorPicture)null);
            Info.texturePath = null;
        }

        public override string ToValidName(string text) => Names.WithPrefix(text, Plugin.ModPrefix);

        public override string CheckNewName(string name) => MaskStorage.CheckNewName(name);

        public override void SetName(string name) => Info.maskName = name;

        /// <summary>
        /// Loads the picture again if it was saved in a paint program. What was drawn here since then goes, because it was for the old one.
        /// </summary>
        /// <returns>Whether it was.</returns>
        public bool ReloadChanged()
        {
            EditorPicture picture = Picture?.Reload(a => EditorPicture.Load(a, MaxSize));
            if (picture == Picture)
            {
                return false;
            }
            (Picture, Paint) = (picture, null);
            return true;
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

        #region The picture

        /// <summary>
        /// The picture for the mask as it is now. Null for the look that the model has itself.
        /// </summary>
        public EditorPicture GetResult()
        {
            if (resultOf != (Picture, Paint, Model))
            {
                if (madeResult)
                {
                    Object.Destroy(result.Texture);
                }
                madeResult = Paint != null || Picture == null && Shape.IsFlat;
                result = madeResult ? new EditorPicture(Shape.Apply(Picture?.Texture, Picture == null ? null : GetSheet().Texture, Paint?.Texture)) : Picture;
                resultOf = (Picture, Paint, Model);
                if (result != null)
                {
                    // As JSONLoader loads it. The pictures of some models go past their edge and start again
                    result.Texture.wrapMode = TextureWrapMode.Repeat;
                }
            }
            return result;
        }

        private EditorPicture GetSheet()
        {
            if (sheetPicture != Picture || sheetModel != Model)
            {
                sheet = new EditorPicture(Shape.CreateSheet(Picture.Texture)) { Drawn = Picture.Drawn };
                (sheetPicture, sheetModel) = (Picture, Model);
            }
            return sheet;
        }

        /// <summary>
        /// The mask as the API has it, for the table.
        /// </summary>
        public CustomMask CreatePreview()
        {
            CustomMask mask = new CustomMask(JLPlugin.Plugin.PluginGuid, Name, Worn ?? LeshyAnimationController.Mask.Prospector, true);
            mask.SetModelType(MaskData.FindModel(Model) ?? MaskManager.ModelType.FlatMask);
            EditorPicture picture = GetResult();
            if (picture != null)
            {
                MaterialOverride material = new MaterialOverride();
                material.ChangeMainTexture(picture.Texture);
                mask.AddMaterialOverride(material);
            }
            return mask;
        }

        #endregion

        #region Saving

        public override void Save()
        {
            MaskData saved = WriteTo(MaskStorage.Folder);
            Info.texturePath = saved.texturePath;
            FilePath = MaskStorage.GetFilePath(Name);
            Source = null;
            HasUnsavedChanges = false;
            if (Worn == null || MaskData.FindModel(Model) == null)
            {
                // The file is complete, but without the mod that it needs JSONLoader leaves it out
                Plugin.Log.LogWarning($"{Name} is saved, but it needs a mod that is not installed");
                return;
            }
            MaskData.Register(saved, FilePath);
        }

        /// <summary>
        /// Puts the mask in the game as it is now, without saving it. The files are the ones that saving would write, so the test is of what players get.
        /// </summary>
        public CustomMask RegisterForTest()
        {
            if (Directory.Exists(CardStorage.TestFolder))
            {
                Directory.Delete(CardStorage.TestFolder, true);
            }
            WriteTo(CardStorage.TestFolder);
            string file = MaskStorage.GetFilePath(CardStorage.TestFolder, Name);
            return MaskData.Register(MaskData.FromFile(file), file);
        }

        public void UnregisterTest() => MaskData.Unregister(MaskStorage.GetFilePath(CardStorage.TestFolder, Name));

        /// <returns>What is in the file.</returns>
        private MaskData WriteTo(string folder)
        {
            Directory.CreateDirectory(folder);
            MaskData info = Info.ToJSON().FromJson<MaskData>();
            Complete(info);
            if (IsNew)
            {
                info.maskType = null;
            }
            EditorPicture picture = GetResult();
            if (picture != null && (Picture != null || Paint != null || string.IsNullOrEmpty(info.texturePath)))
            {
                info.texturePath = Name + ".png";
                picture.Save(Path.Combine(folder, info.texturePath));
            }
            File.WriteAllText(MaskStorage.GetFilePath(folder, Name), info.ToJSON());
            return info;
        }

        #endregion
    }
}
