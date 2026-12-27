using System.Reflection;
using DiskCardGame;
using HarmonyLib;
using InscryptionAPI.Saves;

namespace InscryptionRegionEditor.Session
{
    /// <summary>
    /// Keeps the save as it was. The API writes its own file after every save, also after a skipped one, so that needs its own patch.
    /// </summary>
    [HarmonyPatch]
    internal static class SavePatches
    {
        [HarmonyPatch(typeof(SaveManager), nameof(SaveManager.SaveToFile))]
        [HarmonyPrefix]
        private static bool SaveToFile() => !EditorSession.Active;

        [HarmonyPatch(typeof(ModdedSaveManager), "SaveDataToFile")]
        [HarmonyPrefix]
        private static bool SaveModdedDataToFile() => !EditorSession.Active;
    }

    /// <summary>
    /// The map shows the region that is being edited.
    /// </summary>
    [HarmonyPatch(typeof(RunState), nameof(RunState.CurrentMapRegion), MethodType.Getter)]
    internal static class RunState_CurrentMapRegion
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(ref RegionData __result)
        {
            if (EditorSession.Active && EditorSession.Document != null)
            {
                __result = EditorSession.Document.Preview;
            }
        }
    }

    /// <summary>
    /// The keyboard belongs to the editor. Without this, typing would turn the camera, stand up from the table or open the menu.
    /// </summary>
    [HarmonyPatch]
    internal static class InputPatches
    {
        [HarmonyPatch(typeof(InputButtons), nameof(InputButtons.GetButton))]
        [HarmonyPatch(typeof(InputButtons), nameof(InputButtons.GetButtonDown))]
        [HarmonyPatch(typeof(InputButtons), nameof(InputButtons.GetButtonUp))]
        [HarmonyPatch(typeof(InputButtons), nameof(InputButtons.GetButtonRepeating))]
        [HarmonyPrefix]
        private static bool GetButton(Button button, ref bool __result)
        {
            if (!EditorSession.Active || button == Button.Select)
            {
                return true;
            }
            __result = false;
            return false;
        }

        [HarmonyPatch(typeof(InputButtons), nameof(InputButtons.GetAxis))]
        [HarmonyPrefix]
        private static bool GetAxis(ref float __result)
        {
            if (!EditorSession.Active)
            {
                return true;
            }
            __result = 0f;
            return false;
        }
    }

    /// <summary>
    /// JSONLoader reloads the game at Shift+R, which is also a capital R.
    /// </summary>
    [HarmonyPatch]
    internal static class HotkeyPatches
    {
        private static MethodBase TargetMethod() => AccessTools.Method("JLPlugin.Hotkeys.HotkeyController:Update");

        private static bool Prefix() => !EditorSession.Active;
    }
}
