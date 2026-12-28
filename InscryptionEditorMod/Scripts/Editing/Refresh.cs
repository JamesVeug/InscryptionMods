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
        Look = 2,
        Particles = 4,
        Scenery = 8,
        Sound = 16,

        /// <summary>Numbers, texts and names of other things. For a region these are not on the table.</summary>
        Contents = 32,

        Everything = Textures | Look | Particles | Scenery | Sound | Contents
    }
}
