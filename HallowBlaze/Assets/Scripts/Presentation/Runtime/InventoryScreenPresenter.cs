using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HallowBlaze.Presentation.Runtime
{
    /// <summary>PC bag and pickup view. All edits are draft proposals; the existing presenters own command submission.</summary>
    [DefaultExecutionOrder(-90)]
    public sealed class InventoryScreenPresenter : MonoBehaviour, IDisposable
    {
        private static readonly Color Background = new Color32(25, 31, 29, 255);
        private static readonly Color CellColor = new Color32(48, 57, 53, 255);
        private static readonly Color SelectedColor = new Color32(205, 167, 78, 255);
        private static readonly Color ErrorColor = new Color32(241, 137, 118, 255);
        private BoardRuntime runtime;
        private BoardEventPresenter presenter;
        private Func<bool> inputAllowed;
        private Func<string, Sprite> spriteFor;
        private RectTransform panel, content, grid, ghost;
        private GameObject bagActions, pickupActions;
        private Text title, summary, details, feedback, starvationWarning, storeTarget, actionCount, finishLabel;
        private Button use, discard, clear, confirmDiscard, keep, finish, store, useGround, split, merge;
        private RectTransform pileControls;
        private Slider pileQuantity;
        private Text pileQuantityLabel;
        private bool splitting, merging;
        private readonly List<Button> cells = new List<Button>();
        private readonly List<GameObject> itemViews = new List<GameObject>();
        private readonly List<Text> slotLabels = new List<Text>();
        private KeyboardMenuFocus focus;
        private InventoryState renderedInventory;
        private string selected, pendingDiscard, error, renderedSelection, placementHint;
        private Vector2 viewport;
        private float cellSize, gridSize;
        private bool disposed, pickupMode, wasOpen, refreshing;
        private PresentationInputBlock closingInput;
        private int observedRevision = -1;

        /// <summary>Gets the transient canvas; hiding it never cancels or commits a bag session.</summary>
        public GameObject Root { get; private set; }
        /// <summary>Gets whether the modal view is currently visible.</summary>
        public bool IsOpen => panel != null && panel.gameObject.activeInHierarchy;
        /// <summary>Gets the exact selected carried identity, not a definition or Unity object identifier.</summary>
        public string SelectedInstanceId => selected;
        /// <summary>Gets current error/confirmation feedback and the independently visible starvation warning.</summary>
        public string FeedbackText => (feedback != null ? feedback.text : error) +
            (starvationWarning != null && starvationWarning.isActiveAndEnabled ? "\n" + starvationWarning.text : string.Empty);
        /// <summary>Gets whether permanent discard still awaits explicit confirmation.</summary>
        public bool IsDiscardPending => pendingDiscard != null;
        /// <summary>Gets the visible turn/cost command, including no-op Finish.</summary>
        public Button FinishButton => finish;

        /// <summary>Borrows one board, its existing bag/pickup/quick owners and optional existing sprite lookup.</summary>
        public void Bind(BoardRuntime runtime, BoardEventPresenter presenter, Func<bool> inputAllowed = null,
            Func<string, Sprite> spriteFor = null)
        {
            if (this.runtime != null || disposed) throw new InvalidOperationException("Inventory view belongs to one board.");
            this.runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            this.presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
            this.inputAllowed = inputAllowed;
            this.spriteFor = spriteFor;
            Build();
            Resize(new Vector2(Screen.width, Screen.height));
            Refresh();
        }

        /// <summary>Opens an idle bag session for free, clearing a pending quick modifier; only Finish may leave normally.</summary>
        public bool TryOpen()
        {
            if (!CanUse() || !presenter.InventoryDisplay.TryOpen()) return false;
            presenter.QuickDisplay.ForgetSelection();
            selected = pendingDiscard = error = null;
            splitting = merging = false;
            Refresh();
            return true;
        }

        /// <summary>Handles B/1/2 in walking mode; Escape in a bag does not grant a free close or open pause.</summary>
        public bool HandleKey(KeyCode key)
        {
            if (!CanUse()) return false;
            if (presenter.InventoryDisplay.IsOpen)
            {
                if (key != PcInputBindings.Cancel) return key == PcInputBindings.Backpack;
                if (pendingDiscard != null) { pendingDiscard = null; error = null; }
                else error = "Finish required: 1 turn";
                Refresh();
                return true;
            }
            if (key == PcInputBindings.Backpack) return TryOpen();
            string pocket = key == PcInputBindings.LeftPocket ? InventoryLayoutEntry.LeftPocket :
                key == PcInputBindings.RightPocket ? InventoryLayoutEntry.RightPocket : null;
            if (pocket == null) return false;
            return presenter.QuickDisplay.Selection?.Item.PocketId == pocket
                ? presenter.QuickDisplay.ClearSelection() : presenter.QuickDisplay.TrySelect(pocket);
        }

        /// <summary>Selects an existing item or proposes its exact target anchor; occupied/invalid targets never repack other items.</summary>
        public bool ChooseCell(InventoryContainer container, int column = 0, int row = 0)
        {
            if (!CanEdit() || pendingDiscard != null) return false;
            pickupMode = presenter.PickupDisplay.IsOpen;
            if (pickupMode)
            {
                bool accepted = presenter.PickupDisplay.SelectPlacement(ContainerId(container), column, row);
                error = accepted ? null : "Invalid placement";
                PreviewPlacement(container, column, row);
                Refresh();
                return accepted;
            }
            InventoryState inventory = presenter.InventoryDisplay.Draft.Layout;
            ItemInstanceState item = container == InventoryContainer.MainGrid ? inventory.GetMainGridItem(column, row) : inventory.GetPocketItem(container);
            if (selected == null) { splitting = merging = false; selected = item?.InstanceId; error = item == null ? "Empty slot" : null; Refresh(); return item != null; }
            if (splitting || merging)
            {
                bool accepted = splitting ? presenter.InventoryDisplay.TrySplit(selected, (int)pileQuantity.value, container, column, row) :
                    item != null && presenter.InventoryDisplay.TryMerge(selected, item.InstanceId, (int)pileQuantity.value);
                error = accepted ? null : "Invalid pile transfer";
                if (accepted)
                {
                    splitting = merging = false;
                    if (!presenter.InventoryDisplay.Draft.Layout.TryGetPlacement(selected, out _)) selected = null;
                }
                Refresh(); return accepted;
            }
            if (item?.InstanceId == selected && inventory.TryGetPlacement(selected, out InventoryPlacement current) &&
                current.Container == container && current.Column == column && current.Row == row)
            { selected = null; error = null; Refresh(); return true; }
            bool moved = presenter.InventoryDisplay.TryMove(selected, container, column, row);
            error = moved ? null : "Invalid placement: occupied, outside grid or ineligible pocket";
            Refresh();
            return moved;
        }

        /// <summary>Stages one selected Use if its trusted effect and remaining action budget permit it.</summary>
        public bool StageUse()
        {
            if (!CanEdit() || pickupMode || selected == null || pendingDiscard != null) return false;
            splitting = merging = false;
            if (presenter.InventoryDisplay.Draft.Layout.TryGetPlacement(selected, out InventoryPlacement stone) &&
                stone.Item.DefinitionId == StoneItemContent.DefinitionId)
                return presenter.StoneAim.TryOpenBag(selected);
            bool accepted = presenter.InventoryDisplay.TryStage(InventoryItemActionKind.Use, selected);
            if (accepted) selected = null;
            error = accepted ? null : "Item action unavailable";
            Refresh(); return accepted;
        }

        /// <summary>Requests explicit permanent destruction confirmation without changing even the draft.</summary>
        public bool RequestDiscard()
        {
            if (!CanEdit() || pickupMode || selected == null || presenter.InventoryDisplay.Draft.Actions.Count >= 2) return false;
            splitting = merging = false;
            pendingDiscard = selected; error = null; Refresh(); return true;
        }

        /// <summary>Confirms or rejects permanent discard; only confirmation stages an action in the draft.</summary>
        public bool ConfirmDiscard(bool confirmed)
        {
            if (!CanEdit() || pendingDiscard == null) return false;
            bool accepted = !confirmed || presenter.InventoryDisplay.TryStage(InventoryItemActionKind.Discard, pendingDiscard);
            if (confirmed && accepted) selected = null;
            pendingDiscard = null; error = accepted ? null : "Item action unavailable"; Refresh(); return accepted;
        }

        /// <summary>Commits the entire draft exactly once; rejection retains the session with a current coherent draft.</summary>
        public async Task<CommandSubmission> FinishAsync()
        {
            if (pendingDiscard != null) return new CommandSubmission(CommandSubmissionStatus.Blocked);
            CommandSubmission result = await presenter.InventoryDisplay.FinishAsync();
            if (result.Result?.Accepted == true) HoldClosingInput(PresentationInputBlock.Inventory);
            if (result.Result != null) { selected = pendingDiscard = null; error = result.Result.Accepted ? null : "Inventory changed: review the current layout"; }
            Refresh(); return result;
        }

        private bool CanUse() => !disposed && runtime != null && !runtime.IsDisposed && !runtime.Controller.IsTerminal &&
            runtime.RunState.Status == RunStatus.Active && (inputAllowed?.Invoke() ?? true);
        private bool CanEdit() => CanUse() && (presenter.InventoryDisplay.IsOpen ? presenter.InventoryDisplay.CanEdit : presenter.PickupDisplay.CanConfirm);

        private void Update()
        {
            if (Input.GetKeyDown(PcInputBindings.Backpack)) HandleKey(PcInputBindings.Backpack);
            if (Input.GetKeyDown(PcInputBindings.LeftPocket)) HandleKey(PcInputBindings.LeftPocket);
            if (Input.GetKeyDown(PcInputBindings.RightPocket)) HandleKey(PcInputBindings.RightPocket);
            if (presenter != null && presenter.InventoryDisplay.IsOpen && Input.GetKeyDown(PcInputBindings.Cancel)) HandleKey(PcInputBindings.Cancel);
        }

        private void LateUpdate()
        {
            if (disposed || runtime == null) return;
            if (closingInput != PresentationInputBlock.None)
            {
                presenter.Coordinator.Gate.SetBlocked(closingInput, false);
                closingInput = PresentationInputBlock.None;
            }
            Vector2 size = new Vector2(Screen.width, Screen.height);
            if (size != viewport) Resize(size);
            Refresh();
        }

        /// <summary>Synchronizes view state and focus without resolving commands or changing authoritative ownership.</summary>
        public void Refresh()
        {
            if (disposed || panel == null || refreshing) return;
            refreshing = true;
            try { RefreshView(); }
            finally { refreshing = false; }
        }

        private void RefreshView()
        {
            bool open = CanUse() && !presenter.StoneAim.IsOpen && (presenter.InventoryDisplay.IsOpen || presenter.PickupDisplay.IsOpen);
            pickupMode = presenter.PickupDisplay.IsOpen;
            if (open && !CanEdit()) focus.enabled = false;
            panel.gameObject.SetActive(open);
            if (!open) { wasOpen = false; renderedInventory = null; return; }
            pickupMode = presenter.PickupDisplay.IsOpen;
            InventoryState inventory = pickupMode ? presenter.PickupDisplay.AvailableInventory : presenter.InventoryDisplay.Draft.Layout;
            if (observedRevision != (pickupMode ? presenter.PickupDisplay.Option.Revision : presenter.InventoryDisplay.Draft.ExpectedRevision))
            { selected = pendingDiscard = null; observedRevision = pickupMode ? presenter.PickupDisplay.Option.Revision : presenter.InventoryDisplay.Draft.ExpectedRevision; }
            title.text = pickupMode ? "GROUND ITEM" : "BACKPACK";
            int cost = pickupMode ? presenter.PickupDisplay.Option.SatietyCost : runtime.Tools.ActionCosts.GetCost(runtime.RunState);
            var preview = presenter.InventoryDisplay.Preview;
            summary.text = pickupMode ? "Health " + runtime.RunState.Health + "/" + runtime.RunState.ResourceRules.MaximumHealth +
                "    Food " + runtime.RunState.Satiety + "/" + runtime.RunState.ResourceRules.MaximumSatiety + "    Cost " + cost :
                "Health " + runtime.RunState.Health + " > " + preview.Health + "    Food " + runtime.RunState.Satiety + " > " + preview.Satiety +
                "\nWasted: health " + preview.HealthWaste + ", Food " + preview.SatietyWaste;
            finishLabel.text = "Finish: 1 turn / -" + cost + " Food";
            actionCount.text = pickupMode ? "1 turn / -" + cost + " Food" : "ACTIONS " + presenter.InventoryDisplay.Draft.Actions.Count + "/2";
            bagActions.SetActive(!pickupMode); pickupActions.SetActive(pickupMode);
            finish.gameObject.SetActive(!pickupMode);
            bool editable = CanEdit();
            bool selectedPile = !pickupMode && selected != null && inventory.TryGetPlacement(selected, out InventoryPlacement selectedPlacement) &&
                selectedPlacement.Item.DefinitionId == StoneItemContent.DefinitionId;
            pileControls.gameObject.SetActive(selectedPile);
            if (selectedPile)
            {
                inventory.TryGetPlacement(selected, out InventoryPlacement pile);
                pileQuantity.maxValue = Mathf.Max(1, pile.Item.Quantity - (splitting ? 1 : 0));
                pileQuantity.value = Mathf.Clamp(pileQuantity.value, 1, pileQuantity.maxValue);
                pileQuantityLabel.text = (int)pileQuantity.value + " units";
                pileQuantity.interactable = editable && pendingDiscard == null;
                split.interactable = editable && pendingDiscard == null && pile.Item.Quantity > 1;
                merge.interactable = editable && pendingDiscard == null;
            }
            use.GetComponentInChildren<Text>().text = selectedPile ? "Throw" : "Use";
            use.interactable = discard.interactable = editable && selected != null && pendingDiscard == null && presenter.InventoryDisplay.Draft?.Actions.Count < 2;
            clear.interactable = editable && selected != null && pendingDiscard == null;
            confirmDiscard.gameObject.SetActive(pendingDiscard != null); keep.gameObject.SetActive(pendingDiscard != null);
            finish.interactable = editable && pendingDiscard == null;
            store.interactable = editable && presenter.PickupDisplay.Placement != null;
            InventoryLayoutEntry storedAt = pickupMode ? presenter.PickupDisplay.Placement : null;
            string target = storedAt == null ? null : storedAt.ContainerId == InventoryLayoutEntry.MainGrid ?
                ((char)('A' + storedAt.Column)).ToString() + (storedAt.Row + 1) :
                storedAt.ContainerId == InventoryLayoutEntry.LeftPocket ? "Left pocket" : "Right pocket";
            string buttonTarget = storedAt?.ContainerId == InventoryLayoutEntry.LeftPocket ? "Left" :
                storedAt?.ContainerId == InventoryLayoutEntry.RightPocket ? "Right" : target;
            store.GetComponentInChildren<Text>().text = target == null ? "Store" : "Store > " + buttonTarget;
            storeTarget.gameObject.SetActive(pickupMode && target != null);
            int incoming = pickupMode ? presenter.PickupDisplay.Option.Item.Quantity : 0;
            int received = incoming;
            if (storedAt != null && presenter.PickupDisplay.AvailableInventory.TryGetPlacement(storedAt.InstanceId, out InventoryPlacement destination))
                received = Mathf.Min(incoming, StoneItemContent.MaximumQuantity - destination.Item.Quantity);
            storeTarget.text = "STORE TARGET: " + target + (pickupMode && presenter.PickupDisplay.Option.Item.DefinitionId == StoneItemContent.DefinitionId
                ? "  +" + received + " / left " + (incoming - received) : "");
            useGround.interactable = editable && presenter.PickupDisplay.Option?.UseAvailable == true;
            string definitionId = pickupMode ? presenter.PickupDisplay.Option.Item.DefinitionId :
                selected != null && inventory.TryGetPlacement(selected, out InventoryPlacement owned) ? owned.Item.DefinitionId : null;
            details.text = DefinitionText(definitionId);
            if (definitionId == StoneItemContent.DefinitionId)
            {
                int quantity = pickupMode ? presenter.PickupDisplay.Option.Item.Quantity :
                    selected != null && inventory.TryGetPlacement(selected, out InventoryPlacement pile) ? pile.Item.Quantity : 0;
                details.text += "   " + quantity + "/5";
            }
            feedback.text = pendingDiscard != null ? "Permanently discard " + DefinitionTextForInstance(inventory, pendingDiscard) + "?" :
                error ?? (splitting ? "SPLIT DESTINATION" : merging ? "MERGE DESTINATION" :
                    pickupMode && !presenter.PickupDisplay.Option.CanStore ? presenter.PickupDisplay.Option.StoreUnavailableReason : placementHint ?? string.Empty);
            feedback.color = error != null ? ErrorColor : Color.white;
            starvationWarning.gameObject.SetActive(!pickupMode && preview.WouldStarve);
            if (inventory != renderedInventory || selected != renderedSelection)
            { renderedInventory = inventory; renderedSelection = selected; RenderItems(inventory); }
            foreach (Button cell in cells) cell.interactable = editable && pendingDiscard == null;
            focus.enabled = editable;
            if (!wasOpen && editable)
            {
                wasOpen = true;
                if (pickupMode)
                    EventSystem.current.SetSelectedGameObject(useGround.interactable ? useGround.gameObject : cells[0].gameObject);
                focus.RecoverFocus();
            }
        }

        /// <summary>Places a fixed-format 3x3 grid in a scrollable modal, with commands outside its scrolling body.</summary>
        public void Resize(Vector2 size)
        {
            if (panel == null || disposed) return;
            viewport = size;
            float width = Mathf.Min(620, Mathf.Max(280, size.x - 24));
            float height = Mathf.Min(700, Mathf.Max(380, size.y - 24));
            panel.sizeDelta = new Vector2(width, height);
            Set(title.rectTransform, 16, 8, width - 32, 28);
            Set(summary.rectTransform, 16, 40, width - 32, 48);
            Set(actionCount.rectTransform, 16, 92, width - 32, 22);
            RectTransform scroll = content.parent as RectTransform;
            Set(scroll, 12, 120, width - 24, height - 304);
            gridSize = Mathf.Min(330, width - 48, Mathf.Max(180, height - 430)); cellSize = (gridSize - 12) / 3;
            Set(content, 0, 0, width - 24, gridSize + 144);
            Set(pileControls, 8, gridSize + 140, width - 40, 62);
            ((RectTransform)content).sizeDelta = new Vector2(width - 24, gridSize + 208);
            Set(pileQuantity.GetComponent<RectTransform>(), 0, 0, width - 150, 22);
            Set(pileQuantityLabel.rectTransform, width - 142, 0, 90, 22);
            Set((RectTransform)split.transform, 0, 28, (width - 48) / 2, 30);
            Set((RectTransform)merge.transform, (width - 48) / 2 + 8, 28, (width - 48) / 2, 30);
            Set(details.rectTransform, 8, 0, width - 40, 56);
            Set(grid, (width - 24 - gridSize) / 2, 62, gridSize, gridSize);
            for (int index = 0; index < 9; index++) Set((RectTransform)cells[index].transform,
                index % 3 * (cellSize + 6), index / 3 * (cellSize + 6), cellSize, cellSize);
            float pocketWidth = (gridSize - 8) / 2;
            for (int index = 9; index < 11; index++) Set((RectTransform)cells[index].transform,
                (width - 24 - gridSize) / 2 + (index - 9) * (pocketWidth + 8), gridSize + 74, pocketWidth, 58);
            Set(bagActions.GetComponent<RectTransform>(), 16, height - 100, width - 32, 38);
            Set((RectTransform)use.transform, 0, 0, (width - 56) / 3, 38);
            Set((RectTransform)discard.transform, (width - 56) / 3 + 8, 0, (width - 56) / 3, 38);
            Set((RectTransform)clear.transform, 2 * ((width - 56) / 3 + 8), 0, (width - 56) / 3, 38);
            Set(feedback.rectTransform, 16, height - 146, width - 32, 42);
            Set(starvationWarning.rectTransform, 16, height - 180, width - 32, 30);
            Set(storeTarget.rectTransform, 16, height - 180, width - 32, 30);
            Set((RectTransform)confirmDiscard.transform, 16, height - 100, (width - 40) / 2, 38);
            Set((RectTransform)keep.transform, width / 2 + 4, height - 100, (width - 40) / 2, 38);
            Set((RectTransform)finish.transform, 16, height - 62, width - 32, 46);
            Set(pickupActions.GetComponent<RectTransform>(), 16, height - 96, width - 32, 80);
            for (int index = 0; index < pickupActions.transform.childCount; index++)
                Set((RectTransform)pickupActions.transform.GetChild(index), index % 2 * ((width - 40) / 2 + 8), index / 2 * 42, (width - 40) / 2, 38);
            renderedInventory = null;
        }

        private void Build()
        {
            Root = new GameObject("Inventory UI", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)) { hideFlags = HideFlags.DontSave };
            Root.transform.SetParent(transform, false);
            Canvas canvas = Root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 95;
            panel = Rect("Inventory modal", Root.transform); panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.gameObject.AddComponent<Image>().color = Background;
            title = Label("Title", panel, 22); summary = Label("Resource projection", panel, 14); actionCount = Label("Action budget", panel, 15);
            RectTransform scrollOwner = Rect("Body", panel); scrollOwner.gameObject.AddComponent<Image>().color = Background;
            scrollOwner.gameObject.AddComponent<RectMask2D>();
            content = Rect("Content", scrollOwner);
            ScrollRect scroll = scrollOwner.gameObject.AddComponent<ScrollRect>();
            scroll.content = content; scroll.viewport = scrollOwner; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            details = Label("Selected item", content, 15);
            grid = Rect("Main grid 3x3", content);
            for (int row = 0; row < 3; row++)
                for (int column = 0; column < 3; column++)
                {
                    int targetColumn = column, targetRow = row;
                    Button cell = Command(((char)('A' + column)) + (row + 1).ToString(), grid,
                        () => ChooseCell(InventoryContainer.MainGrid, targetColumn, targetRow));
                    cells.Add(cell); slotLabels.Add(cell.GetComponentInChildren<Text>());
                    var hover = cell.gameObject.AddComponent<PlacementHover>();
                    hover.Activated = () => PreviewPlacement(InventoryContainer.MainGrid, targetColumn, targetRow);
                }
            cells.Add(Command("Left pocket", content, () => ChooseCell(InventoryContainer.LeftPocket)));
            cells.Add(Command("Right pocket", content, () => ChooseCell(InventoryContainer.RightPocket)));
            for (int index = 9; index < 11; index++)
            {
                InventoryContainer pocket = index == 9 ? InventoryContainer.LeftPocket : InventoryContainer.RightPocket;
                cells[index].gameObject.AddComponent<PlacementHover>().Activated = () => PreviewPlacement(pocket);
            }
            slotLabels.Add(cells[9].GetComponentInChildren<Text>()); slotLabels.Add(cells[10].GetComponentInChildren<Text>());
            pileControls = Rect("Stone pile controls", content);
            pileQuantity = Rect("Pile transfer quantity", pileControls).gameObject.AddComponent<Slider>();
            pileQuantity.wholeNumbers = true; pileQuantity.minValue = pileQuantity.maxValue = 1;
            Image track = pileQuantity.gameObject.AddComponent<Image>(); track.color = CellColor; pileQuantity.targetGraphic = track;
            RectTransform handle = Rect("Handle", pileQuantity.transform); Image handleImage = handle.gameObject.AddComponent<Image>(); handleImage.color = SelectedColor;
            handle.sizeDelta = new Vector2(18, 22); pileQuantity.handleRect = handle;
            pileQuantity.onValueChanged.AddListener(_ => Refresh());
            pileQuantityLabel = Label("Pile quantity", pileControls, 13);
            split = Command("Split", pileControls, () => { splitting = true; merging = false; Refresh(); });
            merge = Command("Merge", pileControls, () => { merging = true; splitting = false; Refresh(); });
            ghost = Rect("Footprint preview", grid); ghost.gameObject.AddComponent<Image>().raycastTarget = false; ghost.gameObject.SetActive(false);
            bagActions = Rect("Item actions", panel).gameObject;
            use = Command("Use", bagActions.transform, () => StageUse());
            discard = Command("Discard", bagActions.transform, () => RequestDiscard());
            clear = Command("X", bagActions.transform, () => { selected = pendingDiscard = null; error = null; Refresh(); });
            feedback = Label("Feedback", panel, 14);
            starvationWarning = Label("Starvation warning", panel, 14);
            starvationWarning.text = "WARNING: Finish empties Food";
            starvationWarning.color = ErrorColor;
            storeTarget = Label("Committed Store target", panel, 14);
            confirmDiscard = Command("Discard permanently", panel, () => ConfirmDiscard(true));
            keep = Command("Keep", panel, () => ConfirmDiscard(false));
            finish = Command("Finish", panel, () => FinishFromUi()); finishLabel = finish.GetComponentInChildren<Text>();
            pickupActions = Rect("Pickup choices", panel).gameObject;
            useGround = Command("Use now", pickupActions.transform, () => PickupFromUi(GroundPickupChoice.UseNow));
            store = Command("Store", pickupActions.transform, () => PickupFromUi(GroundPickupChoice.Store));
            Command("Leave", pickupActions.transform, () => PickupFromUi(GroundPickupChoice.Leave));
            Command("X  Cancel", pickupActions.transform, () => { presenter.PickupDisplay.Cancel(); Refresh(); });
            panel.gameObject.SetActive(false);
            focus = KeyboardMenuFocus.Attach(panel.gameObject, cells[0].gameObject, () =>
            {
                if (pickupMode) presenter.PickupDisplay.Cancel();
                else HandleKey(PcInputBindings.Cancel);
            });
        }

        private void RenderItems(InventoryState inventory)
        {
            foreach (GameObject item in itemViews) { item.SetActive(false); Destroy(item); }
            itemViews.Clear();
            foreach (InventoryPlacement placement in inventory.Placements)
            {
                runtime.RunState.InventoryContent.Items.TryGetDefinition(placement.Item.DefinitionId, out ItemDefinition definition);
                bool main = placement.Container == InventoryContainer.MainGrid;
                Transform parent = main ? grid : cells[placement.Container == InventoryContainer.LeftPocket ? 9 : 10].transform;
                RectTransform item = Rect("Item " + placement.Item.InstanceId, parent);
                Set(item, main ? placement.Column * (cellSize + 6) + 3 : 4, main ? placement.Row * (cellSize + 6) + 3 : 4,
                    main ? definition.Width * (cellSize + 6) - 12 : ((RectTransform)parent).rect.width - 8,
                    main ? definition.Height * (cellSize + 6) - 12 : 50);
                Image image = item.gameObject.AddComponent<Image>(); image.raycastTarget = false;
                image.color = placement.Item.InstanceId == selected ? new Color32(144, 122, 58, 220) : new Color32(63, 76, 69, 235);
                Sprite sprite = FindSprite(placement.Item.DefinitionId);
                if (sprite != null)
                {
                    RectTransform icon = Rect("Item sprite", item); Set(icon, main ? (item.rect.width - 28) / 2 : 4, 4, 28, Mathf.Max(16, item.rect.height - 24));
                    Image art = icon.gameObject.AddComponent<Image>(); art.sprite = sprite; art.preserveAspect = true; art.raycastTarget = false;
                }
                Text label = Label("Item name", item, 12);
                Set(label.rectTransform, 3, main && sprite != null ? item.rect.height - 24 : 0, item.rect.width - 6,
                    main && sprite != null ? 22 : item.rect.height);
                label.alignment = TextAnchor.MiddleCenter;
                label.text = (placement.Item.InstanceId == selected ? "> " : "") +
                    (main && item.rect.width < 72 ? definition.Width + "x" + definition.Height : ItemName(placement.Item.DefinitionId));
                if (placement.Item.DefinitionId == StoneItemContent.DefinitionId) label.text = "Stones " + placement.Item.Quantity + "/5";
                itemViews.Add(item.gameObject);
            }
            ghost.SetAsLastSibling();
        }

        /// <summary>Projects a fixed-orientation footprint at one anchor without changing the draft or ground proposal.</summary>
        public bool PreviewPlacement(InventoryContainer container, int column = 0, int row = 0)
        {
            if (!CanEdit() || column < 0 || column >= 3 || row < 0 || row >= 3) return false;
            pickupMode = presenter.PickupDisplay.IsOpen;
            InventoryState inventory = pickupMode ? presenter.PickupDisplay.AvailableInventory : presenter.InventoryDisplay.Draft.Layout;
            string definitionId = pickupMode ? presenter.PickupDisplay.Option.Item.DefinitionId :
                selected != null && inventory.TryGetPlacement(selected, out InventoryPlacement owned) ? owned.Item.DefinitionId : null;
            if (definitionId == null || !runtime.RunState.InventoryContent.Items.TryGetDefinition(definitionId, out ItemDefinition definition))
            { ghost.gameObject.SetActive(false); placementHint = null; return false; }
            string id = pickupMode ? presenter.PickupDisplay.Option.Item.InstanceId : selected;
            var placements = new List<InventoryPlacement>();
            foreach (InventoryPlacement placement in inventory.Placements)
                if (placement.Item.InstanceId != selected || pickupMode) placements.Add(placement);
            int quantity = pickupMode ? presenter.PickupDisplay.Option.Item.Quantity :
                inventory.TryGetPlacement(id, out InventoryPlacement source) ? source.Item.Quantity : 1;
            placements.Add(new InventoryPlacement(new ItemInstanceState(id, definitionId, quantity), container, column, row));
            bool fits = runtime.RunState.InventoryContent.TryCreateInventory(placements, out _, out _);
            if (pickupMode && definitionId == StoneItemContent.DefinitionId)
            {
                ItemInstanceState destination = container == InventoryContainer.MainGrid ? inventory.GetMainGridItem(column, row) : inventory.GetPocketItem(container);
                if (destination?.DefinitionId == definitionId && destination.Quantity < StoneItemContent.MaximumQuantity) fits = true;
            }
            placementHint = (fits ? "Fits: " : "Blocked: ") + definition.Width + "x" + definition.Height + " / " + ContainerId(container);
            ghost.gameObject.SetActive(container == InventoryContainer.MainGrid);
            Set(ghost, column * (cellSize + 6), row * (cellSize + 6),
                Mathf.Min(definition.Width, 3 - column) * (cellSize + 6) - 6,
                Mathf.Min(definition.Height, 3 - row) * (cellSize + 6) - 6);
            ghost.GetComponent<Image>().color = fits ? new Color(0.5f, 0.85f, 0.65f, 0.38f) : new Color(1, 0.3f, 0.25f, 0.4f);
            Refresh(); return fits;
        }

        private sealed class PlacementHover : MonoBehaviour, IPointerEnterHandler, ISelectHandler
        {
            internal Action Activated;
            /// <summary>Previews only the hovered anchor without submitting an action.</summary>
            public void OnPointerEnter(PointerEventData eventData) => Activated?.Invoke();
            /// <summary>Shares footprint preview with keyboard focus.</summary>
            public void OnSelect(BaseEventData eventData) => Activated?.Invoke();
        }

        private Sprite FindSprite(string definitionId)
        {
            Sprite sprite = spriteFor?.Invoke(definitionId);
            if (sprite != null) return sprite;
            foreach (var entity in runtime.BoardState.GetEntities())
                if (entity.Definition.ContentId == definitionId && runtime.Views.TryGetValue(entity.Id, out GameObject view) && view != null)
                    return view.GetComponentInChildren<SpriteRenderer>()?.sprite;
            return null;
        }

        private string DefinitionTextForInstance(InventoryState inventory, string id) =>
            inventory.TryGetPlacement(id, out InventoryPlacement item) ? ItemName(item.Item.DefinitionId) : "item";
        private string DefinitionText(string definitionId)
        {
            if (definitionId == null) return "Select an item";
            if (!runtime.RunState.InventoryContent.Items.TryGetDefinition(definitionId, out ItemDefinition definition)) return ItemName(definitionId);
            string text = ItemName(definitionId) + "  " + definition.Width + "x" + definition.Height;
            if (runtime.RunState.InventoryContent.Effects.TryGetDefinition(definition.EffectId, out ConsumableEffectDefinition effect))
            {
                if (effect.IsStoneThrow) return text + "\nRange 3 / noise 4 / lifetime 2";
                bool health = effect.Resource == ConsumableResource.Health;
                InventoryResourcePreview projected = pickupMode ? presenter.PickupDisplay.ResourcesBeforeChoice :
                    presenter.InventoryDisplay.IsOpen ? presenter.InventoryDisplay.Preview : null;
                var gain = new ResourceGain(health ? projected?.Health ?? runtime.RunState.Health : projected?.SatietyBeforeCost ?? runtime.RunState.Satiety, effect.Amount,
                    health ? runtime.RunState.ResourceRules.MaximumHealth : runtime.RunState.ResourceRules.MaximumSatiety);
                text += "\n" + (health ? "Health" : "Food") + " +" + gain.Applied + " / wasted " + gain.Wasted;
            }
            return text;
        }

        /// <summary>Gets presentation names for current published consumables, retaining a readable placeholder for other stable IDs.</summary>
        public static string ItemName(string definitionId)
        {
            switch (definitionId)
            {
                case "legacy.food": case "landmark.radio-tower.rations": return "Raspberries";
                case "legacy.bush-food": case "ordinary.berries": return "Blueberries";
                case "legacy.aid": return "Medicine";
                case "legacy.soda": return "Soda";
                case "ordinary.carrot": return "Carrot";
                case "shovel.cache-ration": return "Ration";
                case StoneItemContent.DefinitionId: return "Stones";
                default: return definitionId ?? "Empty";
            }
        }

        private async void FinishFromUi() { try { await FinishAsync(); } catch (Exception error) { Debug.LogException(error, this); } }
        private async void PickupFromUi(GroundPickupChoice choice)
        {
            try
            {
                if (choice == GroundPickupChoice.UseNow && presenter.PickupDisplay.Option?.Item.DefinitionId == StoneItemContent.DefinitionId)
                { presenter.StoneAim.TryOpenGround(); return; }
                CommandSubmission result = await presenter.PickupDisplay.ConfirmAsync(choice);
                if (result.Result != null) HoldClosingInput(PresentationInputBlock.Pickup);
                Refresh();
            }
            catch (Exception error) { Debug.LogException(error, this); }
        }

        private void HoldClosingInput(PresentationInputBlock owner)
        {
            if (disposed || runtime.IsDisposed || !Application.isPlaying) return;
            closingInput |= owner;
            presenter.Coordinator.Gate.SetBlocked(owner, true);
        }
        private static string ContainerId(InventoryContainer container) => container == InventoryContainer.MainGrid ? InventoryLayoutEntry.MainGrid :
            container == InventoryContainer.LeftPocket ? InventoryLayoutEntry.LeftPocket : InventoryLayoutEntry.RightPocket;
        private static RectTransform Rect(string name, Transform parent)
        {
            var owner = new GameObject(name, typeof(RectTransform)); owner.transform.SetParent(parent, false);
            var rect = (RectTransform)owner.transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); return rect;
        }
        private static void Set(RectTransform rect, float x, float y, float width, float height)
        { rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height); }
        private static Text Label(string name, Transform parent, int size)
        {
            Text text = Rect(name, parent).gameObject.AddComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size; text.color = Color.white; text.alignment = TextAnchor.MiddleLeft; text.raycastTarget = false;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 11; text.resizeTextMaxSize = size;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate; return text;
        }
        private static Button Command(string name, Transform parent, UnityEngine.Events.UnityAction action)
        {
            RectTransform rect = Rect(name, parent); Image image = rect.gameObject.AddComponent<Image>(); image.color = CellColor;
            Button button = rect.gameObject.AddComponent<Button>(); button.onClick.AddListener(action);
            ColorBlock colors = button.colors; colors.selectedColor = colors.highlightedColor = SelectedColor; colors.fadeDuration = 0; button.colors = colors;
            Text label = Label("Label", rect, 14); label.text = name; label.alignment = TextAnchor.MiddleCenter;
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(4, 2); label.rectTransform.offsetMax = new Vector2(-4, -2);
            return button;
        }

        private void OnDestroy() => Dispose();
        /// <summary>Closes owned UI and focus without committing or mutating the borrowed domain or another input owner.</summary>
        public void Dispose()
        {
            if (disposed) return;
            if (closingInput != PresentationInputBlock.None) presenter.Coordinator.Gate.SetBlocked(closingInput, false);
            closingInput = PresentationInputBlock.None;
            disposed = true;
            if (Root != null) { Root.SetActive(false); if (Application.isPlaying) Destroy(Root); else DestroyImmediate(Root); }
        }
    }
}