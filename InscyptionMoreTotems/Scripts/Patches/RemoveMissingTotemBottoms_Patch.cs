using DiskCardGame;
using HarmonyLib;

namespace MoreTotems;

/// <summary>
/// A run can hold a totem bottom whose sigil no longer exists, because its mod was removed. Showing it throws inside the
/// woodcarver's coroutine, which then never continues: the game is locked. So such bottoms are removed before the
/// woodcarver shows them.
/// </summary>
[HarmonyPatch(typeof(BuildTotemSequencer), nameof(BuildTotemSequencer.BuildTotem))]
public static class RemoveMissingTotemBottoms_Patch
{
	public static void Prefix()
	{
		int removed = RunState.Run.totemBottoms.RemoveAll(a => !TotemBottoms.SigilExists(a));
		if (removed > 0)
		{
			Plugin.Log.LogWarning($"Removed {removed} totem bottom(s) from this run: their sigil no longer exists");
		}
	}
}
