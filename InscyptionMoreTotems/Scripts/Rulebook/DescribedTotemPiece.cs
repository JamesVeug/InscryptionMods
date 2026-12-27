using DiskCardGame;
using InscryptionAPI.Helpers.Extensions;
using UnityEngine;

namespace MoreTotems;

/// <summary>
/// A totem piece with an icon on it. A right-click on it opens the rulebook at the page that tells what it does
/// </summary>
public abstract class DescribedTotemPiece : CompositeTotemPiece
{
	protected void ShowIcon(string objectName, Texture icon)
	{
		GameObject iconObject = gameObject.FindChild(objectName);
		if (iconObject != null)
		{
			emissiveRenderer = iconObject.GetComponent<Renderer>();
			emissiveRenderer.material.mainTexture = icon;
		}
		else if (emissiveRenderer == null)
		{
			// A model without a place for an icon glows as a whole, like the game's own
			emissiveRenderer = GetComponentInChildren<Renderer>();
		}
	}

	protected void OpenOnRightClick(string rulebookPageId)
	{
		TotemRulebookInteractable.AddTo(this, rulebookPageId);
	}
}
