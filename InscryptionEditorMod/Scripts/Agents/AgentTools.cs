using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DiskCardGame;
using InscryptionAPI.Regions;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Bosses;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects.Testing;
using InscryptionEditorMod.Items.Testing;
using InscryptionEditorMod.Masks;
using InscryptionEditorMod.Regions;
using InscryptionEditorMod.Session;
using InscryptionEditorMod.Sigils.Testing;
using InscryptionEditorMod.Testing;
using InscryptionEditorMod.Tribes;
using UnityEngine;

namespace InscryptionEditorMod.Agents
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
        private const string Type = "\"type\":{\"type\":\"string\",\"enum\":[\"region\",\"card\",\"sigil\",\"tribe\",\"starterDeck\",\"encounter\",\"item\",\"mask\",\"boss\"],\"description\":\"The menu. Left out: the one that is open\"}";

        /// <summary>What a test can be. The first one is what every menu has.</summary>
        private static readonly string[] TestEvents = { "battle", TribeEditor.ChoiceEvent, MaskScene.EventId, BossTestPart.Intro, BossTestPart.PhaseChange };

        private static MonoBehaviour runner;

        private static EditorController Editor
        {
            get
            {
                if (TestBench.Playing)
                {
                    throw new InvalidOperationException("A test battle is being played. editor_test_stop ends it");
                }
                return IsReady ? EditorController.Instance : throw new InvalidOperationException("The editor is not open. Use editor_open first");
            }
        }

        private static bool IsReady => EditorSession.Active && EditorController.Instance != null && EditorController.Instance.Ready;

        /// <summary>The menu that is open, with something in it.</summary>
        private static EditorType Current
        {
            get
            {
                _ = Editor;
                return EditorSession.Current ?? throw new InvalidOperationException("Nothing is open yet. Use editor_load or editor_new with a type");
            }
        }

        private static EditorDocument Document => Current.Document;

        public static void Register(MonoBehaviour plugin, Action<IDictionary<string, object>> addTool)
        {
            runner = plugin;

            void Add(string name, string description, string schema, bool readOnly, Func<AgentArguments, object> run)
            {
                addTool(new Dictionary<string, object>
                {
                    ["name"] = name,
                    ["description"] = description,
                    ["inputSchema"] = schema,
                    ["readOnly"] = readOnly,
                    ["handler"] = (Func<string, string>)(json => AgentJson.Write(run(new AgentArguments(json))))
                });
            }

            addTool(new Dictionary<string, object>
            {
                ["name"] = "open",
                ["description"] = "Opens the editor from the Kaycee's Mod menu and waits until it can be used. Real runs and the save are not touched.",
                ["inputSchema"] = "{\"type\":\"object\",\"properties\":{" + Type + "}}",
                ["handler"] = (Func<string, Task<string>>)Open
            });
            Add("status", "What is open in the editor: the menu, the region, card or starter deck, whether it is saved and where, the page of the book, and how the last test battle went.", NoArguments, true, _ => GetStatus());
            Add("list", "The names that can be used, from the game and the installed mods. Use these names in editor_set.",
                "{\"type\":\"object\",\"required\":[\"what\"],\"properties\":{\"what\":{\"type\":\"string\",\"enum\":[" + string.Join(",", AgentCatalogs.Names.Select(a => $"\"{a}\"")) + "]}," +
                "\"search\":{\"type\":\"string\",\"description\":\"Only names with this in it\"},\"limit\":{\"type\":\"integer\",\"description\":\"Default 100\"}}}", true, List);
            Add("load", "Opens a region, a card, a sigil, a tribe, a starter deck, an encounter, an item, a mask of Leshy or a boss. One of the user's own is opened to continue with; any other becomes a copy with a new name, and the original stays as it is.",
                "{\"type\":\"object\",\"required\":[\"name\"],\"properties\":{\"name\":{\"type\":\"string\"}," + Type + ",\"as\":{\"type\":\"string\",\"description\":\"Make a copy with this name\"}," + Discard + "}}", false, Load);
            Add("new", "Starts a new region (from the Forest), a new card, a new sigil, a new tribe, a new starter deck (without cards), a new encounter, a new item, a new mask (a plain flat face for the Prospector) or a new boss.",
                "{\"type\":\"object\",\"required\":[\"name\"],\"properties\":{\"name\":{\"type\":\"string\"}," + Type + "," + Discard + "}}", false, New);
            Add("get", "What is open as it is now, as in its .jldr2 file.",
                "{\"type\":\"object\",\"properties\":{\"fields\":{\"type\":\"array\",\"items\":{\"type\":\"string\"},\"description\":\"Only these fields\"}}}", true,
                arguments => Current.Tools.Get(arguments.Has("fields") ? arguments.Texts("fields") : null));
            Add("set", "Changes fields of what is open, in the form editor_get gives them. Only the fields you send change; a list replaces the old list. " +
                       "A prop entry of a region without minScale and maxScale gets the usual size of that prop. The answer names everything the game does not know. One call is one undo step.",
                "{\"type\":\"object\",\"required\":[\"values\"],\"properties\":{\"values\":{\"type\":\"object\",\"description\":\"For a region {\\\"boardLightColor\\\":\\\"#FFE08AFF\\\",\\\"bosses\\\":[\\\"AnglerBoss\\\"]}, for a card {\\\"baseAttack\\\":2,\\\"abilities\\\":[\\\"Flying\\\"]}, for a sigil {\\\"abilityBehaviour\\\":[{\\\"trigger\\\":{\\\"triggerType\\\":\\\"OnDie\\\"},\\\"drawCards\\\":[{\\\"card\\\":{\\\"name\\\":\\\"Squirrel\\\"}}]}]}, for a tribe {\\\"appearInTribeChoices\\\":true,\\\"cards\\\":[\\\"MyMod_Crab\\\"]}, the user's own cards that have it, for a starter deck {\\\"cards\\\":[\\\"Stoat\\\",\\\"Wolf\\\"]}, for an encounter {\\\"turns\\\":[{\\\"cardInfo\\\":[{\\\"card\\\":\\\"Wolf\\\",\\\"randomReplaceChance\\\":25,\\\"difficultyReq\\\":8,\\\"difficultyReplacement\\\":\\\"Grizzly\\\"}]},{\\\"cardInfo\\\":[]}]}, for a boss {\\\"phases\\\":[{\\\"encounter\\\":\\\"ProspectorBossP1\\\",\\\"mask\\\":\\\"Angler\\\",\\\"music\\\":\\\"boss_angler_base\\\"},{\\\"encounter\\\":\\\"AnglerBossP2\\\",\\\"changes\\\":[{\\\"type\\\":\\\"ClearQueue\\\"},{\\\"type\\\":\\\"AddCards\\\",\\\"side\\\":\\\"Opponent\\\",\\\"place\\\":\\\"FreeSlots\\\",\\\"cards\\\":[\\\"Wolf\\\"]}]}],\\\"dialogueEvents\\\":[{\\\"eventName\\\":\\\"Intro\\\",\\\"mainLines\\\":[\\\"Hello.\\\"]}]}: one phase for each candle, 1 to 3, and a later one only has what is different (none takes something away; for props that is []). A phase can have \\\"props\\\":[{\\\"image\\\":\\\"C:/tree.png\\\",\\\"position\\\":{\\\"x\\\":-4,\\\"y\\\":0,\\\"z\\\":0},\\\"rotation\\\":{\\\"x\\\":0,\\\"y\\\":0,\\\"z\\\":0},\\\"height\\\":4.5,\\\"from\\\":\\\"Below\\\"}]: 0,0,0 is on the table behind the middle of the board, x is to the right (the player sees -11 to 11), y up (0 to 5.5), z away from the player. from is Below, Above, Left, Right or Sides (a half from each). A sound is a name of editor_list sounds or the full path of a file. For a mask {\\\"type\\\":\\\"Random\\\",\\\"maskType\\\":\\\"Angler\\\",\\\"modelType\\\":\\\"FlatMask\\\"} (type is Override: always instead of maskType, Random: now and then, or Add: only from code. The names are in the lists masks and maskModels). For an item {\\\"bottledCardName\\\":\\\"Wolf\\\"} or {\\\"bottledCardName\\\":\\\"\\\",\\\"abilityBehaviour\\\":[{\\\"trigger\\\":{\\\"triggerType\\\":\\\"OnActivate\\\"},\\\"drawCards\\\":[{\\\"card\\\":{\\\"name\\\":\\\"Squirrel\\\"}}]}]}. editor_list has sigilTriggers, sigilActions, sigilValues (ready-made slots, cards and conditions) and sigilExpressions, and the same for items: itemTriggers, itemActions, itemValues and itemExpressions. talk makes a card talk: true, false, or any of {\\\"emotions\\\":[\\\"Anger\\\"],\\\"voice\\\":\\\"kobold_voice\\\",\\\"pitch\\\":1,\\\"blinkRate\\\":1.5,\\\"dialogueEvents\\\":[{\\\"eventName\\\":\\\"OnDrawn\\\",\\\"mainLines\\\":[\\\"[e:Anger]Again?\\\"],\\\"repeatLines\\\":[[\\\"Hm.\\\"]]}]}. A voice is female1_voice, kobold_voice, cat_voice or the full path of a sound\"}}}", false, Set);
            Add("picture", "Sets a picture from a PNG or JPG. A region has the slots map (the scroll, 1024 x 1024 is best) and glow (black does not glow). " +
                           "A card has portrait (black ink on transparent, 114 x 94, or exactly 125 x 190 to cover the whole card), emission (its glow, in the same sizes), alt, altEmission, tailLost, title, pixel (Act 2, 41 x 28) and decal (added on top of the others, 125 x 190). " +
                           "A card that talks also has face, eyesOpen, eyesClosed, mouthOpen, mouthClosed, emissionOpen and emissionClosed (114 x 94, shown in their own colors over each other), and the same for another emotion, like anger.mouthOpen. " +
                           "A sigil has icon (black on transparent, 49 x 49) and pixel (Act 2, 17 x 17). " +
                           "A tribe has icon (88 x 142, larger ones are made to fit; it is saved as 109 x 149 like those of the game, with the empty edge that a card cuts off) and back (the card back in a choice; without one it is made from the icon. One of 125 x 190 is the whole back, any other goes in the middle of an empty one, inside the frame). " +
                           "A mask has front (as it is seen from the front; a flat one has only this, 1000 x 1350 with see-through holes, and larger is fine) and picture (for a model: cut up like the picture of that model). " +
                           "A starter deck has icon (35 x 44, only its shape counts). A boss has icon (49 x 49, for the map, which only shows the shape; each one is added to the animation, remove takes all of them off) and prop (one more thing that stands or hangs around the table in the phase that is open, of any size up to 960 x 480, solid where it is seen; remove takes all of them off. Its place is in props of the phase, see editor_set). An item has icon (100 x 150). While it is open, saving that file again also changes it here.",
                "{\"type\":\"object\",\"properties\":{\"slot\":{\"type\":\"string\",\"description\":\"map, portrait or icon if left out\"},\"path\":{\"type\":\"string\",\"description\":\"Full path\"}," +
                "\"remove\":{\"type\":\"boolean\",\"description\":\"Take the picture off. Not for a region\"}," +
                "\"fromIcon\":{\"type\":\"boolean\",\"description\":\"Back of a tribe: take the drawn one away, so it is made from the icon again\"}," +
                "\"tint\":{\"type\":\"string\",\"description\":\"Region: #RRGGBB\"},\"brightness\":{\"type\":\"number\",\"description\":\"Region: 0 to 2, 1 is as it is\"}}}", false, SetPicture);
            addTool(new Dictionary<string, object>
            {
                ["name"] = "draw",
                ["description"] = "Draws in a picture on the Draw page, pixel by pixel, like the mouse does. [0,0] is the pixel at the top left. Each stroke is one undo step. " +
                                  "Without strokes it only opens the picture. The answer has its size; look at the drawing with a screenshot. A mask has one picture, its front: on a flat one the eraser makes holes, on a model it brings back the wood.",
                ["inputSchema"] = "{\"type\":\"object\",\"properties\":{\"picture\":{\"type\":\"string\",\"description\":\"A card has portrait (black ink) and emission (white glow), one that talks also the parts of its face, like eyesOpen or anger.eyesOpen, a sigil icon and pixel (both black), a tribe icon (use all of it) and back (it starts with the icon on it, clear takes that off), a starter deck icon (black), an item icon, a boss icon, icon2 and so on (its pictures on the map) and prop, prop2 and so on (of the phase that is open; one more than there are makes a new one). Left out: the one that is on the page\"}," +
                    "\"strokes\":{\"type\":\"array\",\"description\":\"What a stroke leaves out stays as in the one before\",\"items\":{\"type\":\"object\",\"required\":[\"points\"],\"properties\":{" +
                    "\"tool\":{\"type\":\"string\",\"enum\":[\"pencil\",\"eraser\",\"fill\",\"replace\"],\"description\":\"fill: an area of one color. replace: that color everywhere. pencil if left out\"}," +
                    "\"points\":{\"type\":\"array\",\"items\":{\"type\":\"array\",\"items\":{\"type\":\"integer\"}},\"description\":\"[[x,y],[x,y]]: a line through these. One point is a dot, and all that fill and replace need\"}," +
                    "\"color\":{\"type\":\"string\",\"description\":\"#RRGGBB\"},\"opacity\":{\"type\":\"number\",\"description\":\"0.05 to 1. The eraser has its own: with less than 1 it only takes a part away\"}," +
                    "\"size\":{\"type\":\"integer\",\"description\":\"Of the brush in pixels, 1 to 20. From 4 it is round\"},\"mirror\":{\"type\":\"string\",\"enum\":[\"Off\",\"X\",\"Y\",\"XY\"],\"description\":\"X repeats it left and right, Y top and bottom\"}}}}," +
                    "\"clear\":{\"type\":\"boolean\",\"description\":\"Start with an empty picture\"},\"wholeCard\":{\"type\":\"boolean\",\"description\":\"Card: draw on all of the card, or only in the usual place. Back of a tribe: all of it, 125 x 190, or only the middle inside the frame, 88 x 142\"}," +
                    "\"seconds\":{\"type\":\"number\",\"description\":\"Draw it slowly in this time, for someone who watches\"}}}",
                ["handler"] = (Func<string, Task<string>>)Draw
            });
            Add("import", "Adds the user's own prop to the region: a PNG that stands up on the map, or an AssetBundle made with Unity 2019.4. The answer has the names for scarceScenery and fillerScenery.",
                "{\"type\":\"object\",\"required\":[\"path\"],\"properties\":{\"path\":{\"type\":\"string\",\"description\":\"Full path\"}}}", false, Import);
            Add("view", "What the table and the book show: a page of the book, or the table without the book. For a region also another random map (seed) and further along the path.",
                "{\"type\":\"object\",\"properties\":{\"page\":{\"type\":\"string\",\"description\":\"The word on its tab: Region, Map, Paint, Look, Props, Import, Fights, Cards, Leshy; or Card, Stats, Sigils, Kind, Pictures, Draw, Face, Lines, Leshy, Changes, Try it, Decks; or Sigil, Effect, Use, Leshy, Icons, Draw, Sandbox, Try it, Decks; or Tribe, Pictures, Draw, Cards, Try it; or Deck, Cards, Icon, Draw, Hands, Try it; or Encounter, Turns, Random, Totem, Rare, Preview, Try it, Decks; or Item, Effect, Leshy, Use, Look, Draw, Try it; or Mask, Look, Draw, Try it; or Boss, Look, Props, Draw, Phases, Cards, Leshy, Try it, Decks\"}," +
                "\"onLeshy\":{\"type\":\"boolean\",\"description\":\"Mask: Leshy puts it on across the table, or takes it off. It takes 3 seconds\"},\"angle\":{\"type\":\"number\",\"description\":\"Mask: turned to its side, in degrees. 0 is the front\"},\"tilt\":{\"type\":\"number\",\"description\":\"Mask: seen from below, or from above if it is less than 0\"}," +
                "\"phase\":{\"type\":\"integer\",\"description\":\"Boss: the phase on the table, from 1\"},\"prop\":{\"type\":\"integer\",\"description\":\"Boss: opens a prop of that phase on the page Props, from 1\"},\"change\":{\"type\":\"integer\",\"description\":\"Boss: opens a change of that phase on the page Phases, from 1\"}," +
                "\"emotion\":{\"type\":\"string\",\"description\":\"A card that talks, page Face: the face to show\"},\"eyesClosed\":{\"type\":\"boolean\"},\"mouthOpen\":{\"type\":\"boolean\"}," +
                "\"event\":{\"type\":\"string\",\"description\":\"A card that talks, page Lines: the moment to show, like OnDrawn\"}," +
                "\"difficulty\":{\"type\":\"integer\",\"description\":\"Encounter: 1 to 20, for the page Preview. seed changes its random cards\"}," +
                "\"turn\":{\"type\":\"integer\",\"description\":\"Encounter: opens a turn on the page Turns, from 1\"},\"card\":{\"type\":\"integer\",\"description\":\"Encounter: opens a card of that turn, from 1\"}," +
                "\"bookPage\":{\"type\":\"integer\",\"description\":\"From 1, for pages that are longer than the book\"},\"book\":{\"type\":\"boolean\",\"description\":\"false puts the book away\"}," +
                "\"seed\":{\"type\":\"integer\",\"description\":\"0 to 99999. The same seed gives the same map, or the same opening hands\"},\"randomSeed\":{\"type\":\"boolean\"}," +
                "\"progress\":{\"type\":\"number\",\"description\":\"0 is the start of the path, 1 the boss\"}}}", false, View);
            addTool(new Dictionary<string, object>
            {
                ["name"] = "talk",
                ["description"] = "Lets the card on the table say something with its face and voice, as it will in the game, and waits until it is done. editor_set {\"talk\":{...}} gives a card its lines; editor_get talk shows them.",
                ["inputSchema"] = "{\"type\":\"object\",\"properties\":{\"event\":{\"type\":\"string\",\"description\":\"Its lines for this moment, like OnDrawn or OnAttacked\"},\"time\":{\"type\":\"integer\",\"description\":\"1 for the first lines, 2 and up for those of later times\"}," +
                    "\"lines\":{\"type\":\"array\",\"items\":{\"type\":\"string\"},\"description\":\"Or any lines, like [e:Anger]Go away. They are not kept\"}}}",
                ["handler"] = (Func<string, Task<string>>)Talk
            });
            Add("undo", "Takes back the last change.", NoArguments, false, _ => Undo());
            Add("redo", "Does the change again that undo took back last. Not after another change.", NoArguments, false, _ => Redo());
            Add("save", "Writes what is open to the user's mod folder in BepInEx/plugins, where JSONLoader loads it without the editor. The answer has the folder.", NoArguments, false, _ => Save());
            Add("close", "Leaves the editor, back to the Kaycee's Mod menu.", "{\"type\":\"object\",\"properties\":{" + Discard + "}}", false, Close);
            Add("test", "Plays a battle with the card, the sigil (on a card) or the starter deck that is open, or against the encounter or the boss that is open, also if it is not saved. A tribe gets a totem and a deck of cards that have it, or a choice between tribes (event). An item is in the pack, and comes back when it was used (editor_sandbox uses it). A mask gets the fight with its boss, or the event of the map where Leshy wears it. Play it with battle_status and the other battle tools; at the end the editor comes back and editor_status has the result. What you leave out stays as in the last test.",
                "{\"type\":\"object\",\"properties\":{\"deck\":{\"type\":\"string\",\"description\":\"From editor_list testDecks. Empty: only this card. For a starter deck: one from starterDecks to compare, empty for this one\"},\"stage\":{\"type\":\"integer\",\"description\":\"1 to 4: the deck as it is in region 1, 2, 3 or at the final boss\"}," +
                "\"against\":{\"type\":\"string\",\"description\":\"From editor_list testOpponents: dummies, or an encounter\"},\"difficulty\":{\"type\":\"integer\",\"description\":\"0 to 19, for an encounter. Set by the stage if left out. The game adds 1 to it\"}," +
                "\"place\":{\"type\":\"string\",\"enum\":[" + string.Join(",", Enum.GetNames(typeof(TestPlace)).Select(a => $"\"{a}\"")) + "],\"description\":\"Where the card starts\"}," +
                "\"totem\":{\"type\":\"boolean\",\"description\":\"Encounter: Leshy has a totem of its first tribe\"},\"giveCost\":{\"type\":\"boolean\",\"description\":\"Start with the squirrels, bones, energy and gems it costs\"},\"seed\":{\"type\":\"integer\",\"description\":\"The same seed draws the same cards\"}," +
                "\"event\":{\"type\":\"string\",\"enum\":[" + string.Join(",", TestEvents.Select(a => $"\"{a}\"")) + "],\"description\":\"Tribe: choice offers it in a choice between tribes. Mask: battle is the boss, event the event of the map. Play those with the node tools. Boss: intro is only the introduction, phaseChange only the change to phase\"},\"phase\":{\"type\":\"integer\",\"description\":\"Boss: the phase it starts with, from 1\"}," +
                "\"sigil\":{\"type\":\"string\",\"description\":\"Tribe: what the totem gives\"},\"cards\":{\"type\":\"array\",\"items\":{\"type\":\"string\"},\"description\":\"Tribe: cards of the game that have it in the test, next to the user's own\"}," +
                "\"runsGivenUp\":{\"type\":\"integer\",\"description\":\"Starter deck, 0 to 2: with 0 the game adds two hare pelts to it, then an Opossum with a pelt or a Ring Worm\"}}}", false, Test);
            addTool(new Dictionary<string, object>
            {
                ["name"] = "sandbox",
                ["description"] = "For the sigil or the item that is open: a table with the sigil on a card, or the item in the pack, where you make one thing happen at a time. An item has the causes use, yourCard, leshysCard, resources and clear. The answer has what it did, which conditions were not true, what each expression gave, and the cards on the table. " +
                                  "The first call starts it. What needs the card on the board plays it first. editor_test_stop goes back to the editor.",
                ["inputSchema"] = "{\"type\":\"object\",\"properties\":{\"cause\":{\"type\":\"string\",\"enum\":[" + string.Join(",", SandboxCauses.Ids.Union(ItemSandbox.Ids).Select(a => $"\"{a}\"")) + "],\"description\":\"Left out: only starts it, or looks again\"}," +
                    "\"onLeshysSide\":{\"type\":\"boolean\",\"description\":\"Leshy has the card with the sigil\"},\"card\":{\"type\":\"string\",\"description\":\"Before it starts: the card that gets the sigil, or the one on your side to use the item on\"},\"other\":{\"type\":\"string\",\"description\":\"Before it starts: the card across from it, or the one that leshysCard places\"}}}",
                ["handler"] = (Func<string, Task<string>>)(json => SandboxTool.Run(runner, new AgentArguments(json)))
            });
            Add("test_stop", "Ends the test battle and goes back to the editor.", NoArguments, false, _ => StopTest());
            Add("test_run", "Test aid, only for a test copy of the game with its own save: puts the run in progress at the start of a region, to see it as players do. The editor has to be closed.",
                "{\"type\":\"object\",\"required\":[\"region\"],\"properties\":{\"region\":{\"type\":\"string\"}}}", false, TestRun);
        }

        #region Opening and closing

        private static Task<string> Open(string json)
        {
            AgentArguments arguments = new AgentArguments(json);
            if (!EditorSession.Active)
            {
                if (SceneLoader.ActiveSceneName != MenuScene)
                {
                    throw new InvalidOperationException("The editor opens from the Kaycee's Mod menu. Go there first (menu_open)");
                }
                EditorSession.Open();
            }

            EditorType type = arguments.Has("type") ? FindType(arguments) : null;
            TaskCompletionSource<string> opened = new TaskCompletionSource<string>();
            runner.StartCoroutine(WaitUntilReady(opened, type));
            return opened.Task;
        }

        private static IEnumerator WaitUntilReady(TaskCompletionSource<string> opened, EditorType type)
        {
            float end = Time.realtimeSinceStartup + OpenTimeout;
            while (!IsReady)
            {
                if (Time.realtimeSinceStartup > end)
                {
                    opened.SetException(new InvalidOperationException("The editor is still opening. Look at editor_status in a few seconds"));
                    yield break;
                }
                yield return null;
            }
            if (type != null)
            {
                EditorController.Instance.Select(type);
            }
            opened.SetResult(AgentJson.Write(GetStatus()));
        }

        /// <summary>The menu that was asked for, or the one that is open.</summary>
        private static EditorType FindType(AgentArguments arguments)
        {
            if (!arguments.Has("type"))
            {
                return EditorSession.Current ?? throw new ArgumentException("type is needed: " + string.Join(" or ", EditorSession.Types.Select(a => a.Id)));
            }
            string id = arguments.Text("type");
            return EditorSession.Types.FirstOrDefault(a => a.Id == id)
                ?? throw new ArgumentException($"There is no type {id}. The types are {string.Join(", ", EditorSession.Types.Select(a => a.Id))}");
        }

        private static object Close(AgentArguments arguments)
        {
            _ = Editor;
            CheckSaved(arguments, EditorSession.GetUnsaved());
            EditorSession.Close();
            return new Dictionary<string, object> { ["closed"] = true };
        }

        private static object Load(AgentArguments arguments)
        {
            EditorController editor = Editor;
            EditorType type = FindType(arguments);
            string name = arguments.Text("name");
            if (!type.GetNames().Exists(a => a.Id == name))
            {
                throw new ArgumentException($"There is no {type.Id} {name}. editor_list has the names");
            }
            string copyName = arguments.Has("as") ? CheckName(type, arguments.Text("as")) : null;

            CheckSaved(arguments, type);
            type.Open(name, copyName);
            editor.Select(type);
            return GetStatus();
        }

        private static object New(AgentArguments arguments)
        {
            EditorController editor = Editor;
            EditorType type = FindType(arguments);
            string name = CheckName(type, arguments.Text("name"));

            CheckSaved(arguments, type);
            type.CreateNew(name);
            editor.Select(type);
            return GetStatus();
        }

        private static string CheckName(EditorType type, string text)
        {
            string name = type.Document.ToValidName(text);
            string problem = type.Document.CheckNewName(name);
            return problem == null ? name : throw new ArgumentException(problem);
        }

        private static void CheckSaved(AgentArguments arguments, EditorType type)
        {
            CheckSaved(arguments, type.IsOpen && type.Document.HasUnsavedChanges ? new List<string> { type.Document.Name } : new List<string>());
        }

        private static void CheckSaved(AgentArguments arguments, List<string> unsaved)
        {
            if (unsaved.Count > 0 && !arguments.Flag("discard"))
            {
                throw new InvalidOperationException($"{string.Join(" and ", unsaved)} has changes that are not saved. Save first, or send discard: true to lose them");
            }
        }

        private static object Save()
        {
            string name = Document.Name;
            if (!Editor.Save())
            {
                throw new InvalidOperationException("Could not save. The reason is in the log");
            }

            string directory = Path.GetDirectoryName(Document.FilePath);
            return new Dictionary<string, object>
            {
                ["saved"] = name,
                ["file"] = Document.FilePath,
                ["folder"] = directory,
                ["files"] = Directory.GetFiles(directory, EditorStorage.ToFileName(name) + "*").Select(Path.GetFileName).ToList()
            };
        }

        #endregion

        #region Testing

        private static object Test(AgentArguments arguments)
        {
            _ = Editor;
            EditorType type = Current;
            if (!type.HasTest)
            {
                throw new InvalidOperationException($"{type.Title} can't be tested yet");
            }

            TestSetup setup = type.Document.Test;
            if (arguments.Has("deck"))
            {
                string deck = arguments.Text("deck");
                setup.Deck = type.GetTestDecks().Exists(a => a.Id == deck) ? deck : throw new ArgumentException($"There is no deck {deck}. editor_list testDecks has the names");
            }
            if (arguments.Has("against"))
            {
                string opponent = arguments.Text("against");
                setup.Opponent = TestOpponents.GetOptions().Exists(a => a.Id == opponent) ? opponent : throw new ArgumentException($"There is no opponent {opponent}. editor_list testOpponents has the names");
            }
            if (arguments.Has("stage"))
            {
                setup.SetStage((int)arguments.Number("stage"));
            }
            if (arguments.Has("difficulty"))
            {
                setup.Difficulty = Mathf.Clamp((int)arguments.Number("difficulty"), 0, TestSetup.MaxDifficulty);
            }
            if (arguments.Has("place"))
            {
                setup.Place = Enum.TryParse(arguments.Text("place"), true, out TestPlace place) ? place : throw new ArgumentException("place has to be " + string.Join(", ", Enum.GetNames(typeof(TestPlace))));
            }
            if (arguments.Has("giveCost"))
            {
                setup.GiveCost = arguments.Flag("giveCost");
            }
            if (arguments.Has("totem"))
            {
                setup.LeshysTotem = arguments.Flag("totem");
            }
            if (arguments.Has("seed"))
            {
                setup.Seed = (int)arguments.Number("seed");
            }

            if (arguments.Has("event"))
            {
                string scene = arguments.Text("event");
                setup.Event = TestEvents.Contains(scene) ? scene == TestEvents[0] ? null : scene : throw new ArgumentException("event has to be " + string.Join(", ", TestEvents));
            }
            type.Tools.SetTest(arguments, setup);

            TestBench.Start(type);
            return GetStatus();
        }

        private static object StopTest()
        {
            if (!TestBench.Playing)
            {
                throw new InvalidOperationException("No test battle is being played");
            }
            TestBench.Stop();
            return GetStatus();
        }

        /// <summary>
        /// This changes the run in the save, so it refuses to work on the player's own.
        /// </summary>
        private static object TestRun(AgentArguments arguments)
        {
            string ownSave = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "SaveFile.gwsave"));
            if (EditorStorage.IsSameFile(SaveManager.SaveFilePath, ownSave))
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
                throw new ArgumentException($"There is no region {region}. editor_list has the names");
            }

            RunState.Run.regionOrder[RunState.Run.regionTier] = index;
            MapPreview.PickBoss(RegionManager.AllRegionsCopy[index], 0);
            RunState.Run.map = null;
            LoadingScreenManager.LoadScene("Part1_Cabin");
            return new Dictionary<string, object> { ["region"] = region };
        }

        #endregion

        #region Reading

        private static object GetStatus()
        {
            if (TestBench.Playing)
            {
                return new Dictionary<string, object> { ["open"] = true, ["testing"] = TestBench.Setup };
            }
            if (!IsReady)
            {
                return new Dictionary<string, object> { ["open"] = false, ["opening"] = EditorSession.Active };
            }

            Dictionary<string, object> status = new Dictionary<string, object>
            {
                ["open"] = true,
                ["type"] = EditorSession.Current?.Id,
                ["page"] = EditorController.Instance.Book.CurrentPage.Tab,
                ["importFolder"] = EditorStorage.ImportFolder
            };
            if (EditorSession.Current != null)
            {
                EditorDocument document = EditorSession.Document;
                status["name"] = document.Name;
                status["copyOf"] = document.Source;
                status["file"] = document.FilePath;
                status["unsavedChanges"] = document.HasUnsavedChanges;
                EditorSession.Current.Tools.AddStatus(status);
            }
            if (TestBench.Result != null)
            {
                status["lastTest"] = TestBench.Result;
            }
            return status;
        }

        private static object List(AgentArguments arguments)
        {
            string search = arguments.Has("search") ? arguments.Text("search") : string.Empty;
            List<PickerOption> found = AgentCatalogs.Get(arguments.Text("what"))
                .FindAll(a => Contains(a.Id, search) || Contains(a.Label, search) || Contains(a.Hint, search) || Contains(a.Details, search));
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
            void AddText(string key, string text)
            {
                if (!string.IsNullOrEmpty(text) && text != option.Id)
                {
                    entry[key] = text;
                }
            }
            AddText("title", option.Label);
            AddText("note", option.Hint);
            AddText("text", option.Details);
            return entry.Count == 1 ? option.Id : (object)entry;
        }

        private static bool Contains(string text, string search) => text != null && text.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;

        #endregion

        #region Changing

        private static object Set(AgentArguments arguments)
        {
            Dictionary<string, object> sent = arguments.Object("values");
            Dictionary<string, object> unknown = Current.Tools.Set(sent);
            Editor.Book.Rebuild();
            return new Dictionary<string, object>
            {
                ["name"] = Document.Name,
                ["changed"] = sent.Keys.ToList(),
                ["unknownNames"] = unknown
            };
        }

        private static object SetPicture(AgentArguments arguments)
        {
            string picture = Current.Tools.SetPicture(arguments);
            Editor.Book.Rebuild();
            return new Dictionary<string, object> { ["picture"] = picture };
        }

        private static Task<string> Draw(string json)
        {
            AgentArguments arguments = new AgentArguments(json);
            EditorType type = Current;
            DrawPage page = type.Pages.OfType<DrawPage>().FirstOrDefault() ?? throw new InvalidOperationException($"{type.Title} have no pictures to draw");
            string id = arguments.Has("picture") ? arguments.Text("picture") : page.Slot.Id;
            DrawSlot slot = page.Slots.FirstOrDefault(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException($"There is no picture {id} to draw. There are {string.Join(", ", page.Slots.Select(a => a.Id))}");
            string problem = page.Open(slot.Id);
            if (problem != null)
            {
                throw new InvalidOperationException(problem);
            }

            if (arguments.Has("wholeCard"))
            {
                page.SetWhole(arguments.Flag("wholeCard"));
            }
            List<DrawStroke> strokes = arguments.Has("strokes") ? arguments.Items("strokes").Select(a => ReadStroke(a, slot.Size)).ToList() : new List<DrawStroke>();
            if (arguments.Flag("clear"))
            {
                page.Clear();
            }

            TaskCompletionSource<string> drawn = new TaskCompletionSource<string>();
            runner.StartCoroutine(FinishDrawing(page.Draw(strokes, arguments.Has("seconds") ? arguments.Number("seconds") : 0f), drawn, () => new Dictionary<string, object>
            {
                ["picture"] = slot.Id,
                ["width"] = slot.Size.x,
                ["height"] = slot.Size.y,
                ["strokes"] = strokes.Count
            }));
            return drawn.Task;
        }

        private static Task<string> Talk(string json)
        {
            AgentArguments arguments = new AgentArguments(json);
            IEnumerator talking = Current.Tools.Talk(arguments);
            TaskCompletionSource<string> done = new TaskCompletionSource<string>();
            runner.StartCoroutine(FinishDrawing(talking, done, () => new Dictionary<string, object> { ["said"] = true }));
            Editor.Book.Rebuild();
            return done.Task;
        }

        private static IEnumerator FinishDrawing(IEnumerator drawing, TaskCompletionSource<string> drawn, Func<object> getAnswer)
        {
            while (true)
            {
                try
                {
                    if (!drawing.MoveNext())
                    {
                        drawn.SetResult(AgentJson.Write(getAnswer()));
                        yield break;
                    }
                }
                catch (Exception e)
                {
                    // Otherwise the agent would wait for an answer that never comes
                    drawn.SetException(e);
                    yield break;
                }
                yield return drawing.Current;
            }
        }

        /// <param name="size">Of the picture. Agents count from the top, like every paint program does.</param>
        private static DrawStroke ReadStroke(AgentArguments sent, Vector2Int size)
        {
            DrawStroke stroke = new DrawStroke { Points = sent.Points("points").Select(a => new Vector2Int(a.x, size.y - 1 - a.y)).ToList() };
            if (stroke.Points.Count == 0)
            {
                throw new ArgumentException("A stroke needs at least one point");
            }
            if (sent.Has("tool") && (!Enum.TryParse(sent.Text("tool"), true, out stroke.Tool) || stroke.Tool == DrawTool.Pick))
            {
                throw new ArgumentException("tool has to be pencil, eraser, fill or replace");
            }
            if ((stroke.Tool == DrawTool.Fill || stroke.Tool == DrawTool.Replace) && !new RectInt(Vector2Int.zero, size).Contains(stroke.Points[0]))
            {
                throw new ArgumentException($"{stroke.Tool} needs a point in the picture, which is {size.x} x {size.y}");
            }
            if (sent.Has("color"))
            {
                stroke.Color = ColorUtility.TryParseHtmlString(sent.Text("color"), out Color color) ? new Color(color.r, color.g, color.b) : throw new ArgumentException("color has to be like #FF8000");
            }
            if (sent.Has("mirror"))
            {
                stroke.Mirror = Enum.TryParse(sent.Text("mirror"), true, out CanvasMirror mirror) ? mirror : throw new ArgumentException("mirror has to be Off, X, Y or XY");
            }
            stroke.Opacity = sent.Has("opacity") ? Mathf.Clamp(sent.Number("opacity"), 0.05f, 1f) : (float?)null;
            stroke.Size = sent.Has("size") ? (int)sent.Number("size") : (int?)null;
            return stroke;
        }

        private static object Import(AgentArguments arguments)
        {
            List<string> props = Current.Tools.Import(DocumentTools.CheckFile(arguments.Text("path")));
            Editor.Book.Rebuild();
            return new Dictionary<string, object> { ["props"] = props };
        }

        private static object Undo()
        {
            if (!Document.CanUndo)
            {
                throw new InvalidOperationException("Nothing to undo");
            }
            Document.Undo();
            Editor.Book.Rebuild();
            return GetStatus();
        }

        private static object Redo()
        {
            if (!Document.CanRedo)
            {
                throw new InvalidOperationException("Nothing to redo");
            }
            Document.Redo();
            Editor.Book.Rebuild();
            return GetStatus();
        }

        private static object View(AgentArguments arguments)
        {
            EditorBook book = Editor.Book;
            if (arguments.Has("page"))
            {
                string title = arguments.Text("page");
                BookPage page = book.Pages.FirstOrDefault(a => string.Equals(a.Tab, title, StringComparison.OrdinalIgnoreCase))
                    ?? book.Pages.FirstOrDefault(a => a.Tab.StartsWith(title, StringComparison.OrdinalIgnoreCase))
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
            EditorSession.Current?.Tools.View(arguments);
            book.Rebuild();
            return GetStatus();
        }

        #endregion
    }
}
