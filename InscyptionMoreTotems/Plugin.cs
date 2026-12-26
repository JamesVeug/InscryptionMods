using BepInEx;
using BepInEx.Logging;
using DiskCardGame;
using HarmonyLib;
using InscryptionAPI.Card;
using InscryptionAPI.Helpers;
using InscryptionAPI.Totems;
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

            Logger.LogInfo($"Loaded {PluginName}!");	        
        }

        private void CustomTotemBottoms()
        {
	       byte[] resourceBytes = TextureHelper.GetResourceBytes("totembottom_doublesigil", typeof(Plugin).Assembly);
	       if (!AssetBundleHelper.TryGet(resourceBytes, "TotemBottomDoubleSigil", out GameObject go))
	       {
		       Logger.LogError("Could not load asset bundle!");
		       return;
	       }
	       
	       TotemManager.CustomTotemBottom doubleSigil = TotemManager.NewBottomPiece<DoubleSigilTrigger, DoubleSigilEffect>(PluginGuid, "Double Sigil",
			       "Gives the drawn card two sigils", go)
		       .SetCompositeTotemPieceType(typeof(DoubleSigilComponentPiece));
	       doubleSigil.Icon = TextureHelper.GetImageAsTexture("doublesigil_bottom.png", typeof(Plugin).Assembly); // The rulebook page needs one
	       DoubleSigilEffect.ID = doubleSigil.EffectID;
        }
    }
}
