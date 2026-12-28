using DiskCardGame;

namespace InscryptionEditorMod.Cards.Talking
{
    /// <summary>
    /// What the face on the table does while it does not talk, to see the picture that is being changed.
    /// </summary>
    public struct FacePose
    {
        public Emotion Emotion;

        /// <summary>It does not blink then.</summary>
        public bool EyesClosed;

        public bool MouthOpen;
    }
}
