using System;
using System.Collections.Generic;
using System.Linq;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using JLPlugin.V2.Data;
using UnityEngine;

namespace InscryptionEditorMod.Cards
{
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

        /// <summary>
        /// A picture that the player picked for this place. Too large ones are made to fit.
        /// </summary>
        /// <param name="shape">Of the card that it is for.</param>
        /// <param name="whole">Make it fit the whole card, not just the place for the portrait.</param>
        /// <returns>Null if the file is not an image.</returns>
        public EditorPicture Load(string path, CardShape shape, bool whole = false)
        {
            Texture2D texture = Pictures.Load(path);
            Vector2Int fit = GetSize(shape);
            if (texture == null || fit.x == 0 || IsPortrait && shape.IsCopyOfWhole(texture))
            {
                return texture == null ? null : new EditorPicture(texture, path);
            }

            if (IsPortrait && (whole || texture.width == shape.Width && texture.height == shape.Height))
            {
                PixelCanvas card = new PixelCanvas();
                card.Load(EditorPicture.Fit(texture, shape.Width, shape.Height), shape.Width, shape.Height);
                return new EditorPicture(shape.CopyWhole(card, texture.name), path);
            }
            return new EditorPicture(EditorPicture.Fit(texture, fit.x, fit.y), path);
        }

        public string GetFile(CardSerializeInfo info) => get(info);

        public void SetFile(CardSerializeInfo info, string file) => set(info, file);
    }

    /// <summary>
    /// All pictures of a card at one moment.
    /// </summary>
    public class CardPictures
    {
        private readonly Dictionary<CardPictureSlot, EditorPicture> bySlot;

        public List<EditorPicture> Decals { get; }

        public CardPictures()
        {
            bySlot = new Dictionary<CardPictureSlot, EditorPicture>();
            Decals = new List<EditorPicture>();
        }

        public CardPictures(CardPictures other)
        {
            bySlot = new Dictionary<CardPictureSlot, EditorPicture>(other.bySlot);
            Decals = new List<EditorPicture>(other.Decals);
        }

        /// <summary>The picture in the slot, or null.</summary>
        public EditorPicture this[CardPictureSlot slot]
        {
            get => bySlot.TryGetValue(slot, out EditorPicture picture) ? picture : null;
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
            EditorPicture Reload(EditorPicture picture, Func<string, EditorPicture> load)
            {
                EditorPicture loaded = picture.Reload(load);
                changed |= loaded != picture;
                return loaded;
            }

            foreach (KeyValuePair<CardPictureSlot, EditorPicture> pair in bySlot.ToList())
            {
                bySlot[pair.Key] = Reload(pair.Value, path => pair.Key.Load(path, shape, shape.IsWhole(pair.Value.Texture)));
            }
            for (int i = 0; i < Decals.Count; i++)
            {
                Decals[i] = Reload(Decals[i], EditorPicture.Load);
            }
            return changed;
        }
    }
}
