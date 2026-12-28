using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Session;
using UnityEngine;

namespace InscryptionEditorMod
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("cyantist.inscryption.api", "2.25.0")]
    [BepInDependency("MADH.inscryption.JSONLoader", "2.8.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "jamesgames.inscryption.editor";
        public const string PluginName = "Editor";
        public const string PluginVersion = "0.1.0";

        public static ManualLogSource Log;

        private static ConfigEntry<string> modFolder;
        private static ConfigEntry<string> modPrefix;

        /// <summary>
        /// Where everything is saved. It is in the plugins folder because that is where JSONLoader looks for it.
        /// </summary>
        public static string ModFolder => Path.Combine(Paths.PluginPath, modFolder.Value);

        /// <summary>
        /// In front of the names of new cards, so they are never the same as those of another mod.
        /// </summary>
        public static string ModPrefix
        {
            get => modPrefix.Value;
            set => modPrefix.Value = value;
        }

        private void Awake()
        {
            Log = Logger;
            Log.LogInfo($"Loading {PluginName}...");

            modFolder = Config.Bind("Saving", "Mod Folder", "MyMod",
                "The folder in BepInEx/plugins that everything is saved to. There is a folder in it for each type.");
            modPrefix = Config.Bind("Saving", "Mod Prefix", "MyMod",
                "Goes in front of the names of new cards, so they are never the same as those of another mod. Letters and numbers only.");

            new Harmony(PluginGuid).PatchAll();
            EditorSession.Initialize();

            Log.LogInfo($"Loaded {PluginName}!");
        }

        /// <summary>
        /// InscryptionMCP looks for this method and gives the tools to AI agents. Nothing calls it without that mod.
        /// </summary>
        private void RegisterControlTools(Action<IDictionary<string, object>> addTool) => AgentTools.Register(this, addTool);
    }
}
