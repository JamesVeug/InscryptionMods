using System;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Sigils;
using JLPlugin;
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
    /// Everything that JSONLoader does with the sigil that is tried, in words.
    /// </summary>
    internal class SandboxLog
    {
        private const int MaxLines = 400;

        private static readonly Color CauseColor = new Color(1f, 0.85f, 0.6f);
        private static readonly Color TriggerColor = Color.white;
        private static readonly Color ActionColor = new Color(0.65f, 0.95f, 0.65f);
        private static readonly Color SkippedColor = new Color(1f, 0.75f, 0.35f);
        private static readonly Color ExpressionColor = new Color(0.75f, 0.75f, 0.75f);
        private static readonly Color ErrorColor = new Color(1f, 0.45f, 0.4f);

        private readonly List<AbilityBehaviourData> behaviours;

        public List<SandboxLine> Lines { get; } = new List<SandboxLine>();

        /// <summary>How many lines there have been, also those that are gone.</summary>
        public int Count { get; private set; }

        /// <summary>How often the sigil has started to do something.</summary>
        public int Triggers { get; private set; }

        /// <param name="card">Has the sigil. Other sigils made with JSONLoader would only be confusing.</param>
        public SandboxLog(SigilDocument document)
        {
            Ability ability = SigilTestCard.FindAbility(document);
            SpecialTriggeredAbility special = SigilTestCard.FindSpecialAbility(document) ?? SpecialTriggeredAbility.None;
            SigilData data = document.Kind == SigilKind.Sigil ? SigilData.GetAbilityArguments(ability)
                : SigilDicts.PowerStatArgumentList.TryGetValue(special, out Tuple<Type, SigilData, SpecialStatIcon> stat) ? stat.Item2 : SigilData.GetAbilityArguments(special);
            behaviours = data?.abilityBehaviour ?? new List<AbilityBehaviourData>();
        }

        public void Start() => ConfigilLog.Logged += OnLogged;

        public void Stop() => ConfigilLog.Logged -= OnLogged;

        public void AddCause(string text) => Add(text, CauseColor);

        public void AddRemark(string text) => Add(text, ExpressionColor);

        public void AddProblem(string text) => Add(text, ErrorColor);

        private void OnLogged(ConfigilLogEntry entry)
        {
            if (entry.Quiet || entry.Behaviour != null && !behaviours.Exists(a => a.trigger == entry.Behaviour.trigger))
            {
                return;
            }

            switch (entry.Kind)
            {
                case ConfigilLogKind.Trigger:
                    Triggers++;
                    Add($"  When {EffectTriggers.Describe(entry.Subject)}{DescribeCard(entry.Result)}", TriggerColor);
                    break;
                case ConfigilLogKind.ConditionFailed:
                    Add($"  Not when {EffectTriggers.Describe(entry.Subject)}{DescribeCard(entry.Result)}: {GetCondition(entry.Subject)} is not true", SkippedColor);
                    break;
                case ConfigilLogKind.Action:
                    Add($"    {EffectGuide.GetAction(entry.Subject).Label}", ActionColor);
                    break;
                case ConfigilLogKind.Skipped:
                    Add($"    Skipped: {EffectGuide.GetAction(entry.Subject).Label}. Only if {entry.Result}", SkippedColor);
                    break;
                case ConfigilLogKind.Expression:
                    Add($"      {entry.Subject} = {entry.Result ?? "null"}", ExpressionColor);
                    break;
                case ConfigilLogKind.Error:
                    Add($"  {entry.Subject}", ErrorColor);
                    break;
            }
        }

        private static string GetCondition(string trigger) => trigger == EffectTriggers.Activate ? "Only if" : "For";

        private static string DescribeCard(string card) => string.IsNullOrEmpty(card) ? string.Empty : $" ({card})";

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
