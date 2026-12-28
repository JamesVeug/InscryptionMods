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
        /// Whether the card talks, and with a face that a file can have too.
        /// </summary>
        public static bool CanCopy(CardInfo card) => GetFace(card) != null && FindTalkAbility(card) != null;

        /// <param name="info">The copy. What makes the original talk is taken off, because that belongs to its name.</param>
        public static CardTalk Create(CardInfo card, CardSerializeInfo info)
        {
            SpecialTriggeredAbilityManager.FullSpecialTriggeredAbility ability = FindTalkAbility(card);
            string[] looks = { nameof(CardAppearanceBehaviour.Appearance.AnimatedPortrait), nameof(CardAppearanceBehaviour.Appearance.DynamicPortrait) };
            info.specialAbilities = info.specialAbilities.Where(a => a != RegionSerializeInfo.EnumToString(ability.Id)).ToArray();
            info.appearanceBehaviour = info.appearanceBehaviour.Except(looks).ToArray();
            info.animatedPortrait = null;

            CardTalk talk = CardTalk.Create(info.name);
            CharacterFace face = GetFace(card);
            CopyFaces(face, talk);
            CopyVoice(face, talk);
            talk.Events = GetEventIds(card, ability).Select(a => CopyEvent(a.Key, a.Value)).Where(a => a != null).ToList();
            return talk;
        }

        private static CharacterFace GetFace(CardInfo card) => card.AnimatedPortrait == null ? null : card.AnimatedPortrait.GetComponentInChildren<CharacterFace>(true);

        private static SpecialTriggeredAbilityManager.FullSpecialTriggeredAbility FindTalkAbility(CardInfo card)
        {
            return SpecialTriggeredAbilityManager.AllSpecialTriggers.FirstOrDefault(a => card.SpecialAbilities.Contains(a.Id) && typeof(TalkingCard).IsAssignableFrom(a.AbilityBehaviour));
        }

        #region Face

        private static void CopyFaces(CharacterFace face, CardTalk talk)
        {
            // One picture for every sprite, so what is the same in two emotions stays the same in the file
            Dictionary<Sprite, EditorPicture> pictures = new Dictionary<Sprite, EditorPicture>();
            EditorPicture ToPicture(Sprite sprite)
            {
                if (sprite == null || sprite.texture == GeneratePortrait.EmptyPortrait.texture)
                {
                    return null;
                }
                if (!pictures.TryGetValue(sprite, out EditorPicture picture))
                {
                    pictures[sprite] = picture = new EditorPicture(Editing.Pictures.Copy(sprite));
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
                    EditorPicture picture = ToPicture(sprite);
                    if (picture != talk.GetPicture(emotion, part))
                    {
                        talk.SetPicture(emotion, part, picture);
                    }
                }
            }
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
        private static Dictionary<string, string> GetEventIds(CardInfo card, SpecialTriggeredAbilityManager.FullSpecialTriggeredAbility ability)
        {
            // All cards of files share this one, and it goes by the name of the card
            if (ability.Id == GeneratePortrait.DialogueDummy)
            {
                return TalkEvent.All.Select(a => a.Id).Append(TalkEvent.DrawnFallback).ToDictionary(a => a, a => $"{card.name}_{a}");
            }

            // The code of the card knows them, and only gives them to an object. That one is never switched on
            GameObject holder = new GameObject("Editor Talking Card");
            holder.SetActive(false);
            try
            {
                TalkingCard talking = (TalkingCard)holder.AddComponent(ability.AbilityBehaviour);

                // Asking a card of the game what it says on being drawn moves its story on
                bool isOfGame = ability.AbilityBehaviour.Assembly == typeof(TalkingCard).Assembly;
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
