using DiskCardGame;
using InscryptionAPI.Card;
using UnityEngine;

namespace MoreTotems;

public class DoubleSigilEffect : TotemBottomEffect
{
	public class DoubleSigilEffectParameters : TotemBottomData.EffectParameters
	{
		public Ability ability2;
	}

	public override List<TotemBottomData> GetAllOptions(int randomSeed)
	{
		HashSet<Ability> existingAbilities = new HashSet<Ability>();
		foreach (TotemBottomData bottom in TotemBottoms.InRun)
		{
			existingAbilities.UnionWith(bottom.effect == EffectID ? GetSigils(bottom.effectParams) : new List<Ability> { bottom.effectParams.ability });
		}
		Plugin.Log.LogInfo("[DoubleSigilEffect] existingAbilities: " + existingAbilities.Count + " " + string.Join(", ", existingAbilities));

		List<AbilityInfo> fullAbilities = new List<AbilityInfo>(AbilityManager.AllAbilityInfos);
		fullAbilities.RemoveAll((a) => existingAbilities.Contains(a.ability) || !a.metaCategories.Contains(AbilityMetaCategory.Part1Modular));
		Plugin.Log.LogInfo("[DoubleSigilEffect] fullAbilities: " + fullAbilities.Count + " " + string.Join(", ", fullAbilities));
		
		// Shuffle so each ability is paired with a random other one
		for (int i = fullAbilities.Count - 1; i > 0; i--)
		{
			int j = SeededRandom.Range(0, i + 1, randomSeed++);
			(fullAbilities[i], fullAbilities[j]) = (fullAbilities[j], fullAbilities[i]);
		}

		List<TotemBottomData> bottoms = new List<TotemBottomData>();
		for (int i = 0; i < fullAbilities.Count - 1; i+=2)
		{
			Ability a = fullAbilities[i].ability;
			Ability b = fullAbilities[i+1].ability;

			TotemBottomData data = ScriptableObject.CreateInstance<TotemBottomData>();
			data.effect = EffectID;

			DoubleSigilEffectParameters effectParams = new DoubleSigilEffectParameters()
			{
				ability = a,
				ability2 = b,
			};
			data.effectParams = effectParams;
			
			
			Plugin.Log.LogInfo("[DoubleSigilEffect] " + effectParams.ability + " " + effectParams.ability2);
			bottoms.Add(data);
		}
		
		Plugin.Log.LogInfo("[DoubleSigilEffect] bottoms: " + bottoms.Count + " " + string.Join(", ", bottoms));
		return bottoms;
	}

	public override List<Ability> GetSigils(TotemBottomData.EffectParameters parameters)
	{
		return new List<Ability>()
		{
			parameters.ability,
			((DoubleSigilEffectParameters)parameters).ability2,
		};
	}
}
