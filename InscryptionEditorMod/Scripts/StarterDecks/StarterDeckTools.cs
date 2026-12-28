using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Agents;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Testing;
using UnityEngine;
using StarterDeckData = JLPlugin.Data.StarterDeckList.StarterDeckInfo;

namespace InscryptionEditorMod.StarterDecks
{
    /// <summary>
    /// What agents can do with a starter deck.
    /// </summary>
    internal class StarterDeckTools : DocumentTools<StarterDeckDocument, StarterDeckData>
    {
        private const string IconSlot = "icon";

        protected override string[] FileFields { get; } = { nameof(StarterDeckData.iconTexture) };

        protected override string NameField => nameof(StarterDeckData.name);

        public StarterDeckTools(Func<StarterDeckDocument> getDocument) : base(getDocument)
        {
        }

        protected override IEnumerable<(string Field, string Catalog, IEnumerable<string> Names)> GetNames()
        {
            yield return (nameof(StarterDeckData.cards), "cards", Document.Info.cards);
        }

        protected override void AfterChange(List<string> changed) => Document.Info.unlockLevel = Mathf.Max(0, Document.Info.unlockLevel);

        public override string SetPicture(AgentArguments arguments)
        {
            if (arguments.Has("slot") && !SameName(arguments.Text("slot"), IconSlot))
            {
                throw new ArgumentException($"A starter deck has no picture {arguments.Text("slot")}, only {IconSlot}");
            }

            EditorPicture picture = null;
            if (!arguments.Flag("remove"))
            {
                string path = CheckFile(arguments.Text("path"));
                picture = StarterDeckDocument.LoadIcon(path) ?? throw new ArgumentException($"{path} is not a PNG or JPG");
            }
            Document.SetIcon(picture);
            return picture == null ? null : $"{IconSlot}, {picture.Texture.width} x {picture.Texture.height}";
        }

        public override void SetTest(AgentArguments arguments, TestSetup setup)
        {
            if (arguments.Has("runsGivenUp"))
            {
                Document.RunsGivenUp = Mathf.Clamp((int)arguments.Number("runsGivenUp"), 0, NewRun.AddedNames.Length - 1);
            }
        }

        public override void View(AgentArguments arguments)
        {
            if (arguments.Has("seed"))
            {
                Document.Test.Seed = (int)arguments.Number("seed");
            }
            else if (arguments.Flag("randomSeed"))
            {
                Document.Test.Seed = UnityEngine.Random.Range(0, 100000);
            }
        }

        public override void AddStatus(Dictionary<string, object> status)
        {
            status["icon"] = EditorPicture.Describe(Document.Icon, Document.Info.iconTexture);
            status["cardsThatAreMissing"] = Document.GetMissingCards();
            HandsComparison hands = HandsComparison.Get(Document);
            status["seed"] = Document.Test.Seed;
            status["openingHands"] = hands.Shown.Hands.Select(a => string.Join(", ", a.Cards.Select(b => a.Playable.Contains(b) ? b.name : $"({b.name})"))).ToList();
            status["handsWithACardToPlay"] = $"{hands.Shown.PlayableHands} of {hands.Shown.Hands.Count}. In brackets: can't be played at once";
        }
    }
}
