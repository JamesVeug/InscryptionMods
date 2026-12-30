using System;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// What has to be shown again after a change. Showing everything is too slow for each step of a slider.
    /// </summary>
    [Flags]
    public enum Refresh
    {
        None = 0,
        Textures = 1,

        /// <summary>Numbers, texts and names of other things.</summary>
        Contents = 2,

        Everything = Textures | Contents
    }
}
