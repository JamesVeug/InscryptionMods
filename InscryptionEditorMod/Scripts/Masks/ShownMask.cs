using DiskCardGame;
using HarmonyLib;
using InscryptionAPI.Masks;
using InscryptionEditorMod.Session;

namespace InscryptionEditorMod.Masks
{
    /// <summary>
    /// Makes Leshy put on the mask that is being edited. In a run another mask can replace it, and a random one only comes now and then.
    /// </summary>
    [HarmonyPatch(typeof(MaskManager), "GetRandomMask")]
    internal static class ShownMask
    {
        /// <summary>Null for the usual masks.</summary>
        public static CustomMask Mask { get; set; }

        private static bool Prefix(LeshyAnimationController.Mask maskType, ref CustomMask __result)
        {
            if (!EditorSession.Active || Mask == null || Mask.ID != maskType)
            {
                return true;
            }
            __result = Mask;
            return false;
        }
    }
}
