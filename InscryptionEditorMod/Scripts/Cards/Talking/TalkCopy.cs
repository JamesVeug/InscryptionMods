using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionAPI.TalkingCards.Animation;
using InscryptionAPI.TalkingCards.Create;
using InscryptionEditorMod.Drawing;
using InscryptionEditorMod.Editing;
using JLPlugin.V2.Data;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Cards.Talking
{
    /// <summary>
    /// Makes the talking part for a copy of a card of the game or of a mod, from what that card is made of.
    /// </summary>
    internal static class TalkCopy
    {
        /// <summary>
        /// The cards of the game share one ability, TalkingCardChooser, which goes by a part of their name.
        /// </summary>
        private static readonly Dictionary<string, Type> OfTheGame = new Dictionary<string, Type>
        {
            ["Stoat"] = typeof(StoatTalkingCard),
            ["Stinkbug"] = typeof(StinkbugTalkingCard),
            ["Wolf"] = typeof(WolfTalkingCard),
            ["Angler"] = typeof(AnglerTalkingCard),
            ["BlueMage"] = typeof(BlueMageTalkingCard)
        };

        /// <summary>
        /// Whether the card talks, and with a face that a file can have too.
        /// </summary>
        public static bool CanCopy(CardInfo card) => GetFace(card) != null && TryFindTalk(card, out _, out _);

        /// <param name="info">The copy. What makes the original talk is taken off, because that belongs to its name.</param>
        public static CardTalk Create(CardInfo card, CardSerializeInfo info)
        {
            TryFindTalk(card, out SpecialTriggeredAbility ability, out Type behaviour);
            string[] looks = { nameof(CardAppearanceBehaviour.Appearance.AnimatedPortrait), nameof(CardAppearanceBehaviour.Appearance.DynamicPortrait) };
            info.specialAbilities = info.specialAbilities.Where(a => a != RegionSerializeInfo.EnumToString(ability)).ToArray();
            info.appearanceBehaviour = info.appearanceBehaviour.Except(looks).ToArray();
            info.animatedPortrait = null;

            CardTalk talk = CardTalk.Create(info.name);
            CharacterFace face = GetFace(card);
            CopyFaces(card, talk);
            CopyVoice(face, talk);
            talk.Events = GetEventIds(card, ability, behaviour).Select(a => CopyEvent(a.Key, a.Value)).Where(a => a != null).ToList();
            return talk;
        }

        private static CharacterFace GetFace(CardInfo card) => card.AnimatedPortrait == null ? null : card.AnimatedPortrait.GetComponentInChildren<CharacterFace>(true);

        /// <param name="behaviour">The class with what the card says.</param>
        private static bool TryFindTalk(CardInfo card, out SpecialTriggeredAbility ability, out Type behaviour)
        {
            if (card.SpecialAbilities.Contains(SpecialTriggeredAbility.TalkingCardChooser))
            {
                ability = SpecialTriggeredAbility.TalkingCardChooser;
                behaviour = OfTheGame.FirstOrDefault(a => card.name.Contains(a.Key)).Value;
                return behaviour != null;
            }

            SpecialTriggeredAbilityManager.FullSpecialTriggeredAbility found = SpecialTriggeredAbilityManager.AllSpecialTriggers
                .FirstOrDefault(a => card.SpecialAbilities.Contains(a.Id) && typeof(TalkingCard).IsAssignableFrom(a.AbilityBehaviour));
            ability = found?.Id ?? SpecialTriggeredAbility.None;
            behaviour = found?.AbilityBehaviour;
            return found != null;
        }

        #region Face

        private static void CopyFaces(CardInfo card, CardTalk talk)
        {
            // What a file makes, to put everything in the same place. Cards keep the position that a portrait has itself
            GameObject usual = talk.CreatePortrait();
            SpriteRenderer usualFace = usual.GetComponentInChildren<CharacterFace>(true).face;
            Transform portrait = Object.Instantiate(card.AnimatedPortrait).transform;
            CharacterFace face = portrait.GetComponentInChildren<CharacterFace>(true);
            SpriteRenderer[] body = GetBody(face, portrait);

            // Their animations move them, also while they only wait
            foreach (Animator animator in usual.GetComponentsInChildren<Animator>().Concat(portrait.GetComponentsInChildren<Animator>()))
            {
                animator.Update(0f);
            }

            // One picture for the same sprites, so what is the same in two emotions stays the same in the file
            Dictionary<string, EditorPicture> pictures = new Dictionary<string, EditorPicture>();
            EditorPicture ToPicture(IEnumerable<(SpriteRenderer Shown, Sprite Sprite)> layers)
            {
                List<(SpriteRenderer Shown, Sprite Sprite)> seen = layers.Where(a => a.Shown != null && a.Sprite != null && a.Sprite.texture != GeneratePortrait.EmptyPortrait.texture).ToList();
                if (seen.Count == 0)
                {
                    return null;
                }
                string key = string.Join(",", seen.Select(a => $"{a.Shown.GetInstanceID()} {a.Sprite.GetInstanceID()}"));
                if (!pictures.TryGetValue(key, out EditorPicture picture))
                {
                    Color[] pixels = new Color[TalkPart.Size.x * TalkPart.Size.y];
                    seen.ForEach(a => Draw(pixels, a.Shown, a.Sprite, usualFace.transform));
                    pictures[key] = picture = new EditorPicture(ToTexture(pixels));
                }
                return picture;
            }

            foreach (CharacterFace.EmotionSprites sprites in face.emotionSprites.OrderBy(a => a.emotion != Emotion.Neutral))
            {
                string emotion = CardTalk.ToEmotion(sprites.emotion.ToString());
                if (emotion == null)
                {
                    continue;
                }
                talk.AddEmotion(emotion);
                foreach ((TalkPart part, Sprite sprite) in GetParts(sprites))
                {
                    EditorPicture picture = ToPicture(part == TalkPart.Face
                        ? body.Select(a => (a, a == face.face && sprite != null ? sprite : a.sprite))
                        : new[] { (GetRenderer(face, part), sprite) });
                    if (picture != talk.GetPicture(emotion, part))
                    {
                        talk.SetPicture(emotion, part, picture);
                    }
                }
            }
            Object.Destroy(usual);
            Object.Destroy(portrait.gameObject);
        }

        /// <summary>
        /// Everything that is not the eyes or the mouth, from back to front. In a file that is one picture.
        /// </summary>
        private static SpriteRenderer[] GetBody(CharacterFace face, Transform portrait)
        {
            SpriteRenderer[] others = { GetRenderer(face, TalkPart.EyesOpen), GetRenderer(face, TalkPart.MouthOpen), GetRenderer(face, TalkPart.EmissionOpen) };
            int glow = LayerMask.NameToLayer("CardOffscreenEmission");
            return portrait.GetComponentsInChildren<SpriteRenderer>().Except(others).Where(a => a.enabled && a.gameObject.layer != glow)
                .OrderBy(a => SortingLayer.GetLayerValueFromID(a.sortingLayerID)).ThenBy(a => a.sortingOrder).ThenByDescending(a => portrait.InverseTransformPoint(a.transform.position).z).ToArray();
        }

        private static SpriteRenderer GetRenderer(CharacterFace face, TalkPart part)
        {
            if (part.IsEmission)
            {
                return face.eyes == null ? null : face.eyes.emissionRenderer;
            }
            bool isMouth = part == TalkPart.MouthOpen || part == TalkPart.MouthClosed;
            Component shown = isMouth ? (Component)face.mouth : face.eyes;
            return shown == null ? null : shown.GetComponent<SpriteRenderer>();
        }

        /// <summary>
        /// The faces of the game are put together from small sprites, each in its own place. A file has pictures of the same size, which start at the bottom.
        /// </summary>
        private static void Draw(Color[] pixels, SpriteRenderer shown, Sprite sprite, Transform usualFace)
        {
            const float UsualPixels = 100f; // Per unit
            Texture2D copy = Editing.Pictures.Copy(sprite);
            Color32[] from = copy.GetPixels32();
            Vector2Int size = TalkPart.Size;
            Vector2 flip = new Vector2(shown.flipX ? -1f : 1f, shown.flipY ? -1f : 1f);
            for (int y = 0; y < size.y; y++)
            {
                for (int x = 0; x < size.x; x++)
                {
                    Vector3 place = usualFace.TransformPoint(new Vector3((x + 0.5f - size.x / 2f) / UsualPixels, (y + 0.5f) / UsualPixels));
                    Vector2 pixel = Vector2.Scale(shown.transform.InverseTransformPoint(place), flip) * sprite.pixelsPerUnit + sprite.pivot;

                    // Between two pixels, always the same one
                    int fromX = Mathf.FloorToInt(pixel.x + 0.01f);
                    int fromY = Mathf.FloorToInt(pixel.y + 0.01f);
                    if (fromX < 0 || fromY < 0 || fromX >= copy.width || fromY >= copy.height)
                    {
                        continue;
                    }
                    Color above = (Color)from[fromY * copy.width + fromX] * shown.color;
                    Color below = pixels[y * size.x + x];
                    float alpha = above.a + below.a * (1f - above.a);
                    if (alpha > 0f)
                    {
                        Color mixed = (above * above.a + below * (below.a * (1f - above.a))) / alpha;
                        mixed.a = alpha;
                        pixels[y * size.x + x] = mixed;
                    }
                }
            }
            Object.Destroy(copy);
        }

        private static Texture2D ToTexture(Color[] pixels)
        {
            Texture2D texture = new Texture2D(TalkPart.Size.x, TalkPart.Size.y, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private static IEnumerable<(TalkPart, Sprite)> GetParts(CharacterFace.EmotionSprites sprites)
        {
            yield return (TalkPart.Face, sprites.face);
            yield return (TalkPart.EyesOpen, sprites.eyesOpen);
            yield return (TalkPart.EyesClosed, sprites.eyesClosed);
            yield return (TalkPart.MouthOpen, sprites.mouthOpen);
            yield return (TalkPart.MouthClosed, sprites.mouthClosed);
            yield return (TalkPart.EmissionOpen, sprites.eyesOpenEmission);
            yield return (TalkPart.EmissionClosed, sprites.eyesClosedEmission);
        }

        private static void CopyVoice(CharacterFace face, CardTalk talk)
        {
            talk.BlinkRate = face.eyes == null ? talk.BlinkRate : face.eyes.blinkRate;
            talk.VoicePitch = face.voiceSoundPitch;
            if (TalkVoice.OfTheGame.ContainsKey(face.voiceSoundId))
            {
                talk.SetVoice(face.voiceSoundId);
            }
            else if (Path.IsPathRooted(face.voiceSoundId) && File.Exists(face.voiceSoundId) && TalkVoice.Load(face.voiceSoundId) is TalkVoice voice)
            {
                // JSONLoader calls a voice by its file
                talk.SetVoice(voice);
            }
        }

        #endregion

        #region Lines

        /// <summary>
        /// The events of the original, by what they are called in a file.
        /// </summary>
        private static Dictionary<string, string> GetEventIds(CardInfo card, SpecialTriggeredAbility ability, Type behaviour)
        {
            // All cards of files share this one, and it goes by the name of the card
            if (ability == GeneratePortrait.DialogueDummy)
            {
                return TalkEvent.All.Select(a => a.Id).Append(TalkEvent.DrawnFallback).ToDictionary(a => a, a => $"{card.name}_{a}");
            }

            // The code of the card knows them, and only gives them to an object. That one is never switched on
            GameObject holder = new GameObject("Editor Talking Card");
            holder.SetActive(false);
            try
            {
                TalkingCard talking = (TalkingCard)holder.AddComponent(behaviour);

                // Asking a card of the game what it says on being drawn moves its story on
                bool isOfGame = behaviour.Assembly == typeof(TalkingCard).Assembly;
                Dictionary<string, string> ids = new Dictionary<string, string>
                {
                    [TalkEvent.Drawn] = isOfGame ? talking.OnDrawnFallbackDialogueId : talking.OnDrawnDialogueId,
                    ["OnPlayFromHand"] = talking.OnPlayFromHandDialogueId,
                    ["OnAttacked"] = talking.OnAttackedDialogueId,
                    ["OnSacrificed"] = talking.OnSacrificedDialogueId,
                    ["OnBecomeSelectablePositive"] = talking.OnBecomeSelectablePositiveDialogueId,
                    ["OnBecomeSelectableNegative"] = talking.OnBecomeSelectableNegativeDialogueId,
                    ["OnSelectedForCardMerge"] = talking.OnSelectedForCardMergeDialogueId,
                    ["OnSelectedForCardRemove"] = talking.OnSelectedForCardRemoveDialogueId,
                    ["OnSelectedForDeckTrial"] = talking.OnSelectedForDeckTrialDialogueId,
                    ["OnDiscoveredInExploration"] = talking.OnDiscoveredInExplorationDialogueId
                };
                foreach (KeyValuePair<Opponent.Type, string> pair in talking.OnDrawnSpecialOpponentDialogueIds ?? new Dictionary<Opponent.Type, string>())
                {
                    string id = pair.Key == Opponent.Type.Default ? "DefaultOpponent" : pair.Key.ToString();
                    if (TalkEvent.Find(id) != null)
                    {
                        ids[id] = pair.Value;
                    }
                }
                return ids;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not find out what {card.name} says: {e.Message}");
                return new Dictionary<string, string>();
            }
            finally
            {
                Object.Destroy(holder);
            }
        }

        /// <returns>Null if there is no such event, or if it is a conversation with other cards.</returns>
        private static DialogueEventStrings CopyEvent(string name, string id)
        {
            DialogueEvent original = string.IsNullOrEmpty(id) ? null : DialogueDataUtil.Data.GetEvent(id);
            if (original == null || original.speakers.Count > 1)
            {
                return null;
            }
            return new DialogueEventStrings(name, CopyLines(original.mainLines), original.repeatLines.Select(CopyLines).ToArray());
        }

        private static string[] CopyLines(DialogueEvent.LineSet set)
        {
            return set.lines.Select(a => a.emotion == Emotion.Neutral ? a.text : $"[e:{a.emotion}]{a.text}").ToArray();
        }

        #endregion
    }
}
