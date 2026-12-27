using DiskCardGame;
using HarmonyLib;
using UnityEngine;

namespace MoreTotems;

[HarmonyPatch]
internal static class DoubleSigil_TotemIcons_Patches // Lets a card in act 1 show two sigils from a totem. The game only has a place for one
{
    private const float SmallScale = 0.7f;
    private const float FirstOffsetX = -0.15f;
    private const float SecondOffsetX = 0.1f;
    private const float SmallPositionY = 0.2f;

    // How the game places the icon when the totem gives one sigil
    private class SingleIconLayout : MonoBehaviour
    {
        public Vector3 Position;
        public Vector3 Scale;

        // Keeps the sign, because the game flips icons with a negative scale
        public void ScaleIcon(Transform icon, float multiplier)
        {
            Vector3 current = icon.localScale;
            icon.localScale = new Vector3(
                Mathf.Sign(current.x) * Mathf.Abs(Scale.x) * multiplier,
                Mathf.Sign(current.y) * Mathf.Abs(Scale.y) * multiplier,
                Scale.z);
        }
    }

    [HarmonyPrefix, HarmonyPatch(typeof(CardAbilityIcons), nameof(CardAbilityIcons.UpdateAbilityIcons))]
    private static void AddSecondTotemIcon(CardAbilityIcons __instance)
    {
        // Some cards have no place for totem sigils at all
        if (!SaveManager.SaveFile.IsPart1 || __instance.totemIcons.Count != 1)
        {
            return;
        }

        AbilityIconInteractable icon = __instance.totemIcons[0];
        SingleIconLayout layout = __instance.gameObject.AddComponent<SingleIconLayout>();
        layout.Position = icon.transform.localPosition;
        layout.Scale = icon.transform.localScale;

        __instance.totemIcons.Add(GameObject.Instantiate(icon, icon.transform.parent));
    }

    [HarmonyPostfix, HarmonyPatch(typeof(CardAbilityIcons), nameof(CardAbilityIcons.UpdateAbilityIcons))]
    private static void PositionTotemIcons(CardAbilityIcons __instance)
    {
        if (!__instance.TryGetComponent(out SingleIconLayout layout))
        {
            return;
        }

        AbilityIconInteractable first = __instance.totemIcons[0];
        AbilityIconInteractable second = __instance.totemIcons[1];

        // One sigil looks as it does without this mod. The game has already positioned it
        bool showingBoth = second.gameObject.activeSelf;
        layout.ScaleIcon(first.transform, showingBoth ? SmallScale : 1f);
        if (showingBoth)
        {
            layout.ScaleIcon(second.transform, SmallScale);
            first.transform.localPosition = new Vector3(layout.Position.x + FirstOffsetX, SmallPositionY, layout.Position.z);
            second.transform.localPosition = new Vector3(layout.Position.x + SecondOffsetX, SmallPositionY, layout.Position.z);
        }
    }
}
