using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Effects
{
    /// <summary>
    /// Something with an effect: a list of parts, each with a moment and what happens then. It is the file itself, as a tree of values.
    /// JSONLoader's own class is not used for it, because that would lose what it does not know and fill in what was left out.
    /// </summary>
    internal abstract class EffectDocument : EditorDocument
    {
        private const string Behaviours = "abilityBehaviour";
        private const string Appearance = "changeAppearance";
        private const string InlinePicture = "base64:";

        /// <summary>Where the pictures are that actions use, by the name they have in the file.</summary>
        private readonly Dictionary<string, string> actionPictures = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>Everything in the file. It only changes through <see cref="EditorDocument.Change"/>.</summary>
        public Dictionary<string, object> Tree { get; protected set; }

        public override object Values => Tree;

        /// <summary>What can set the effect off, and what works in it.</summary>
        public abstract EffectOwner Owner { get; }

        /// <summary>The folder with the player's own files of this type.</summary>
        public abstract string Folder { get; }

        /// <summary>What a copy could not take over, to tell the player. Null if nothing is missing.</summary>
        public string Missing { get; protected set; }

        /// <summary>Why JSONLoader can't load it as it is now, or null.</summary>
        public string Problem { get; protected set; }

        protected EffectDocument(Dictionary<string, object> tree)
        {
            Tree = tree;
        }

        /// <summary>
        /// Changes one value at the top of the file, as one step to undo.
        /// </summary>
        public void Set(string name, object value) => Change(Refresh.Everything, () => Tree.Set(name, value));

        /// <summary>
        /// Changes the half of the name that tells it from those of other mods.
        /// </summary>
        /// <returns>What is wrong with it, or null.</returns>
        public abstract string SetGuid(string guid);

        #region The effect

        /// <summary>The parts of the effect: what happens when.</summary>
        public List<Dictionary<string, object>> GetBehaviours()
        {
            return (Tree.GetList(Behaviours) ?? new List<object>()).OfType<Dictionary<string, object>>().ToList();
        }

        /// <summary>What the player can pick to set it off.</summary>
        public virtual IEnumerable<EffectTrigger> GetTriggers() => Owner.Triggers.All.Where(a => !a.Hidden);

        public void AddBehaviour(Dictionary<string, object> behaviour)
        {
            List<object> list = Tree.GetList(Behaviours);
            if (list == null)
            {
                Tree.Set(Behaviours, list = new List<object>());
            }
            list.Add(behaviour);
        }

        public void RemoveBehaviour(Dictionary<string, object> behaviour) => Tree.GetList(Behaviours).Remove(behaviour);

        #endregion

        #region Pictures

        /// <summary>
        /// Makes a picture of the player's own known, so an action can use it. Saving puts it next to the file.
        /// </summary>
        /// <returns>What it is called in the file.</returns>
        public string AddActionPicture(string path)
        {
            string file = Path.GetFileName(path);
            actionPictures[file] = path;
            return file;
        }

        /// <summary>The names of the pictures that actions put on cards.</summary>
        private List<string> GetActionPictures()
        {
            return GetBehaviours().SelectMany(a => a.GetList(Appearance) ?? new List<object>()).OfType<Dictionary<string, object>>()
                .SelectMany(a => (a.GetList("addDecals") ?? new List<object>()).Append(a.Get("changePortrait")))
                .Select(JsonTree.ToText).Where(a => !string.IsNullOrEmpty(a) && !a.StartsWith(InlinePicture, StringComparison.Ordinal)).Distinct().ToList();
        }

        /// <param name="folder">Where the file is that was opened.</param>
        protected void FindActionPictures(string folder)
        {
            foreach (string picture in GetActionPictures())
            {
                string found = EffectFiles.FindPicture(picture, folder);
                if (found != null)
                {
                    actionPictures[picture] = found;
                }
            }
        }

        private static EditorPicture LoadPicture(string file, string folder)
        {
            if (string.IsNullOrEmpty(file))
            {
                return null;
            }
            if (file.StartsWith(InlinePicture, StringComparison.Ordinal))
            {
                Texture2D texture = new Texture2D(1, 1);
                return texture.LoadImage(Convert.FromBase64String(file.Substring(InlinePicture.Length))) ? new EditorPicture(texture) : null;
            }

            string path = EffectFiles.FindPicture(file, folder);
            EditorPicture picture = path == null ? null : EditorPicture.Load(path);
            if (picture == null)
            {
                Plugin.Log.LogWarning($"Could not load picture {file}");
            }
            return picture;
        }

        /// <returns>Null for one that is missing, and for the empty one that is only there because JSONLoader needs it.</returns>
        protected EditorPicture LoadPicture(Dictionary<string, object> tree, string field, string folder)
        {
            EditorPicture picture = LoadPicture(tree.GetText(field), folder);
            if (picture == null || !picture.IsBlank)
            {
                return picture;
            }
            tree.Set(field, null);
            return null;
        }

        /// <param name="field">Gets the name of the file.</param>
        protected static void WritePicture(string folder, Dictionary<string, object> tree, string field, EditorPicture picture, string file)
        {
            // Without a picture the file keeps the name of one that is missing. One that has not changed stays as it is
            string current = tree.GetText(field);
            if (picture == null || current != null && picture.File != null && !picture.Drawn && EditorStorage.IsSameFile(picture.File, Path.Combine(folder, current)))
            {
                return;
            }
            picture.Save(Path.Combine(folder, file));
            tree.Set(field, file);
        }

        /// <summary>
        /// Gives a file without a picture an empty one, because JSONLoader can't do without.
        /// </summary>
        protected static void WriteBlankPicture(string folder, Dictionary<string, object> tree, string field, Vector2Int size, string file)
        {
            if (string.IsNullOrEmpty(tree.GetText(field)))
            {
                EditorPicture.CreateBlank(size).Save(Path.Combine(folder, file));
                tree.Set(field, file);
            }
        }

        protected void WriteActionPictures(string folder)
        {
            foreach (string file in GetActionPictures().Where(actionPictures.ContainsKey))
            {
                string target = Path.Combine(folder, file);
                if (!EditorStorage.IsSameFile(actionPictures[file], target))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(actionPictures[file], target, true);
                }
            }
        }

        #endregion
    }
}
