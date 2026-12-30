using System.Collections.Generic;
using System.IO;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using JLPlugin.Data;
using TinyJson;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// Bosses that were saved until 2026-12-30 have one picture per phase for everything around the table. That was never released,
    /// so this can go once James has saved his own bosses again.
    /// </summary>
    internal static class OldProps
    {
        private const string Above = "Above";

        /// <summary>
        /// Makes one prop of each of those pictures, at the same place. JSONLoader skips them.
        /// </summary>
        /// <param name="converted">Whether there were any. The game shows them only after the boss is saved again.</param>
        public static BossData Convert(BossData info, string path, out bool converted)
        {
            converted = false;
            List<object> phases = (File.ReadAllText(path).FromJson<object>() as Dictionary<string, object>)?.GetList("phases");
            string from = null;
            for (int i = 0; phases != null && i < phases.Count && i < info.phases.Count; i++)
            {
                Dictionary<string, object> phase = (Dictionary<string, object>)phases[i];
                from = phase.GetText("propsFrom") ?? from;
                if (phase.Get("props") is string image)
                {
                    converted = true;
                    info.phases[i].props = new List<BossProp>();
                    if (image.Length > 0 && image != BossData.None)
                    {
                        info.phases[i].props.Add(Create(image, from, Path.GetDirectoryName(path)));
                    }
                }
            }
            return info;
        }

        private static BossProp Create(string image, string from, string directory)
        {
            string path = Path.Combine(directory, image);
            Texture2D picture = File.Exists(path) ? Pictures.Load(path) : null;
            float height = picture == null ? BossTable.VisibleHeight : Mathf.Min(BossTable.VisibleHeight, BossTable.VisibleWidth * picture.height / picture.width);
            Object.Destroy(picture);
            return new BossProp { image = image, position = new Vector3(0f, from == Above ? BossTable.VisibleHeight - height : 0f, 0f), height = height, from = from };
        }
    }
}
