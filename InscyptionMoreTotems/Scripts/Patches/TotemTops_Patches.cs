using DiskCardGame;
using HarmonyLib;
using Pixelplacement;
using UnityEngine;

namespace MoreTotems;

[HarmonyPatch]
internal static class TotemTops_Patches
{
	// The game has 5 tribes on its tops, without the squirrel
	private const int OrdinaryTops = 5;

	[HarmonyPostfix, HarmonyPatch(typeof(CardInfo), nameof(CardInfo.IsOfTribe))]
	private static void IsOfTotemTribe(CardInfo __instance, Tribe tribe, ref bool __result)
	{
		// Every bottom checks the card's tribe, and no card has the one of a custom top
		TotemTop top = TotemTops.Get(tribe);
		if (top != null)
		{
			__result = top.Condition != null ? top.Condition(__instance) : ReferenceEquals(__instance, TotemTopTrigger.CardOfTotemTribe);
		}
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Totem), nameof(Totem.SetData))]
	private static void AddTrigger(Totem __instance)
	{
		TotemTop top = TotemTops.Get(__instance.TotemItemData.top.prerequisites.tribe);
		if (top?.Trigger != null && !(__instance is OpponentTotem))
		{
			__instance.gameObject.AddComponent(top.Trigger);
		}
	}

	// The API's setting to show every tribe with the same model must not replace these, because that model needs a real tribe
	[HarmonyPostfix, HarmonyPatch(typeof(TotemTopData), nameof(TotemTopData.PrefabId), MethodType.Getter)]
	private static void KeepModelID(TotemTopData __instance, ref string __result)
	{
		if (TotemTops.Get(__instance.prerequisites.tribe) != null)
		{
			__result = "TotemPieces/TotemTop_" + __instance.prerequisites.tribe;
		}
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Totem), nameof(Totem.GetTopPiecePrefab))]
	private static void KeepModel(TotemTopData data, ref GameObject __result)
	{
		if (TotemTops.Get(data.prerequisites.tribe) != null)
		{
			__result = TotemTops.GetModel(data.prerequisites.tribe);
		}
	}

	[HarmonyPostfix, HarmonyPatch(typeof(BuildTotemSequencer), nameof(BuildTotemSequencer.GenerateTotemChoices))]
	private static void OfferCustomTops(List<ItemData> __result, int randomSeed)
	{
		// The first totem is explained in a dialogue that names the tribe
		if (!ProgressionData.LearnedMechanic(MechanicsConcept.BuildingTotems))
		{
			return;
		}

		List<Tribe> inRun = TotemTops.InRun;
		List<Tribe> custom = TotemTops.All.Select(a => a.ID).Where(a => !inRun.Contains(a) && TotemTops.GetModel(a) != null).ToList();
		for (int i = 0; i < __result.Count && custom.Count > 0; i++)
		{
			// As likely as any other top
			if (__result[i] is TotemTopData && SeededRandom.Range(0, OrdinaryTops + custom.Count, randomSeed++) < custom.Count)
			{
				Tribe id = custom[SeededRandom.Range(0, custom.Count, randomSeed++)];
				custom.Remove(id);

				TotemTopData data = ScriptableObject.CreateInstance<TotemTopData>();
				data.prerequisites = new TotemTopData.TriggerCardPrerequisites { tribe = id };
				__result[i] = data;
			}
		}
	}

	// The top of a tribe whose mod was removed would lock the woodcarver like a missing bottom does (RemoveMissingTotemBottoms_Patch)
	[HarmonyPrefix, HarmonyPatch(typeof(BuildTotemSequencer), nameof(BuildTotemSequencer.BuildTotem))]
	private static void RemoveMissingTops()
	{
		int removed = RunState.Run.totemTops.RemoveAll(a => ResourceBank.Get<GameObject>("Prefabs/Items/" + new TotemTopData(a).PrefabId) == null);
		if (removed > 0)
		{
			Plugin.Log.LogWarning($"Removed {removed} totem top(s) from this run: they no longer exist");
		}
	}

	// The tops of tribes are the game's own or the API's, which open nothing on a right-click
	[HarmonyPostfix, HarmonyPatch(typeof(CompositeTotemPiece), nameof(CompositeTotemPiece.SetData))]
	private static void OpenTribePage(CompositeTotemPiece __instance, ItemData data)
	{
		if (data is TotemTopData top && TotemRulebookPages.Tribes.Contains(top.prerequisites.tribe))
		{
			TotemRulebookInteractable.AddTo(__instance, TotemRulebookPages.PageId(top.prerequisites.tribe));
		}
	}

	// A bottom shows the card above the hand, where a drawn card faces the player. One waiting to be played lies next to the board
	[HarmonyPostfix, HarmonyPatch(typeof(PlayerHand3D), nameof(PlayerHand3D.MoveCardAboveHand))]
	private static void FacePlayer(PlayerHand3D __instance, PlayableCard card)
	{
		if (card == Singleton<BoardManager>.Instance.CurrentSacrificeDemandingCard)
		{
			Tween.Rotation(card.transform, __instance.cardsParent.rotation * Quaternion.Euler(5.5f, 0f, 0f), 0.2f, 0f, Tween.EaseOut);
		}
	}
}
