using System.Collections.Generic;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using UnityEngine;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// The icon of a boss on the map: a few pictures that follow each other. The game only looks at their shape, and fills it with ink.
    /// </summary>
    public static class BossIcon
    {
        /// <summary>That of the icons of the game.</summary>
        public static readonly Vector2Int Size = new Vector2Int(49, 49);

        /// <summary>The color of the ink on the map.</summary>
        public static readonly Color Ink = new Color(0.05f, 0.04f, 0.026f);

        /// <summary>The place on the map of every boss that comes from a file.</summary>
        private const string NodePrefab = "Prefabs/Map/MapNodesPart1/MapNode_ProspectorBoss";

        private static AnimatingSprite node;

        private static AnimatingSprite Node => node != null ? node : node = ResourceBank.Get<GameObject>(NodePrefab).GetComponentInChildren<AnimatingSprite>();

        /// <summary>What a boss without its own icon has.</summary>
        public static IReadOnlyList<Texture2D> Usual => Node.textureFrames;

        /// <summary>How long each picture stays, in seconds.</summary>
        public static float FrameTime => Node.AnimSpeed;

        /// <summary>
        /// The picture that the map would show now.
        /// </summary>
        /// <param name="count">How many there are.</param>
        public static int GetFrame(int count) => (int)(Time.unscaledTime / FrameTime) % count;

        public static EditorPicture CreateEmpty()
        {
            Texture2D texture = new Texture2D(Size.x, Size.y, TextureFormat.RGBA32, false) { name = "icon" };
            texture.SetPixels32(new Color32[Size.x * Size.y]);
            texture.Apply();
            return new EditorPicture(texture) { Drawn = true };
        }

        /// <summary>
        /// An image that the player picked. A larger one is made to fit, and the rest of the square stays empty. The game would stretch it.
        /// </summary>
        /// <returns>Null if the file is not an image.</returns>
        public static EditorPicture Load(string path)
        {
            Texture2D texture = Pictures.Load(path);
            if (texture == null)
            {
                return null;
            }
            PixelCanvas canvas = new PixelCanvas();
            canvas.Load(EditorPicture.Fit(texture, Size.x, Size.y), Size.x, Size.y);
            return new EditorPicture(canvas.Copy(texture.name), path);
        }

        /// <summary>
        /// Puts a picture on the canvas as the map shows it, so one of another size is stretched.
        /// </summary>
        public static void LoadInto(PixelCanvas canvas, Texture2D picture)
        {
            bool fits = picture == null || picture.width == Size.x && picture.height == Size.y;
            canvas.Load(fits ? picture : Pictures.Resize(picture, Size.x, Size.y), Size.x, Size.y);
        }
    }
}
