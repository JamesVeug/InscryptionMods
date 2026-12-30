using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using InscryptionAPI.Regions;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Regions.Pages;
using InscryptionEditorMod.Regions.Painting;
using UnityEngine;

namespace InscryptionEditorMod.Regions
{
    /// <summary>
    /// What agents can do with a region.
    /// </summary>
    internal class RegionTools : DocumentTools<RegionDocument, RegionSerializeInfo>
    {
        protected override string[] FileFields { get; } = { "mapAlbedo", "mapEmission", "assetBundles", "flatProps" };
        protected override string NameField => nameof(RegionSerializeInfo.name);

        public RegionTools(Func<RegionDocument> getDocument) : base(getDocument)
        {
        }

        #region Changing

        protected override void Prepare(Dictionary<string, object> sent, RegionSerializeInfo values)
        {
            foreach (SceneryEntrySerializedInfo scenery in FindSceneryWithoutSize(sent, values))
            {
                float? radius = scenery.radius;
                bool? perlinNoiseHeight = scenery.perlinNoiseHeight;
                PropCatalog.CopyUsualValues(scenery.prefabNames[0], scenery);
                scenery.radius = radius > 0f ? radius : scenery.radius;
                scenery.perlinNoiseHeight = perlinNoiseHeight ?? scenery.perlinNoiseHeight;
            }
            values.FillInDefaults();
        }

        protected override object Merge(FieldInfo field, object old, object value, object sent)
        {
            return value is RegionAtmosphereInfo atmosphere
                ? Merge((RegionAtmosphereInfo)old, atmosphere, (Dictionary<string, object>)sent)
                : value;
        }

        protected override void AfterChange(List<string> changed) => Document.Info.dialogueEvent.eventName = Document.Info.name;

        private static RegionAtmosphereInfo Merge(RegionAtmosphereInfo old, RegionAtmosphereInfo values, Dictionary<string, object> sent)
        {
            foreach (FieldInfo field in typeof(RegionAtmosphereInfo).GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                if (!sent.Keys.Contains(field.Name, StringComparer.OrdinalIgnoreCase))
                {
                    field.SetValue(values, field.GetValue(old));
                }
            }
            if (values.fogEnabled && string.IsNullOrEmpty(values.fogProfile))
            {
                values.fogProfile = LookPage.GetFogProfiles().FirstOrDefault();
            }
            return values;
        }

        /// <summary>
        /// Props differ a hundredfold in size, so one size for all of them would hide some and fill the table with others.
        /// </summary>
        private static IEnumerable<SceneryEntrySerializedInfo> FindSceneryWithoutSize(Dictionary<string, object> sent, RegionSerializeInfo values)
        {
            HashSet<string> known = new HashSet<string>(PropCatalog.GetNames());
            foreach (KeyValuePair<string, object> field in sent)
            {
                List<SceneryEntrySerializedInfo> entries = SameName(field.Key, nameof(RegionSerializeInfo.scarceScenery)) ? values.scarceScenery.Cast<SceneryEntrySerializedInfo>().ToList()
                    : SameName(field.Key, nameof(RegionSerializeInfo.fillerScenery)) ? values.fillerScenery : null;
                if (entries == null || !(field.Value is List<object> sentEntries))
                {
                    continue;
                }

                for (int i = 0; i < entries.Count; i++)
                {
                    Dictionary<string, object> entry = (Dictionary<string, object>)sentEntries[i];
                    if (!entry.ContainsKey("minScale") && !entry.ContainsKey("maxScale") && entries[i].prefabNames.Count > 0 && known.Contains(entries[i].prefabNames[0]))
                    {
                        yield return entries[i];
                    }
                }
            }
        }

        protected override IEnumerable<(string Field, string Catalog, IEnumerable<string> Names)> GetNames()
        {
            RegionSerializeInfo info = Document.Info;
            yield return (nameof(info.terrainCards), "terrain", info.terrainCards);
            yield return (nameof(info.likelyCards), "deckCards", info.likelyCards);
            yield return (nameof(info.encounters), "encounters", info.encounters);
            yield return (nameof(info.bossPrepEncounter), "encounters", new[] { info.bossPrepEncounter });
            yield return (nameof(info.dominantTribes), "tribes", info.dominantTribes);
            yield return (nameof(info.bosses), "bosses", info.bosses);
            yield return (nameof(info.consumableItems), "items", info.consumableItems);
            yield return (nameof(info.mapParticles), "particles", info.mapParticles);
            yield return (nameof(info.ambientLoopId), "sounds", new[] { info.ambientLoopId });
            yield return (nameof(info.atmosphere), "fog", new[] { info.atmosphere.fogProfile });
            yield return (nameof(info.scarceScenery), "props", info.scarceScenery.SelectMany(a => a.prefabNames));
            yield return (nameof(info.fillerScenery), "props", info.fillerScenery.SelectMany(a => a.prefabNames));
            yield return (nameof(info.predefinedScenery), "props", info.predefinedScenery.SelectMany(a => a.prefabNames));
        }

        public override string SetPicture(AgentArguments arguments)
        {
            string slot = arguments.Has("slot") ? arguments.Text("slot") : "map";
            PaintCanvas canvas = slot == "map" ? Document.Map
                : slot == "glow" ? Document.Glow
                : throw new ArgumentException("A region has the pictures map and glow");
            string path = arguments.Has("path") ? CheckFile(arguments.Text("path")) : null;

            Document.RememberCanvas(canvas);
            if (path != null && !canvas.SetBaseFile(path))
            {
                throw new ArgumentException($"{path} is not a PNG or JPG");
            }
            if (arguments.Has("tint"))
            {
                canvas.Tint = ColorText.ToColor(arguments.Text("tint"));
            }
            if (arguments.Has("brightness"))
            {
                canvas.Brightness = Mathf.Clamp(arguments.Number("brightness"), 0f, 2f);
            }

            Document.ShowGlow();
            Document.Changed(Refresh.Textures);
            return canvas.BaseName;
        }

        public override List<string> Import(string path)
        {
            List<string> props = null;
            if (EditorStorage.IsImage(path))
            {
                Document.Change(Refresh.Scenery, () =>
                {
                    string prop = Document.AddFlatProp(path);
                    props = prop == null ? null : new List<string> { prop };
                });
            }
            else
            {
                Document.Change(Refresh.Scenery | Refresh.Particles, () => props = Document.AddAssetBundle(path));
            }

            if (props == null)
            {
                Document.CancelChange();
                throw new ArgumentException($"Could not load {path}. It has to be a PNG, a JPG or an AssetBundle of Unity 2019.4 that no mod has loaded");
            }
            return props;
        }

        #endregion

        public override void AddStatus(Dictionary<string, object> status)
        {
            status["seed"] = MapPreview.Seed;
            status["progress"] = MapPreview.MaxProgress > 0f ? MapPreview.Progress / MapPreview.MaxProgress : 0f;
        }

        public override void View(AgentArguments arguments)
        {
            if (arguments.Flag("randomSeed"))
            {
                MapPreview.Shuffle();
            }
            else if (arguments.Has("seed"))
            {
                MapPreview.SetSeed((int)arguments.Number("seed"));
            }
            if (arguments.Has("progress"))
            {
                MapPreview.SetProgress(arguments.Number("progress") * MapPreview.MaxProgress);
            }
        }
    }
}
