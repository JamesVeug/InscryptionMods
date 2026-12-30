using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;
using UnityEngine;

namespace InscryptionEditorMod.Bosses.Pages
{
    /// <summary>
    /// How a phase looks and sounds. A later phase only has what is different from the one before.
    /// </summary>
    public class BossLookPage : BossPhasePage
    {
        private const float UsualFog = 0.3f;

        /// <summary>What it is called when the phase has nothing of its own.</summary>
        private string Unchanged => IsLater ? AsBefore : "As the region";

        public override string Title => "Look";

        public BossLookPage(BossTable table) : base(table)
        {
        }

        public override void OnClosed() => Table.StopListening();

        public override void Build(PageContent content)
        {
            PhaseButtons.Add(content, Book, Document);

            content.Heading("Leshy");
            AddName(content, "Mask", "What Leshy has on his face. Point at one to see it", BossCatalog.GetMasks, BossCatalog.GetMaskName, a => a.mask, (a, b) => a.mask = b);

            content.Heading("Sound");
            AddSound(content, "Music", "Your own go in the import folder: .wav, .ogg or .mp3. Point at one to hear it", a => a.music, (a, b) => a.music = b);
            AddSound(content, "Below the music", "A second loop, like the wind of the Prospector. It is louder in Leshy's turns", a => a.ambience, (a, b) => a.ambience = b);
            content.ToolToggle("Listen", Table.Listening, a => Table.SetListening(a, Document), "Plays both while this page is open");

            content.Heading("Light");
            AddColor(content, "Lamp", "On the table and on Leshy", a => a.boardLightColor, (a, b) => a.boardLightColor = b, () => ExplorableLight.Main);
            AddColor(content, "On the cards", "The light on the cards in the battle", a => a.cardsLightColor, (a, b) => a.cardsLightColor = b, () => ExplorableLight.Cards);
            AddColor(content, "Glow", "The bell, the scales and the place that you point at", a => a.glowColor, (a, b) => a.glowColor = b, () => DiskCardGame.GameColors.Instance.glowSeafoam);
            AddColor(content, "Places for cards", "Their frames on the board", a => a.slotColor, (a, b) => a.slotColor = b, () => DiskCardGame.GameColors.Instance.darkSeafoam);

            content.Heading("Air");
            AddFog(content);
            AddUnderwater(content);
        }

        private void AddSound(PageContent content, string label, string hint, Func<BossPhase, string> get, Action<BossPhase, string> set)
        {
            content.Value(label, GetLabel(get(Phase), BossCatalog.GetSoundName), IsLater ? $"{hint}. {BeforeHint}" : hint, () => Book.Show(new Picker
            {
                Title = label,
                Options = GetEmptyOptions(IsLater).Concat(BossCatalog.GetOwnSounds()).Concat(BossCatalog.GetSounds()).ToList(),
                IsPicked = a => a == (Document.GetPath(get(Phase)) ?? string.Empty),
                Hover = option => Table.PlaySounds(Document.GetPath(Resolve(option.Id, get)), null),
                Pick = option => Document.Change(Refresh.Sound, () => set(Phase, BossCatalog.IsSound(option.Id) ? Document.AddFile(option.Id) : ToValue(option.Id))),
                Closed = () => Table.UpdateSounds(Document)
            }));
        }

        /// <param name="usual">The color to start with, if nothing before has one.</param>
        private void AddColor(PageContent content, string label, string hint, Func<BossPhase, string> get, Action<BossPhase, string> set, Func<Color> usual)
        {
            bool own = get(Phase) != null && get(Phase) != BossData.None;
            string[] choices = IsLater ? new[] { Unchanged, "As the region", "Own color" } : new[] { Unchanged, "Own color" };
            int current = own ? choices.Length - 1 : get(Phase) == null ? 0 : 1;
            content.Choice(label, choices, current, a => Document.Change(Refresh.Look, () => set(Phase,
                a == choices.Length - 1 ? get(Document.GetLook()) ?? ColorText.ToText(usual()) : a == 0 ? null : BossData.None)), $"{hint}. Click for the next choice");
            if (own)
            {
                content.Color("   " + label, () => get(Phase), a => set(Phase, a), Refresh.Look, hint);
            }
        }

        private void AddFog(PageContent content)
        {
            if (IsLater)
            {
                content.Choice("Fog", new[] { Unchanged, "Own" }, Phase.fogAlpha == null ? 0 : 1, a => Document.Change(Refresh.Look, () => Phase.fogAlpha = a == 0 ? (float?)null : Document.GetLook().fogAlpha ?? UsualFog));
            }
            if (!IsLater || Phase.fogAlpha != null)
            {
                content.Slider(IsLater ? "   Thickness" : "Fog", () => Phase.fogAlpha ?? 0f, a => Phase.fogAlpha = a > 0f || IsLater ? a : (float?)null, 0f, 1f, 0.02f, Refresh.Look, "0 is none, the Prospector has 0.3");
            }
        }

        private void AddUnderwater(PageContent content)
        {
            string[] choices = IsLater ? new[] { Unchanged, "No", "Yes" } : new[] { "No", "Yes" };
            int yes = choices.Length - 1;
            int current = Phase.underwater == true ? yes : Phase.underwater == false ? yes - 1 : 0;
            content.Choice("Under water", choices, current, a => Document.Change(Refresh.Look, () => Phase.underwater = a == yes ? true : IsLater && a == 1 ? false : (bool?)null),
                "Light that moves like waves, as with the Angler");
        }

        /// <summary>The usual light of the Table.</summary>
        private static class ExplorableLight
        {
            public static Color Main => Singleton<DiskCardGame.ExplorableAreaManager>.Instance.MapZoneMainLightColor;
            public static Color Cards => Singleton<DiskCardGame.ExplorableAreaManager>.Instance.MapZoneCardLightColor;
        }
    }
}
