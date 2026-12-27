using System;
using System.Threading;
using System.Threading.Tasks;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;
using HallowBlaze.Core.Turns.Resolution;
using UnityEngine;

namespace HallowBlaze.Presentation.Runtime
{
    /// <summary>Board-owned pre-command consumable modal; cancel is free and the authoritative move/reward has not happened yet.</summary>
    [DefaultExecutionOrder(-60)]
    public sealed class GroundPickupPresenter : MonoBehaviour, IDisposable
    {
        private BoardRuntime runtime;
        private CommandPresentationCoordinator coordinator;
        private Func<bool> inputAllowed;
        private Action<CommandSubmission> completed;
        private QuickPocketOption quick;
        private InventoryState availableInventory;
        private bool disposed, submitting, releasePending;
        private InventoryLayoutEntry placement;

        /// <summary>Gets whether an uncommitted pickup intent owns input.</summary>
        public bool IsOpen => Option != null;
        /// <summary>Gets the detached observed option; it never owns a ground entity or applies an effect.</summary>
        public GroundPickupOption Option { get; private set; }
        /// <summary>Gets the explicitly selected valid Store anchor, or null before selection.</summary>
        public InventoryLayoutEntry Placement => placement;
        /// <summary>Gets the detached post-quick-use layout used for legal placement preview, or current authoritative inventory.</summary>
        public InventoryState AvailableInventory => availableInventory ?? runtime.RunState.Inventory;
        /// <summary>Gets resources after the frozen quick effect and before the incoming item; cost remains selected before all effects.</summary>
        public InventoryResourcePreview ResourcesBeforeChoice => new InventoryUiModel(runtime.RunState, runtime.Tools.ActionCosts)
            .PreviewQuick(quick, Option?.SatietyCost);
        /// <summary>Gets whether this modal exclusively owns input and may submit a conscious choice.</summary>
        public bool CanConfirm => CanChoose();

        /// <summary>Borrows one runtime and its sole coordinator; the optional callback forgets a quick snapshot only after a domain result.</summary>
        public void Bind(BoardRuntime runtime, CommandPresentationCoordinator coordinator, Func<bool> inputAllowed = null,
            Action<CommandSubmission> completed = null)
        {
            if (this.runtime != null || disposed) throw new InvalidOperationException("A pickup modal belongs to one board.");
            this.runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            this.coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
            this.inputAllowed = inputAllowed;
            this.completed = completed;
        }

        /// <summary>Opens only for a decision-producing intent; an optional frozen quick selection projects capacity without changing inventory.</summary>
        public bool TryOpen(PlayerCommand primary, QuickPocketOption quick = null)
        {
            if (!CanUse() || IsOpen || releasePending || submitting || !coordinator.CanSubmit) return false;
            availableInventory = null;
            if (quick != null && !quick.TryProjectInventory(runtime.RunState, out availableInventory)) return false;
            Option = runtime.GroundPickups.GetOption(runtime.BoardState, runtime.RunState, runtime.PlayerId, primary, availableInventory);
            if (Option == null) return false;
            this.quick = quick;
            placement = null;
            coordinator.Gate.SetBlocked(PresentationInputBlock.Pickup, true);
            return true;
        }

        /// <summary>Selects one currently legal anchor without rearranging items, applying effects or spending resources.</summary>
        public bool SelectPlacement(string containerId, int column = 0, int row = 0)
        {
            if (!CanChoose() || !Option.CanStore) return false;
            if (column < 0 || column >= InventoryState.MainGridWidth || row < 0 || row >= InventoryState.MainGridHeight) return false;
            ItemInstanceState destination = containerId == InventoryLayoutEntry.MainGrid ? AvailableInventory.GetMainGridItem(column, row) :
                containerId == InventoryLayoutEntry.LeftPocket ? AvailableInventory.GetPocketItem(InventoryContainer.LeftPocket) :
                containerId == InventoryLayoutEntry.RightPocket ? AvailableInventory.GetPocketItem(InventoryContainer.RightPocket) : null;
            bool merge = Option.Item.DefinitionId == StoneItemContent.DefinitionId && destination?.DefinitionId == StoneItemContent.DefinitionId;
            var proposed = new InventoryLayoutEntry(merge ? destination.InstanceId : Option.Item.InstanceId, containerId, column, row);
            if (!Fits(proposed)) return false;
            placement = proposed;
            return true;
        }

        /// <summary>Submits one complete composite exactly once; stale rejection closes rather than silently retargeting the snapshot.</summary>
        public async Task<CommandSubmission> ConfirmAsync(GroundPickupChoice choice, CancellationToken token = default, GridPosition? landing = null)
        {
            if (!CanChoose() || choice == GroundPickupChoice.Store && placement == null ||
                choice == GroundPickupChoice.UseNow && !Option.UseAvailable || choice == GroundPickupChoice.Store && !Option.CanStore)
                return new CommandSubmission(CommandSubmissionStatus.Blocked);
            PlayerCommand command = Option.CreateCommand(choice, choice == GroundPickupChoice.Store ? placement : null, landing);
            if (quick != null) command = quick.CreateCommand(command);
            submitting = true;
            coordinator.Gate.SetBlocked(PresentationInputBlock.Pickup, false);
            try
            {
                CommandSubmission submission = await coordinator.SubmitAsync(command, token);
                completed?.Invoke(submission);
                if (submission.Result != null) Close(false);
                return submission;
            }
            finally
            {
                submitting = false;
                if (!disposed && IsOpen) coordinator.Gate.SetBlocked(PresentationInputBlock.Pickup, true);
            }
        }

        /// <summary>Cancels before domain submission without moving, revealing, using, storing or spending a turn.</summary>
        public bool Cancel()
        {
            if (!IsOpen || submitting) return false;
            Close(Application.isPlaying);
            return true;
        }

        private bool CanUse() => !disposed && runtime != null && !runtime.IsDisposed && !runtime.Controller.IsTerminal &&
            !runtime.Controller.IsResolving && runtime.RunState.Status == RunStatus.Active && (inputAllowed?.Invoke() ?? true);
        private bool CanChoose() => CanUse() && IsOpen && !submitting && coordinator.Gate.State == PresentationGateState.Idle &&
            coordinator.Gate.Blocks == PresentationInputBlock.Pickup;

        private bool Fits(InventoryLayoutEntry entry)
        {
            InventoryContainer container;
            switch (entry.ContainerId)
            {
                case InventoryLayoutEntry.MainGrid: container = InventoryContainer.MainGrid; break;
                case InventoryLayoutEntry.LeftPocket: container = InventoryContainer.LeftPocket; break;
                case InventoryLayoutEntry.RightPocket: container = InventoryContainer.RightPocket; break;
                default: return false;
            }
            if (entry.InstanceId != Option.Item.InstanceId)
                return Option.Item.DefinitionId == StoneItemContent.DefinitionId && AvailableInventory.TryGetPlacement(entry.InstanceId, out InventoryPlacement destination) &&
                    destination.Item.DefinitionId == StoneItemContent.DefinitionId && destination.Item.Quantity < StoneItemContent.MaximumQuantity &&
                    destination.Container == container && destination.Column == entry.Column && destination.Row == entry.Row;
            return (availableInventory ?? runtime.RunState.Inventory).TryPlace(new InventoryPlacement(new ItemInstanceState(Option.Item.InstanceId,
                Option.Item.DefinitionId, Option.Item.Quantity), container, entry.Column, entry.Row), out _, out _);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) HandleKey(KeyCode.Escape);
        }

        /// <summary>Consumes one cancel edge only while this modal owns input, retaining its block through the closing frame.</summary>
        public bool HandleKey(KeyCode key) => key == KeyCode.Escape && CanChoose() && Cancel();
        private void LateUpdate()
        {
            if (!releasePending) return;
            releasePending = false;
            coordinator.Gate.SetBlocked(PresentationInputBlock.Pickup, false);
        }
        private void Close(bool holdFrame)
        {
            Option = null;
            quick = null;
            availableInventory = null;
            placement = null;
            releasePending = holdFrame;
            coordinator?.Gate.SetBlocked(PresentationInputBlock.Pickup, holdFrame);
        }
        private void OnDisable() { if (!submitting) Close(false); }
        private void OnDestroy() => Dispose();
        /// <summary>Closes this board's modal and only its input ownership; no gameplay mutation is performed.</summary>
        public void Dispose() { if (disposed) return; disposed = true; Close(false); }
    }
}