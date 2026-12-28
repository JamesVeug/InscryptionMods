using System.Collections;
using System.Linq;
using DiskCardGame;
using UnityEngine;

namespace InscryptionEditorMod.Testing
{
    /// <summary>
    /// Runs next to a test battle: gives what the card costs and ends the battle at a key.
    /// </summary>
    internal class TestRunner : MonoBehaviour
    {
        public const KeyCode StopKey = KeyCode.F8;

        private GUIStyle style;

        public string CardName;

        /// <summary>The card whose cost the player gets, or null.</summary>
        public CardInfo Cost;

        private IEnumerator Start()
        {
            yield return new WaitUntil(() => Singleton<TurnManager>.Instance.IsPlayerMainPhase);
            if (Cost == null)
            {
                yield break;
            }

            ResourcesManager resources = Singleton<ResourcesManager>.Instance;
            if (Cost.BonesCost > 0)
            {
                yield return resources.AddBones(Cost.BonesCost);
            }
            if (Cost.EnergyCost > resources.PlayerEnergy)
            {
                yield return resources.AddMaxEnergy(Cost.EnergyCost - resources.PlayerMaxEnergy);
                yield return resources.AddEnergy(Cost.EnergyCost - resources.PlayerEnergy);
            }
            foreach (GemType gem in Cost.GemsCost.Distinct())
            {
                yield return resources.AddGem(gem);
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(StopKey))
            {
                TestBench.Stop();
            }
        }

        private void OnGUI()
        {
            float scale = Screen.height / 1080f;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter };
            style.fontSize = Mathf.RoundToInt(26f * scale);

            // Drawn twice, so it can be read on anything
            string text = $"Trying {CardName}    {StopKey}: back to the editor";
            Rect rect = new Rect(0f, 14f * scale, Screen.width, 50f * scale);
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
            style.normal.textColor = new Color(1f, 0.85f, 0.6f);
            GUI.Label(rect, text, style);
        }
    }
}
