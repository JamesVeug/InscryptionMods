using System.Collections;
using DiskCardGame;

namespace MoreTotems;

/// <summary>
/// What makes a custom totem top go off that picks the moment itself. Exists while the totem is on the table.
/// <para>Override any trigger of the game (OnOtherCardDie, OnTurnEnd, ...), or implement one of the API's trigger
/// interfaces, <see cref="IOnCardSacrificed"/> or <see cref="IOnBonesGained"/>. Then pick a card and <see cref="Give"/>
/// it what the totem bottom gives. That works with every bottom.</para>
/// </summary>
public abstract class TotemTopTrigger : NonCardTriggerReceiver
{
	/// <summary>
	/// The card that counts as one of the totem's tribe, while a bottom is asked whether it has something for it
	/// </summary>
	internal static CardInfo CardOfTotemTribe { get; private set; }

	protected Totem Totem => GetComponent<Totem>();

	/// <returns>false when the bottom has nothing for this card, for example because the card already has the sigil</returns>
	protected bool CanGive(PlayableCard card)
	{
		if (card == null || card.Dead || card.OpponentCard)
		{
			return false;
		}

		CardOfTotemTribe = card.Info;
		try
		{
			return Totem.TriggerReceiver.RespondsToOtherCardDrawn(card);
		}
		finally
		{
			CardOfTotemTribe = null;
		}
	}

	/// <summary>
	/// Gives a card in the hand or on the board what the totem bottom gives, if it can have it
	/// </summary>
	protected IEnumerator Give(PlayableCard card)
	{
		if (!CanGive(card))
		{
			yield break;
		}

		if (card.OnBoard)
		{
			yield return Totem.TriggerReceiver.OnOtherCardAssignedToSlot(card);
		}
		else
		{
			yield return Totem.TriggerReceiver.OnOtherCardDrawn(card);
		}
	}
}
