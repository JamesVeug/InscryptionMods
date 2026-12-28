using System.Collections.Generic;
using System.Linq;
using InscryptionAPI.Regions;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Regions.Pages
{
    /// <summary>
    /// Light, fog, particles and sound.
    /// </summary>
    public class LookPage : BookPage<RegionDocument>
    {
        private const string LoopFolder = "ambient";

        public override string Title => "Look";

        private RegionAtmosphereInfo Atmosphere => Document.Info.atmosphere;

        public override void Build(PageContent content)
        {
            content.Heading("Light");
            content.Color("Table", () => Document.Info.boardLightColor, a => Document.Info.boardLightColor = a, Refresh.Look, "The lamp over the map and the board");
            content.Color("Cards", () => Document.Info.cardsLightColor, a => Document.Info.cardsLightColor = a, Refresh.Look, "The light on the cards in battles");

            content.Heading("Air");
            content.Toggle("Fog", () => Atmosphere.fogEnabled, SetFog, Refresh.Look);
            if (Atmosphere.fogEnabled)
            {
                content.Value("Kind of fog", Atmosphere.fogProfile ?? "None", null, ShowFogProfiles);
                content.Slider("Thickness", () => Atmosphere.fogAlpha, a => Atmosphere.fogAlpha = a, 0f, 1f, 0.02f, Refresh.Look);
            }
            content.Toggle("Dust in the light", () => !Atmosphere.dustParticlesDisabled, a => Atmosphere.dustParticlesDisabled = !a, Refresh.Look);

            content.Heading("Particles");
            foreach (string particles in Document.Info.mapParticles)
            {
                content.Item(particles, () => Remove(particles));
            }
            content.Button("Add or remove particles...", ShowParticles, "Snow, ash and the like, from the game and your mods");

            content.Heading("Sound");
            content.Value("Sound of the region", string.IsNullOrEmpty(Document.Info.ambientLoopId) ? "None" : Document.Info.ambientLoopId, "Move over a sound to hear it", ShowLoops);
            content.Toggle("Quiet cabin", () => Atmosphere.silenceCabinAmbience, a => Atmosphere.silenceCabinAmbience = a, Refresh.None, "Leaves out the usual sound when you stand up from the table");
        }

        private void SetFog(bool on)
        {
            Atmosphere.fogEnabled = on;
            if (on && string.IsNullOrEmpty(Atmosphere.fogProfile))
            {
                Atmosphere.fogProfile = GetFogProfiles().FirstOrDefault();
            }
            if (on && Atmosphere.fogAlpha <= 0f)
            {
                Atmosphere.fogAlpha = 0.5f;
            }
        }

        internal static List<string> GetFogProfiles()
        {
            return RegionSerializeInfo.GetFogProfiles(RegionManager.AllRegionsCopy).Select(a => a.name).ToList();
        }

        private void ShowFogProfiles()
        {
            Book.Show(new Picker
            {
                Title = "Kind of fog",
                Options = GetFogProfiles().Select(a => new PickerOption(a)).ToList(),
                IsPicked = a => a == Atmosphere.fogProfile,
                Pick = option => Document.Change(Refresh.Look | Refresh.Contents, () => Atmosphere.fogProfile = option.Id)
            });
        }

        internal static List<string> GetParticles(string regionName)
        {
            return RegionSerializeInfo.GetParticles(RegionManager.AllRegionsCopy).Concat(RegionProps.GetParticles(regionName))
                .Select(a => a.name).Distinct().OrderBy(a => a).ToList();
        }

        /// <summary>Sounds that are made for a region come first.</summary>
        internal static List<string> GetLoops()
        {
            return AudioController.Instance.Loops.Select(a => a.name).Distinct()
                .OrderByDescending(a => a.StartsWith(LoopFolder)).ThenBy(a => a).ToList();
        }

        private void ShowParticles()
        {
            Book.Show(Picker.ForList(Book, "Particles", GetParticles(Document.Info.name).Select(a => new PickerOption(a)), () => Document.Info.mapParticles, Refresh.Particles));
        }

        private void Remove(string particles)
        {
            Document.Change(Refresh.Particles, () => Document.Info.mapParticles.Remove(particles));
            Book.Rebuild();
        }

        private void ShowLoops()
        {
            List<PickerOption> options = GetLoops().Select(a => new PickerOption(a)).ToList();
            options.Insert(0, new PickerOption(string.Empty, "None"));

            Book.Show(new Picker
            {
                Title = "Sound",
                Options = options,
                IsPicked = a => a == (Document.Info.ambientLoopId ?? string.Empty),
                Hover = option => MapPreview.PlayAmbientLoop(option.Id),
                Pick = option => Document.Change(Refresh.Sound, () => Document.Info.ambientLoopId = option.Id),
                Closed = () => MapPreview.PlayAmbientLoop(Document.Info.ambientLoopId)
            });
        }
    }
}
