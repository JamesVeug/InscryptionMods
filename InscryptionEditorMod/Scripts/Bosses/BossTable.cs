using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionAPI.Card;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Drawing;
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
        internal static readonly Vector3 CameraPosition = new Vector3(0f, 7.65f, -6.86f);
        private const float CameraTilt = 14f;
        private static readonly Vector3 BookOffset = new Vector3(1.3f, 0.4f, -1.7f);
        private const float BookTurn = 17f;

        // For the page with the props
        private static readonly Vector3 PropsPosition = new Vector3(3f, 8.5f, -15f);
        private const float PropsMiddle = 2.5f;

        /// <summary>The space next to the book is too small for all of the table, so the camera goes along with a prop, but less far.</summary>
        private const float PropsFollow = 0.6f;

        /// <summary>Above the board, so a card does not lie in it.</summary>
        private const float CardHeight = 0.03f;

        /// <summary>How much of the space behind the board the player sees in a battle.</summary>
        public const float VisibleWidth = 22f;
        public const float VisibleHeight = 5.5f;

        /// <summary>How long the table stays without the props before they come back.</summary>
        private const float PropsPause = 0.4f;

        private readonly List<(GameObject Holder, CardView View)> cards = new List<(GameObject, CardView)>();

        private BossDocument document;
        private BossPhase shown;
        private BossSkull skull;
        private GameObject scenery;

        private readonly List<ShownProp> props = new List<ShownProp>();

        /// <summary>When the props come in again, while they are away to show that.</summary>
        private float? propsReturn;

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
            StopListening();
            if (shown != null)
            {
                BossLook.Reset(shown);
                shown = null;
            }
            Singleton<ExplorableAreaManager>.Instance.HangingLight.transform.rotation = lampRotation;
            SetMask(null);
            Object.Destroy(scenery);
            ShowProps(new List<BossProp>());
            propsReturn = null;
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

        public void Show(BossDocument newDocument)
        {
            document = newDocument;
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
                Remove(scenery);
                scenery = look.scenery != null && BossLook.HasScenery(look.scenery) ? Object.Instantiate(ResourceBank.Get<GameObject>(SceneryFolder + look.scenery)) : null;
            }
            ShowProps(look.props);
            shown = look;
        }

        /// <summary>
        /// Takes it away at once. It is only destroyed at the end of the frame, and until then a camera can still see it.
        /// </summary>
        private static void Remove(GameObject gameObject)
        {
            if (gameObject != null)
            {
                gameObject.SetActive(false);
                Object.Destroy(gameObject);
            }
        }

        #region Props

        /// <summary>
        /// A prop that is on the table, and what it was made from to notice when that is different.
        /// </summary>
        private class ShownProp
        {
            public BossProp Values;
            public EditorPicture Picture;

            /// <summary>Null while it is away.</summary>
            public BossPropModel Model;
        }

        /// <summary>
        /// Makes only those again that have changed, because this is also for every step of a slider.
        /// </summary>
        private void ShowProps(List<BossProp> newProps)
        {
            for (int i = props.Count - 1; i >= newProps.Count; i--)
            {
                Remove(props[i]);
                props.RemoveAt(i);
            }
            for (int i = 0; i < newProps.Count; i++)
            {
                EditorPicture picture = document.GetPicture(newProps[i].image);
                if (i == props.Count)
                {
                    props.Add(new ShownProp());
                }
                else if (picture == props[i].Picture && newProps[i].IsSame(props[i].Values))
                {
                    continue;
                }

                // The document changes its own ones
                Remove(props[i]);
                props[i].Values = BossDocument.Copy(newProps[i]);
                props[i].Picture = picture;
                props[i].Model = picture == null || propsReturn != null ? null : BossPropModel.Create(picture.Texture, props[i].Values, i);
            }
        }

        private static void Remove(ShownProp prop)
        {
            if (prop.Model != null)
            {
                Remove(prop.Model.gameObject);
                prop.Model = null;
            }
        }

        /// <summary>
        /// Lets the props go away as at the end of a fight, and come in again as at the start.
        /// </summary>
        public void PlayProps()
        {
            foreach (ShownProp prop in props.Where(a => a.Model != null))
            {
                prop.Model.Leave();
                prop.Model = null;
                propsReturn = Time.time + BossPropModel.LeaveTime + PropsPause;
            }
        }

        public void Update()
        {
            if (Time.time >= propsReturn)
            {
                propsReturn = null;
                for (int i = 0; i < props.Count; i++)
                {
                    props[i].Model = props[i].Picture == null ? null : BossPropModel.Create(props[i].Picture.Texture, props[i].Values, i);
                }
                BossPropModel.Enter(props.Select(a => a.Model).Where(a => a != null).ToList());
            }
        }

        #endregion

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

        public void SetListening(bool listening, BossDocument document)
        {
            Listening = listening;
            UpdateSounds(document);
        }

        /// <summary>
        /// Needs no document, because another menu can be open already when a page is closed.
        /// </summary>
        public void StopListening()
        {
            Listening = false;
            PlaySounds(null, null);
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

        #region Camera

        public static void GetCamera(bool bookOpen, out Vector3 position, out Quaternion rotation)
        {
            position = bookOpen ? CameraPosition + BookOffset : CameraPosition;
            rotation = Quaternion.Euler(CameraTilt, bookOpen ? BookTurn : 0f, 0f);
        }

        /// <summary>
        /// Further back, to have everything that stands around the table next to the book.
        /// </summary>
        /// <param name="side">How far to the right the prop is that has to be seen best. 0 is the middle.</param>
        /// <param name="place">As for <see cref="GetDrawCamera"/>, for the middle of the props.</param>
        public static void GetPropsCamera(float side, Vector2 place, out Vector3 position, out Quaternion rotation)
        {
            position = PropsPosition;
            rotation = LookAt(BossPropModel.Origin + new Vector3(side * PropsFollow, PropsMiddle, 0f) - position, place);
        }

        /// <summary>
        /// Looks at one prop, so it is seen in the space that is left below the sheet it is drawn on.
        /// </summary>
        /// <param name="prop">Null for one that is not there yet.</param>
        /// <param name="place">Where the middle of it comes, from -1 to 1. 0,0 is the middle of the screen.</param>
        public static void GetDrawCamera(BossProp prop, Vector2 place, out Vector3 position, out Quaternion rotation)
        {
            position = CameraPosition;
            Vector3 middle = prop == null ? Vector3.up * BossProp.DefaultHeight * 0.5f
                : prop.position + Quaternion.Euler(prop.rotation) * Vector3.up * (prop.height ?? BossProp.DefaultHeight) * 0.5f;
            rotation = LookAt(BossPropModel.Origin + middle - position, place);
        }

        /// <summary>
        /// Where a point next to the book is on the screen, from -1 to 1.
        /// </summary>
        /// <param name="height">That of the screen, in the units of the point.</param>
        public static Vector2 GetPlace(Vector2 point, float height) => new Vector2(point.x * 2f / (height * Camera.main.aspect) - 1f, 1f - point.y * 2f / height);

        /// <param name="place">Where on the screen it is then.</param>
        private static Quaternion LookAt(Vector3 direction, Vector2 place)
        {
            Camera camera = Camera.main;
            float top = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float turn = Mathf.Atan2(direction.x, direction.z) - Mathf.Atan(place.x * top * camera.aspect);
            float tilt = Mathf.Atan(place.y * top) - Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude);
            return Quaternion.Euler(tilt * Mathf.Rad2Deg, turn * Mathf.Rad2Deg, 0f);
        }

        #endregion
    }
}
