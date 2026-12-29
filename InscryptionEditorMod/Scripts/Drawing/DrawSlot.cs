using System;
using InscryptionEditorMod.Book;
using UnityEngine;

namespace InscryptionEditorMod.Drawing
{
    /// <summary>
    /// A picture that a <see cref="DrawPage"/> can draw: its size, where it is kept, and what lies around it.
    /// </summary>
    public class DrawSlot
    {
        private readonly Func<Vector2Int> getSize;
        private readonly Func<EditorPicture> get;
        private readonly Action<EditorPicture> set;

        /// <summary>What agents call it, for example "icon".</summary>
        public string Id { get; }

        /// <summary>The word on its button.</summary>
        public string Label { get; }

        public string Hint { get; set; }

        /// <summary>What the game does with it, for the page.</summary>
        public Func<string> Note { get; set; }

        /// <summary>The game only looks at how see-through a pixel is, so the page offers to turn a normal picture into ink.</summary>
        public bool InkOnly { get; set; }

        /// <summary>What the pencil starts with.</summary>
        public Color FirstColor { get; set; } = Color.black;

        /// <summary>The folder with the document's own pictures, to import them too. Null for only the import folder.</summary>
        public Func<string> Folder { get; set; }

        /// <summary>Why it can't be drawn now, or null. The first slot of a page always can.</summary>
        public Func<string> Problem { get; set; }

        /// <summary>Draws what is behind the picture, with orders from 0 up to <see cref="DrawPage.PictureOrder"/>.</summary>
        public Action<PageSurface, Rect> DrawBelow { get; set; }

        /// <summary>Draws what lies over the picture, with the order <see cref="DrawPage.AboveOrder"/>.</summary>
        public Action<PageSurface, Rect> DrawAbove { get; set; }

        /// <summary>Puts a picture on the empty canvas, if that is not just in the middle.</summary>
        public Action<PixelCanvas, Texture2D> Load { get; set; }

        /// <summary>Makes a picture of the canvas, if that is not of the same size.</summary>
        public Func<PixelCanvas, Texture2D> Copy { get; set; }

        /// <summary>Makes a picture of a file, if that is not just making a larger one fit. Gives null if the file is not an image.</summary>
        public Func<string, EditorPicture> Read { get; set; }

        /// <summary>Makes an empty picture to start again with, if that is not the same as none.</summary>
        public Func<EditorPicture> Empty { get; set; }

        /// <summary>Lets the player pick an image, if that needs more than <see cref="LoadFile"/>.</summary>
        public Action Import { get; set; }

        /// <summary>How much can be drawn on, in pixels.</summary>
        public Vector2Int Size => getSize();

        /// <summary>The picture as it is now, or null.</summary>
        public EditorPicture Picture => get();

        /// <param name="get">The picture of the document, or null for none.</param>
        /// <param name="set">Puts another picture in the document, or none, as one step to undo that refreshes what shows it.</param>
        public DrawSlot(string id, string label, Func<Vector2Int> getSize, Func<EditorPicture> get, Action<EditorPicture> set)
        {
            Id = id;
            Label = label;
            this.getSize = getSize;
            this.get = get;
            this.set = set;
        }

        public DrawSlot(string id, string label, Vector2Int size, Func<EditorPicture> get, Action<EditorPicture> set) : this(id, label, () => size, get, set)
        {
        }

        public void SetPicture(EditorPicture picture) => set(picture);

        public void Clear() => set(Empty?.Invoke());

        public string GetProblem() => Problem?.Invoke();

        /// <returns>Null if the file is not an image.</returns>
        public EditorPicture LoadFile(string path) => Read != null ? Read(path) : EditorPicture.Load(path, Size);

        public void LoadInto(PixelCanvas canvas)
        {
            Texture2D picture = Picture?.Texture;
            if (Load != null)
            {
                Load(canvas, picture);
            }
            else
            {
                canvas.Load(picture, Size.x, Size.y);
            }
        }

        public Texture2D CopyFrom(PixelCanvas canvas) => Copy != null ? Copy(canvas) : canvas.Copy(Label);
    }
}
