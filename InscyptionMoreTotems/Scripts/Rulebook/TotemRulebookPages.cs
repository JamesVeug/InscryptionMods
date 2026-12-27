using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.RuleBook;
using TMPro;
using UnityEngine;

namespace MoreTotems;

/// <summary>
/// The pages in the rulebook that tell what the totem pieces do: the custom ones, and the tops of the tribes. A base that shows sigils has none: those have pages of their own
/// </summary>
internal static class TotemRulebookPages
{
	private const string BottomsSection = "TOTEM BOTTOMS";
	private const string TopsSection = "TOTEM TOPS";

	// Also right for the totem of an opponent
	private const string TribeDescription = "When a card of this Tribe is added to your deck it will gain the power of the bottom totem piece.";

	/// <summary>
	/// The tribes the woodcarver can offer a top of
	/// </summary>
	internal static IEnumerable<Tribe> Tribes => new[] { Tribe.Bird, Tribe.Canine, Tribe.Hooved, Tribe.Insect, Tribe.Reptile, Tribe.Squirrel }
		.Concat(TribeManager.NewTribes.Where(a => a.tribeChoice).Select(a => a.tribe));

	internal static void AddSections()
	{
		AddSection(BottomsSection, "X", PageRangeType.Abilities, () => TotemBottoms.All.Where(a => a.Description != null).Select(PageId), FillBottomPage);
		AddSection(TopsSection, "XI", PageRangeType.Boons, () => Tribes.Concat(TotemTops.All.Select(a => a.ID)).Select(PageId), FillTopPage);
	}

	// The API finds the section of a page by this start of its ID. The rest is as the game writes the ID: a name for its own tribes, a number for the others
	internal static string PageId(TotemBottom bottom) => $"{RuleBookManagerPatches.API_ID}{BottomsSection}]{bottom.ID}";
	internal static string PageId(Tribe top) => $"{RuleBookManagerPatches.API_ID}{TopsSection}]{top}";

	private static void AddSection(string name, string numeral, PageRangeType looksLike, Func<IEnumerable<string>> pageIds, Action<RuleBookPage, string, object[]> fillPage)
	{
		RuleBookManager.New(Plugin.PluginGuid, looksLike, name,
			getInsertPositionFunc: (_, pages) => pages.Count,
			createPagesFunc: (_, _, category) => category == AbilityMetaCategory.Part1Rulebook
				? pageIds().Select(a => new RuleBookPageInfo { pageId = a }).ToList()
				: new List<RuleBookPageInfo>(),
			headerPrefix: RuleBookManager.HeaderPrefixSimple(numeral),
			fillPageAction: fillPage);
	}

	private static void FillBottomPage(RuleBookPage page, string id, object[] _)
	{
		TotemBottom bottom = TotemBottoms.All.First(a => a.ID.ToString() == id);
		AbilityPageContent content = ((AbilityPage)page).mainAbilityGroup;
		Fill(content.nameTextMesh, content.descriptionTextMesh, bottom.Name, bottom.Description);
		content.iconRenderer.material.mainTexture = bottom.Icon;
	}

	private static void FillTopPage(RuleBookPage page, string id, object[] _)
	{
		Tribe tribe = (Tribe)Enum.Parse(typeof(Tribe), id);
		TotemTop top = TotemTops.Get(tribe);
		string name = top?.Name ?? TribeManager.GetCustomTribeInfo(tribe)?.name ?? tribe.ToString();
		string description = top?.Description ?? string.Format(Localization.Translate(TribeDescription), Localization.Translate(name));
		Texture2D icon = top != null ? top.Icon : TribeManager.GetTribeIcon(tribe);

		BoonPage boonPage = (BoonPage)page;
		Fill(boonPage.nameTextMesh, boonPage.descriptionTextMesh, name, description);
		boonPage.iconRenderer.material.mainTexture = icon;
		boonPage.iconRenderer2.material.mainTexture = icon;
	}

	private static void Fill(TextMeshPro nameText, TextMeshPro descriptionText, string name, string description)
	{
		nameText.text = Localization.Translate(name);
		descriptionText.text = Localization.Translate(description);
	}
}
