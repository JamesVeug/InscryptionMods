using BepInEx;
using BepInEx.Logging;
using DiskCardGame;
using HarmonyLib;
using InscryptionAPI.Card;
using InscryptionAPI.Helpers;
using UnityEngine;

namespace MoreTotems
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("cyantist.inscryption.api", BepInDependency.DependencyFlags.HardDependency)]
    public class Plugin : BaseUnityPlugin
    {
	    public const string PluginGuid = "jamesgames.inscryption.moretotems";
	    public const string PluginName = "More Totems";
	    public const string PluginVersion = "0.1.0.0";

	    public static string PluginDirectory;
	    public static ManualLogSource Log;

        private void Awake()
        {
	        Log = Logger;
	        Log.LogInfo($"Loading {PluginName}...");
            PluginDirectory = this.Info.Location.Replace("MoreTotems.dll", "");

            new Harmony(PluginGuid).PatchAll();
            CustomTotemBottoms();
            CustomTotemTops();
            CustomChallenges();
            TotemRulebookPages.AddSections();

            Logger.LogInfo($"Loaded {PluginName}!");	        
        }

        private void CustomTotemBottoms()
        {
	        DoubleSigil.Add();
        }

        private void CustomTotemTops()
        {
	        BloodTop.Add();
	        BonesTop.Add();
        }

        private void CustomChallenges()
        {
	        DoubleSigilChallenge.Add();
        }
    }
}
