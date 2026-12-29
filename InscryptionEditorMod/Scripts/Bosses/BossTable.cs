using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Regions;
using JLPlugin.Data;
using JSONLoader.V2Code;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Bosses
{
    /// <summary>
    /// Leshy across the table as he is in one phase of the boss: with his mask, the skull with its candles, and everything around the board.
    /// The game's own parts are used for it, without the time that they take in a battle.
    /// </summary>
    public class BossTable
    {
        private const string SkullPrefab = "Prefabs/CardBattle/BossSkull";
        private const string SceneryFolder = "Prefabs/Environment/TableEffects/";
        private const int MusicSource = 0;
        private const int AmbienceSource = 1;
        private const float AmbienceVolume = 0.25f;

        // The usual place of the camera in a battle. It turns to have everything next to the book
        private static readonly Vector3 CameraPosition = new Vector3(0f, 7.65f, -6.86f);
        private const float CameraTilt = 14f;
        private static readonly Vector3 BookOffset = new Vector3(1.3f, 0.4f, -1.7f);
        private const float BookTurn = 17f;

        /// <summary>Above the board, so a card does not lie in it.</summary>
        private const float CardHeight = 0.03f;

        private readonly List<(GameObject Holder, CardView View)> cards = new List<(GameObject, CardView)>();

        private BossPhase shown;
        private BossSkull skull;
        private GameObject scenery;
        private Quaternion lampRotation;
        private string music;
        private string ambience;

        /// <summary>The music plays while it is edited.</summary>
        public bool Listening { get; private set; }

        private static BoardManager Board => Singleton<BoardManager>.Instance;

        private static LeshyAnimationController Leshy => LeshyAnimationController.Instance;

        public void Create()
        {
            MapPreview.SetVisible(false);
            MapPreview.PlayAmbientLoop(null);
            MapPreview.ShowLook(RunState.CurrentMapRegion);
            lampRotation = Singleton<ExplorableAreaManager>.Instance.HangingLight.transform.rotation;
            SetBoardShown(true);
            skull = Object.Instantiate(ResourceBank.Get<GameObject>(SkullPrefab)).GetComponent<BossSkull>();
        }

        public void Clear()
        {
            SetListening(false, null);
            PlaySounds(null, null);
            if (shown != null)
            {
                BossLook.Reset(shown);
                shown = null;
            }
            Singleton<ExplorableAreaManager>.Instance.HangingLight.transform.rotation = lampRotation;
            SetMask(null);
            Object.Destroy(scenery);
            Object.Destroy(skull.gameObject);
            cards.ForEach(a => Object.Destroy(a.Holder));
            cards.Clear();
            SetBoardShown(false);
        }

        private static void SetBoardShown(bool visible)
        {
            foreach (HighlightedInteractable slot in Board.OpponentQueueSlots.Concat(Board.AllSlots))
            {
                slot.SetShown(visible, true);
            }
        }

        public void Show(BossDocument document)
        {
            ShowCandles(document.Info.phases.Count - document.PickedPhase);
            ShowLook(document.GetLook());

            // What is on the board later depends on the battle
            BossCards starting = document.Info.startingCards;
            List<string> names = document.PickedPhase > 0 ? new List<string>() : starting.queue.Concat(starting.opponent).Concat(starting.player).ToList();
            ShowCards(names);
            UpdateSounds(document);
        }

        /// <summary>
        /// Everything but the candles and the cards. Also for something that is only pointed at.
        /// </summary>
        public void ShowLook(BossPhase look)
        {
            BossLook.Show(look, shown);
            if (shown == null || shown.mask != look.mask)
            {
                SetMask(MaskData.FindMask(look.mask));
            }
            if (shown?.scenery != look.scenery)
            {
                Object.Destroy(scenery);
                scenery = look.scenery != null && BossLook.HasScenery(look.scenery) ? Object.Instantiate(ResourceBank.Get<GameObject>(SceneryFolder + look.scenery)) : null;
            }
            shown = look;
        }

        /// <summary>
        /// Puts it on his face at once. In a battle that takes some seconds.
        /// </summary>
        private static void SetMask(LeshyAnimationController.Mask? mask)
        {
            if (mask != null)
            {
                Leshy.SpawnMask(mask.Value, true);
            }
            else if (Leshy.CurrentMask != null)
            {
                Object.Destroy(Leshy.CurrentMask);
                Leshy.CurrentMask = null;
            }
            Leshy.SetMaskShown(mask != null);
        }

        /// <param name="burning">How many are left at the start of the phase.</param>
        private void ShowCandles(int burning)
        {
            for (int i = 0; i < skull.candleFlames.Count; i++)
            {
                skull.candleFlames[i].gameObject.SetActive(i < burning);
            }
            skull.handAnim.gameObject.SetActive(burning == BossData.MaxPhases);
        }

        /// <param name="names">Of the cards behind Leshy's, his own and the player's, from left to right. Empty for a free place.</param>
        private void ShowCards(List<string> names)
        {
            List<Transform> places = Board.OpponentQueueSlots.Select(a => a.transform).Concat(Board.OpponentSlotsCopy.Concat(Board.PlayerSlotsCopy).Select(a => a.transform)).ToList();
            for (int i = 0; i < places.Count; i++)
            {
                CardInfo card = i < names.Count && names[i].Length > 0 ? CardManager.AllCardsCopy.CardByName(names[i]) : null;
                if (cards.Count == i)
                {
                    // The views show their cards to someone who looks along z
                    GameObject holder = new GameObject("Boss Card");
                    holder.transform.position = places[i].position + Vector3.up * CardHeight;
                    holder.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                    cards.Add((holder, new CardView(holder.transform, null)));
                }
                cards[i].Holder.SetActive(card != null);
                if (card != null)
                {
                    cards[i].View.Place(Vector3.zero, 1f, 1f);
                    cards[i].View.Show(card);
                }
            }
        }

        #region Sound

        /// <param name="document">Null to stop.</param>
        public void SetListening(bool listening, BossDocument document)
        {
            Listening = listening;
            if (document != null)
            {
                UpdateSounds(document);
            }
        }

        /// <summary>
        /// Goes on with the music of the phase, or silence.
        /// </summary>
        public void UpdateSounds(BossDocument document)
        {
            BossPhase look = document.GetLook();
            PlaySounds(Listening ? document.GetPath(look.music) : null, Listening ? document.GetPath(look.ambience) : null);
        }

        /// <param name="newMusic">A loop of the game or the path of a file. Null for silence.</param>
        public void PlaySounds(string newMusic, string newAmbience)
        {
            if (music != newMusic)
            {
                music = newMusic;
                Play(newMusic, MusicSource, 1f);
            }
            if (ambience != newAmbience)
            {
                ambience = newAmbience;
                Play(newAmbience, AmbienceSource, AmbienceVolume);
            }
        }

        private static void Play(string sound, int source, float volume)
        {
            string loop = BossLook.GetLoop(sound, null);
            if (loop == null)
            {
                AudioController.Instance.StopLoop(source);
                return;
            }
            AudioController.Instance.SetLoopAndPlay(loop, source);
            AudioController.Instance.SetLoopVolumeImmediate(volume, source);
        }

        #endregion

        public static void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation)
        {
            position = bookOpen ? CameraPosition + BookOffset : CameraPosition;
            rotation = Quaternion.Euler(CameraTilt, bookOpen ? BookTurn : 0f, 0f);
        }
    }
}
