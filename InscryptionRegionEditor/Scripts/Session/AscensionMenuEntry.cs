using System.Collections;
using DiskCardGame;
using GBC;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionRegionEditor.Session
{
    /// <summary>
    /// The line in the menu of Kaycee's Mod that opens the editor.
    /// </summary>
    [HarmonyPatch]
    internal static class AscensionMenuEntry
    {
        private const string Text = "- REGION EDITOR -";

        [HarmonyPatch(typeof(AscensionStartScreen), "Start")]
        [HarmonyPostfix]
        private static void AddLine(AscensionStartScreen __instance)
        {
            AscensionMenuInteractable above = __instance.unlocksText;
            AscensionMenuInteractable below = __instance.exitText;
            AscensionMenuInteractable line = Object.Instantiate(above, above.transform.parent);
            line.name = "RegionEditor";
            line.CursorSelectStarted = _ => __instance.StartCoroutine(OpenSequence(__instance));
            line.GetComponentInChildren<PixelText>(true).SetText(Text);

            // Everything below moves down one line
            float spacing = above.transform.localPosition.y - __instance.statsText.transform.localPosition.y;
            line.transform.localPosition = above.transform.localPosition + new Vector3(0f, spacing, 0f);
            foreach (AscensionMenuInteractable lower in new[] { below, __instance.quitAppText })
            {
                lower.transform.localPosition += new Vector3(0f, spacing, 0f);
            }

            AscensionMenuScreenTransition transition = __instance.GetComponent<AscensionMenuScreenTransition>();
            transition.screenInteractables.Add(line);
            transition.onEnableRevealedObjects.Insert(transition.onEnableRevealedObjects.IndexOf(above.gameObject) + 1, line.gameObject);
        }

        private static IEnumerator OpenSequence(AscensionStartScreen screen)
        {
            CommandLineTextDisplayer.PlayCommandLineClickSound();
            AudioController.Instance.FadeOutLoop(0.75f);
            yield return screen.GetComponent<AscensionMenuScreenTransition>().SequentiallyHideContents();
            EditorSession.Open();
        }
    }
}
