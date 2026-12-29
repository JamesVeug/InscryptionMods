using DiskCardGame;
using InscryptionEditorMod.Cards;
using InscryptionEditorMod.Effects;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InscryptionEditorMod.Items
{
    /// <summary>
    /// The item with its model, as it stands in the pack, and its page of the rulebook.
    /// </summary>
    internal class ItemTable
    {
        private const float PageScale = 0.93f;

        // Where the game has the text and the icon on its page. The rest of the page is empty
        private static readonly Rect UsedPart = new Rect(-4.1f, 0.75f, 8.2f, 2.5f);

        private static readonly Vector3 PagePosition = new Vector3(-4.1f, -3.95f, CardStage.Distance);

        // Above the page, and between the picture and the book while that is drawn
        private static readonly Vector3 ModelPosition = new Vector3(-4.1f, -0.6f, CardStage.Distance);
        private static readonly Vector3 DrawingPosition = new Vector3(-1.95f, -1.4f, CardStage.Distance);
        private const float ModelScale = 1.9f;
        private const float DrawingScale = 1.5f;

        // Has the even light of the cards. The rest of the table only has the orange lamp
        private const string LitLayer = "CardRenderPlane";

        // In a battle the pack has more light than the cards have here
        private const float ExtraLight = 0.5f;

        // The player looks at the pack from a little above
        private const float ViewAngle = -16f;

        private readonly CardStage stage = new CardStage();

        private RulebookView page;
        private Transform holder;
        private bool drawing;

        public void Create()
        {
            stage.Create();
            CardStage.SetLampShown(false);
            page = new RulebookView(stage.Root, PagePosition, PageScale, UsedPart);
            holder = new GameObject("Item").transform;
            holder.SetParent(stage.Root, false);
            holder.localRotation = Quaternion.Euler(ViewAngle, 0f, 0f);
            Light light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(stage.Root, false);
            light.type = LightType.Directional;
            light.cullingMask = LayerMask.GetMask(LitLayer);
            light.intensity = ExtraLight;
            Place();
        }

        public void Clear() => stage.Clear();

        /// <param name="nowDrawing">The icon is being drawn where the item is, so that goes next to it.</param>
        public void Arrange(bool nowDrawing)
        {
            if (drawing != nowDrawing)
            {
                drawing = nowDrawing;
                Place();
            }
        }

        private void Place()
        {
            holder.localPosition = drawing ? DrawingPosition : ModelPosition;
            holder.localScale = Vector3.one * (drawing ? DrawingScale : ModelScale);
            page.Shown = !drawing;
        }

        /// <param name="item">Null if the game can't load it now.</param>
        public void Show(ConsumableItemData item)
        {
            foreach (Transform old in holder)
            {
                old.gameObject.SetActive(false);
                Object.Destroy(old.gameObject);
            }
            if (item == null)
            {
                page.Clear();
                return;
            }

            // The game and the API only make items in a slot
            ItemSlot slot = new GameObject("Slot").AddComponent<ItemSlot>();
            slot.transform.SetParent(holder, false);
            slot.CreateItem(item, true);

            // What it does when it is loaded is not for here
            slot.Item.enabled = false;
            foreach (Transform part in slot.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = LayerMask.NameToLayer(LitLayer);
            }
            page.Show(PageRangeType.Items, item.name);
        }
    }
}
