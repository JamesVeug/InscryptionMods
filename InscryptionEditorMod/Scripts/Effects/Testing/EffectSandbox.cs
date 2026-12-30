using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Editing;
using JLPlugin.Data;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Effects.Testing
{
    /// <summary>
    /// The panel next to a battle in which something with an effect is tried: a button for everything that can happen, and what the effect did.
    /// </summary>
    internal abstract class EffectSandbox : MonoBehaviour
    {
        // For the height of a screen of 1080 lines
        private const int TextSize = 19;
        private const float ButtonHeight = 38f;
        private const float Margin = 14f;
        private const int Columns = 2;

        // More than any effect needs for one cause
        private const int MaxTriggers = 100;

        // The game ends the battle at 5
        private const int MaxBalance = 5;

        // To see the scale move
        private const float ScaleTime = 0.6f;

        private static readonly Color PanelColor = new Color(0.07f, 0.05f, 0.04f, 0.94f);

        private EffectOwner owner;
        private Coroutine running;
        private string title;

        private GUIStyle textStyle;
        private GUIStyle buttonStyle;
        private Texture2D background;
        private Vector2 scroll;
        private int shownLines;
        private bool hasMouse;

        public static EffectSandbox Instance { get; private set; }

        protected SandboxLog Log { get; private set; }

        protected abstract IReadOnlyList<List<SandboxCause>> Groups { get; }

        /// <summary>Something is still going on, or the game waits for the player to pick a slot.</summary>
        public virtual bool Busy => running != null;

        /// <summary>The player's turn, in which the buttons work.</summary>
        public bool Ready => !Busy && Singleton<TurnManager>.Instance != null && Singleton<TurnManager>.Instance.IsPlayerMainPhase;

        public int LineCount => Log.Count;

        /// <summary>How much of the width of the screen the panel takes.</summary>
        protected virtual float PanelPart => 0.29f;

        protected virtual bool PanelOnLeft => false;

        /// <summary>Whether it is away for now, because the player needs what is behind it.</summary>
        protected virtual bool PanelHidden => false;

        /// <summary>What is tried can be on both sides of the table.</summary>
        public virtual bool HasSides => false;

        /// <summary>Leshy has the card with what is tried.</summary>
        public virtual bool OnLeshysSide { get; set; }

        /// <param name="behaviours">Of what is tried, as they are in the game.</param>
        protected static TSandbox Create<TSandbox>(EffectOwner owner, string title, List<AbilityBehaviourData> behaviours) where TSandbox : EffectSandbox
        {
            TSandbox sandbox = new GameObject("Editor Sandbox").AddComponent<TSandbox>();
            Instance = sandbox;
            sandbox.owner = owner;
            sandbox.title = title;
            sandbox.Log = new SandboxLog(owner, behaviours);
            sandbox.Log.Start();
            return sandbox;
        }

        public static void End()
        {
            if (Instance == null)
            {
                return;
            }
            Instance.Log.Stop();
            Instance.gameObject.SetActive(false);
            Destroy(Instance.gameObject);
            Instance = null;
        }

        public List<string> GetLines(int since = 0) => Log.GetLines(since);

        #region Making things happen

        public void Run(string id)
        {
            List<SandboxCause> causes = Groups.SelectMany(a => a).ToList();
            SandboxCause cause = causes.Find(a => string.Equals(a.Id, id, StringComparison.OrdinalIgnoreCase)) ?? throw new ArgumentException($"There is no {id}. There are {string.Join(", ", causes.Select(a => a.Id))}");
            if (Ready)
            {
                Log.AddCause(cause.Label);
                running = StartCoroutine(RunSafely(cause));
            }
        }

        /// <summary>
        /// Runs it to its end. Unity stops at an exception in one of the parts without saying so, which would leave the buttons off.
        /// </summary>
        private IEnumerator RunSafely(SandboxCause cause)
        {
            int since = Log.Count;
            int triggers = Log.Triggers;
            View view = Singleton<ViewManager>.Instance.CurrentView;
            Stack<IEnumerator> parts = new Stack<IEnumerator>();
            parts.Push(cause.Run());
            while (parts.Count > 0)
            {
                object current;
                try
                {
                    if (!parts.Peek().MoveNext())
                    {
                        parts.Pop();
                        continue;
                    }
                    current = parts.Peek().Current;
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError(e);
                    Log.AddProblem($"It stopped: {e.Message}");
                    break;
                }

                if (Log.Triggers - triggers > MaxTriggers)
                {
                    Log.AddProblem($"The {owner.Noun} keeps setting itself off, so it was stopped. This would never end in a battle. Clear the table to go on");
                    break;
                }

                if (current is IEnumerator nested && !(current is CustomYieldInstruction))
                {
                    parts.Push(nested);
                }
                else
                {
                    yield return current;
                }
            }

            KeepBattleGoing();
            if (Log.Count == since && cause.IsForEffect)
            {
                Log.AddRemark($"  The {owner.Noun} did nothing");
            }
            yield return ReturnView(view);
            running = null;
        }

        /// <summary>
        /// The game goes back to the cards at the end of a turn. A single attack would leave the player locked at the scale, where no card can be seen.
        /// </summary>
        /// <param name="before">Where the player was looking. Anything there that is not a card, like the pack, is their own choice.</param>
        private static IEnumerator ReturnView(View before)
        {
            ViewManager views = Singleton<ViewManager>.Instance;
            views.Controller.LockState = ViewLockState.Unlocked;
            if (views.CurrentView != before && !views.Controller.CurrentControlModeAllowsView(views.CurrentView))
            {
                yield return new WaitForSeconds(ScaleTime);
                views.SwitchToView(Singleton<BoardManager>.Instance.DefaultView);
            }
        }

        protected void KeepBattleGoing()
        {
            if (Mathf.Abs(Singleton<LifeManager>.Instance.Balance) >= MaxBalance)
            {
                SandboxTable.Level();
                Log.AddCause("The scale tipped over, so it was put back");
            }
        }

        /// <summary>What is on the table, for agents.</summary>
        public virtual Dictionary<string, object> Describe()
        {
            List<object> cards = new List<object>();
            foreach (CardSlot slot in Singleton<BoardManager>.Instance.AllSlotsCopy.Where(a => a.Card != null))
            {
                cards.Add(new Dictionary<string, object>
                {
                    ["card"] = GameLists.GetCardName(slot.Card.Info),
                    ["side"] = slot.IsPlayerSlot ? "player" : "leshy",
                    ["slot"] = slot.Index,
                    ["power"] = slot.Card.Attack,
                    ["health"] = slot.Card.Health
                });
            }
            return new Dictionary<string, object>
            {
                ["board"] = cards,
                ["hand"] = Singleton<PlayerHand>.Instance.CardsInHand.Select(a => GameLists.GetCardName(a.Info)).ToList(),
                ["scale"] = Singleton<LifeManager>.Instance.Balance,
                ["bones"] = Singleton<ResourcesManager>.Instance.PlayerBones,
                ["energy"] = Singleton<ResourcesManager>.Instance.PlayerEnergy,
                ["busy"] = Busy
            };
        }

        #endregion

        #region The panel

        private Rect Panel => new Rect(PanelOnLeft ? 0f : Screen.width * (1f - PanelPart), 0f, Screen.width * PanelPart, Screen.height);

        protected virtual void Update()
        {
            // Otherwise a click on a button also plays a card behind it
            Vector2 mouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            bool over = Application.isFocused && !PanelHidden && Panel.Contains(mouse);
            if (over != hasMouse)
            {
                hasMouse = over;
                Singleton<InteractionCursor>.Instance.InteractionDisabled = over;
            }
        }

        private void OnDestroy()
        {
            Object.Destroy(background);
        }

        private void OnGUI()
        {
            if (PanelHidden)
            {
                return;
            }

            float scale = Screen.height / 1080f;
            MakeStyles(scale);

            Rect panel = Panel;
            GUI.DrawTexture(panel, background);
            float margin = Margin * scale;
            float width = panel.width - margin * 2f;
            float y = margin;

            GUI.Label(new Rect(panel.x + margin, y, width, 30f * scale), $"Sandbox: {title}", textStyle);
            y += 34f * scale;

            if (HasSides)
            {
                GUI.enabled = !Busy;
                if (GUI.Button(new Rect(panel.x + margin, y, width, ButtonHeight * scale), OnLeshysSide ? "The card is on Leshy's side" : "The card is on your side", buttonStyle))
                {
                    OnLeshysSide = !OnLeshysSide;
                }
                y += (ButtonHeight + 10f) * scale;
            }

            GUI.enabled = Ready;
            foreach (List<SandboxCause> group in Groups)
            {
                float gap = 6f * scale;
                float buttonWidth = (width - gap * (Columns - 1)) / Columns;
                for (int i = 0; i < group.Count; i++)
                {
                    Rect rect = new Rect(panel.x + margin + i % Columns * (buttonWidth + gap), y + i / Columns * (ButtonHeight * scale + gap), buttonWidth, ButtonHeight * scale);
                    if (GUI.Button(rect, group[i].Label, buttonStyle))
                    {
                        Run(group[i].Id);
                    }
                }
                y += Mathf.Ceil(group.Count / (float)Columns) * (ButtonHeight * scale + gap) + 8f * scale;
            }
            GUI.enabled = true;

            DrawLog(new Rect(panel.x + margin, y, width, panel.height - y - margin), scale);
        }

        private void DrawLog(Rect rect, float scale)
        {
            float inside = rect.width - 20f * scale;
            GUIContent content = new GUIContent();
            float GetHeight(SandboxLine line)
            {
                content.text = line.Text;
                return textStyle.CalcHeight(content, inside);
            }

            float height = Log.Lines.Sum(GetHeight);
            if (shownLines != Log.Count)
            {
                shownLines = Log.Count;
                scroll.y = height;
            }

            scroll = GUI.BeginScrollView(rect, scroll, new Rect(0f, 0f, inside, height));
            float y = 0f;
            foreach (SandboxLine line in Log.Lines)
            {
                float lineHeight = GetHeight(line);
                textStyle.normal.textColor = line.Color;
                GUI.Label(new Rect(0f, y, inside, lineHeight), line.Text, textStyle);
                y += lineHeight;
            }
            textStyle.normal.textColor = Color.white;
            GUI.EndScrollView();
        }

        private void MakeStyles(float scale)
        {
            if (background == null)
            {
                background = new Texture2D(1, 1);
                background.SetPixel(0, 0, PanelColor);
                background.Apply();
            }
            textStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true, padding = new RectOffset(0, 0, 1, 1), margin = new RectOffset() };
            buttonStyle ??= new GUIStyle(GUI.skin.button);
            textStyle.normal.textColor = Color.white;
            textStyle.fontSize = buttonStyle.fontSize = Mathf.RoundToInt(TextSize * scale);
        }

        #endregion
    }
}
