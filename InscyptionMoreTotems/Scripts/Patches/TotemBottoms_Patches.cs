using DiskCardGame;
using HarmonyLib;
using UnityEngine;

namespace MoreTotems;

[HarmonyPatch]
internal static class TotemBottoms_Patches
{
	#region Woodcarver

	[HarmonyPostfix, HarmonyPatch(typeof(BuildTotemSequencer), nameof(BuildTotemSequencer.GenerateTotemChoices))]
	private static void OfferCustomBottoms(List<ItemData> __result, int randomSeed)
	{
		// The first totem is explained in a dialogue that names the sigil
		if (!ProgressionData.LearnedMechanic(MechanicsConcept.BuildingTotems))
		{
			return;
		}

		// Each kind of custom bottom is as likely as all of the game's own together
		List<int> places = Enumerable.Range(0, __result.Count).Where(a => __result[a] is TotemBottomData).ToList();
		List<ItemData> options = places.Select(a => __result[a]).ToList();
		IEnumerable<TotemBottom> customBottoms = TotemBottoms.All;
		if (DoubleSigilChallenge.IsActive && places.Count > 0)
		{
			options.Clear();
			customBottoms = new[] { DoubleSigil.Bottom };
			DoubleSigilChallenge.ShowActivation();
		}

		foreach (TotemBottom bottom in customBottoms)
		{
			List<TotemBottomData> versions = bottom.Effect.GetAllOptions(randomSeed++);
			for (int i = 0; i < places.Count && versions.Count > 0; i++)
			{
				options.Add(TakeRandom(versions, randomSeed++));
			}
		}

		// Fewer options than places only if the challenge has used up nearly all sigils. The rest then stay the game's own
		foreach (int place in places.Take(options.Count))
		{
			__result[place] = TakeRandom(options, randomSeed++);
		}
	}

	private static T TakeRandom<T>(List<T> list, int randomSeed)
	{
		int index = SeededRandom.Range(0, list.Count, randomSeed);
		T item = list[index];
		list.RemoveAt(index);
		return item;
	}

	#endregion

	#region Totem

	// Called every frame for the totem on the table: the rulebook opens only while the player can play cards.
	// The game fails on a model without a sigil to look up
	[HarmonyPrefix, HarmonyPatch(typeof(CompositeTotemPiece), nameof(CompositeTotemPiece.SetIconInteractable))]
	private static bool SetRulebookInteractable(CompositeTotemPiece __instance, bool interactable)
	{
		TotemRulebookInteractable rulebook = __instance.GetComponentInChildren<TotemRulebookInteractable>();
		if (rulebook != null)
		{
			rulebook.SetEnabled(interactable);
			return false;
		}
		return __instance.emissiveRenderer.GetComponent<AbilityIconInteractable>() != null;
	}

	// The game does this only for the bottom, because its tops have nothing to look up
	[HarmonyPostfix, HarmonyPatch(typeof(Totem), nameof(Totem.SetIconInteractable))]
	private static void SetTopInteractable(Totem __instance, bool interactable)
	{
		TotemRulebookInteractable top = __instance.topPieceParent.GetComponentInChildren<TotemRulebookInteractable>();
		if (top != null)
		{
			top.SetEnabled(interactable);
		}
	}

	[HarmonyTranspiler, HarmonyPatch(typeof(Totem), nameof(Totem.SetData))]
	private static IEnumerable<CodeInstruction> AddCustomTrigger(IEnumerable<CodeInstruction> instructions)
	{
		return instructions.MethodReplacer(
			AccessTools.Method(typeof(CustomType), nameof(CustomType.GetType), new[] { typeof(string), typeof(string) }),
			AccessTools.Method(typeof(TotemBottoms_Patches), nameof(GetTriggerType)));
	}

	private static Type GetTriggerType(string nameSpace, string effect)
	{
		TotemBottom bottom = TotemBottoms.Get((TotemEffect)Enum.Parse(typeof(TotemEffect), effect));
		return bottom == null ? CustomType.GetType(nameSpace, effect) : bottom.Trigger;
	}

	// The game gives an opponent's cards the one sigil by itself, without the trigger
	[HarmonyPrefix, HarmonyPatch(typeof(Part1Opponent), nameof(Part1Opponent.TryModifyCardWithTotem))]
	private static bool ModifyOpponentCard(Part1Opponent __instance, PlayableCard card)
	{
		TotemItemData totem = __instance.totem == null ? null : __instance.totem.TotemItemData;
		TotemBottom bottom = totem == null ? null : TotemBottoms.Get(totem.bottom.effect);
		if (bottom == null)
		{
			return true;
		}

		if (card.Info.IsOfTribe(totem.top.prerequisites.tribe))
		{
			card.StatsLayer.SetEmissionColor(__instance.InteractablesGlowColor);
			if (!card.HasModFromTotem())
			{
				CardModificationInfo mod = new CardModificationInfo { fromTotem = true };
				bottom.Effect.ModifyCardWithTotem(totem.bottom, mod);
				card.AddTemporaryMod(mod);
			}
		}
		return false;
	}

	#endregion
}
