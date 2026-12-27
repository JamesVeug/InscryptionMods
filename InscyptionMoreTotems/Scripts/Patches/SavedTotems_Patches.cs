using System.Collections;
using DiskCardGame;
using HarmonyLib;

namespace MoreTotems;

/// <summary>
/// Keeps custom pieces out of the game's own save, and brings them back where the game reads it
/// </summary>
[HarmonyPatch]
internal static class SavedTotems_Patches
{
	// The woodcarver also shows its offers with this, but only a chosen piece goes into the inventory.
	// Unlimited Inscryption, where the player can choose more than one, does the same
	[HarmonyPrefix, HarmonyPatch(typeof(BuildTotemSequencer), nameof(BuildTotemSequencer.CreatePieceInSlot))]
	private static void SaveChosenPiece(BuildTotemSequencer __instance, ItemData data, SelectableItemSlot slot)
	{
		if (__instance.inventorySlots.Contains(slot))
		{
			SavedTotems.Add(data);
		}
	}

	[HarmonyPostfix, HarmonyPatch(typeof(BuildTotemSequencer), nameof(BuildTotemSequencer.BuildPhase))]
	private static IEnumerator SaveBuiltTotem(IEnumerator sequence, BuildTotemSequencer __instance)
	{
		TotemDefinition current = RunState.Run.totems.FirstOrDefault();
		while (sequence.MoveNext())
		{
			TotemDefinition built = RunState.Run.totems.FirstOrDefault();
			if (built != null && built != current)
			{
				current = built;
				SavedTotems.SetOnTable(built, (TotemItemData)__instance.completeTotemSlot.Item.Data);
			}
			yield return sequence.Current;
		}
	}

	[HarmonyTranspiler, HarmonyPatch(typeof(BuildTotemSequencer), nameof(BuildTotemSequencer.FillInventorySlots), MethodType.Enumerator)]
	private static IEnumerable<CodeInstruction> ShowCollected(IEnumerable<CodeInstruction> instructions)
	{
		return instructions.MethodReplacer(
			AccessTools.Method(typeof(TotemsUtil), nameof(TotemsUtil.AlternateTopsAndBottoms)),
			AccessTools.Method(typeof(SavedTotems_Patches), nameof(AlternateCollected)));
	}

	private static List<ItemData> AlternateCollected(List<ItemData> tops, List<ItemData> bottoms)
	{
		SavedTotems.Restore(tops.Concat(bottoms));
		return TotemsUtil.AlternateTopsAndBottoms(tops, bottoms);
	}

	[HarmonyPostfix, HarmonyPatch(typeof(TotemDefinition), nameof(TotemDefinition.MakeTop))]
	private static void MakeCustomTop(TotemDefinition __instance, TotemTopData __result)
	{
		SavedTotems.Top custom = IsOnTable(__instance) ? SavedTotems.Load().TopOnTable : null;
		if (custom?.StandIn == __instance.tribe)
		{
			custom.ApplyTo(__result);
		}
	}

	[HarmonyPostfix, HarmonyPatch(typeof(TotemDefinition), nameof(TotemDefinition.MakeBottom))]
	private static void MakeCustomBottom(TotemDefinition __instance, TotemBottomData __result)
	{
		SavedTotems.Bottom custom = IsOnTable(__instance) ? SavedTotems.Load().BottomOnTable : null;
		if (custom?.StandIn == __instance.ability)
		{
			custom.ApplyTo(__result);
		}
	}

	private static bool IsOnTable(TotemDefinition totem)
	{
		return RunState.Run.totems.Contains(totem);
	}
}
