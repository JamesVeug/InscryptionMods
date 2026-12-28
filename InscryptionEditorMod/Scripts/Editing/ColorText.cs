using UnityEngine;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// Colors as JSONLoader writes them in files.
    /// </summary>
    public static class ColorText
    {
        /// <summary>
        /// Files have colors as "#RRGGBBAA" or as "255,255,255,255", so this leaves reading them to JSONLoader.
        /// </summary>
        public static Color ToColor(string text)
        {
            Color color = Color.white;
            if (!string.IsNullOrEmpty(text))
            {
                ImportExportUtils.ApplyValue(ref color, ref text, true, "Editor", "color");
            }
            return color;
        }

        public static string ToText(Color color) => "#" + ColorUtility.ToHtmlStringRGBA(color);
    }
}
