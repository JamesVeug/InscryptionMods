using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace InscryptionEditorMod.Cards.Drawing
{
    /// <summary>
    /// The order of colors to pick from.
    /// </summary>
    internal static class ColorOrder
    {
        // Ink that is nearly black counts as black
        private const float MaxGrey = 0.12f;

        /// <summary>
        /// Black to white first, then more and more see-through. The other colors come after that, by hue.
        /// </summary>
        public static IEnumerable<T> InOrder<T>(this IEnumerable<T> items, Func<T, Color> getColor)
        {
            return items.OrderBy(a => GetGroup(getColor(a))).ThenByDescending(a => getColor(a).a).ThenBy(a => getColor(a).grayscale);
        }

        private static float GetGroup(Color color)
        {
            float difference = Mathf.Max(color.r, color.g, color.b) - Mathf.Min(color.r, color.g, color.b);
            if (difference < MaxGrey)
            {
                return 0f;
            }
            Color.RGBToHSV(color, out float hue, out _, out _);
            return 1f + hue;
        }
    }
}
