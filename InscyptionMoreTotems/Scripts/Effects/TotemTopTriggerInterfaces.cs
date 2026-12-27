using System.Collections;
using DiskCardGame;
using HarmonyLib;
using InscryptionAPI.Triggers;

namespace MoreTotems;

/// <summary>
/// Goes off after one of the player's cards was sacrificed. For totem tops, but sigils can use it too.
/// </summary>
public interface IOnCardSacrificed
{
	/// <param name="sacrifice">The card that was sacrificed. Dead, unless it has Many Lives</param>
	/// <param name="playedCard">The card it was sacrificed for, still in the hand. null if it was not to play a card</param>
	bool RespondsToCardSacrificed(PlayableCard sacrifice, PlayableCard playedCard);

	IEnumerator OnCardSacrificed(PlayableCard sacrifice, PlayableCard playedCard);
}

/// <summary>
/// Goes off after the player gained bones. For totem tops, but sigils can use it too.
/// </summary>
public interface IOnBonesGained
{
	/// <param name="amount">How many were gained at once</param>
	/// <param name="slot">Where they came from, or null</param>
	bool RespondsToBonesGained(int amount, CardSlot slot);

	IEnumerator OnBonesGained(int amount, CardSlot slot);
}

[HarmonyPatch]
internal static class TotemTopTriggerInterfaces_Patches
{
	[HarmonyPostfix, HarmonyPatch(typeof(PlayableCard), nameof(PlayableCard.Sacrifice))]
	private static IEnumerator AfterSacrifice(IEnumerator sequence, PlayableCard __instance)
	{
		PlayableCard playedCard = Singleton<BoardManager>.Instance.CurrentSacrificeDemandingCard;
		yield return sequence;
		yield return CustomTriggerFinder.TriggerAll<IOnCardSacrificed>(false,
			a => a.RespondsToCardSacrificed(__instance, playedCard),
			a => a.OnCardSacrificed(__instance, playedCard));
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ResourcesManager), nameof(ResourcesManager.AddBones))]
	private static IEnumerator AfterAddBones(IEnumerator sequence, int amount, CardSlot slot)
	{
		yield return sequence;
		if (amount > 0)
		{
			yield return CustomTriggerFinder.TriggerAll<IOnBonesGained>(false,
				a => a.RespondsToBonesGained(amount, slot),
				a => a.OnBonesGained(amount, slot));
		}
	}
}
