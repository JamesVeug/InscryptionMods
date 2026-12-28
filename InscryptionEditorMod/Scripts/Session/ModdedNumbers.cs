using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using InscryptionAPI;
using InscryptionAPI.Guid;
using InscryptionAPI.Saves;

namespace InscryptionEditorMod.Session
{
    /// <summary>
    /// The numbers that the API gives to what mods add, like tribes. It keeps them with the save, because runs refer to them.
    /// Loading the real save would forget those of what was made in the editor, and the next new thing would get the same number.
    /// </summary>
    internal class ModdedNumbers
    {
        private static readonly System.Reflection.FieldInfo ModdedSaveData_SaveData = AccessTools.Field(typeof(ModdedSaveData), "SaveData");

        private readonly Dictionary<string, object> numbers = Get().ToDictionary(a => a.Key, a => a.Value);

        /// <summary>
        /// Adds the ones that the save does not have.
        /// </summary>
        /// <returns>Whether there were any, so the API has to write them.</returns>
        public bool Restore()
        {
            Dictionary<string, object> saved = Get();
            List<KeyValuePair<string, object>> missing = numbers.Where(a => a.Value != null && !(saved.TryGetValue(a.Key, out object value) && value != null)).ToList();
            if (missing.Count == 0)
            {
                return false;
            }

            foreach (KeyValuePair<string, object> number in missing)
            {
                saved[number.Key] = number.Value;
            }
            saved[GuidManager.MAX_DATA] = numbers[GuidManager.MAX_DATA];
            return true;
        }

        private static Dictionary<string, object> Get()
        {
            Dictionary<string, Dictionary<string, object>> all = (Dictionary<string, Dictionary<string, object>>)ModdedSaveData_SaveData.GetValue(ModdedSaveManager.SaveData);
            if (!all.TryGetValue(InscryptionAPIPlugin.ModGUID, out Dictionary<string, object> found))
            {
                all[InscryptionAPIPlugin.ModGUID] = found = new Dictionary<string, object>();
            }
            return found;
        }
    }
}
