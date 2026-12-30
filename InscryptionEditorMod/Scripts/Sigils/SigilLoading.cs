using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using DiskCardGame;
using HarmonyLib;
using InscryptionAPI.Card;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects;
using JLPlugin.Data;
using JLPlugin.SigilCode;
using TinyJson;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Sigils
{
    /// <summary>
    /// Puts sigils of files in the game while it runs, as often as they change. JSONLoader only loads them once, when the game starts.
    /// </summary>
    [HarmonyPatch]
    internal static class SigilLoading
    {
        private static bool changing;

        /// <summary>What the editor made the API copy the last time.</summary>
        private static List<AbilityInfo> copies = new List<AbilityInfo>();

        /// <summary>
        /// Adds the sigil of a file to the game, or replaces it if JSONLoader or the editor has added one with that GUID and name.
        /// </summary>
        public static void Register(string path)
        {
            // JSONLoader's own reader, so this is the sigil that players get
            SigilData data = path.FromFilePath<SigilData>();
            data.abilityBehaviour ??= new List<AbilityBehaviourData>();
            string directory = Path.GetDirectoryName(path);
            data.texture = EditorStorage.FindNextTo(directory, data.texture);
            data.pixelTexture = EditorStorage.FindNextTo(directory, data.pixelTexture);
            EffectFiles.FindActionPictures(data.abilityBehaviour, directory);

            string guid = EffectFiles.ToGuid(data.GUID);
            string name = data.name.EnglishValue;
            AbilityManager.FullAbility ability = FindAbility(guid, name);
            SpecialTriggeredAbilityManager.FullSpecialTriggeredAbility special = FindSpecialAbility(guid, name);
            StatIconManager.FullStatIcon icon = FindStatIcon(special);
            int abilityIndex = AbilityManager.NewAbilities.IndexOf(ability);
            int specialIndex = SpecialTriggeredAbilityManager.NewSpecialTriggers.IndexOf(special);
            int iconIndex = StatIconManager.NewStatIcons.IndexOf(icon);

            Change(() =>
            {
                Remove(guid, name);
                data.GenerateNew();

                // Back in the same place, because the order of the sigils decides which ones a seed gives
                MoveLast(AbilityManager.NewAbilities, a => a.Id == ability.Id, abilityIndex);
                MoveLast(SpecialTriggeredAbilityManager.NewSpecialTriggers, a => a.Id == special.Id, specialIndex);
                MoveLast(StatIconManager.NewStatIcons, a => a.Id == icon.Id, iconIndex);
            });
        }

        /// <summary>
        /// Takes a sigil out of the game. One that is made in code stays.
        /// </summary>
        public static void Unregister(string guid, string name) => Change(() => Remove(guid, name));

        /// <summary>
        /// The API copies all sigils each time that one is added, removed or moved, and Unity never lets go of the old copies. After some hundred changes
        /// the table took a quarter of a minute to load. So they are copied once per change, and the copies of the last change are destroyed.
        /// </summary>
        private static void Change(Action change)
        {
            changing = true;
            try
            {
                change();
            }
            finally
            {
                changing = false;
                AbilityManager.SyncAbilityList();
                foreach (AbilityInfo old in copies.Except(AbilityManager.AllAbilityInfos))
                {
                    Object.Destroy(old);
                }
                copies = AbilityManager.AllAbilityInfos.ToList();
            }
        }

        [HarmonyPatch(typeof(AbilityManager), nameof(AbilityManager.SyncAbilityList))]
        [HarmonyPrefix]
        private static bool SyncAbilityList() => !changing;

        private static void Remove(string guid, string name)
        {
            AbilityManager.FullAbility ability = FindAbility(guid, name);
            if (ability != null)
            {
                SigilDicts.ArgumentList.Remove(ability.Id);
                AbilityManager.NewAbilities.Remove(ability);
            }

            SpecialTriggeredAbilityManager.FullSpecialTriggeredAbility special = FindSpecialAbility(guid, name);
            if (special != null)
            {
                StatIconManager.NewStatIcons.Remove(FindStatIcon(special));
                SigilDicts.SpecialArgumentList.Remove(special.Id);
                SigilDicts.PowerStatArgumentList.Remove(special.Id);
                SpecialTriggeredAbilityManager.NewSpecialTriggers.Remove(special);
            }
        }

        private static AbilityManager.FullAbility FindAbility(string guid, string name)
        {
            return AbilityManager.NewAbilities.FirstOrDefault(a => a.ModGUID == guid && a.Info.rulebookName == name && SigilDicts.ArgumentList.ContainsKey(a.Id));
        }

        private static SpecialTriggeredAbilityManager.FullSpecialTriggeredAbility FindSpecialAbility(string guid, string name)
        {
            return SpecialTriggeredAbilityManager.NewSpecialTriggers.FirstOrDefault(a => a.ModGUID == guid && a.AbilityName == name
                && (SigilDicts.SpecialArgumentList.ContainsKey(a.Id) || SigilDicts.PowerStatArgumentList.ContainsKey(a.Id)));
        }

        private static StatIconManager.FullStatIcon FindStatIcon(SpecialTriggeredAbilityManager.FullSpecialTriggeredAbility special)
        {
            return special == null ? null : StatIconManager.NewStatIcons.FirstOrDefault(a => a.AbilityId == special.Id);
        }

        private static void MoveLast<T>(ObservableCollection<T> all, Func<T, bool> isIt, int index)
        {
            if (index >= 0 && index < all.Count - 1 && isIt(all[all.Count - 1]))
            {
                all.Move(all.Count - 1, index);
            }
        }
    }
}
