using System;
using System.Collections.Generic;
using DiskCardGame;
using InscryptionEditorMod.Effects;
using InscryptionEditorMod.Effects.Testing;
using JLPlugin;
using JLPlugin.Data;

namespace InscryptionEditorMod.Sigils.Testing
{
    /// <summary>
    /// The panel next to a battle against nothing: a button for everything that can happen to the card with the sigil, and what the sigil did.
    /// </summary>
    internal class SigilSandbox : EffectSandbox
    {
        private SandboxCauses causes;

        protected override IReadOnlyList<List<SandboxCause>> Groups => causes.Groups;

        public override bool HasSides => true;

        public override bool OnLeshysSide
        {
            get => causes.OnLeshysSide;
            set => causes.OnLeshysSide = value;
        }

        public static void Begin(SigilDocument document)
        {
            SigilSandbox sandbox = Create<SigilSandbox>(EffectOwner.Sigil, document.EnglishName, FindData(document)?.abilityBehaviour);
            sandbox.causes = new SandboxCauses(SigilTestCard.Name, document.OtherCard, sandbox.Log);
        }

        /// <summary>The sigil as JSONLoader has it.</summary>
        private static SigilData FindData(SigilDocument document)
        {
            if (document.Kind == SigilKind.Sigil)
            {
                return SigilData.GetAbilityArguments(SigilTestCard.FindAbility(document));
            }
            SpecialTriggeredAbility special = SigilTestCard.FindSpecialAbility(document) ?? SpecialTriggeredAbility.None;
            return SigilDicts.PowerStatArgumentList.TryGetValue(special, out Tuple<Type, SigilData, SpecialStatIcon> stat) ? stat.Item2 : SigilData.GetAbilityArguments(special);
        }
    }
}
