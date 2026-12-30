using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Book;
using InscryptionEditorMod.Editing;

namespace InscryptionEditorMod.Effects.Pages
{
    /// <summary>
    /// Everything that is said by something with an effect. The page Effect only shows where in the effect a line comes. A menu can add more above it.
    /// </summary>
    internal class EffectDialoguePage : BookPage<EffectDocument>
    {
        /// <summary>The action that says something.</summary>
        private const string Action = "showMessage";

        private const string Text = "message";

        private EffectOwner Owner => Document.Owner;

        public override string Title => "Dialogue";

        /// <summary>Whether an action of the page Effect is a line of this page.</summary>
        public static bool IsLine(EffectAction action) => action.Name == Action;

        public override void Build(PageContent content)
        {
            content.Heading("During its effect");
            List<Dictionary<string, object>> behaviours = Document.GetBehaviours();
            bool any = false;
            for (int i = 0; i < behaviours.Count; i++)
            {
                foreach (EffectAction line in EffectActions.GetActions(behaviours[i]).Where(IsLine))
                {
                    AddLine(content, behaviours[i], line, $"{Owner.Noun}/dialogue/{i}");
                    any = true;
                }
            }
            if (!any)
            {
                content.Note("Nothing is said yet.");
            }
            content.Button("Add a line...", ShowMoments, "Pick when it is said");
            content.Note("On the page Effect you can put a line before or after the other things that happen.");
        }

        private void AddLine(PageContent content, Dictionary<string, object> behaviour, EffectAction line, string key)
        {
            string type = EffectTriggers.GetTriggerType(behaviour);
            content.Value("When", Owner.Triggers.Find(type)?.Label ?? type ?? "Not picked yet", "Click to go to the page Effect, where you can change it", ShowEffect);
            content.LongTextField(() => line.Node.GetText(Text) ?? string.Empty, a => SetText(line, a), () => Remove(behaviour, line), Owner.HasCard
                ? "Click to type. It can have expressions in it, like: That did ([DamageAmount]) damage"
                : "Click to type. It can have expressions in it, like: You have ([BoneAmount]) bones");
            content.Button(Book.IsExpanded(key) ? "Less" : "Who says it, and how...", () => Book.ToggleExpanded(key), "The speaker, the emotion, how long it stays, and when it is left out");
            if (Book.IsExpanded(key))
            {
                EffectRows rows = new EffectRows(content, Book, Document, Owner.GetVariables(behaviour));
                System.Type data = EffectFields.FindAction(Action).Type;
                foreach (EffectField field in EffectFields.Of(data).Where(a => a.Name != Text))
                {
                    rows.AddField(line.Node, field, Owner.Guide.GetField(data, field), $"{key}/{field.Name}", 1);
                }
            }
            content.Space(0.3f);
        }

        private void SetText(EffectAction line, string text)
        {
            if (text != (line.Node.GetText(Text) ?? string.Empty))
            {
                Document.Change(Refresh.Contents, () => line.Node.Set(Text, text.Length == 0 ? null : text));
                Book.Rebuild();
            }
        }

        private void Remove(Dictionary<string, object> behaviour, EffectAction line)
        {
            Document.Change(Refresh.Everything, () =>
            {
                EffectActions.Remove(behaviour, line);
                EffectTrigger trigger = Owner.Triggers.Find(EffectTriggers.GetTriggerType(behaviour));
                if (trigger != null && JsonTree.IsSame(behaviour, EffectTriggers.CreateBehaviour(trigger)))
                {
                    // It was only there for the line
                    Document.RemoveBehaviour(behaviour);
                }
            });
            Book.Rebuild();
        }

        private void ShowEffect()
        {
            BookPage effect = Book.Pages.OfType<EffectPage>().FirstOrDefault();
            if (effect != null)
            {
                Book.Turn(effect);
            }
        }

        private void ShowMoments()
        {
            Book.Show(new Picker
            {
                Title = "Say something when...",
                Options = Document.GetTriggers().Where(a => a.OnlyAction == null).Select(a => new PickerOption(a.Id, a.Label) { Details = a.Details }).ToList(),
                Pick = option => AddLine(Owner.Triggers.Find(option.Id))
            });
        }

        /// <summary>
        /// Adds a part to the effect that only says something, so it does not get the conditions of another part.
        /// </summary>
        private void AddLine(EffectTrigger trigger)
        {
            Document.Change(Refresh.Everything, () =>
            {
                Dictionary<string, object> behaviour = EffectTriggers.CreateBehaviour(trigger);
                Document.AddBehaviour(behaviour);
                EffectActions.Add(behaviour, EffectFields.FindAction(Action), Owner.Guide.CreateAction(Action, Owner.GetVariables(behaviour)));
            });
            Book.Rebuild();
        }
    }
}
