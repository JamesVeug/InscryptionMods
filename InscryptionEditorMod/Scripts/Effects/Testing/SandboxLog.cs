using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using HarmonyLib;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;
using UnityEngine;

namespace InscryptionEditorMod.Effects.Testing
{
    internal class SandboxLine
    {
        public string Text;
        public Color Color;
    }

    /// <summary>
    /// What happens to the sigil or item that is tried, in words. JSONLoader does not say which actions it skips, so only the moments are in here.
    /// </summary>
    [HarmonyPatch]
    internal class SandboxLog
    {
        private const int MaxLines = 400;

        private static readonly Color CauseColor = new Color(1f, 0.85f, 0.6f);
        private static readonly Color TriggerColor = Color.white;
        private static readonly Color RemarkColor = new Color(0.75f, 0.75f, 0.75f);
        private static readonly Color ErrorColor = new Color(1f, 0.45f, 0.4f);

        /// <summary>The one that listens, or null.</summary>
        private static SandboxLog current;

        private readonly EffectOwner owner;
        private readonly List<AbilityBehaviourData> behaviours;

        public List<SandboxLine> Lines { get; } = new List<SandboxLine>();

        /// <summary>How many lines there have been, also those that are gone.</summary>
        public int Count { get; private set; }

        /// <summary>How often it has started to do something.</summary>
        public int Triggers { get; private set; }

        /// <param name="behaviours">Of what is tried, as they are in the game. Other things made with JSONLoader would only be confusing.</param>
        public SandboxLog(EffectOwner owner, List<AbilityBehaviourData> behaviours)
        {
            this.owner = owner;
            this.behaviours = behaviours ?? new List<AbilityBehaviourData>();
        }

        public void Start() => current = this;

        public void Stop() => current = null;

        public void AddCause(string text) => Add(text, CauseColor);

        public void AddRemark(string text) => Add(text, RemarkColor);

        public void AddProblem(string text) => Add(text, ErrorColor);

        /// <summary>
        /// JSONLoader comes here once a moment and its condition are right.
        /// </summary>
        [HarmonyPatch(typeof(AConfigilData), nameof(AConfigilData.RunActions))]
        [HarmonyPrefix]
        private static void BeforeActions(AbilityBehaviourData abilitydata)
        {
            if (current != null && current.behaviours.Exists(a => a.trigger == abilitydata.trigger))
            {
                current.AddTrigger(abilitydata);
            }
        }

        private void AddTrigger(AbilityBehaviourData behaviour)
        {
            Triggers++;
            object card = null;
            behaviour.generatedVariables?.TryGetValue("TriggerCard", out card);
            string name = card is PlayableCard playable && playable != null ? $" ({GameLists.GetCardName(playable.Info)})" : string.Empty;
            Add($"  When {owner.Triggers.Describe(behaviour.trigger?.triggerType)}{name}", TriggerColor);
        }

        private void Add(string text, Color color)
        {
            Count++;
            Lines.Add(new SandboxLine { Text = text, Color = color });
            if (Lines.Count > MaxLines)
            {
                Lines.RemoveAt(0);
            }
        }

        /// <summary>The lines after a moment that <see cref="Count"/> gave.</summary>
        public List<string> GetLines(int since = 0) => Lines.Skip(Math.Max(0, Lines.Count - (Count - since))).Select(a => a.Text).ToList();
    }
}
