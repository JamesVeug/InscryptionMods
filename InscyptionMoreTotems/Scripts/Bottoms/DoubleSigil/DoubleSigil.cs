using InscryptionAPI.Helpers;
using MoreTotems;
using UnityEngine;

public static class DoubleSigil
{
    /// <summary>
    /// null when its model could not be loaded
    /// </summary>
    public static TotemBottom Bottom { get; private set; }

    public static void Add()
    {
        byte[] resourceBytes = TextureHelper.GetResourceBytes("totembottom_doublesigil", typeof(Plugin).Assembly);
        if (!AssetBundleHelper.TryGet(resourceBytes, "TotemBottomDoubleSigil", out GameObject go))
        {
            Plugin.Log.LogError("Could not load asset bundle!");
            return;
        }
	       
        Bottom = TotemBottoms.Add<DoubleSigilTrigger, DoubleSigilEffect, DoubleSigilComponentPiece>(Plugin.PluginGuid, "Double Sigil", go);
    }
}