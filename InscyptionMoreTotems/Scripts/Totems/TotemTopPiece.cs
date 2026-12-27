using DiskCardGame;

namespace MoreTotems;

/// <summary>
/// The model of a custom totem top
/// </summary>
public class TotemTopPiece : DescribedTotemPiece
{
	public override void SetData(ItemData data)
	{
		base.SetData(data);
		TotemTop top = TotemTops.Get(((TotemTopData)data).prerequisites.tribe);
		ShowIcon("Icon", top.Icon);
		OpenOnRightClick(TotemRulebookPages.PageId(top.ID));
	}
}
