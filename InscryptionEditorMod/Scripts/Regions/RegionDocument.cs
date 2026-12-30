using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiskCardGame;
using InscryptionAPI.Regions;
using InscryptionAPI.TalkingCards.Create;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Regions.Painting;
using TinyJson;
using UnityEngine;

namespace InscryptionEditorMod.Regions
{
    /// <summary>
    /// The region that is being edited, in the same form as the file it is saved to.
    /// Mods that are not installed stay in there by name, so opening and saving a region does not lose them.
    /// </summary>
    public class RegionDocument : EditorDocument
    {
        private const string TemplateRegion = "Forest";
        private const string BlankName = "MyRegion";

        private static readonly FieldInfo[] InfoFields = typeof(RegionSerializeInfo).GetFields(BindingFlags.Instance | BindingFlags.Public);

        // Images and AssetBundles that are part of the region: the name in the region's folder, and where the file is now
        private readonly Dictionary<string, string> files = new Dictionary<string, string>();

        public RegionSerializeInfo Info { get; private set; }

        public override string Name => Info.name;
        public override object Values => Info;

        /// <summary>The scroll itself.</summary>
        public PaintCanvas Map { get; } = new PaintCanvas("Editor Map");

        /// <summary>The parts of the scroll that glow in the dark.</summary>
        public PaintCanvas Glow { get; } = new PaintCanvas("Editor Glow");

        /// <summary>What the table shows. It is made from <see cref="Info"/>.</summary>
        public RegionData Preview { get; } = ScriptableObject.CreateInstance<RegionData>();

        private RegionDocument(RegionSerializeInfo info)
        {
            Info = info;
            Info.terrainCards ??= new List<string>();
            Info.likelyCards ??= new List<string>();
            Info.dominantTribes ??= new List<string>();
            Info.encounters ??= new List<string>();
            Info.bosses ??= new List<string>();
            Info.consumableItems ??= new List<string>();
            Info.mapParticles ??= new List<string>();
            Info.assetBundles ??= new List<string>();
            Info.flatProps ??= new List<FlatPropInfo>();
            Info.fillerScenery ??= new List<SceneryEntrySerializedInfo>();
            Info.scarceScenery ??= new List<ScarceSceneryEntrySerializedInfo>();
            Info.predefinedScenery ??= new List<PredefinedEntrySerializedInfo>();
            Info.atmosphere ??= new RegionAtmosphereInfo { fogAlpha = 1f };
            Info.boardLightColor ??= ColorText.ToText(Color.white);
            Info.cardsLightColor ??= ColorText.ToText(Color.white);
            Info.dialogueEvent ??= new DialogueEventStrings(Info.name, new string[0], new string[0][]);
        }

        #region Opening

        public static RegionDocument CreateBlank()
        {
            RegionData template = RegionManager.AllRegionsCopy.First(a => a.name == TemplateRegion);
            RegionDocument document = CopyOf(template, RegionStorage.GetFreeName(BlankName));
            document.Source = null;
            return document;
        }

        /// <summary>
        /// One of the player's own regions to continue with, or a copy of any other region.
        /// </summary>
        /// <param name="copyName">The name for a copy. Null picks one.</param>
        public static RegionDocument Open(string regionName, string copyName = null)
        {
            if (RegionStorage.IsOwnRegion(regionName) && copyName == null)
            {
                return FromFile(RegionStorage.GetFilePath(regionName));
            }

            RegionData region = GameLists.Regions.First(a => a.name == regionName);
            return CopyOf(region, copyName ?? RegionStorage.GetFreeName("My" + regionName));
        }

        /// <summary>
        /// A copy of any region in the game, under a new name. The original is never changed.
        /// </summary>
        public static RegionDocument CopyOf(RegionData region, string newName)
        {
            RegionDocument document = new RegionDocument(RegionSerializeInfo.FromRegion(region)) { Source = region.name };
            document.Map.SetBase(region.mapAlbedo, region.name);
            if (region.mapEmission != null)
            {
                document.Glow.SetBase(region.mapEmission, region.name);
            }
            document.SetName(newName);
            return document;
        }

        /// <summary>
        /// Opens a region the player has saved, to continue with it.
        /// </summary>
        public static RegionDocument FromFile(string path)
        {
            RegionDocument document = new RegionDocument(RegionSerializeInfo.FromFile(path)) { FilePath = path };
            RegionSerializeInfo info = document.Info;

            document.LoadCanvas(document.Map, info.mapAlbedo);
            document.LoadCanvas(document.Glow, info.mapEmission);

            foreach (string file in info.assetBundles.Concat(info.flatProps.Select(a => a.texture)))
            {
                document.files[file] = Path.Combine(Path.GetDirectoryName(path), file);
            }
            document.RegisterProps();
            return document;
        }

        private void LoadCanvas(PaintCanvas canvas, string file)
        {
            if (string.IsNullOrEmpty(file))
            {
                return;
            }

            string path = Path.Combine(Path.GetDirectoryName(FilePath), file);
            if (!File.Exists(path) || !canvas.SetBaseFile(path))
            {
                Plugin.Log.LogWarning($"Could not load image {file} of region {Info.name}");
            }
        }

        #endregion

        #region Changes

        /// <summary>
        /// A region without a glow has black as its glow color. That would hide a glow that is added to it.
        /// </summary>
        public void ShowGlow()
        {
            if (!Glow.IsEmpty && ColorText.ToColor(Info.mapEmissionColor).maxColorComponent <= 0f)
            {
                Info.mapEmissionColor = ColorText.ToText(Color.white);
            }
        }

        protected override Action TakeSnapshot()
        {
            string before = Info.ToJSON();
            return () =>
            {
                Info = before.FromJson<RegionSerializeInfo>();
                RegisterProps();
            };
        }

        /// <summary>
        /// Makes the picture as it is now the one that undo goes back to.
        /// </summary>
        public void RememberCanvas(PaintCanvas canvas) => Remember(() => TakeSnapshot(canvas));

        private Action TakeSnapshot(PaintCanvas canvas)
        {
            string baseFile = canvas.BaseFile;
            string baseName = canvas.BaseName;
            Color tint = canvas.Tint;
            float brightness = canvas.Brightness;
            string glowColor = Info.mapEmissionColor;
            Color32[] pixels = canvas.HasBase ? canvas.CopyBase() : null;

            return () =>
            {
                canvas.RestoreBase(pixels, baseName, baseFile, tint, brightness);
                Info.mapEmissionColor = glowColor;
            };
        }

        public override string ToValidName(string text) => EditorStorage.ToFileName(text);

        public override string CheckNewName(string name) => RegionStorage.CheckNewName(name);

        /// <summary>
        /// Props of the region itself have its name in front, so those names change with it.
        /// </summary>
        public override void SetName(string newName)
        {
            string oldPrefix = Info.name + "/";
            HashSet<string> ownProps = new HashSet<string>(GetOwnProps());
            foreach (SceneryEntrySerializedInfo scenery in AllScenery())
            {
                scenery.prefabNames = scenery.prefabNames
                    .Select(a => ownProps.Contains(a) ? newName + "/" + a.Substring(oldPrefix.Length) : a).ToList();
            }

            Info.name = newName;
            Info.dialogueEvent.eventName = newName;
            RegisterProps();
        }

        public IEnumerable<SceneryEntrySerializedInfo> AllScenery()
        {
            return Info.scarceScenery.Concat(Info.fillerScenery).Concat(Info.predefinedScenery);
        }

        #endregion

        #region Own props

        /// <summary>
        /// The names of the props that come with this region, as they are used in the scenery.
        /// </summary>
        public List<string> GetOwnProps()
        {
            List<string> names = Info.flatProps.Select(a => Info.name + "/" + a.name).ToList();
            foreach (string bundle in Info.assetBundles)
            {
                if (files.TryGetValue(bundle, out string path) && File.Exists(path))
                {
                    names.AddRange(RegionProps.AddAssetBundle(Info.name, path) ?? new List<string>());
                }
            }
            return names;
        }

        /// <returns>The name of the prop, or null if the file is not an image.</returns>
        public string AddFlatProp(string path)
        {
            string file = Path.GetFileName(path);
            string name = Path.GetFileNameWithoutExtension(path);
            FlatPropInfo prop = new FlatPropInfo { name = name, texture = file };
            if (!RegisterFlatProp(prop, path))
            {
                return null;
            }

            files[file] = path;
            Info.flatProps.RemoveAll(a => a.name == name);
            Info.flatProps.Add(prop);
            return Info.name + "/" + name;
        }

        /// <returns>The names of the props in the bundle, or null if it could not be loaded.</returns>
        public List<string> AddAssetBundle(string path)
        {
            string file = Path.GetFileName(path);
            int particlesBefore = RegionProps.GetParticles(Info.name).Count;
            List<string> props = RegionProps.AddAssetBundle(Info.name, path);
            if (props?.Count > 0 || RegionProps.GetParticles(Info.name).Count > particlesBefore)
            {
                files[file] = path;
                if (!Info.assetBundles.Contains(file))
                {
                    Info.assetBundles.Add(file);
                }
            }
            return props;
        }

        public void RemoveOwnFile(string file)
        {
            HashSet<string> before = new HashSet<string>(GetOwnProps());
            Info.assetBundles.Remove(file);
            Info.flatProps.RemoveAll(a => a.texture == file);

            before.ExceptWith(GetOwnProps());
            foreach (SceneryEntrySerializedInfo scenery in AllScenery())
            {
                scenery.prefabNames.RemoveAll(before.Contains);
            }
        }

        private void RegisterProps()
        {
            GetOwnProps();
            foreach (FlatPropInfo prop in Info.flatProps)
            {
                if (files.TryGetValue(prop.texture, out string path) && File.Exists(path))
                {
                    RegisterFlatProp(prop, path);
                }
            }
        }

        private bool RegisterFlatProp(FlatPropInfo prop, string path)
        {
            Texture2D texture = Pictures.Load(path);
            if (texture == null)
            {
                return false;
            }
            RegionProps.AddFlatProp(Info.name, prop.name, texture);
            return true;
        }

        #endregion

        /// <summary>
        /// Brings <see cref="Preview"/> up to date.
        /// </summary>
        /// <returns>What has to change on the table.</returns>
        public Refresh UpdatePreview()
        {
            Refresh refresh = PendingRefresh;
            PendingRefresh = Refresh.None;
            if (refresh == Refresh.None)
            {
                return refresh;
            }

            RegionSerializeInfo info = new RegionSerializeInfo();
            foreach (FieldInfo field in InfoFields)
            {
                field.SetValue(info, field.GetValue(Info));
            }

            // The canvases have the textures, and looking up every card of the region is too slow for each step of a slider
            info.mapAlbedo = null;
            info.mapEmission = null;
            if ((refresh & Refresh.Contents) == 0)
            {
                info.terrainCards = info.likelyCards = info.encounters = info.bosses = info.consumableItems = info.dominantTribes = null;
                info.bossPrepEncounter = null;
            }

            info.Apply(Preview, null);
            Preview.mapAlbedo = Map.Texture;
            Preview.mapEmission = Glow.IsEmpty ? null : Glow.Texture;
            if (Glow.IsEmpty)
            {
                Preview.mapEmissionColor = Color.black;
            }
            return refresh;
        }

        public override void Save()
        {
            string directory = RegionStorage.GetDirectory(Info.name);
            Directory.CreateDirectory(directory);

            foreach (string file in Info.assetBundles.Concat(Info.flatProps.Select(a => a.texture)))
            {
                string target = Path.Combine(directory, file);
                if (files.TryGetValue(file, out string source) && File.Exists(source) && !EditorStorage.IsSameFile(source, target))
                {
                    File.Copy(source, target, true);
                    files[file] = target;
                }
            }

            Info.mapAlbedo = SaveCanvas(Map, directory, "map");
            Info.mapEmission = Glow.IsEmpty ? null : SaveCanvas(Glow, directory, "glow");
            if (Glow.IsEmpty)
            {
                Info.mapEmissionColor = ColorText.ToText(Color.black);
            }

            string path = RegionStorage.GetFilePath(Info.name);
            File.WriteAllText(path, Info.ToJSON());

            // A copy, so changes from here on do not end up in the game before the next save
            RegionSerializeInfo.Register(RegionSerializeInfo.FromFile(path), directory);

            FilePath = path;
            Source = null;
            HasUnsavedChanges = false;
        }

        private string SaveCanvas(PaintCanvas canvas, string directory, string suffix)
        {
            string file = $"{Info.name}_{suffix}.png";
            string path = Path.Combine(directory, file);
            File.WriteAllBytes(path, canvas.Texture.EncodeToPNG());
            return file;
        }
    }
}
