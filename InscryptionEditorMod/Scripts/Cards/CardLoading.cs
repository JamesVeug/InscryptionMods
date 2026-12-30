using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Editing;
using JLPlugin.V2.Data;
using TinyJson;
using UnityEngine;

namespace InscryptionEditorMod.Cards
{
    /// <summary>
    /// Puts cards of files in the game while it runs, as often as they change. JSONLoader only loads them once, when the game starts.
    /// </summary>
    internal static class CardLoading
    {
        /// <summary>
        /// The other cards that a card turns into, leaves behind or has inside. They are looked up again whenever the API makes its list of cards,
        /// so a card that has changed also changes for those that point at it.
        /// </summary>
        private class References
        {
            public string Evolution;
            public int EvolveTurns;
            public string Tail;
            public Sprite TailLostPortrait;
            public string IceCube;
        }

        // These describe one loaded card, so a copy does not get them
        private static readonly string[] OwnProperties = { "ModPrefix", "JSONFilePath", "CallStackModGUID", "BaseGameCard", "AddedByOldApi" };

        private static readonly Dictionary<string, References> Known = new Dictionary<string, References>();

        /// <summary>
        /// The name of the card in the game: the one in the file, with the prefix of the mod in front.
        /// </summary>
        public static string GetFullName(CardSerializeInfo data)
        {
            string prefix = GetPrefix(data);
            return data.name.StartsWith(prefix + "_") ? data.name : $"{prefix}_{data.name}";
        }

        private static string GetPrefix(CardSerializeInfo data) => string.IsNullOrEmpty(data.modPrefix) ? CardSerializeInfo.DEFAULT_MOD_PREFIX : data.modPrefix;

        /// <summary>
        /// A card as it would be in a file. Its pictures are left out, because those are files of their own.
        /// </summary>
        public static CardSerializeInfo FromCard(CardInfo card)
        {
            CardInfo copy = (CardInfo)card.Clone();
            copy.name = card.name;
            copy.portraitTex = null;
            copy.alternatePortrait = null;
            copy.pixelPortrait = null;
            copy.titleGraphic = null;
            copy.decals = new List<Texture>();
            copy.holoPortraitPrefab = null;
            copy.animatedPortrait = null;
            copy.tailParams = card.tailParams == null ? null : new TailParams { tail = card.tailParams.tail };
            copy.iceCubeParams = card.iceCubeParams?.creatureWithin == null ? null : card.iceCubeParams;

            CardSerializeInfo data = new CardSerializeInfo();
            CardSerializeInfo.Apply(copy, data, false, card.name);
            data.modPrefix = card.GetModPrefix();
            data.extensionProperties = CardManager.GetCardExtensionTable(card).Where(a => !OwnProperties.Contains(a.Key)).ToDictionary(a => a.Key, a => a.Value);
            return data;
        }

        /// <summary>
        /// Adds the card of a file to the game, or replaces it if it is there already.
        /// </summary>
        public static CardInfo Register(string path)
        {
            // JSONLoader's own reader, so this is the card that players get
            CardSerializeInfo data = path.FromFilePath<CardSerializeInfo>();
            data.filePath = path;
            string directory = Path.GetDirectoryName(path);
            string fullName = GetFullName(data);

            CardInfo card = ScriptableObject.CreateInstance<CardInfo>();
            card.name = fullName;
            ApplyTo(data, card, directory);
            card.name = fullName;
            Remember(fullName, new References
            {
                Evolution = data.evolveIntoName,
                EvolveTurns = data.evolveTurns ?? 1,
                Tail = data.tailName,
                TailLostPortrait = LoadSprite(data.tailLostPortrait, directory),
                IceCube = data.iceCubeName
            });

            int index = CardManager.NewCards.ToList().FindIndex(a => a.name == fullName);
            if (index < 0)
            {
                CardManager.Add(GetPrefix(data), card);
            }
            else
            {
                // In the same place, because the order of the cards decides which ones a seed gives
                card.SetExtendedProperty("ModPrefix", GetPrefix(data));
                card.SetExtendedProperty("CallStackModGUID", CardManager.NewCards[index].GetModTag());
                CardManager.NewCards[index] = card;
            }
            return card;
        }

        /// <summary>
        /// Takes a card out of the game. One of the game itself stays.
        /// </summary>
        public static void Unregister(string fullName)
        {
            Known.Remove(fullName);
            CardInfo card = CardManager.NewCards.FirstOrDefault(a => a.name == fullName);
            if (card != null)
            {
                CardManager.NewCards.Remove(card);
            }
        }

        /// <summary>
        /// Gives a card everything of a file but the names of other cards.
        /// </summary>
        /// <param name="directory">The folder with the pictures of the card.</param>
        public static void ApplyTo(CardSerializeInfo data, CardInfo card, string directory)
        {
            CardSerializeInfo copy = JsonFile.Copy(data);
            copy.texture = EditorStorage.FindNextTo(directory, data.texture);
            copy.emissionTexture = EditorStorage.FindNextTo(directory, data.emissionTexture);
            copy.altTexture = EditorStorage.FindNextTo(directory, data.altTexture);
            copy.altEmissionTexture = EditorStorage.FindNextTo(directory, data.altEmissionTexture);
            copy.pixelTexture = EditorStorage.FindNextTo(directory, data.pixelTexture);
            copy.titleGraphic = EditorStorage.FindNextTo(directory, data.titleGraphic);
            copy.decals = data.decals?.Where(a => !string.IsNullOrEmpty(a)).Select(a => EditorStorage.FindNextTo(directory, a)).ToArray();
            copy.evolveIntoName = copy.tailName = copy.iceCubeName = null;
            CardSerializeInfo.Apply(card, copy, true, card.name);
        }

        private static Sprite LoadSprite(string file, string directory)
        {
            Sprite sprite = null;
            string path = EditorStorage.FindNextTo(directory, file);
            ImportExportUtils.ApplyValue(ref sprite, ref path, true, "Cards", "tailLostPortrait");
            return sprite;
        }

        private static void Remember(string cardName, References references)
        {
            CardManager.ModifyCardList -= AddReferences;
            CardManager.ModifyCardList += AddReferences;
            Known[cardName] = references;
        }

        private static List<CardInfo> AddReferences(List<CardInfo> cards)
        {
            Dictionary<string, CardInfo> byName = cards.GroupBy(a => a.name).ToDictionary(a => a.Key, a => a.First());
            foreach (KeyValuePair<string, References> pair in Known)
            {
                if (!byName.TryGetValue(pair.Key, out CardInfo card))
                {
                    continue;
                }

                References references = pair.Value;
                if (Find(references.Evolution, byName, out CardInfo evolution))
                {
                    card.evolveParams = new EvolveParams { evolution = evolution, turnsToEvolve = references.EvolveTurns };
                }
                if (Find(references.Tail, byName, out CardInfo tail))
                {
                    card.tailParams = new TailParams { tail = tail, tailLostPortrait = references.TailLostPortrait };
                }
                if (Find(references.IceCube, byName, out CardInfo iceCube))
                {
                    card.iceCubeParams = new IceCubeParams { creatureWithin = iceCube };
                }
            }
            return cards;
        }

        private static bool Find(string cardName, Dictionary<string, CardInfo> cards, out CardInfo card)
        {
            card = null;
            return !string.IsNullOrEmpty(cardName) && cards.TryGetValue(cardName.Trim(), out card);
        }
    }
}
