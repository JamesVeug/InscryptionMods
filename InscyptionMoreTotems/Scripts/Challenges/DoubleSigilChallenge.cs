using DiskCardGame;
using InscryptionAPI.Ascension;
using InscryptionAPI.Helpers;

namespace MoreTotems;

/// <summary>
/// Kaycee's Mod challenge: every totem bottom the woodcarver offers is a double sigil. <see cref="TotemBottoms_Patches"/> makes the offers
/// </summary>
internal static class DoubleSigilChallenge
{
	private static ChallengeManager.FullChallenge challenge;

	public static bool IsActive => challenge != null && AscensionSaveData.Data.ChallengeIsActive(challenge.Challenge.challengeType);

	public static void Add()
	{
		// Its model could not be loaded
		if (DoubleSigil.Bottom == null)
		{
			return;
		}

		// The title is part of the saved ID, so do not change it later
		challenge = ChallengeManager.Add(Plugin.PluginGuid,
			"Double Sigils",
			"The woodcarver only offers totem bottoms with two sigils.",
			5,
			TextureHelper.GetImageAsTexture("doublesigil_challenge.png", typeof(Plugin).Assembly),
			TextureHelper.GetImageAsTexture("doublesigil_challenge_activated.png", typeof(Plugin).Assembly));
	}

	/// <summary>
	/// Tells the player that the challenge changed something, as the game does for its own
	/// </summary>
	public static void ShowActivation()
	{
		ChallengeActivationUI.TryShowActivation(challenge.Challenge.challengeType);
	}
}
