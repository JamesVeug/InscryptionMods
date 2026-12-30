using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Masks;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JSONLoader.V2Code;
using Mask = DiskCardGame.LeshyAnimationController.Mask;

namespace InscryptionEditorMod.Masks
{
    /// <summary>
    /// The masks and models of the game and of mods, and where the game uses them.
    /// </summary>
    internal static class MaskCatalog
    {
        private static readonly Dictionary<Mask, (string Title, string Where)> OfGame = new Dictionary<Mask, (string, string)>
        {
            [Mask.Prospector] = ("The Prospector", "in that fight, and when you choose a boulder"),
            [Mask.Angler] = ("The Angler", "in that fight"),
            [Mask.Trapper] = ("The Trapper", "when you buy pelts, and in the first half of the fight in the snow. Not anymore once you have won that"),
            [Mask.Trader] = ("The Trader", "when you trade pelts, and in the second half of the fight in the snow. Not anymore once you have won that"),
            [Mask.Woodcarver] = ("The Woodcarver", "when you build a totem"),
            [Mask.Doctor] = ("The Mycologists", "when they make one card of two")
        };

        #region Masks

        /// <summary>Everything that can be opened, the player's own first.</summary>
        public static List<PickerOption> GetMasks()
        {
            IEnumerable<PickerOption> own = MaskStorage.GetOwnNames().Select(a => new PickerOption(a, $"{a} (yours)"));
            IEnumerable<PickerOption> game = MaskManager.BaseMasks.Select(a => new PickerOption(a.Name, GetTitle(a.Name), "Make a copy of this mask", () => GetPreview(a.ModelType)) { Modded = false });
            IEnumerable<PickerOption> mods = MaskManager.CustomMasks.Where(a => !IsOwn(a))
                .Select(a => new PickerOption(a.ToString(), Names.Spaced(a.Name), "Make a copy of this mask", () => GetPicture(a) ?? (object)GetPreview(a.ModelType)) { Modded = true });
            return own.Concat(game).Concat(mods).ToList();
        }

        /// <returns>A mask of the game or of a mod, or null.</returns>
        public static CustomMask Find(string id)
        {
            return MaskManager.BaseMasks.Find(a => a.Name == id) ?? MaskManager.CustomMasks.Find(a => !IsOwn(a) && a.ToString() == id);
        }

        public static UnityEngine.Texture2D GetPicture(CustomMask mask) => mask.MaterialOverrides?.FirstOrDefault(a => a != null && a.OverrideMainTexture)?.MainTexture;

        /// <summary>It comes from a file of the player's, or is the one that is being tried.</summary>
        private static bool IsOwn(CustomMask mask) => mask.GUID == JLPlugin.Plugin.PluginGuid && (MaskStorage.IsOwnMask(mask.Name) || mask == ShownMask.Mask);

        /// <summary>
        /// Those that Leshy can put on: the ones of the game, and new ones of mods.
        /// </summary>
        public static List<PickerOption> GetWorn()
        {
            IEnumerable<PickerOption> game = OfGame.Keys.Select(a => new PickerOption(a.ToString(), GetTitle(a.ToString()), GetWhere(a.ToString()), () => GetPreview(FindModel(a.ToString()))) { Modded = false });
            IEnumerable<PickerOption> mods = MaskManager.CustomMasks.Where(a => MaskData.FromMask(a).type == nameof(MaskData.AdditionType.Add) && !IsOwn(a))
                .Select(a => new PickerOption(a.ToString(), Names.Spaced(a.Name), "A mask that another mod puts on", () => GetPicture(a)) { Modded = true });
            return game.Concat(mods).ToList();
        }

        /// <param name="id">A mask as in the file.</param>
        public static string GetTitle(string id)
        {
            if (Enum.TryParse(id, out Mask mask) && OfGame.TryGetValue(mask, out (string Title, string) found))
            {
                return found.Title;
            }
            return string.IsNullOrEmpty(id) ? "Nobody" : Names.Spaced(Names.WithoutGuid(id)) + (MaskData.FindMask(id) == null ? " (missing)" : "");
        }

        /// <summary>
        /// When Leshy puts on this mask, as a sentence.
        /// </summary>
        public static string GetWhere(string id)
        {
            return Enum.TryParse(id, out Mask mask) && OfGame.TryGetValue(mask, out (string, string Where) found)
                ? $"Leshy puts it on {found.Where}."
                : "Leshy puts it on when the mod that it belongs to tells him to.";
        }

        /// <summary>
        /// Other masks that always replace the same one. The last one that loads is the one that is seen.
        /// </summary>
        public static List<string> GetReplacing(MaskDocument document)
        {
            Mask? mask = MaskData.FindMask(document.Info.maskType);
            return MaskManager.CustomMasks.Where(a => a.Override && a.ID == mask && a != ShownMask.Mask && a.Name != document.Name)
                .Select(a => IsOwn(a) ? $"{a.Name} (yours)" : Names.Spaced(a.Name)).Distinct().ToList();
        }

        #endregion

        #region Models

        public static List<PickerOption> GetModels()
        {
            return MaskManager.TypeToPrefabLookup.Keys.Select(a =>
            {
                string id = RegionSerializeInfo.EnumToString(a);
                return new PickerOption(id, GetModelTitle(id), a == MaskManager.ModelType.FlatMask ? "Your picture is the whole mask" : "Your picture is the paint on it", () => GetPreview(a))
                {
                    Modded = a != MaskManager.ModelType.FlatMask && !OfGame.ContainsKey(ToMask(a))
                };
            }).OrderBy(a => a.Id != MaskDocument.FlatModel).ThenBy(a => a.Modded).ToList();
        }

        public static string GetModelTitle(string id)
        {
            if (id == MaskDocument.FlatModel)
            {
                return "A flat picture";
            }
            MaskManager.ModelType? model = MaskData.FindModel(id);
            return model == null ? $"{Names.Spaced(Names.WithoutGuid(id))} (missing)"
                : OfGame.TryGetValue(ToMask(model.Value), out (string Title, string) found) ? found.Title + (found.Title.EndsWith("s") ? "'" : "'s") + " mask" : Names.Spaced(Names.WithoutGuid(id));
        }

        private static MaskManager.ModelType FindModel(string id) => MaskData.FindModel(id) ?? MaskManager.ModelType.FlatMask;

        /// <summary>The front of the model, for a list.</summary>
        private static PreviewModel GetPreview(MaskManager.ModelType model) => new PreviewModel(MaskShape.GetPrefab(model), MaskShape.ToCamera);

        /// <summary>The API counts its models from 1, in the order of the masks of the game.</summary>
        private static Mask ToMask(MaskManager.ModelType model) => Enum.TryParse(model.ToString(), out Mask mask) && Enum.IsDefined(typeof(Mask), mask) ? mask : (Mask)(-1);

        #endregion
    }
}
