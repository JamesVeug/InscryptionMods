using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.Guid;
using InscryptionAPI.Helpers;
using InscryptionAPI.Resource;
using UnityEngine;

namespace MoreTotems;

/// <summary>
/// A totem bottom that gives something else than the game's own, which all give one sigil.
/// </summary>
public class TotemBottom
{
	public TotemEffect ID;
	public string Name;
	public Type Trigger;
	public TotemBottomEffect Effect;

	/// <summary>
	/// Only bottoms with the plain model have a description and an icon
	/// </summary>
	public string Description;
	public Texture2D Icon;
}

/// <summary>
/// Add custom totem bottoms here, also from other mods.
/// </summary>
public static class TotemBottoms
{
	private static readonly List<TotemBottom> bottoms = new List<TotemBottom>();
	private static GameObject defaultModel;

	public static IReadOnlyList<TotemBottom> All => bottoms;

	/// <summary>
	/// The bottoms the player has collected in this run, the game's own included
	/// </summary>
	public static List<TotemBottomData> InRun
	{
		get
		{
			List<TotemBottomData> inRun = RunState.Run.totemBottoms.Select(a => new TotemBottomData(a)).ToList();
			SavedTotems.Restore(inRun);
			return inRun;
		}
	}

	/// <summary>
	/// Adds a bottom that always does the same, with a plain model that shows an icon
	/// </summary>
	/// <param name="guid">The GUID of the mod that adds the bottom. Saves refer to a bottom by this and its name, so do not change them later</param>
	/// <param name="name">The name of the bottom</param>
	/// <param name="description">Shown in the rulebook, which opens when the player right-clicks the bottom</param>
	/// <param name="icon">Shown on the model</param>
	/// <typeparam name="T">Reacts in battle, and gives a card what the bottom gives</typeparam>
	public static TotemBottom Add<T>(string guid, string name, string description, Texture2D icon) where T : TotemTriggerReceiver
	{
		TotemBottom bottom = Add<T, TotemBottomEffect, TotemBottomIconPiece>(guid, name, DefaultModel);
		bottom.Description = description;
		bottom.Icon = icon;
		return bottom;
	}

	/// <summary>
	/// Adds a bottom that comes in different versions, with its own model
	/// </summary>
	/// <param name="guid">The GUID of the mod that adds the bottom. Saves refer to a bottom by this and its name, so do not change them later</param>
	/// <param name="name">The name of the bottom</param>
	/// <param name="model">The model for every version of it</param>
	/// <typeparam name="TTrigger">Reacts in battle, and gives a card what the bottom gives</typeparam>
	/// <typeparam name="TEffect">Which versions the woodcarver can offer</typeparam>
	/// <typeparam name="TPiece">Shows on the model which version it is. Added to the model, unless that already has a piece on it</typeparam>
	public static TotemBottom Add<TTrigger, TEffect, TPiece>(string guid, string name, GameObject model)
		where TTrigger : TotemTriggerReceiver
		where TEffect : TotemBottomEffect, new()
		where TPiece : CompositeTotemPiece
	{
		TotemEffect id = GuidManager.GetEnumValue<TotemEffect>(guid, name);
		TotemBottom bottom = new TotemBottom
		{
			ID = id,
			Name = name,
			Trigger = typeof(TTrigger),
			Effect = new TEffect { EffectID = id },
		};
		bottoms.Add(bottom);

		PrepareModel<TPiece>(model);
		ResourceBankManager.Add(guid, "Prefabs/Items/TotemPieces/TotemBottom_" + id, model);
		return bottom;
	}

	/// <returns>null when it is one of the game's own bottoms, or no longer exists</returns>
	public static TotemBottom Get(TotemEffect id)
	{
		return bottoms.Find(a => a.ID == id);
	}

	internal static bool SigilExists(Ability ability)
	{
		return AbilityManager.AllAbilities.Exists(a => a.Id == ability);
	}

	private static void PrepareModel<T>(GameObject model) where T : CompositeTotemPiece
	{
		if (model.GetComponent<CompositeTotemPiece>() == null)
		{
			model.AddComponent<T>();
		}

		if (model.GetComponent<Animator>() == null)
		{
			Animator animator = model.AddComponent<Animator>();
			animator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("animation/items/ItemAnim");
			animator.Rebind();
		}

		UnityEngine.Object.DontDestroyOnLoad(model);
	}

	private static GameObject DefaultModel
	{
		get
		{
			if (defaultModel == null)
			{
				byte[] bundle = TextureHelper.GetResourceBytes("totembottom_default", typeof(Plugin).Assembly);
				AssetBundleHelper.TryGet(bundle, "CustomTotemBottom", out defaultModel);
			}
			return defaultModel;
		}
	}
}
