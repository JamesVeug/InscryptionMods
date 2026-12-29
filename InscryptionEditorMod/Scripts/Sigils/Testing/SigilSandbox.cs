using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiskCardGame;
using InscryptionEditorMod.Editing;
using InscryptionEditorMod.Effects.Testing;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Sigils.Testing
{
    /// <summary>
    /// The panel next to a battle against nothing: a button for everything that can happen to the card with the sigil, and what the sigil did.
    /// </summary>
    internal class SigilSandbox : MonoBehaviour
    {
        private const float PanelPart = 0.29f;

        // For the height of a screen of 1080 lines
        private const int TextSize = 19;
        private const float ButtonHeight = 38f;
        private const float Margin = 14f;
        private const int Columns = 2;

        // More than any sigil needs for one cause
        private const int MaxTriggers = 100;

        // The game ends the battle at 5
        private const int MaxBalance = 5;

        private static readonly Color PanelColor = new Color(0.07f, 0.05f, 0.04f, 0.94f);

        private SandboxLog log;
        private SandboxCauses causes;
        private Coroutine running;
        private string title;

        private GUIStyle textStyle;
        private GUIStyle buttonStyle;
        private Texture2D background;
        private Vector2 scroll;
        private int shownLines;
        private bool hasMouse;

        public static SigilSandbox Instance { get; private set; }

        /// <summary>Something is still going on, or the game waits for the player to pick a slot.</summary>
        public bool Busy => running != null;

        /// <summary>The player's turn, in which the buttons work.</summary>
        public bool Ready => !Busy && Singleton<TurnManager>.Instance != null && Singleton<TurnManager>.Instance.IsPlayerMainPhase;

        public int LineCount => log.Count;

        /// <summary>Leshy has the card with the sigil.</summary>
        public bool OnLeshysSide
        {
            get => causes.OnLeshysSide;
            set => causes.OnLeshysSide = value;
        }

        public static void Begin(SigilDocument document)
        {
            Instance = new GameObject("Sigil Sandbox").AddComponent<SigilSandbox>();
            Instance.title = document.EnglishName;
            Instance.log = new SandboxLog(document);
            Instance.log.Start();
            Instance.causes = new SandboxCauses(SigilTestCard.Name, document.OtherCard, Instance.log);
        }

        public static void End()
        {
            if (Instance == null)
            {
                return;
            }
            Instance.log.Stop();
            Instance.gameObject.SetActive(false);
            Destroy(Instance.gameObject);
            Instance = null;
        }

        public List<string> GetLines(int since = 0) => log.GetLines(since);

        #region Making things happen

        public void Run(string id)
        {
            SandboxCause cause = causes.Find(id) ?? throw new ArgumentException($"There is no {id}. There are {string.Join(", ", SandboxCauses.Ids)}");
            if (Ready)
            {
                log.AddCause(cause.Label);
                running = StartCoroutine(RunSafely(cause));
            }
        }

        /// <summary>
        /// Runs it to its end. Unity stops at an exception in one of the parts without saying so, which would leave the buttons off.
        /// </summary>
        private IEnumerator RunSafely(SandboxCause cause)
        {
            int since = log.Count;
            int triggers = log.Triggers;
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
                    log.AddProblem($"It stopped: {e.Message}");
                    break;
                }

                if (log.Triggers - triggers > MaxTriggers)
                {
                    log.AddProblem("The sigil keeps setting itself off, so it was stopped. This would never end in a battle. Clear the table to go on");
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

            if (Mathf.Abs(Singleton<LifeManager>.Instance.Balance) >= MaxBalance)
            {
                SandboxCauses.Level();
                log.AddCause("The scale tipped over, so it was put back");
            }
            if (log.Count == since && cause.IsForSigil)
            {
                log.AddRemark("  The sigil did nothing");
            }
            running = null;
        }

        /// <summary>What is on the table, for agents.</summary>
        public Dictionary<string, object> Describe()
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

        private Rect Panel => new Rect(Screen.width * (1f - PanelPart), 0f, Screen.width * PanelPart, Screen.height);

        private void Update()
        {
            // Otherwise a click on a button also plays a card behind it
            Vector2 mouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            bool over = Application.isFocused && Panel.Contains(mouse);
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
            float scale = Screen.height / 1080f;
            MakeStyles(scale);

            Rect panel = Panel;
            GUI.DrawTexture(panel, background);
            float margin = Margin * scale;
            float width = panel.width - margin * 2f;
            float y = margin;

            GUI.Label(new Rect(panel.x + margin, y, width, 30f * scale), $"Sandbox: {title}", textStyle);
            y += 34f * scale;

            GUI.enabled = !Busy;
            if (GUI.Button(new Rect(panel.x + margin, y, width, ButtonHeight * scale), OnLeshysSide ? "The card is on Leshy's side" : "The card is on your side", buttonStyle))
            {
                OnLeshysSide = !OnLeshysSide;
            }
            y += (ButtonHeight + 10f) * scale;

            GUI.enabled = Ready;
            foreach (List<SandboxCause> group in causes.Groups)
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

            float height = log.Lines.Sum(GetHeight);
            if (shownLines != log.Count)
            {
                shownLines = log.Count;
                scroll.y = height;
            }

            scroll = GUI.BeginScrollView(rect, scroll, new Rect(0f, 0f, inside, height));
            float y = 0f;
            foreach (SandboxLine line in log.Lines)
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
