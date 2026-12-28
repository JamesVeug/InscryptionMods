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

        private readonly List<Action> undoSteps = new List<Action>();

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
        /// Call after a change that <see cref="RememberInfo"/> or <see cref="RememberUndo"/> has been called for.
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
        public abstract void RememberInfo();

        public void RememberUndo(Action undo)
        {
            undoSteps.Add(undo);
            if (undoSteps.Count > MaxUndoSteps)
            {
                undoSteps.RemoveAt(0);
            }
        }

        public void Undo()
        {
            if (undoSteps.Count == 0)
            {
                return;
            }

            Action undo = undoSteps[undoSteps.Count - 1];
            undoSteps.RemoveAt(undoSteps.Count - 1);
            undo();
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

            string problem = CheckNewName(name);
            if (problem == null)
            {
                Change(Refresh.Contents, () => SetName(name));
            }
            return problem;
        }

        /// <summary>The name that is used when the player types this.</summary>
        public abstract string ToValidName(string text);

        /// <returns>What is wrong with the name, or null if something new can have it.</returns>
        public abstract string CheckNewName(string name);

        public abstract void SetName(string name);

        /// <summary>
        /// Writes the document and everything it needs to the player's mod folder, and puts it in the game.
        /// </summary>
        public abstract void Save();
    }
}
