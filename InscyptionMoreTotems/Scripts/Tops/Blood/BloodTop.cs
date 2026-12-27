using InscryptionAPI.Helpers;

namespace MoreTotems;

/// <summary>
/// Cards that cost blood get what the totem bottom gives
/// </summary>
internal static class BloodTop
{
	public static void Add()
	{
		TotemTops.Add(Plugin.PluginGuid, "Blood",
			"Your cards that cost blood gain the power of the totem.",
			TextureHelper.GetImageAsTexture("blood_top.png", typeof(Plugin).Assembly),
			card => card.BloodCost > 0, TotemTops.CostModel);
	}
}
