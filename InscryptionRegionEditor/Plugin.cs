using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using InscryptionRegionEditor.Session;
using UnityEngine;

namespace InscryptionRegionEditor
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("cyantist.inscryption.api", BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency("MADH.inscryption.JSONLoader", "2.8.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "jamesgames.inscryption.regioneditor";
        public const string PluginName = "Region Editor";
        public const string PluginVersion = "0.1.0";

        public static ManualLogSource Log;

        private static ConfigEntry<string> regionFolder;

        /// <summary>
        /// Where regions are saved. It is in the plugins folder because that is where JSONLoader looks for them.
        /// </summary>
        public static string RegionFolder => Path.Combine(Paths.PluginPath, regionFolder.Value);

        private void Awake()
        {
            Log = Logger;
            Log.LogInfo($"Loading {PluginName}...");

            regionFolder = Config.Bind("Saving", "Region Folder", "MyRegions",
                "The folder in BepInEx/plugins that regions are saved to. Every region gets its own folder in there.");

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
