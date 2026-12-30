using System;
using System.Collections.Generic;
using InscryptionEditorMod.Testing;

namespace InscryptionEditorMod.Editing
{
    /// <summary>
    /// Something that is being edited, in the same form as the file it is saved to.
    /// Every change goes through here: that is what makes undo work and shows it on the table.
    /// </summary>
    public abstract class EditorDocument
    {
        private const int MaxUndoSteps = 40;

        /// <summary>Windows does not take a longer path than 260 characters, and the folder of a profile can already have half of that.</summary>
        private const int MaxNameLength = 80;

        private readonly List<UndoStep> undoSteps = new List<UndoStep>();
        private readonly List<UndoStep> redoSteps = new List<UndoStep>();

        /// <summary>The name in the game and of the file.</summary>
        public abstract string Name { get; }

        /// <summary>JSONLoader's class with everything that is in the file.</summary>
        public abstract object Values { get; }

        /// <summary>What this is a copy of. Null if it is the player's own.</summary>
        public string Source { get; protected set; }

        /// <summary>The file it was last saved to, or null.</summary>
        public string FilePath { get; protected set; }

        public bool HasUnsavedChanges { get; protected set; }

        public bool CanUndo => undoSteps.Count > 0;

        /// <summary>Something was undone, and nothing has changed since.</summary>
        public bool CanRedo => redoSteps.Count > 0;

        /// <summary>The battle it is tried in. It is not saved.</summary>
        public TestSetup Test { get; } = new TestSetup();

        /// <summary>Where it has to start in the battle, or null if the player can pick.</summary>
        public virtual TestPlace? OnlyTestPlace => null;

        /// <summary>What has changed since the table was last updated.</summary>
        protected Refresh PendingRefresh { get; set; } = Refresh.Everything;

        /// <summary>
        /// Changes the document in one step that can be undone.
        /// </summary>
        public void Change(Refresh refresh, Action change)
        {
            RememberInfo();
            change();
            Changed(refresh);
        }

        /// <summary>
        /// Call after a change that <see cref="RememberInfo"/> or <see cref="Remember(Action, Func{Action})"/> has been called for.
        /// </summary>
        public void Changed(Refresh refresh)
        {
            HasUnsavedChanges = true;
            PendingRefresh |= refresh;
        }

        /// <summary>
        /// Shows everything again, for a table that still shows something else.
        /// </summary>
        public void RefreshAll() => PendingRefresh = Refresh.Everything;

        /// <summary>
        /// Makes the values as they are now the ones that undo goes back to.
        /// </summary>
        public void RememberInfo() => Remember(TakeSnapshot);

        /// <summary>
        /// Keeps the values as they are now, whatever happens to them later.
        /// </summary>
        /// <returns>Puts them back.</returns>
        protected abstract Action TakeSnapshot();

        /// <summary>
        /// The same for something that is not part of the values, before it changes.
        /// </summary>
        /// <param name="takeSnapshot">Like <see cref="TakeSnapshot"/>.</param>
        protected void Remember(Func<Action> takeSnapshot) => Remember(takeSnapshot(), takeSnapshot);

        /// <summary>
        /// For something that has changed already.
        /// </summary>
        /// <param name="restore">Puts back what was there before the change.</param>
        /// <param name="takeSnapshot">Keeps what is there when the change is undone, to redo it.</param>
        public void Remember(Action restore, Func<Action> takeSnapshot)
        {
            redoSteps.Clear();
            undoSteps.Add(new UndoStep(restore, takeSnapshot));
            if (undoSteps.Count > MaxUndoSteps)
            {
                undoSteps.RemoveAt(0);
            }
        }

        public void Undo() => Step(undoSteps, redoSteps);

        public void Redo() => Step(redoSteps, undoSteps);

        /// <summary>
        /// Takes back a change that did not work, as if it had never been tried.
        /// </summary>
        public void CancelChange()
        {
            Undo();
            redoSteps.Clear();
        }

        /// <param name="back">Gets the way back.</param>
        private void Step(List<UndoStep> steps, List<UndoStep> back)
        {
            if (steps.Count == 0)
            {
                return;
            }

            UndoStep step = steps[steps.Count - 1];
            steps.RemoveAt(steps.Count - 1);
            back.Add(new UndoStep(step.TakeSnapshot(), step.TakeSnapshot));
            step.Restore();
            Changed(Refresh.Everything);
        }

        /// <returns>What is wrong with the name, or null if the document has it now.</returns>
        public virtual string Rename(string text)
        {
            string name = ToValidName(text);
            if (name == Name)
            {
                return null;
            }

            string problem = FindNameProblem(name);
            if (problem == null)
            {
                Change(Refresh.Contents, () => SetName(name));
            }
            return problem;
        }

        /// <returns>What is wrong with the name, or null if something new can have it.</returns>
        public string FindNameProblem(string name) => name.Length > MaxNameLength ? $"That name is too long. It can have {MaxNameLength} characters" : CheckNewName(name);

        /// <summary>The name that is used when the player types this.</summary>
        public abstract string ToValidName(string text);

        /// <returns>What is wrong with a name of this type, or null.</returns>
        public abstract string CheckNewName(string name);

        public abstract void SetName(string name);

        /// <summary>
        /// Writes the document and everything it needs to the player's mod folder, and puts it in the game.
        /// </summary>
        public abstract void Save();

        private class UndoStep
        {
            public Action Restore { get; }
            public Func<Action> TakeSnapshot { get; }

            public UndoStep(Action restore, Func<Action> takeSnapshot)
            {
                Restore = restore;
                TakeSnapshot = takeSnapshot;
            }
        }
    }
}
