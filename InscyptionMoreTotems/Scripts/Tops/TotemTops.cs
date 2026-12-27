using DiskCardGame;
using InscryptionAPI;
using InscryptionAPI.Guid;
using InscryptionAPI.Helpers;
using InscryptionAPI.Totems;
using UnityEngine;

namespace MoreTotems;

/// <summary>
/// A totem top that goes by something else than the card's tribe. It has either a <see cref="Condition"/> or a <see cref="Trigger"/>.
/// </summary>
public class TotemTop
{
	/// <summary>
	/// The game knows a top only by its tribe, in the save too. So each custom top has a tribe of its own, which no card has.
	/// </summary>
	public Tribe ID;
	public string Name;
	public string Description;
	public Texture2D Icon;

	/// <summary>
	/// Which cards get what the totem bottom gives. They get it when the game's own tops give it: when they are drawn or put on the board
	/// </summary>
	public Predicate<CardInfo> Condition;

	/// <summary>
	/// The <see cref="TotemTopTrigger"/> of a top that picks the moment too
	/// </summary>
	public Type Trigger;
}

/// <summary>
/// Add custom totem tops here, also from other mods.
/// </summary>
public static class TotemTops
{
	private static readonly List<TotemTop> tops = new List<TotemTop>();
	private static GameObject defaultModel;
	private static GameObject costModel;

	public static IReadOnlyList<TotemTop> All => tops;

	/// <summary>
	/// The tops the player has collected in this run, the ones of tribes included
	/// </summary>
	public static List<Tribe> InRun
	{
		get
		{
			List<TotemTopData> inRun = RunState.Run.totemTops.Select(a => new TotemTopData(a)).ToList();
			SavedTotems.Restore(inRun);
			return inRun.Select(a => a.prerequisites.tribe).ToList();
		}
	}

	/// <summary>
	/// A coin with the top's icon on it. Pass it to <see cref="Add{T}"/> for a top that has to do with a cost, like blood or bones
	/// </summary>
	public static GameObject CostModel
	{
		get
		{
			if (costModel == null)
			{
				byte[] bundle = TextureHelper.GetResourceBytes("totemtop_coin", typeof(Plugin).Assembly);
				AssetBundleHelper.TryGet(bundle, "TotemTop_Cost", out costModel);
			}
			return costModel;
		}
	}

	/// <summary>
	/// Adds a top that works like the game's own, but goes by a condition instead of a tribe
	/// </summary>
	/// <param name="guid">The GUID of the mod that adds the top. Saves refer to a top by this and its name, so do not change them later</param>
	/// <param name="name">The name of the top</param>
	/// <param name="description">Shown in the rulebook, which opens when the player right-clicks the top</param>
	/// <param name="icon">Shown on the model's object named "Icon". 109x149 on transparent, dark on the plain model</param>
	/// <param name="condition">Whether a card gets what the totem bottom gives</param>
	/// <param name="model">Your own model, <see cref="CostModel"/>, or null for a plain one with the icon on it</param>
	public static TotemTop Add(string guid, string name, string description, Texture2D icon, Predicate<CardInfo> condition, GameObject model = null)
	{
		TotemTop top = Add(guid, name, description, icon, model);
		top.Condition = condition;
		return top;
	}

	/// <summary>
	/// Adds a top that decides by itself when a card gets what the totem bottom gives, and which card
	/// </summary>
	/// <param name="guid">The GUID of the mod that adds the top. Saves refer to a top by this and its name, so do not change them later</param>
	/// <param name="name">The name of the top</param>
	/// <param name="description">Shown in the rulebook, which opens when the player right-clicks the top</param>
	/// <param name="icon">Shown on the model's object named "Icon". 109x149 on transparent, dark on the plain model</param>
	/// <param name="model">Your own model, <see cref="CostModel"/>, or null for a plain one with the icon on it</param>
	/// <typeparam name="T">What makes the top go off</typeparam>
	public static TotemTop Add<T>(string guid, string name, string description, Texture2D icon, GameObject model = null) where T : TotemTopTrigger
	{
		TotemTop top = Add(guid, name, description, icon, model);
		top.Trigger = typeof(T);
		return top;
	}

	private static TotemTop Add(string guid, string name, string description, Texture2D icon, GameObject model)
	{
		if (model == null)
		{
			model = DefaultModel;
		}

		// The API leaves a model that already has a piece on it as it is, and the game's own shows no icon on a top
		CompositeTotemPiece piece = model.GetComponent<CompositeTotemPiece>();
		if (piece != null && piece.GetType() == typeof(CompositeTotemPiece))
		{
			UnityEngine.Object.DestroyImmediate(piece, true);
		}

		TotemTop top = new TotemTop
		{
			ID = GuidManager.GetEnumValue<Tribe>(guid, "TotemTop_" + name),
			Name = name,
			Description = description,
			Icon = icon,
		};
		tops.Add(top);
		TotemManager.NewTopPiece<TotemTopPiece>(name, guid, top.ID, model);
		return top;
	}

	/// <returns>null when it is the top of an ordinary tribe</returns>
	public static TotemTop Get(Tribe id)
	{
		return tops.Find(a => a.ID == id);
	}

	/// <returns>null when the top does not exist, or the API's setting keeps custom models out of the game</returns>
	internal static GameObject GetModel(Tribe id)
	{
		return ResourceBank.Get<GameObject>("Prefabs/Items/TotemPieces/TotemTop_" + id);
	}

	private static GameObject DefaultModel
	{
		get
		{
			if (defaultModel == null)
			{
				byte[] bundle = TextureHelper.GetResourceBytes("customtotemtop", typeof(InscryptionAPIPlugin).Assembly);
				AssetBundleHelper.TryGet(bundle, "CustomTotemTop", out defaultModel);
			}
			return defaultModel;
		}
	}
}
