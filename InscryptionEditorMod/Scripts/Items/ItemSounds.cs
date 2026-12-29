using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Book;

namespace InscryptionEditorMod.Items
{
    /// <summary>
    /// The sounds of the game, which an item can use.
    /// </summary>
    internal static class ItemSounds
    {
        /// <summary>
        /// Those that items have come first. Of a sound with more versions the game takes a random one, so it is in the list once.
        /// </summary>
        public static List<PickerOption> GetOptions()
        {
            HashSet<string> used = new HashSet<string>(ItemsUtil.AllConsumables.SelectMany(a => new[] { a.pickupSoundId, a.placedSoundId, a.examineSoundId }).Where(a => !string.IsNullOrEmpty(a)), StringComparer.OrdinalIgnoreCase);
            return AudioController.Instance.SFX.Where(a => a != null).Select(a => a.name.Split('#')[0]).Concat(used).GroupBy(a => a, StringComparer.OrdinalIgnoreCase).Select(a => a.First())
                .OrderByDescending(used.Contains).ThenBy(a => a, StringComparer.OrdinalIgnoreCase)
                .Select(a => new PickerOption(a, a, used.Contains(a) ? "Items have it" : null)).ToList();
        }

        public static void Play(string id)
        {
            AudioController.Instance.PlaySound2D(id, MixerGroup.TableObjectsSFX, 1f, 0f, null, null, new AudioParams.Randomization());
        }
    }
}
