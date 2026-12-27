using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.Saves;

namespace MoreTotems;

/// <summary>
/// The custom totem pieces of the current run.
/// <para>The game's own save has a random piece of the game in place of each, because the woodcarver locks the game on a piece
/// it does not know. So when this mod is removed the run goes on with those.</para>
/// </summary>
[Serializable]
public class SavedTotems
{
	[Serializable]
	public class Top
	{
		public Tribe StandIn;
		public Tribe ID;

		// Leaves the stand-in when the custom top no longer exists
		internal void ApplyTo(TotemTopData data)
		{
			if (TotemTops.GetModel(ID) != null)
			{
				data.prerequisites.tribe = ID;
			}
		}
	}

	[Serializable]
	public class Bottom
	{
		public Ability StandIn;
		public TotemEffect Effect;
		public TotemBottomData.EffectParameters Parameters;

		// If the class no longer exists, the parameters load as the game's own class, with only the first sigil
		public string ParametersClass;

		// Leaves the stand-in when the custom bottom or one of its sigils no longer exists
		internal void ApplyTo(TotemBottomData data)
		{
			TotemBottom bottom = TotemBottoms.Get(Effect);
			if (bottom != null && Parameters?.GetType().FullName == ParametersClass && bottom.Effect.GetSigils(Parameters).TrueForAll(TotemBottoms.SigilExists))
			{
				data.effect = Effect;
				data.effectParams = Parameters;
			}
		}
	}

	private static readonly List<Tribe> StandInTribes = new List<Tribe> { Tribe.Bird, Tribe.Canine, Tribe.Hooved, Tribe.Insect, Tribe.Reptile };

	public List<Top> Tops = new List<Top>();
	public List<Bottom> Bottoms = new List<Bottom>();
	public Top TopOnTable;
	public Bottom BottomOnTable;

	// Story mode and Kaycee's Mod each have a run, but the API has one place for both
	private static string Key => SaveFile.IsAscension ? "Totems_Ascension" : "Totems";

	internal static SavedTotems Load()
	{
		string json = ModdedSaveManager.RunState.GetValue(Plugin.PluginGuid, Key);
		return string.IsNullOrEmpty(json) ? new SavedTotems() : SaveManager.FromJSON<SavedTotems>(json);
	}

	// As text, because the API could not load its save if that contained a class of a mod that was removed
	private void Save()
	{
		ModdedSaveManager.RunState.SetValue(Plugin.PluginGuid, Key, SaveManager.ToJSON(this));
	}

	/// <summary>
	/// Call this when the game has added a chosen piece to the run. Puts a random one of the game there if it is a custom piece
	/// </summary>
	internal static void Add(ItemData piece)
	{
		SavedTotems saved = Load();
		if (piece is TotemTopData top && TotemTops.Get(top.prerequisites.tribe) != null)
		{
			Tribe standIn = GetRandom(StandInTribes);
			saved.Tops.Add(From(top, standIn));
			RunState.Run.totemTops.Remove(top.prerequisites.tribe);
			RunState.Run.totemTops.Add(standIn);
			saved.Save();
		}
		else if (piece is TotemBottomData bottom && TotemBottoms.Get(bottom.effect) != null)
		{
			Ability standIn = GetRandom(AbilityManager.BaseGameAbilities.Where(a => a.Info.metaCategories.Contains(AbilityMetaCategory.Part1Modular)).ToList()).Id;
			saved.Bottoms.Add(From(bottom, standIn));
			RunState.Run.totemBottoms.Remove(bottom.effectParams.ability);
			RunState.Run.totemBottoms.Add(standIn);
			saved.Save();
		}
	}

	/// <summary>
	/// Call this when the game has saved the totem the player built. The run's first pieces stand in for custom ones
	/// </summary>
	internal static void SetOnTable(TotemDefinition definition, TotemItemData totem)
	{
		SavedTotems saved = Load();
		saved.TopOnTable = null;
		saved.BottomOnTable = null;
		if (TotemTops.Get(totem.top.prerequisites.tribe) != null)
		{
			definition.tribe = RunState.Run.totemTops[0];
			saved.TopOnTable = From(totem.top, definition.tribe);
		}
		if (TotemBottoms.Get(totem.bottom.effect) != null)
		{
			definition.ability = RunState.Run.totemBottoms[0];
			saved.BottomOnTable = From(totem.bottom, definition.ability);
		}
		saved.Save();
	}

	/// <summary>
	/// Turns pieces the game made from its own lists back into the custom ones they stand in for
	/// </summary>
	internal static void Restore(IEnumerable<ItemData> pieces)
	{
		SavedTotems saved = Load();
		foreach (ItemData piece in pieces)
		{
			if (piece is TotemTopData top)
			{
				Top custom = saved.Tops.Find(a => a.StandIn == top.prerequisites.tribe);
				saved.Tops.Remove(custom);
				custom?.ApplyTo(top);
			}
			else if (piece is TotemBottomData bottom)
			{
				Bottom custom = saved.Bottoms.Find(a => a.StandIn == bottom.effectParams.ability);
				saved.Bottoms.Remove(custom);
				custom?.ApplyTo(bottom);
			}
		}
	}

	private static T GetRandom<T>(List<T> list)
	{
		return list[UnityEngine.Random.Range(0, list.Count)];
	}

	private static Top From(TotemTopData data, Tribe standIn)
	{
		return new Top { StandIn = standIn, ID = data.prerequisites.tribe };
	}

	private static Bottom From(TotemBottomData data, Ability standIn)
	{
		return new Bottom { StandIn = standIn, Effect = data.effect, Parameters = data.effectParams, ParametersClass = data.effectParams.GetType().FullName };
	}
}
