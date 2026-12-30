using System;
using System.Collections;
using DiskCardGame;
using UnityEngine;

namespace InscryptionEditorMod.Effects.Testing
{
    /// <summary>
    /// Something that can be made to happen in the sandbox.
    /// </summary>
    internal class SandboxCause
    {
        /// <summary>What agents call it.</summary>
        public string Id;
        public string Label;
        public Func<IEnumerator> Run;

        /// <summary>What is tried could do something then.</summary>
        public bool IsForEffect = true;

        public SandboxCause(string id, string label, Func<IEnumerator> run)
        {
            Id = id;
            Label = label;
            Run = run;
        }
    }

    /// <summary>
    /// What can be done to the table in every sandbox.
    /// </summary>
    internal static class SandboxTable
    {
        private const int GivenBones = 5;

        // The middle first, so there is a slot on both sides of it
        public static readonly int[] SlotOrder = { 1, 2, 0, 3 };

        public static SandboxCause GiveResourcesCause => new SandboxCause("resources", "Bones and energy", GiveResources) { IsForEffect = false };

        public static SandboxCause ClearCause => new SandboxCause("clear", "Clear the table", Clear) { IsForEffect = false };

        private static IEnumerator GiveResources()
        {
            ResourcesManager resources = Singleton<ResourcesManager>.Instance;
            yield return resources.AddBones(GivenBones);
            yield return resources.AddMaxEnergy(ResourcesManager.MAX_ENERGY - resources.PlayerMaxEnergy);
            yield return resources.AddEnergy(resources.PlayerMaxEnergy - resources.PlayerEnergy);
        }

        private static IEnumerator Clear()
        {
            yield return Singleton<BoardManager>.Instance.ClearBoard();
            Level();
            yield return new WaitForSeconds(0.3f);
        }

        /// <summary>
        /// Puts the scale back, because the battle would end when it tips over.
        /// </summary>
        public static void Level() => Singleton<LifeManager>.Instance.SetNumWeightsImmediate(0, 0);
    }
}
