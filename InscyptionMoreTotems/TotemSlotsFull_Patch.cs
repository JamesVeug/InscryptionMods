using System.Collections;
using DiskCardGame;
using HarmonyLib;
using UnityEngine;

namespace MoreTotems;

/// <summary>
/// Fixes a hard lock of the base game. When all totem slots are full the woodcarver gives a card instead, placed
/// relative to its table. Looking at the deck moves that table out of view, so doing that while the woodcarver talks
/// put the card out of view too, and the game waited forever for a click on it.
/// </summary>
[HarmonyPatch(typeof(BuildTotemSequencer), nameof(BuildTotemSequencer.TotemSlotsFullSequence))]
public static class TotemSlotsFull_Patch
{
	public static IEnumerator Postfix(IEnumerator sequence, BuildTotemSequencer __instance)
	{
		// The dialogue. The card is placed right after it
		if (!sequence.MoveNext())
		{
			yield break;
		}
		yield return sequence.Current;

		ViewManager viewManager = Singleton<ViewManager>.Instance;
		if (viewManager.CurrentView == View.MapDeckReview)
		{
			viewManager.SwitchToView(View.Default);
		}
		yield return new WaitUntil(() => viewManager.CurrentView != View.MapDeckReview
		                                 && Vector3.Distance(__instance.transform.position, __instance.baseParentPos) < 0.01f);

		yield return sequence;
	}
}
