using DiskCardGame;
using UnityEngine;

namespace MoreTotems;

/// <summary>
/// Which versions of a custom totem bottom there are. As it is, there is one version, without a sigil.
/// <para>A version is told apart by its parameters. Extend <see cref="TotemBottomData.EffectParameters"/> if they need more
/// than one sigil. They are saved with the run, so do not rename that class later.</para>
/// </summary>
public class TotemBottomEffect
{
	public TotemEffect EffectID { get; internal set; }

	/// <summary>
	/// The versions the woodcarver can offer now
	/// </summary>
	public virtual List<TotemBottomData> GetAllOptions(int randomSeed)
	{
		List<TotemBottomData> options = new List<TotemBottomData>();
		if (!TotemBottoms.InRun.Exists(a => a.effect == EffectID))
		{
			TotemBottomData data = ScriptableObject.CreateInstance<TotemBottomData>();
			data.effect = EffectID;
			data.effectParams = new TotemBottomData.EffectParameters();
			options.Add(data);
		}
		return options;
	}

	/// <summary>
	/// The sigils a version gives. A bottom is lost when one of them no longer exists: the run then has a random one of the game's own
	/// </summary>
	public virtual List<Ability> GetSigils(TotemBottomData.EffectParameters parameters)
	{
		List<Ability> sigils = new List<Ability>();
		if (parameters.ability != Ability.None)
		{
			sigils.Add(parameters.ability);
		}
		return sigils;
	}

	/// <summary>
	/// What an opponent's card gets when the opponent has a totem with this bottom. The trigger is only for the player's cards
	/// </summary>
	public virtual void ModifyCardWithTotem(TotemBottomData data, CardModificationInfo mod)
	{
		mod.abilities.AddRange(GetSigils(data.effectParams));
	}
}
