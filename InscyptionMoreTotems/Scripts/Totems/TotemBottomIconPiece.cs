using DiskCardGame;
using UnityEngine;

namespace MoreTotems;

/// <summary>
/// The plain model of a custom totem bottom
/// </summary>
public class TotemBottomIconPiece : DescribedTotemPiece
{
	public override void SetData(ItemData data)
	{
		base.SetData(data);
		TotemBottom bottom = TotemBottoms.Get(((TotemBottomData)data).effect);
		ShowIcon("IconRenderer", bottom.Icon);

		// The model's own click area opens the page of a sigil, and this has none
		Destroy(emissiveRenderer.GetComponent<Collider>());
		OpenOnRightClick(TotemRulebookPages.PageId(bottom));
	}
}
