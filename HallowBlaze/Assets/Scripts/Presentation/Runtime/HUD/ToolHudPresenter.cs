using System;
using System.Collections.Generic;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HallowBlaze.Presentation.Runtime
{
    /// <summary>Bottom hotbar with two generic equipment slots between two quick pockets; it owns only transient UI.</summary>
    public sealed class ToolHudPresenter : IDisposable
    {
        /// <summary>Small top margin; equipment now lives in its reserved bottom band.</summary>
        public const float ReservedHeight = 8f;
        /// <summary>Bottom viewport height reserved for pocket/equipment cells independently of the resource band.</summary>
        public const float HotbarHeight = 68f;
        private readonly RunState run;
        private readonly IReadOnlyDictionary<string, ToolDefinition> catalog;
        private readonly Text[] values = new Text[RunState.ToolSlotCount];
        private readonly RectTransform[] cells = new RectTransform[RunState.ToolSlotCount];
        private readonly Button[] pockets = new Button[2];
        private readonly Text[] pocketValues = new Text[2];
        private Button backpack;
        private Text costLabel;
        private QuickPocketPresenter quick;
        private Func<bool> inputAllowed;
        private Action openBackpack;
        private bool disposed;

        /// <summary>Builds a transient display of the supplied run, with no default equipment or resource mutations.</summary>
        /// <param name="run">Borrowed authoritative equipment owner.</param>
        /// <param name="parent">Borrowed lifecycle owner; hiding it hides the HUD during setup and route selection.</param>
        /// <param name="size">Viewport pixel dimensions used for responsive placement.</param>
        /// <param name="catalog">Optional immutable catalog; null loads authored placeholders.</param>
        public ToolHudPresenter(RunState run, Transform parent, Vector2 size,
            IReadOnlyDictionary<string, ToolDefinition> catalog = null)
        {
            this.run = run ?? throw new ArgumentNullException(nameof(run));
            this.catalog = catalog ?? ToolContentCatalog.Load();
            Root = new GameObject("Tool equipment HUD", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)) { hideFlags = HideFlags.DontSave };
            Root.transform.SetParent(parent, false);
            Canvas canvas = Root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 79;
            for (int index = 0; index < RunState.ToolSlotCount; index++)
            {
                var cell = new GameObject("Generic tool slot " + (index + 1), typeof(RectTransform), typeof(Image));
                cell.transform.SetParent(Root.transform, false);
                cells[index] = (RectTransform)cell.transform;
                cells[index].anchorMin = cells[index].anchorMax = new Vector2(0.5f, 0f);
                cells[index].pivot = new Vector2(0.5f, 0f);
                Image background = cell.GetComponent<Image>();
                background.color = new Color32(32, 38, 36, 245);
                background.raycastTarget = false;
                CreateText("Slot name", cell.transform, "Tool " + (index + 1), 11,
                    new Vector2(8, -4), new Vector2(120, 16));
                values[index] = CreateText("Equipment value", cell.transform, "", 16,
                    new Vector2(8, -22), new Vector2(120, 26));
            }
            for (int index = 0; index < 2; index++)
            {
                int pocketIndex = index;
                var owner = new GameObject(index == 0 ? "Left pocket" : "Right pocket", typeof(RectTransform), typeof(Image), typeof(PointerHotbarButton));
                owner.transform.SetParent(Root.transform, false);
                var rect = (RectTransform)owner.transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0);
                pockets[index] = owner.GetComponent<Button>(); pockets[index].image.color = new Color32(32, 38, 36, 245);
                pockets[index].navigation = new Navigation { mode = Navigation.Mode.None };
                pockets[index].onClick.AddListener(() => SelectPocket(pocketIndex));
                CreateText("Pocket name", owner.transform, index == 0 ? "1  Left" : "2  Right", 11, new Vector2(6, -4), new Vector2(120, 16));
                pocketValues[index] = CreateText("Pocket value", owner.transform, "Empty", 14, new Vector2(6, -22), new Vector2(120, 28));
            }
            var bag = new GameObject("Backpack B", typeof(RectTransform), typeof(Image), typeof(PointerHotbarButton)); bag.transform.SetParent(Root.transform, false);
            var bagRect = (RectTransform)bag.transform; bagRect.anchorMin = bagRect.anchorMax = bagRect.pivot = new Vector2(0.5f, 0);
            backpack = bag.GetComponent<Button>(); backpack.image.color = new Color32(62, 88, 74, 255);
            backpack.navigation = new Navigation { mode = Navigation.Mode.None };
            backpack.onClick.AddListener(() => { if (inputAllowed?.Invoke() == true) openBackpack?.Invoke(); });
            CreateText("Backpack label", bag.transform, "B", 18, new Vector2(3, -3), new Vector2(30, 48)).alignment = TextAnchor.MiddleCenter;
            costLabel = CreateText("Next action cost", Root.transform, "", 11, Vector2.zero, new Vector2(280, 12));
            costLabel.rectTransform.anchorMin = costLabel.rectTransform.anchorMax = new Vector2(0.5f, 0);
            costLabel.alignment = TextAnchor.MiddleCenter;
            Resize(size);
            Refresh();
        }

        private sealed class PointerHotbarButton : Button
        {
            /// <summary>Ignores native menu Submit; walking keyboard input belongs exclusively to B/1/2 and gameplay commands.</summary>
            public override void OnSubmit(BaseEventData eventData) => eventData.Use();
        }

        /// <summary>Gets the owned transient canvas; disabling it cannot mutate the run.</summary>
        public GameObject Root { get; }
        /// <summary>Gets whether the display has permanently released its UI lifetime.</summary>
        public bool IsDisposed => disposed;
        /// <summary>Gets the visible label for one generic slot, for accessible read-only inspection.</summary>
        public string GetSlotText(int index) => values[index].text.Replace("\n", "  ");
        /// <summary>Binds pocket and bag commands to existing presentation owners; the HUD never commits domain state.</summary>
        public void BindInventory(QuickPocketPresenter quick, Action openBackpack, Func<bool> inputAllowed)
        { this.quick = quick; this.openBackpack = openBackpack; this.inputAllowed = inputAllowed; Refresh(); }
        /// <summary>Gets the current exact pocket display, including a non-color selection marker.</summary>
        public string GetPocketText(int index) => pocketValues[index].text;

        private void SelectPocket(int index)
        {
            if (quick == null || inputAllowed?.Invoke() != true) return;
            string id = index == 0 ? InventoryLayoutEntry.LeftPocket : InventoryLayoutEntry.RightPocket;
            if (quick.Selection?.Item.PocketId == id) quick.ClearSelection();
            else quick.TrySelect(id);
            Refresh();
        }

        /// <summary>Re-reads authoritative equipment without applying deltas, refilling charges or changing instance identity.</summary>
        public void Refresh()
        {
            if (disposed) return;
            for (int index = 0; index < RunState.ToolSlotCount; index++)
            {
                ToolSlotState slot = run.ToolSlots[index];
                ToolDefinition definition = null;
                if (!slot.IsEmpty) catalog.TryGetValue(slot.ToolId, out definition);
                bool reusable = definition != null && definition.IsReusable;
                string next = slot.IsEmpty ? "Empty" : (definition?.DisplayName ?? "Unknown tool") +
                    (reusable ? "" : "\n" + slot.RemainingUses);
                if (values[index].text != next) values[index].text = next;
                values[index].color = slot.IsEmpty ? new Color32(190, 196, 192, 255) :
                    !reusable && slot.RemainingUses == 0 ? new Color32(255, 198, 93, 255) : Color.white;
            }
            for (int index = 0; index < 2; index++)
            {
                ItemInstanceState item = run.Inventory.GetPocketItem(index == 0 ? InventoryContainer.LeftPocket : InventoryContainer.RightPocket);
                bool selected = quick?.Selection?.Item.PocketId == (index == 0 ? InventoryLayoutEntry.LeftPocket : InventoryLayoutEntry.RightPocket);
                pocketValues[index].text = (selected ? "> " : "") + InventoryScreenPresenter.ItemName(item?.DefinitionId);
                if (item?.DefinitionId == StoneItemContent.DefinitionId) pocketValues[index].text += " " + item.Quantity + "/5";
                pocketValues[index].fontStyle = selected ? FontStyle.Bold : FontStyle.Normal;
                pockets[index].interactable = item != null && quick != null && inputAllowed?.Invoke() == true;
            }
            backpack.interactable = inputAllowed?.Invoke() == true;
            var preview = new InventoryUiModel(run, new HallowBlaze.Core.Turns.Resolution.ActionCostPolicy()).PreviewQuick(quick?.Selection);
            costLabel.text = preview.WouldStarve ? "WARNING: next action reaches 0 satiety" : "Next action: -" + preview.Cost + " satiety";
        }

        /// <summary>Places Left, Tool 1, Tool 2, Right in a bottom band without overlapping resource or board space.</summary>
        /// <param name="size">Finite viewport dimensions, at least 320 by 480 pixels.</param>
        public void Resize(Vector2 size)
        {
            if (disposed) return;
            if (!float.IsFinite(size.x) || !float.IsFinite(size.y) || size.x < 320 || size.y < 480)
                throw new ArgumentException("Tool HUD requires a viewport of at least 320 by 480.", nameof(size));
            float total = Mathf.Min(660f, size.x - 16f);
            float width = (total - 60f) / 4f;
            Bounds = new Rect((size.x - total) / 2f, 8f, total, 68f);
            for (int index = 0; index < cells.Length; index++)
            {
                cells[index].sizeDelta = new Vector2(width, 56f);
                cells[index].anchoredPosition = new Vector2(-total / 2 + width / 2 + (index + 1) * (width + 6), 8f);
                foreach (Text label in cells[index].GetComponentsInChildren<Text>())
                    label.rectTransform.sizeDelta = new Vector2(width - 10f, label.rectTransform.sizeDelta.y);
                var pocket = (RectTransform)pockets[index].transform; pocket.sizeDelta = new Vector2(width, 56);
                pocket.anchoredPosition = new Vector2(-total / 2 + width / 2 + (index == 0 ? 0 : 3) * (width + 6), 8);
                foreach (Text label in pocket.GetComponentsInChildren<Text>())
                    label.rectTransform.sizeDelta = new Vector2(width - 12, label.rectTransform.sizeDelta.y);
            }
            var bag = (RectTransform)backpack.transform; bag.sizeDelta = new Vector2(36, 56);
            bag.anchoredPosition = new Vector2(total / 2 - 18, 8);
            costLabel.rectTransform.anchoredPosition = new Vector2(-total / 2, 76);
            costLabel.rectTransform.sizeDelta = new Vector2(total, 12);
        }

        /// <summary>Gets the occupied bottom-band rectangle in bottom-left viewport pixels.</summary>
        public Rect Bounds { get; private set; }

        /// <summary>Hides and releases only owned UI; borrowed run and definitions remain unchanged.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Root.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(Root);
            else UnityEngine.Object.DestroyImmediate(Root);
        }

        private static Text CreateText(string name, Transform parent, string value, int fontSize, Vector2 offset, Vector2 size)
        {
            var instance = new GameObject(name, typeof(RectTransform), typeof(Text));
            instance.transform.SetParent(parent, false);
            Text text = instance.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 11;
            text.resizeTextMaxSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            text.text = value;
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0, 1);
            text.rectTransform.pivot = new Vector2(0, 1);
            text.rectTransform.anchoredPosition = offset;
            text.rectTransform.sizeDelta = size;
            return text;
        }
    }
}