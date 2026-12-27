using DiskCardGame;
using HarmonyLib;

namespace MoreTotems;

/// <summary>
/// The save remembers every sigil the player has learned, also those of mods that were removed since. The game throws
/// on such a sigil when it generates the woodcarver's pieces. The API (2.24.1) prevents that, but still counts them as
/// sigils that can be offered: with fewer real ones left than bottoms to offer, the game searches forever and freezes.
/// So they are left out while it does. The save keeps them, for when their mod is installed again.
/// </summary>
[HarmonyPatch(typeof(BuildTotemSequencer), nameof(BuildTotemSequencer.GenerateTotemChoices))]
public static class MissingLearnedSigils_Patch
{
	public static void Prefix(out List<Ability> __state)
	{
		ProgressionData data = ProgressionData.Data;
		__state = data.learnedAbilities;
		data.learnedAbilities = __state.FindAll(a => AbilitiesUtil.GetInfo(a) != null);
	}

	// A finalizer also runs when the method throws
	public static void Finalizer(List<Ability> __state)
	{
		if (__state != null)
		{
			ProgressionData.Data.learnedAbilities = __state;
		}
	}
}
