using InscryptionAPI.Helpers;

namespace MoreTotems;

/// <summary>
/// Cards that cost bones get what the totem bottom gives
/// </summary>
internal static class BonesTop
{
	public static void Add()
	{
		TotemTops.Add(Plugin.PluginGuid, "Bones",
			"Your cards that cost bones gain the power of the totem.",
			TextureHelper.GetImageAsTexture("bones_top.png", typeof(Plugin).Assembly),
			card => card.BonesCost > 0, TotemTops.CostModel);
	}
}
