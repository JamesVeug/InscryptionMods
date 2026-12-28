using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using InscryptionAPI.Helpers;
using InscryptionEditorMod.Cards.Drawing;
using InscryptionEditorMod.Editing;
using JLPlugin.V2.Data;
using UnityEngine;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// One picture of a card. It never changes: another picture is another object, so undo can go back to it.
    /// </summary>
    public class CardPicture
    {
        /// <summary>When the editor itself last wrote a file. That is not a change from outside, also not for an older picture of that file that undo brings back.</summary>
        private static readonly Dictionary<string, DateTime> ownWrites = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        private Sprite sprite;

        public Texture2D Texture { get; }

        /// <summary>The file it came from, or null for a picture of the game.</summary>
        public string File { get; }

        public DateTime FileTime { get; }

        /// <summary>It was drawn or changed in the editor.</summary>
        public bool Drawn { get; set; }

        /// <summary>Made the same way as JSONLoader does.</summary>
        public Sprite Sprite => sprite != null ? sprite : sprite = Texture.ConvertTexture();

        public CardPicture(Texture2D texture, string file = null)
        {
            Texture = texture;
            Texture.filterMode = FilterMode.Point;
            Texture.wrapMode = TextureWrapMode.Clamp;
            File = file;
            FileTime = file == null ? default : System.IO.File.GetLastWriteTimeUtc(file);
        }

        /// <returns>Null if the file is not an image.</returns>
        public static CardPicture Load(string path)
        {
            Texture2D texture = Pictures.Load(path);
            return texture == null ? null : new CardPicture(texture, path);
        }

        /// <summary>
        /// A picture that the player picked for a slot. Too large ones are made to fit.
        /// </summary>
        /// <param name="shape">Of the card that it is for.</param>
        /// <param name="whole">Make it fit the whole card, not just the place for the portrait.</param>
        /// <returns>Null if the file is not an image.</returns>
        public static CardPicture LoadFor(CardPictureSlot slot, string path, CardShape shape, bool whole = false)
        {
            Texture2D texture = Pictures.Load(path);
            Vector2Int size = slot.GetSize(shape);
            if (texture == null || size.x == 0 || slot.IsPortrait && shape.IsCopyOfWhole(texture))
            {
                return texture == null ? null : new CardPicture(texture, path);
            }

            if (slot.IsPortrait && (whole || texture.width == shape.Width && texture.height == shape.Height))
            {
                PixelCanvas card = new PixelCanvas();
                card.Load(Fit(texture, shape.Width, shape.Height), shape.Width, shape.Height);
                return new CardPicture(shape.CopyWhole(card, texture.name), path);
            }
            return new CardPicture(Fit(texture, size.x, size.y), path);
        }

        private static Texture2D Fit(Texture2D texture, int width, int height)
        {
            float scale = Mathf.Min(width / (float)texture.width, height / (float)texture.height);
            return scale >= 1f ? texture : Pictures.Resize(texture, Mathf.Max(1, Mathf.RoundToInt(texture.width * scale)), Mathf.Max(1, Mathf.RoundToInt(texture.height * scale)));
        }

        public void Save(string path)
        {
            System.IO.File.WriteAllBytes(path, Texture.EncodeToPNG());
            ownWrites[Path.GetFullPath(path)] = System.IO.File.GetLastWriteTimeUtc(path);
        }

        /// <summary>
        /// Whether another program has saved the file since this picture was loaded.
        /// </summary>
        public bool HasChanged()
        {
            if (File == null || !System.IO.File.Exists(File))
            {
                return false;
            }
            DateTime time = System.IO.File.GetLastWriteTimeUtc(File);
            return time != FileTime && !(ownWrites.TryGetValue(Path.GetFullPath(File), out DateTime own) && own == time);
        }
    }

    /// <summary>
    /// A place for a picture on a card, and the field of the file that has its name.
    /// </summary>
    public class CardPictureSlot
    {
        public static readonly CardPictureSlot Portrait = new CardPictureSlot("portrait", "Portrait", a => a.texture, (a, b) => a.texture = b);
        public static readonly CardPictureSlot Emission = new CardPictureSlot("emission", "Emission", a => a.emissionTexture, (a, b) => a.emissionTexture = b)
        {
            Hint = "What glows over the portrait when the card has got a sigil",
            Needs = Portrait
        };
        public static readonly CardPictureSlot Alt = new CardPictureSlot("alt", "Second portrait", a => a.altTexture, (a, b) => a.altTexture = b)
        {
            Hint = "For cards that change how they look, for example with a special ability"
        };
        public static readonly CardPictureSlot AltEmission = new CardPictureSlot("altEmission", "Emission of the second", a => a.altEmissionTexture, (a, b) => a.altEmissionTexture = b) { Needs = Alt };
        public static readonly CardPictureSlot TailLost = new CardPictureSlot("tailLost", "Without its tail", a => a.tailLostPortrait, (a, b) => a.tailLostPortrait = b)
        {
            Hint = "The portrait after the card has lost its tail"
        };
        public static readonly CardPictureSlot Title = new CardPictureSlot("title", "Name as a picture", a => a.titleGraphic, (a, b) => a.titleGraphic = b) { size = Vector2Int.zero, Hint = "Instead of the name" };
        public static readonly CardPictureSlot Pixel = new CardPictureSlot("pixel", "Portrait in Act 2", a => a.pixelTexture, (a, b) => a.pixelTexture = b) { size = new Vector2Int(41, 28) };

        public static readonly CardPictureSlot[] All = { Portrait, Emission, Alt, AltEmission, TailLost, Title, Pixel };

        private readonly Func<CardSerializeInfo, string> get;
        private readonly Action<CardSerializeInfo, string> set;

        /// <summary>Null for a portrait, which depends on the card.</summary>
        private Vector2Int? size;

        public string Id { get; }
        public string Label { get; }
        public string Hint { get; private set; }

        /// <summary>It is drawn like a portrait, so it can also cover the whole card.</summary>
        public bool IsPortrait => size == null;

        /// <summary>The game only shows it together with this one.</summary>
        public CardPictureSlot Needs { get; private set; }

        private CardPictureSlot(string id, string label, Func<CardSerializeInfo, string> get, Action<CardSerializeInfo, string> set)
        {
            Id = id;
            Label = label;
            this.get = get;
            this.set = set;
        }

        /// <summary>The largest size in pixels, or 0 for any.</summary>
        public Vector2Int GetSize(CardShape shape) => size ?? new Vector2Int(shape.PortraitWidth, shape.PortraitHeight);

        public string GetFile(CardSerializeInfo info) => get(info);

        public void SetFile(CardSerializeInfo info, string file) => set(info, file);
    }

    /// <summary>
    /// All pictures of a card at one moment.
    /// </summary>
    public class CardPictures
    {
        private readonly Dictionary<CardPictureSlot, CardPicture> bySlot;

        public List<CardPicture> Decals { get; }

        public CardPictures()
        {
            bySlot = new Dictionary<CardPictureSlot, CardPicture>();
            Decals = new List<CardPicture>();
        }

        public CardPictures(CardPictures other)
        {
            bySlot = new Dictionary<CardPictureSlot, CardPicture>(other.bySlot);
            Decals = new List<CardPicture>(other.Decals);
        }

        /// <summary>The picture in the slot, or null.</summary>
        public CardPicture this[CardPictureSlot slot]
        {
            get => bySlot.TryGetValue(slot, out CardPicture picture) ? picture : null;
            set
            {
                if (value == null)
                {
                    bySlot.Remove(slot);
                }
                else
                {
                    bySlot[slot] = value;
                }
            }
        }

        /// <summary>
        /// Loads pictures again that were saved in a paint program.
        /// </summary>
        public bool ReloadChanged(CardShape shape)
        {
            bool changed = false;
            CardPicture Reload(CardPicture picture, CardPictureSlot slot)
            {
                CardPicture loaded = null;
                try
                {
                    loaded = slot == null ? CardPicture.Load(picture.File) : CardPicture.LoadFor(slot, picture.File, shape, shape.IsWhole(picture.Texture));
                }
                catch (IOException)
                {
                    // Still being written. The next check tries it again
                }
                changed |= loaded != null;
                return loaded ?? picture;
            }

            foreach (KeyValuePair<CardPictureSlot, CardPicture> pair in bySlot.Where(a => a.Value.HasChanged()).ToList())
            {
                bySlot[pair.Key] = Reload(pair.Value, pair.Key);
            }
            for (int i = 0; i < Decals.Count; i++)
            {
                if (Decals[i].HasChanged())
                {
                    Decals[i] = Reload(Decals[i], null);
                }
            }
            return changed;
        }
    }
}
