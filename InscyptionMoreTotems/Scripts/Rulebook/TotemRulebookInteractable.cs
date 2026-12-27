using DiskCardGame;
using InscryptionAPI.RuleBook;
using UnityEngine;

namespace MoreTotems;

/// <summary>
/// Opens the rulebook at the page of a totem piece when the player right-clicks the piece, as the game does for a sigil
/// </summary>
public class TotemRulebookInteractable : AlternateInputInteractable
{
	public string PageId;

	public override CursorType CursorType => CursorType.Inspect;

	public override void OnAlternateSelectStarted()
	{
		Singleton<RuleBookController>.Instance.OpenToCustomPage(PageId, offsetView: true);
	}

	/// <summary>
	/// Puts a click area around the whole model of the piece
	/// </summary>
	internal static void AddTo(CompositeTotemPiece piece, string pageId)
	{
		// Left clicks ignore this layer, so they still reach the slot the piece is in
		GameObject clickArea = new GameObject("RulebookInteractable") { layer = LayerMask.NameToLayer("AlternateInteractable") };
		clickArea.transform.SetParent(piece.transform, false);

		Bounds bounds = GetModelBounds(piece);
		BoxCollider box = clickArea.AddComponent<BoxCollider>();
		box.center = bounds.center;
		box.size = bounds.size;

		clickArea.AddComponent<TotemRulebookInteractable>().PageId = pageId;
	}

	// Relative to the piece. The bounds of the renderers are not, and are too large for a piece that is turned
	private static Bounds GetModelBounds(CompositeTotemPiece piece)
	{
		Bounds? bounds = null;
		foreach (MeshFilter mesh in piece.GetComponentsInChildren<MeshFilter>())
		{
			Bounds meshBounds = mesh.sharedMesh.bounds;
			for (int corner = 0; corner < 8; corner++)
			{
				Vector3 direction = new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner & 4) / 2 - 1);
				Vector3 point = piece.transform.InverseTransformPoint(mesh.transform.TransformPoint(meshBounds.center + Vector3.Scale(meshBounds.extents, direction)));
				Bounds grown = bounds ?? new Bounds(point, Vector3.zero);
				grown.Encapsulate(point);
				bounds = grown;
			}
		}
		return bounds ?? new Bounds(Vector3.zero, Vector3.one);
	}
}
