using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;
using HallowBlaze.Core.Turns.Resolution;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HallowBlaze.Presentation.Runtime
{
    /// <summary>One board-owned free cell-target draft shared by pocket, bag and ground stone use.</summary>
    public sealed class StoneAimPresenter : MonoBehaviour, IDisposable
    {
        private BoardRuntime runtime;
        private BoardEventPresenter presenter;
        private Func<bool> inputAllowed;
        private QuickPocketOption pocket;
        private InventoryDraft bag;
        private GroundPickupOption ground;
        private string bagInstance;
        private PresentationInputBlock baseBlock;
        private readonly List<GridPosition> legal = new List<GridPosition>();
        private readonly Dictionary<GridPosition, RectTransform> cellButtons = new Dictionary<GridPosition, RectTransform>();
        private readonly Dictionary<long, GameObject> impacts = new Dictionary<long, GameObject>();
        private GameObject markers;
        private Material material;
        private RectTransform header;
        private Text status;
        private Button confirm, ready;
        private bool disposed, confirming, releasePending;

        /// <summary>Gets the owned overlay root; no gameplay scene or asset is saved.</summary>
        public GameObject Root { get; private set; }
        /// <summary>Gets whether an uncommitted target owns the existing Interaction input block.</summary>
        public bool IsOpen { get; private set; }
        /// <summary>Gets the exact legal preview, null at an invalid cursor cell.</summary>
        public StoneLandingOption Preview { get; private set; }
        /// <summary>Gets the cursor cell without changing actors, supply or locked enemy intents.</summary>
        public GridPosition SelectedCell { get; private set; }
        /// <summary>Gets the detached legal range at opening; confirmation always revalidates the live board.</summary>
        public IReadOnlyList<GridPosition> LegalCells => legal.AsReadOnly();
        /// <summary>Gets the last completed submit, or null for free target editing.</summary>
        public CommandSubmission LastSubmission { get; private set; }

        /// <summary>Borrows the sole runtime/coordinator and builds transient cell controls without granting stones.</summary>
        public void Bind(BoardRuntime runtime, BoardEventPresenter presenter, Func<bool> inputAllowed = null)
        {
            if (this.runtime != null || disposed) throw new InvalidOperationException("Stone aiming belongs to one board.");
            this.runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            this.presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
            this.inputAllowed = inputAllowed;
            Build();
        }

        /// <summary>Opens one exact pocket pile for free; Ready may attach the landing to the next ordinary primary.</summary>
        public bool TryOpenPocket(string pocketId)
        {
            if (!CanOpen(PresentationInputBlock.None)) return false;
            QuickPocketOption option = runtime.QuickPockets.GetOption(runtime.BoardState, runtime.RunState, runtime.PlayerId, pocketId);
            if (option?.Effect.IsStoneThrow != true) return false;
            pocket = option;
            return Begin(PresentationInputBlock.None);
        }

        /// <summary>Opens a selected bag pile without staging an action or leaving the paid bag session.</summary>
        public bool TryOpenBag(string instanceId)
        {
            if (!CanOpen(PresentationInputBlock.Inventory) || !presenter.InventoryDisplay.CanEdit ||
                presenter.InventoryDisplay.Draft.Actions.Count >= 2 ||
                !presenter.InventoryDisplay.Draft.Layout.TryGetPlacement(instanceId, out InventoryPlacement owned) ||
                owned.Item.DefinitionId != StoneItemContent.DefinitionId) return false;
            bag = presenter.InventoryDisplay.Draft;
            bagInstance = instanceId;
            return Begin(PresentationInputBlock.Inventory);
        }

        /// <summary>Opens a ground Use now target while preserving the frozen primary and pickup ownership.</summary>
        public bool TryOpenGround()
        {
            if (!CanOpen(PresentationInputBlock.Pickup) || !presenter.PickupDisplay.CanConfirm ||
                presenter.PickupDisplay.Option.Item.DefinitionId != StoneItemContent.DefinitionId) return false;
            ground = presenter.PickupDisplay.Option;
            return Begin(PresentationInputBlock.Pickup);
        }

        /// <summary>Moves the visible cursor within board bounds; illegal cells remain gray and leaving the board retains the previous selection.</summary>
        public bool ChooseCell(GridPosition cell)
        {
            if (!CanAim() || !runtime.BoardState.Bounds.Contains(cell)) return false;
            SelectedCell = cell;
            Preview = TryLanding(cell, out StoneLandingOption option) ? option : null;
            Render();
            return Preview != null;
        }

        /// <summary>Confirms one revalidated landing; bag stages, ground completes its primary, and pocket throws with Wait unless queued.</summary>
        /// <param name="queueOnly">Pocket-only Ready: keep a free exact selection for the next ordinary primary.</param>
        /// <returns>At most one coordinator submission; stale/canceled targets consume nothing.</returns>
        public async Task<CommandSubmission> ConfirmAsync(bool queueOnly = false)
        {
            if (!CanAim() || confirming || Preview == null || queueOnly && pocket == null || !TryLanding(SelectedCell, out _))
                return new CommandSubmission(CommandSubmissionStatus.Blocked);
            if (pocket != null && (pocket.Revision != runtime.RunState.InventoryRevision ||
                !runtime.RunState.Inventory.TryGetPlacement(pocket.Item.InstanceId, out InventoryPlacement owned) ||
                owned.Item.Quantity != pocket.Item.ExpectedQuantity) ||
                bag != null && !ReferenceEquals(bag, presenter.InventoryDisplay.Draft) ||
                ground != null && !ReferenceEquals(ground, presenter.PickupDisplay.Option))
            { Close(true); return new CommandSubmission(CommandSubmissionStatus.Blocked); }
            confirming = true;
            GridPosition target = SelectedCell;
            QuickPocketOption selectedPocket = pocket;
            string selectedBag = bagInstance;
            bool isGround = ground != null;
            Close(false);
            try
            {
                if (selectedPocket != null)
                {
                    if (!presenter.QuickDisplay.TrySelect(selectedPocket.Item.PocketId, target))
                        return new CommandSubmission(CommandSubmissionStatus.Blocked);
                    LastSubmission = queueOnly ? new CommandSubmission(CommandSubmissionStatus.NoCommand) :
                        await presenter.SubmitAsync(new WaitCommand());
                }
                else if (isGround) LastSubmission = await presenter.PickupDisplay.ConfirmAsync(GroundPickupChoice.UseNow, landing: target);
                else LastSubmission = new CommandSubmission(presenter.InventoryDisplay.TryStage(InventoryItemActionKind.Use, selectedBag, target)
                    ? CommandSubmissionStatus.NoCommand : CommandSubmissionStatus.Blocked);
                presenter.InventoryScreen.Refresh();
                return LastSubmission;
            }
            finally
            {
                confirming = false;
                if (!disposed && !runtime.IsDisposed) HoldClosingFrame();
            }
        }

        /// <summary>Cancels only this free target draft; a parent bag or pickup retains its original ownership.</summary>
        public bool Cancel()
        {
            if (!IsOpen || confirming) return false;
            Close(true);
            presenter.InventoryScreen.Refresh();
            return true;
        }

        /// <summary>Draws one accepted impact from its recorded noise; no emission, resource use or planner is invoked.</summary>
        public void PresentImpact(StoneThrownEvent impact)
        {
            if (disposed || runtime.IsDisposed) return;
            EnsureMaterial();
            var owner = new GameObject("Stone impact " + impact.Noise.Id) { hideFlags = HideFlags.DontSave };
            owner.transform.SetParent(transform, false);
            LineRenderer ring = owner.AddComponent<LineRenderer>();
            Configure(ring, Color.white, 0.035f);
            ring.positionCount = 16; ring.loop = true;
            for (int index = 0; index < 16; index++)
            {
                float angle = index * Mathf.PI / 8;
                ring.SetPosition(index, new Vector3(impact.Noise.Position.X + Mathf.Cos(angle) * 0.17f,
                    impact.Noise.Position.Y + Mathf.Sin(angle) * 0.17f, -0.25f));
            }
            impacts[impact.Noise.Id] = owner;
        }

        /// <summary>Abandons target/impact presentation on recovery without replaying or reverting the accepted throw.</summary>
        public void Synchronize()
        {
            Close(false);
            foreach (GameObject impact in impacts.Values) Release(impact);
            impacts.Clear();
        }

        private bool CanUse() => !disposed && isActiveAndEnabled && runtime != null && !runtime.IsDisposed && !runtime.Controller.IsTerminal &&
            runtime.RunState.Status == RunStatus.Active && (inputAllowed?.Invoke() ?? true);
        private bool CanOpen(PresentationInputBlock expected) => CanUse() && !IsOpen && !confirming && !releasePending &&
            presenter.Coordinator.Gate.State == PresentationGateState.Idle && presenter.Coordinator.Gate.Blocks == expected;
        private bool CanAim() => CanUse() && IsOpen && presenter.Coordinator.Gate.State == PresentationGateState.Idle &&
            presenter.Coordinator.Gate.Blocks == (baseBlock | PresentationInputBlock.Interaction);

        private bool Begin(PresentationInputBlock expected)
        {
            baseBlock = expected;
            IsOpen = true;
            LastSubmission = null;
            presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Interaction, true);
            legal.Clear();
            foreach (BoardEntityState entity in runtime.BoardState.GetEntities())
                if (entity.Definition.Layer == BoardLayer.Terrain && TryLanding(entity.Position, out _)) legal.Add(entity.Position);
            Root.SetActive(true);
            SelectedCell = legal.Count > 0 ? legal[0] : default;
            ChooseCell(SelectedCell);
            presenter.InventoryScreen?.Refresh();
            return true;
        }

        private bool TryLanding(GridPosition cell, out StoneLandingOption option)
        {
            if (ground != null) return ground.TryGetStoneLanding(runtime.BoardState, runtime.PlayerId, cell, out option);
            runtime.BoardState.TryGetEntity(runtime.PlayerId, out BoardEntityState player);
            return new StoneThrowQuery().TryGetLanding(runtime.BoardState, player.Position, cell, out option);
        }

        private void Build()
        {
            Root = new GameObject("Stone aiming", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)) { hideFlags = HideFlags.DontSave };
            Root.transform.SetParent(transform, false);
            Canvas canvas = Root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 110;
            header = new GameObject("Stone action bar", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            header.SetParent(Root.transform, false); header.anchorMin = header.anchorMax = header.pivot = new Vector2(0.5f, 1);
            header.GetComponent<Image>().color = new Color32(25, 31, 29, 250);
            status = new GameObject("Stone target and cost", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            status.transform.SetParent(header, false); status.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            status.fontSize = 13; status.color = Color.white; status.alignment = TextAnchor.MiddleCenter; status.raycastTarget = false;
            confirm = Button("Throw", header, () => ConfirmFromUi(false));
            ready = Button("Ready", header, () => ConfirmFromUi(true));
            Button("X", header, () => Cancel());
            foreach (BoardEntityState entity in runtime.BoardState.GetEntities())
            {
                if (entity.Definition.Layer != BoardLayer.Terrain) continue;
                GridPosition cell = entity.Position;
                Button button = Button("Target " + cell.X + "." + cell.Y, Root.transform, () => ChooseCell(cell));
                button.GetComponent<Image>().color = new Color(1, 1, 1, 0.001f);
                button.GetComponentInChildren<Text>().text = string.Empty;
                cellButtons.Add(cell, (RectTransform)button.transform);
            }
            header.SetAsLastSibling();
            Root.SetActive(false);
        }

        private static Button Button(string name, Transform parent, UnityEngine.Events.UnityAction action)
        {
            var owner = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(StoneAimButton)); owner.transform.SetParent(parent, false);
            owner.GetComponent<Image>().color = new Color32(63, 76, 69, 255);
            Button button = owner.GetComponent<Button>(); button.onClick.AddListener(action); button.navigation = new Navigation { mode = Navigation.Mode.None };
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text)); label.transform.SetParent(owner.transform, false);
            Text text = label.GetComponent<Text>(); text.text = name; text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 14; text.color = Color.white; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            RectTransform rect = (RectTransform)label.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return button;
        }

        private sealed class StoneAimButton : Button
        {
            /// <summary>Keeps native Submit from retargeting the cursor; the aim owner samples keyboard confirmation once.</summary>
            public override void OnSubmit(BaseEventData eventData) => eventData.Use();
        }

        private void Render()
        {
            if (markers != null) { markers.SetActive(false); Release(markers); }
            markers = new GameObject("Stone range and hearing preview") { hideFlags = HideFlags.DontSave };
            markers.transform.SetParent(transform, false);
            EnsureMaterial();
            foreach (GridPosition cell in legal) Draw(cell, new Color(1, 0.8f, 0.2f), 0.46f, false);
            if (Preview != null)
            {
                foreach (GridPosition cell in Preview.AudibleCells) Draw(cell, new Color32(50, 164, 164, 255), 0.34f, true);
            }
            Draw(SelectedCell, Preview != null ? Color.white : new Color32(150, 150, 150, 255), 0.4f, true, true);
            int quantity = pocket?.Item.ExpectedQuantity ?? ground?.Item.Quantity ??
                (bag != null && bag.Layout.TryGetPlacement(bagInstance, out InventoryPlacement owned) ? owned.Item.Quantity : 0);
            status.text = "Stones " + quantity + "/5   " + SelectedCell.X + "." + SelectedCell.Y + "   Range " + StoneThrowQuery.Range + "   " +
                (bag != null ? "Finish 1 turn" : "1 turn") + "\nNoise " + StoneThrowQuery.NoiseStrength + "/" + StoneThrowQuery.NoiseLifetime + "t   -1 stone   -" +
                (ground?.SatietyCost ?? runtime.Tools.ActionCosts.GetCost(runtime.RunState)) + " Food";
            confirm.interactable = Preview != null;
            ready.interactable = Preview != null;
            confirm.GetComponentInChildren<Text>().text = bag != null ? "Stage throw" : ground != null ? "Use now" : "Throw";
            ready.gameObject.SetActive(pocket != null);
            AlignControls();
        }

        private void Draw(GridPosition cell, Color color, float radius, bool hearing, bool cursor = false)
        {
            var owner = new GameObject(cursor ? "Stone cursor" : hearing ? "Hearing " + cell : "Range " + cell) { hideFlags = HideFlags.DontSave };
            owner.transform.SetParent(markers.transform, false);
            LineRenderer line = owner.AddComponent<LineRenderer>(); Configure(line, color, cursor ? 0.05f : hearing ? 0.025f : 0.015f);
            line.loop = true; line.positionCount = 4;
            float depth = cursor ? -0.24f : -0.22f;
            line.SetPositions(new[] { new Vector3(cell.X - radius, cell.Y - radius, depth), new Vector3(cell.X + radius, cell.Y - radius, depth),
                new Vector3(cell.X + radius, cell.Y + radius, depth), new Vector3(cell.X - radius, cell.Y + radius, depth) });
        }

        private void EnsureMaterial()
        {
            if (material == null) material = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.HideAndDontSave };
        }
        private void Configure(LineRenderer line, Color color, float width)
        {
            line.sharedMaterial = material; line.useWorldSpace = true; line.widthMultiplier = width;
            line.startColor = line.endColor = color;
            line.sortingLayerName = EnemyIntentView.GlyphSortingLayer; line.sortingOrder = EnemyIntentView.GlyphSortingOrder - 1;
        }

        private void AlignControls()
        {
            float canvasWidth = ((RectTransform)Root.transform).rect.width;
            float width = Mathf.Min(600, (canvasWidth > 0 ? canvasWidth : Screen.width) - 16);
            header.anchoredPosition = new Vector2(0, -4); header.sizeDelta = new Vector2(width, 84);
            RectTransform label = status.rectTransform; label.anchorMin = label.anchorMax = new Vector2(0.5f, 1);
            label.pivot = new Vector2(0.5f, 1); label.anchoredPosition = Vector2.zero; label.sizeDelta = new Vector2(width - 8, 48);
            var buttons = header.GetComponentsInChildren<Button>().Where(value => value.gameObject.activeSelf).ToArray();
            for (int index = 0; index < buttons.Length; index++)
            {
                RectTransform rect = (RectTransform)buttons[index].transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = new Vector2(index * width / buttons.Length + 3, -50); rect.sizeDelta = new Vector2(width / buttons.Length - 6, 28);
            }
            Camera camera = Camera.main;
            if (camera == null) return;
            foreach (var entry in cellButtons)
            {
                Vector3 position = camera.WorldToScreenPoint(new Vector3(entry.Key.X, entry.Key.Y, 0));
                Vector3 edge = camera.WorldToScreenPoint(new Vector3(entry.Key.X + 0.5f, entry.Key.Y + 0.5f, 0));
                RectTransform rect = entry.Value; rect.anchorMin = rect.anchorMax = new Vector2(0, 0); rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = position; rect.sizeDelta = new Vector2(Mathf.Abs(edge.x - position.x) * 2, Mathf.Abs(edge.y - position.y) * 2);
            }
        }

        private async void ConfirmFromUi(bool queued) { try { await ConfirmAsync(queued); } catch (Exception error) { Debug.LogException(error, this); } }
        private void Update()
        {
            if (!IsOpen) return;
            if (!CanUse()) { Close(false); return; }
            if (!CanAim()) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Cancel(); return; }
            foreach (var binding in PcInputBindings.Movement)
                if (Input.GetKeyDown(binding.Key)) { ChooseCell(SelectedCell.Move(binding.Value)); break; }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) ConfirmFromUi(false);
        }
        private void LateUpdate()
        {
            if (disposed || runtime == null || runtime.IsDisposed) return;
            if (releasePending) { releasePending = false; presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Interaction, false); }
            if (IsOpen) AlignControls();
            foreach (long identity in impacts.Keys.ToArray())
                if (!runtime.BoardState.GetActiveNoises().Any(value => value.Id == identity)) { Release(impacts[identity]); impacts.Remove(identity); }
        }
        private void HoldClosingFrame()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            releasePending = true;
            presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Interaction, true);
        }
        private void Close(bool holdFrame)
        {
            bool owned = IsOpen || releasePending;
            IsOpen = false; releasePending = false; Preview = null;
            pocket = null; bag = null; bagInstance = null; ground = null;
            if (Root != null) Root.SetActive(false);
            if (markers != null) { markers.SetActive(false); Release(markers); markers = null; }
            if (owned) presenter?.Coordinator.Gate.SetBlocked(PresentationInputBlock.Interaction, false);
            if (owned && holdFrame) HoldClosingFrame();
        }
        private static void Release(UnityEngine.Object owner)
        { if (owner == null) return; if (Application.isPlaying) Destroy(owner); else DestroyImmediate(owner); }
        private void OnDisable() { if (IsOpen || releasePending) Close(false); }
        private void OnDestroy() => Dispose();
        /// <summary>Releases only this board's target block, UI and cosmetic markers; no command or checkpoint is submitted.</summary>
        public void Dispose()
        {
            if (disposed) return;
            Synchronize(); disposed = true;
            Release(Root); Release(material);
        }
    }
}