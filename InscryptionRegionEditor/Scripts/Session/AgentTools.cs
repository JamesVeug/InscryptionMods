using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using DiskCardGame;
using InscryptionAPI.Regions;
using InscryptionRegionEditor.Book;
using InscryptionRegionEditor.Painting;
using InscryptionRegionEditor.Pages;
using InscryptionRegionEditor.Regions;
using TinyJson;
using UnityEngine;

namespace InscryptionRegionEditor.Session
{
    /// <summary>
    /// The editor for AI agents, as tools of InscryptionMCP. They change the same document as the book does, so everything they do is on the table to see.
    /// </summary>
    internal static class AgentTools
    {
        private const string MenuScene = "Ascension_Configure";
        private const float OpenTimeout = 25f;
        private const int DefaultLimit = 100;

        private const string NoArguments = "{\"type\":\"object\",\"properties\":{}}";
        private const string Discard = "\"discard\":{\"type\":\"boolean\",\"description\":\"Lose changes that are not saved\"}";

        // These belong to files, which have their own tools
        private static readonly string[] FileFields = { "mapAlbedo", "mapEmission", "assetBundles", "flatProps" };

        private static MonoBehaviour runner;

        private static EditorController Editor
        {
            get
            {
                if (!EditorSession.Active || EditorController.Instance == null || !EditorController.Instance.Ready)
                {
                    throw new InvalidOperationException("The editor is not open. Use region_editor_open first");
                }
                return EditorController.Instance;
            }
        }

        private static RegionDocument Document => EditorSession.Document;

        public static void Register(MonoBehaviour plugin, Action<IDictionary<string, object>> addTool)
        {
            runner = plugin;

            void Add(string name, string description, string schema, bool readOnly, Func<Arguments, object> run)
            {
                addTool(new Dictionary<string, object>
                {
                    ["name"] = name,
                    ["description"] = description,
                    ["inputSchema"] = schema,
                    ["readOnly"] = readOnly,
                    ["handler"] = (Func<string, string>)(json => ToJson(run(new Arguments(json))))
                });
            }

            addTool(new Dictionary<string, object>
            {
                ["name"] = "open",
                ["description"] = "Opens the region editor from the Kaycee's Mod menu and waits until it can be used. Real runs and the save are not touched.",
                ["inputSchema"] = NoArguments,
                ["handler"] = (Func<string, Task<string>>)Open
            });
            Add("status", "What is open in the editor: the region, whether it is saved and where, the seed, the page of the book.", NoArguments, true, _ => GetStatus());
            Add("list", "The names that a region can use, from the game and the installed mods. Use these names in region_editor_set.",
                "{\"type\":\"object\",\"required\":[\"what\"],\"properties\":{\"what\":{\"type\":\"string\",\"enum\":[" + string.Join(",", Catalogs.Keys.Select(a => $"\"{a}\"")) + "]}," +
                "\"search\":{\"type\":\"string\",\"description\":\"Only names with this in it\"},\"limit\":{\"type\":\"integer\",\"description\":\"Default 100\"}}}", true, List);
            Add("load", "Puts a region on the table. One of the user's own regions is opened to continue with; any other becomes a copy with a new name, and the original stays as it is.",
                "{\"type\":\"object\",\"required\":[\"region\"],\"properties\":{\"region\":{\"type\":\"string\"},\"as\":{\"type\":\"string\",\"description\":\"Make a copy with this name\"}," + Discard + "}}", false, Load);
            Add("new", "Starts a new region from the Forest.",
                "{\"type\":\"object\",\"required\":[\"name\"],\"properties\":{\"name\":{\"type\":\"string\"}," + Discard + "}}", false, New);
            Add("get", "The region as it is now, as in its _region.jldr2 file.",
                "{\"type\":\"object\",\"properties\":{\"fields\":{\"type\":\"array\",\"items\":{\"type\":\"string\"},\"description\":\"Only these fields\"}}}", true, Get);
            Add("set", "Changes fields of the region, in the form region_editor_get gives them. Only the fields you send change; a list replaces the old list. " +
                       "A prop entry without minScale and maxScale gets the usual size of that prop. The answer names everything the game does not know. One call is one undo step.",
                "{\"type\":\"object\",\"required\":[\"region\"],\"properties\":{\"region\":{\"type\":\"object\",\"description\":\"For example {\\\"boardLightColor\\\":\\\"#FFE08AFF\\\",\\\"bosses\\\":[\\\"AnglerBoss\\\"]}\"}}}", false, Set);
            Add("picture", "Sets the picture of the map (the scroll, 1024 x 1024 is best) or of its glow (black does not glow) from a PNG or JPG. While it is open, saving that file again also changes the map.",
                "{\"type\":\"object\",\"properties\":{\"path\":{\"type\":\"string\",\"description\":\"Full path\"},\"glow\":{\"type\":\"boolean\",\"description\":\"The glow instead of the map\"}," +
                "\"tint\":{\"type\":\"string\",\"description\":\"#RRGGBB\"},\"brightness\":{\"type\":\"number\",\"description\":\"0 to 2, 1 is as it is\"}}}", false, SetPicture);
            Add("import", "Adds the user's own prop to the region: a PNG that stands up on the map, or an AssetBundle made with Unity 2019.4. The answer has the names for scarceScenery and fillerScenery.",
                "{\"type\":\"object\",\"required\":[\"path\"],\"properties\":{\"path\":{\"type\":\"string\",\"description\":\"Full path\"}}}", false, Import);
            Add("view", "What the table shows: another random map (seed), further along the path, a page of the book, or the map without the book.",
                "{\"type\":\"object\",\"properties\":{\"seed\":{\"type\":\"integer\",\"description\":\"0 to 99999. The same seed gives the same map\"},\"randomSeed\":{\"type\":\"boolean\"}," +
                "\"progress\":{\"type\":\"number\",\"description\":\"0 is the start of the path, 1 the boss\"},\"page\":{\"type\":\"string\",\"description\":\"Region, Map, Paint, Look, Props, Import, Fights, Cards or Leshy\"}," +
                "\"bookPage\":{\"type\":\"integer\",\"description\":\"From 1, for pages that are longer than the book\"},\"book\":{\"type\":\"boolean\",\"description\":\"false puts the book away\"}}}", false, View);
            Add("undo", "Takes back the last change.", NoArguments, false, _ => Undo());
            Add("save", "Writes the region to its own folder in BepInEx/plugins, where JSONLoader loads it without the editor. The answer has the folder.", NoArguments, false, _ => Save());
            Add("close", "Leaves the editor, back to the Kaycee's Mod menu.", "{\"type\":\"object\",\"properties\":{" + Discard + "}}", false, Close);
            Add("test_run", "Test aid, only for a test copy of the game with its own save: puts the run in progress at the start of a region, to see it as players do. The editor has to be closed.",
                "{\"type\":\"object\",\"required\":[\"region\"],\"properties\":{\"region\":{\"type\":\"string\"}}}", false, TestRun);
        }

        #region Opening and closing

        private static Task<string> Open(string json)
        {
            if (!EditorSession.Active)
            {
                if (SceneLoader.ActiveSceneName != MenuScene)
                {
                    throw new InvalidOperationException("The editor opens from the Kaycee's Mod menu. Go there first (menu_open)");
                }
                EditorSession.Open();
            }

            TaskCompletionSource<string> opened = new TaskCompletionSource<string>();
            runner.StartCoroutine(WaitUntilReady(opened));
            return opened.Task;
        }

        private static IEnumerator WaitUntilReady(TaskCompletionSource<string> opened)
        {
            float end = Time.realtimeSinceStartup + OpenTimeout;
            while (EditorController.Instance == null || !EditorController.Instance.Ready)
            {
                if (Time.realtimeSinceStartup > end)
                {
                    opened.SetException(new InvalidOperationException("The editor is still opening. Look at region_editor_status in a few seconds"));
                    yield break;
                }
                yield return null;
            }
            opened.SetResult(ToJson(GetStatus()));
        }

        private static object Close(Arguments arguments)
        {
            _ = Editor;
            CheckSaved(arguments);
            EditorSession.Close();
            return new Dictionary<string, object> { ["closed"] = true };
        }

        private static object Load(Arguments arguments)
        {
            EditorController editor = Editor;
            CheckSaved(arguments);

            string region = arguments.Text("region");
            if (!RegionStorage.AllRegions.Exists(a => a.name == region))
            {
                throw new ArgumentException($"There is no region {region}. region_editor_list has the names");
            }

            string copyName = arguments.Has("as") ? CheckName(arguments.Text("as")) : null;
            editor.Show(RegionDocument.Open(region, copyName));
            return GetStatus();
        }

        private static object New(Arguments arguments)
        {
            EditorController editor = Editor;
            CheckSaved(arguments);

            string name = CheckName(arguments.Text("name"));
            RegionDocument document = RegionDocument.CreateBlank();
            document.SetName(name);
            editor.Show(document);
            return GetStatus();
        }

        private static string CheckName(string text)
        {
            string name = RegionStorage.ToValidName(text);
            string problem = RegionStorage.CheckNewName(name);
            return problem == null ? name : throw new ArgumentException(problem);
        }

        private static void CheckSaved(Arguments arguments)
        {
            if (Document.HasUnsavedChanges && !arguments.Flag("discard"))
            {
                throw new InvalidOperationException($"{Document.Info.name} has changes that are not saved. Save it, or send discard: true to lose them");
            }
        }

        private static object Save()
        {
            if (!Editor.Save())
            {
                throw new InvalidOperationException("Could not save. The reason is in the log");
            }

            string directory = Path.GetDirectoryName(Document.FilePath);
            return new Dictionary<string, object>
            {
                ["saved"] = Document.Info.name,
                ["folder"] = directory,
                ["files"] = Directory.GetFiles(directory).Select(Path.GetFileName).ToList()
            };
        }

        #endregion

        /// <summary>
        /// This changes the run in the save, so it refuses to work on the player's own.
        /// </summary>
        private static object TestRun(Arguments arguments)
        {
            string ownSave = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "SaveFile.gwsave"));
            if (RegionStorage.IsSameFile(SaveManager.SaveFilePath, ownSave))
            {
                throw new InvalidOperationException("This is the player's own save. Only a test copy of the game with its own save can do this");
            }
            if (EditorSession.Active)
            {
                throw new InvalidOperationException("Close the editor first");
            }
            if (!SaveFile.IsAscension || AscensionSaveData.Data.currentRun == null)
            {
                throw new InvalidOperationException("There is no run in progress. Start one first (run_start)");
            }

            string region = arguments.Text("region");
            int index = RegionManager.AllRegionsCopy.FindIndex(a => a.name == region);
            if (index < 0)
            {
                throw new ArgumentException($"There is no region {region}. region_editor_list has the names");
            }

            RunState.Run.regionOrder[RunState.Run.regionTier] = index;
            RunState.Run.map = null;
            LoadingScreenManager.LoadScene("Part1_Cabin");
            return new Dictionary<string, object> { ["region"] = region };
        }

        #region Reading

        private static object GetStatus()
        {
            bool ready = EditorSession.Active && EditorController.Instance != null && EditorController.Instance.Ready;
            if (!ready)
            {
                return new Dictionary<string, object> { ["open"] = false, ["opening"] = EditorSession.Active };
            }

            return new Dictionary<string, object>
            {
                ["open"] = true,
                ["region"] = Document.Info.name,
                ["copyOf"] = Document.Source,
                ["file"] = Document.FilePath,
                ["unsavedChanges"] = Document.HasUnsavedChanges,
                ["seed"] = MapPreview.Seed,
                ["progress"] = MapPreview.MaxProgress > 0f ? MapPreview.Progress / MapPreview.MaxProgress : 0f,
                ["page"] = Editor.Book.CurrentPage.Tab,
                ["importFolder"] = RegionStorage.ImportFolder
            };
        }

        private static readonly Dictionary<string, Func<List<PickerOption>>> Catalogs = new Dictionary<string, Func<List<PickerOption>>>
        {
            ["regions"] = () => RegionStorage.AllRegions.Select(a => new PickerOption(a.name, null, RegionStorage.IsOwnRegion(a.name) ? "The user's own" : null)).ToList(),
            ["props"] = () => ToOptions(PropCatalog.GetNames()),
            ["particles"] = () => ToOptions(LookPage.GetParticles(Document?.Info.name)),
            ["fog"] = () => ToOptions(LookPage.GetFogProfiles()),
            ["sounds"] = () => ToOptions(LookPage.GetLoops()),
            ["encounters"] = FightsPage.GetEncounters,
            ["bosses"] = FightsPage.GetBosses,
            ["cards"] = CardsPage.GetLikelyCards,
            ["terrain"] = CardsPage.GetTerrainCards,
            ["tribes"] = CardsPage.GetTribes,
            ["items"] = CardsPage.GetItems
        };

        private static List<PickerOption> ToOptions(IEnumerable<string> names) => names.Select(a => new PickerOption(a)).ToList();

        private static object List(Arguments arguments)
        {
            string what = arguments.Text("what");
            if (!Catalogs.TryGetValue(what, out Func<List<PickerOption>> getOptions))
            {
                throw new ArgumentException($"There is no list {what}. The lists are {string.Join(", ", Catalogs.Keys)}");
            }

            string search = arguments.Has("search") ? arguments.Text("search") : string.Empty;
            List<PickerOption> found = getOptions().FindAll(a => Contains(a.Id, search) || Contains(a.Label, search) || Contains(a.Hint, search));
            int limit = arguments.Has("limit") ? (int)arguments.Number("limit") : DefaultLimit;
            return new Dictionary<string, object>
            {
                ["total"] = found.Count,
                ["names"] = found.Take(limit).Select(ToEntry).ToList()
            };
        }

        /// <summary>The name to use, and what the book says about it if that is more than the name.</summary>
        private static object ToEntry(PickerOption option)
        {
            Dictionary<string, object> entry = new Dictionary<string, object> { ["name"] = option.Id };
            if (!string.IsNullOrEmpty(option.Label) && option.Label != option.Id)
            {
                entry["title"] = option.Label;
            }
            if (!string.IsNullOrEmpty(option.Hint) && option.Hint != option.Id)
            {
                entry["note"] = option.Hint;
            }
            return entry.Count == 1 ? option.Id : (object)entry;
        }

        private static bool Contains(string text, string search) => text != null && text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

        private static object Get(Arguments arguments)
        {
            _ = Editor;
            List<string> fields = arguments.Has("fields") ? arguments.Texts("fields") : null;
            return Fields.Where(a => fields == null || fields.Contains(a.Name, StringComparer.OrdinalIgnoreCase))
                .ToDictionary(a => a.Name, a => a.GetValue(Document.Info));
        }

        #endregion

        #region Changing

        private static readonly FieldInfo[] Fields = typeof(RegionSerializeInfo).GetFields(BindingFlags.Instance | BindingFlags.Public);

        private static object Set(Arguments arguments)
        {
            EditorController editor = Editor;
            Dictionary<string, object> sent = arguments.Object("region");
            List<FieldInfo> changed = sent.Keys.Select(FindField).ToList();

            RegionSerializeInfo values = ToJson(sent).FromJson<RegionSerializeInfo>();
            FieldInfo empty = changed.Find(a => a.GetValue(values) == null);
            if (empty != null)
            {
                throw new ArgumentException($"Could not read {empty.Name}. region_editor_get shows its form");
            }

            // Renaming has its own rules and undo step
            FieldInfo name = changed.Find(a => a.Name == nameof(RegionSerializeInfo.name));
            if (name != null)
            {
                changed.Remove(name);
                string problem = Document.Rename(values.name);
                if (problem != null)
                {
                    throw new ArgumentException(problem);
                }
            }

            foreach (SceneryEntrySerializedInfo scenery in FindSceneryWithoutSize(sent, values))
            {
                float radius = scenery.radius;
                PropCatalog.CopyUsualValues(scenery.prefabNames[0], scenery);
                scenery.radius = radius > 0f ? radius : scenery.radius;
            }

            if (changed.Count > 0)
            {
                Document.Change(Refresh.Everything, () =>
                {
                    foreach (FieldInfo field in changed)
                    {
                        field.SetValue(Document.Info, field.Name == nameof(RegionSerializeInfo.atmosphere)
                            ? Merge(Document.Info.atmosphere, values.atmosphere, (Dictionary<string, object>)sent.First(a => SameName(a.Key, field.Name)).Value)
                            : field.GetValue(values));
                    }
                    Document.Info.dialogueEvent.eventName = Document.Info.name;
                });
            }
            editor.Book.Rebuild();

            return new Dictionary<string, object>
            {
                ["region"] = Document.Info.name,
                ["changed"] = sent.Keys.ToList(),
                ["unknownNames"] = FindUnknownNames(changed)
            };
        }

        private static FieldInfo FindField(string name)
        {
            if (FileFields.Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"{name} belongs to a file. Use region_editor_picture or region_editor_import");
            }
            return Fields.FirstOrDefault(a => SameName(a.Name, name))
                ?? throw new ArgumentException($"A region has no {name}. It has {string.Join(", ", Fields.Select(a => a.Name).Except(FileFields))}");
        }

        private static bool SameName(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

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
                    if (!entry.ContainsKey("radius"))
                    {
                        entries[i].radius = 0f;
                    }
                    if (!entry.ContainsKey("minScale") && !entry.ContainsKey("maxScale") && entries[i].prefabNames.Count > 0 && known.Contains(entries[i].prefabNames[0]))
                    {
                        yield return entries[i];
                    }
                }
            }
        }

        private static Dictionary<string, object> FindUnknownNames(List<FieldInfo> changed)
        {
            RegionSerializeInfo info = Document.Info;
            Dictionary<string, object> unknown = new Dictionary<string, object>();

            void Check(string field, string catalog, IEnumerable<string> names)
            {
                if (changed.Exists(a => a.Name == field))
                {
                    List<string> missing = names.Where(a => !string.IsNullOrEmpty(a)).Except(Catalogs[catalog]().Select(a => a.Id)).ToList();
                    if (missing.Count > 0)
                    {
                        unknown[field] = missing;
                    }
                }
            }

            Check(nameof(info.terrainCards), "terrain", info.terrainCards);
            Check(nameof(info.likelyCards), "cards", info.likelyCards);
            Check(nameof(info.encounters), "encounters", info.encounters);
            Check(nameof(info.bossPrepEncounter), "encounters", new[] { info.bossPrepEncounter });
            Check(nameof(info.dominantTribes), "tribes", info.dominantTribes);
            Check(nameof(info.bosses), "bosses", info.bosses);
            Check(nameof(info.consumableItems), "items", info.consumableItems);
            Check(nameof(info.mapParticles), "particles", info.mapParticles);
            Check(nameof(info.ambientLoopId), "sounds", new[] { info.ambientLoopId });
            Check(nameof(info.atmosphere), "fog", new[] { info.atmosphere.fogProfile });
            Check(nameof(info.scarceScenery), "props", info.scarceScenery.SelectMany(a => a.prefabNames));
            Check(nameof(info.fillerScenery), "props", info.fillerScenery.SelectMany(a => a.prefabNames));
            Check(nameof(info.predefinedScenery), "props", info.predefinedScenery.SelectMany(a => a.prefabNames));
            return unknown;
        }

        private static object SetPicture(Arguments arguments)
        {
            EditorController editor = Editor;
            PaintCanvas canvas = arguments.Flag("glow") ? Document.Glow : Document.Map;
            string path = arguments.Has("path") ? CheckFile(arguments.Text("path")) : null;

            Document.RememberCanvas(canvas);
            if (path != null && !canvas.SetBaseFile(path))
            {
                throw new ArgumentException($"{path} is not a PNG or JPG");
            }
            if (arguments.Has("tint"))
            {
                canvas.Tint = RegionDocument.ToColor(arguments.Text("tint"));
            }
            if (arguments.Has("brightness"))
            {
                canvas.Brightness = Mathf.Clamp(arguments.Number("brightness"), 0f, 2f);
            }

            Document.ShowGlow();
            Document.Changed(Refresh.Textures);
            editor.Book.Rebuild();
            return new Dictionary<string, object> { ["picture"] = canvas.BaseName };
        }

        private static object Import(Arguments arguments)
        {
            EditorController editor = Editor;
            string path = CheckFile(arguments.Text("path"));

            List<string> props = null;
            if (RegionStorage.IsImage(path))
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
                Document.Undo();
                throw new ArgumentException($"Could not load {path}. It has to be a PNG, a JPG or an AssetBundle of Unity 2019.4 that no mod has loaded");
            }
            editor.Book.Rebuild();
            return new Dictionary<string, object> { ["props"] = props };
        }

        private static string CheckFile(string path) => File.Exists(path) ? path : throw new ArgumentException($"There is no file {path}");

        private static object Undo()
        {
            EditorController editor = Editor;
            if (!Document.CanUndo)
            {
                throw new InvalidOperationException("Nothing to undo");
            }
            Document.Undo();
            editor.Book.Rebuild();
            return GetStatus();
        }

        private static object View(Arguments arguments)
        {
            EditorBook book = Editor.Book;
            if (arguments.Has("page"))
            {
                string title = arguments.Text("page");
                BookPage page = book.Pages.FirstOrDefault(a => a.Tab.StartsWith(title, StringComparison.OrdinalIgnoreCase))
                    ?? throw new ArgumentException($"There is no page {title}. The pages are {string.Join(", ", book.Pages.Select(a => a.Tab))}");
                book.Turn(page);
            }
            if (arguments.Has("bookPage"))
            {
                book.CurrentPage.PageIndex = Mathf.Max(0, (int)arguments.Number("bookPage") - 1);
            }
            if (arguments.Has("book"))
            {
                book.Open = arguments.Flag("book");
            }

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
            book.Rebuild();
            return GetStatus();
        }

        #endregion

        /// <summary>
        /// JSONLoader's writer goes by the declared type, which is only "object" for the answers of these tools.
        /// </summary>
        private static string ToJson(object value)
        {
            switch (value)
            {
                case null:
                    return "null";
                case bool flag:
                    return flag ? "true" : "false";
                case string _:
                case int _:
                case float _:
                case double _:
                    return value is string text ? Quote(text) : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
                case Dictionary<string, object> dictionary:
                    return "{" + string.Join(",", dictionary.Select(a => Quote(a.Key) + ":" + ToJson(a.Value))) + "}";
                case IEnumerable list:
                    return "[" + string.Join(",", list.Cast<object>().Select(ToJson)) + "]";
                default:
                    // Fields in most of JSONLoader's classes, properties in those of the API
                    IEnumerable<string> fields = value.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public)
                        .Select(a => Quote(a.Name) + ":" + ToJson(a.GetValue(value)));
                    IEnumerable<string> properties = value.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public)
                        .Where(a => a.CanRead && a.CanWrite).Select(a => Quote(a.Name) + ":" + ToJson(a.GetValue(value)));
                    return "{" + string.Join(",", fields.Concat(properties)) + "}";
            }
        }

        private static string Quote(string text)
        {
            System.Text.StringBuilder quoted = new System.Text.StringBuilder("\"");
            foreach (char character in text)
            {
                if (character == '"' || character == '\\')
                {
                    quoted.Append('\\').Append(character);
                }
                else if (character < ' ')
                {
                    quoted.Append("\\u").Append(((int)character).ToString("x4"));
                }
                else
                {
                    quoted.Append(character);
                }
            }
            return quoted.Append('"').ToString();
        }

        /// <summary>
        /// What the agent sent, with an error it can use when something is missing.
        /// </summary>
        private class Arguments
        {
            private readonly Dictionary<string, object> values;

            public Arguments(string json)
            {
                values = string.IsNullOrEmpty(json) ? null : json.FromJson<object>() as Dictionary<string, object>;
                values ??= new Dictionary<string, object>();
            }

            public bool Has(string name) => values.TryGetValue(name, out object value) && value != null;

            public string Text(string name) => Require<string>(name, "a text");

            public Dictionary<string, object> Object(string name) => Require<Dictionary<string, object>>(name, "an object");

            public List<string> Texts(string name) => Require<List<object>>(name, "a list").OfType<string>().ToList();

            public bool Flag(string name) => Has(name) && Require<bool>(name, "true or false");

            public float Number(string name)
            {
                return Has(name) && values[name] is IConvertible number && !(number is string) && !(number is bool)
                    ? number.ToSingle(System.Globalization.CultureInfo.InvariantCulture)
                    : throw new ArgumentException($"{name} has to be a number");
            }

            private T Require<T>(string name, string kind)
            {
                return values.TryGetValue(name, out object value) && value is T typed ? typed : throw new ArgumentException($"{name} has to be {kind}");
            }
        }
    }
}
