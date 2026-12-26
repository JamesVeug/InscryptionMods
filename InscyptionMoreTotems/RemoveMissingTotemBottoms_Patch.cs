using DiskCardGame;
using HarmonyLib;
using InscryptionAPI.Card;
using InscryptionAPI.Totems;
using UnityEngine;

namespace MoreTotems;

/// <summary>
/// A run keeps its totem bottoms by ID, so it can hold one that no longer exists: a piece that was renamed or is no
/// longer registered, or a sigil from a mod that was removed. Showing it throws inside the woodcarver's coroutine,
/// which then never continues: the game is locked. So such pieces are removed before the woodcarver shows them.
/// </summary>
[HarmonyPatch(typeof(BuildTotemSequencer), nameof(BuildTotemSequencer.BuildTotem))]
public static class RemoveMissingTotemBottoms_Patch
{
	public static void Prefix()
	{
		CustomTotemsSaveData saveData = TotemManager.RunStateCustomTotems;
		int removed = saveData.TotemBottoms.RemoveAll(IsMissing);
		if (removed > 0)
		{
			TotemManager.RunStateCustomTotems = saveData;
			Plugin.Log.LogWarning($"Removed {removed} totem bottom(s) from this run: their effect or sigil no longer exists");
		}
	}

	private static bool IsMissing(CustomTotemBottom bottom)
	{
		if (bottom?.EffectParameters == null)
		{
			return true;
		}

		if (bottom.EffectID == DoubleSigilEffect.ID)
		{
			return !(bottom.EffectParameters is DoubleSigilEffect.DoubleSigilEffectParameters parameters)
			       || !SigilExists(parameters.ability) || !SigilExists(parameters.ability2);
		}

		// The API shows a piece it does not know as the game's own one sigil piece
		bool isOneSigilPiece = bottom.EffectID == TotemEffect.CardGainAbility || !IsRegistered(bottom.EffectID);
		return isOneSigilPiece && !SigilExists(bottom.EffectParameters.ability);
	}

	private static bool IsRegistered(TotemEffect effect)
	{
		return ResourceBank.Get<GameObject>("Prefabs/Items/TotemPieces/TotemBottom_" + effect) != null;
	}

	private static bool SigilExists(Ability ability)
	{
		return AbilityManager.AllAbilities.Exists(a => a.Id == ability);
	}
}
