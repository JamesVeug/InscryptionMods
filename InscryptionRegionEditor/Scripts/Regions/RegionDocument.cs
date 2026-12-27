using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DiskCardGame;
using InscryptionAPI.Regions;
using InscryptionAPI.TalkingCards.Create;
using InscryptionRegionEditor.Painting;
using TinyJson;
using UnityEngine;

namespace InscryptionRegionEditor.Regions
{
    /// <summary>
    /// The region that is being edited, in the same form as the file it is saved to.
    /// Mods that are not installed stay in there by name, so opening and saving a region does not lose them.
    /// </summary>
    public class RegionDocument
    {
        private const string TemplateRegion = "Forest";
        private const string BlankName = "MyRegion";
        private const int MaxUndoSteps = 40;

        private static readonly FieldInfo[] InfoFields = typeof(RegionSerializeInfo).GetFields(BindingFlags.Instance | BindingFlags.Public);

        private readonly List<Action> undoSteps = new List<Action>();

        // Images and AssetBundles that are part of the region: the name in the region's folder, and where the file is now
        private readonly Dictionary<string, string> files = new Dictionary<string, string>();

        public RegionSerializeInfo Info { get; private set; }

        /// <summary>The scroll itself.</summary>
        public PaintCanvas Map { get; } = new PaintCanvas("Region Editor Map");

        /// <summary>The parts of the scroll that glow in the dark.</summary>
        public PaintCanvas Glow { get; } = new PaintCanvas("Region Editor Glow");

        /// <summary>What the table shows. It is made from <see cref="Info"/>.</summary>
        public RegionData Preview { get; } = ScriptableObject.CreateInstance<RegionData>();

        /// <summary>The region this one is a copy of. Null if it is one of the player's own.</summary>
        public string Source { get; private set; }

        /// <summary>The file it was last saved to, or null.</summary>
        public string FilePath { get; private set; }

        public bool HasUnsavedChanges { get; private set; }

        public bool CanUndo => undoSteps.Count > 0;

        /// <summary>What has changed since the table was last updated.</summary>
        public Refresh PendingRefresh { get; private set; } = Refresh.Everything;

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
            Info.boardLightColor ??= ToText(Color.white);
            Info.cardsLightColor ??= ToText(Color.white);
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

            RegionData region = RegionStorage.AllRegions.First(a => a.name == regionName);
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
        /// Changes the region in one step that can be undone.
        /// </summary>
        public void Change(Refresh refresh, Action change)
        {
            RememberInfo();
            change();
            Changed(refresh);
        }

        /// <summary>
        /// Call after a change that <see cref="RememberInfo"/> or <see cref="RememberUndo"/> has been called for.
        /// </summary>
        public void Changed(Refresh refresh)
        {
            HasUnsavedChanges = true;
            PendingRefresh |= refresh;
        }

        /// <summary>
        /// A region without a glow has black as its glow color. That would hide a glow that is added to it.
        /// </summary>
        public void ShowGlow()
        {
            if (!Glow.IsEmpty && ToColor(Info.mapEmissionColor).maxColorComponent <= 0f)
            {
                Info.mapEmissionColor = ToText(Color.white);
            }
        }

        /// <summary>
        /// Shows everything again, for a table that still shows another region.
        /// </summary>
        public void RefreshAll() => PendingRefresh = Refresh.Everything;

        /// <summary>
        /// Makes the values of the region as they are now the ones that undo goes back to.
        /// </summary>
        public void RememberInfo()
        {
            string before = Info.ToJSON();
            RememberUndo(() =>
            {
                Info = before.FromJson<RegionSerializeInfo>();
                RegisterProps();
            });
        }

        /// <summary>
        /// Makes the picture as it is now the one that undo goes back to.
        /// </summary>
        public void RememberCanvas(PaintCanvas canvas)
        {
            string baseFile = canvas.BaseFile;
            string baseName = canvas.BaseName;
            Color tint = canvas.Tint;
            float brightness = canvas.Brightness;
            string glowColor = Info.mapEmissionColor;
            Color32[] pixels = canvas.HasBase ? canvas.CopyBase() : null;

            RememberUndo(() =>
            {
                canvas.RestoreBase(pixels, baseName, baseFile, tint, brightness);
                Info.mapEmissionColor = glowColor;
            });
        }

        public void RememberUndo(Action undo)
        {
            undoSteps.Add(undo);
            if (undoSteps.Count > MaxUndoSteps)
            {
                undoSteps.RemoveAt(0);
            }
        }

        public void Undo()
        {
            if (undoSteps.Count == 0)
            {
                return;
            }

            Action undo = undoSteps[undoSteps.Count - 1];
            undoSteps.RemoveAt(undoSteps.Count - 1);
            undo();
            Changed(Refresh.Everything);
        }

        /// <returns>What is wrong with the name, or null if the region has it now.</returns>
        public string Rename(string text)
        {
            string name = RegionStorage.ToValidName(text);
            if (name == Info.name)
            {
                return null;
            }

            string problem = RegionStorage.CheckNewName(name);
            if (problem == null)
            {
                Change(Refresh.None, () => SetName(name));
            }
            return problem;
        }

        /// <summary>
        /// Props of the region itself have its name in front, so those names change with it.
        /// </summary>
        public void SetName(string newName)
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
            Texture2D texture = PaintCanvas.LoadImage(path);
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

        /// <summary>
        /// Writes the region and everything it needs into its own folder, and adds it to the game.
        /// </summary>
        public void Save()
        {
            string directory = RegionStorage.GetDirectory(Info.name);
            Directory.CreateDirectory(directory);

            foreach (string file in Info.assetBundles.Concat(Info.flatProps.Select(a => a.texture)))
            {
                string target = Path.Combine(directory, file);
                if (files.TryGetValue(file, out string source) && File.Exists(source) && !RegionStorage.IsSameFile(source, target))
                {
                    File.Copy(source, target, true);
                    files[file] = target;
                }
            }

            Info.mapAlbedo = SaveCanvas(Map, directory, "map");
            Info.mapEmission = Glow.IsEmpty ? null : SaveCanvas(Glow, directory, "glow");
            if (Glow.IsEmpty)
            {
                Info.mapEmissionColor = ToText(Color.black);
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

        #region Colors

        /// <summary>
        /// Files have colors as "#RRGGBBAA" or as "255,255,255,255", so this leaves reading them to JSONLoader.
        /// </summary>
        public static Color ToColor(string text)
        {
            Color color = Color.white;
            if (!string.IsNullOrEmpty(text))
            {
                ImportExportUtils.ApplyValue(ref color, ref text, true, "Regions", "color");
            }
            return color;
        }

        public static string ToText(Color color) => "#" + ColorUtility.ToHtmlStringRGBA(color);

        #endregion
    }
}
