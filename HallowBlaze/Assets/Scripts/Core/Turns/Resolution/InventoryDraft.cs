using System;
using System.Collections.Generic;
using System.Linq;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;

namespace HallowBlaze.Core.Turns.Resolution
{
    /// <summary>A transient bag proposal, separate from authoritative run state and never serialized into a save.</summary>
    public sealed class InventoryDraft
    {
        private readonly InventoryContent content;
        private readonly List<InventoryItemAction> actions = new List<InventoryItemAction>();
        private readonly List<InventoryPileTransfer> transfers = new List<InventoryPileTransfer>();
        private int splitSequence;

        /// <summary>Captures the observed revision and immutable layout without applying effects or paying a turn.</summary>
        /// <exception cref="ArgumentNullException">The run is null.</exception>
        public InventoryDraft(RunState run)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            ExpectedRevision = run.InventoryRevision;
            Layout = run.Inventory;
            content = run.InventoryContent;
            splitSequence = run.ItemSplitSequence;
            Actions = actions.AsReadOnly();
        }

        /// <summary>Gets the revision captured on opening; only the resolver may accept it.</summary>
        public int ExpectedRevision { get; }
        /// <summary>Gets the current immutable proposal of surviving items, not a run-owned mutable collection.</summary>
        public InventoryState Layout { get; private set; }
        /// <summary>Gets at most two staged ordered actions; staging never executes an effect.</summary>
        public IReadOnlyList<InventoryItemAction> Actions { get; }

        /// <summary>Stages one Use unit or whole-pile Discard only in the draft; stone Use requires an explicit landing.</summary>
        /// <returns>False without changes for a third, missing, malformed or exhausted action; resolver validates targets.</returns>
        public bool TryStage(InventoryItemActionKind kind, string instanceId, GridPosition? landing = null)
        {
            if (actions.Count == 2 || kind != InventoryItemActionKind.Use && kind != InventoryItemActionKind.Discard ||
                !Layout.TryGetPlacement(instanceId, out InventoryPlacement owned)) return false;
            bool stone = owned.Item.DefinitionId == StoneItemContent.DefinitionId;
            if (landing.HasValue != (stone && kind == InventoryItemActionKind.Use)) return false;
            var placements = Layout.Placements.Where(value => value.Item.InstanceId != instanceId).ToList();
            if (kind == InventoryItemActionKind.Use && owned.Item.Quantity > 1)
                placements.Add(new InventoryPlacement(new ItemInstanceState(instanceId, owned.Item.DefinitionId,
                    owned.Item.Quantity - 1), owned.Container, owned.Column, owned.Row));
            if (!content.TryCreateInventory(placements, out InventoryState next, out _)) return false;
            actions.Add(new InventoryItemAction(kind, instanceId, landing, owned.Item.Quantity));
            Layout = next;
            return true;
        }

        /// <summary>Merges explicit positive stone units into an existing pile without spending an item action.</summary>
        /// <returns>False without mutation for missing/equal/non-stone/overfull destinations or insufficient sources.</returns>
        public bool TryMerge(string sourceInstanceId, string destinationInstanceId, int quantity)
        {
            if (sourceInstanceId == destinationInstanceId || quantity <= 0 ||
                !Layout.TryGetPlacement(sourceInstanceId, out InventoryPlacement source) ||
                !Layout.TryGetPlacement(destinationInstanceId, out InventoryPlacement destination) ||
                source.Item.DefinitionId != StoneItemContent.DefinitionId || destination.Item.DefinitionId != StoneItemContent.DefinitionId ||
                quantity > source.Item.Quantity || quantity > StoneItemContent.MaximumQuantity - destination.Item.Quantity) return false;
            var placements = Layout.Placements.Where(value => value.Item.InstanceId != sourceInstanceId &&
                value.Item.InstanceId != destinationInstanceId).ToList();
            if (quantity < source.Item.Quantity) placements.Add(WithQuantity(source, source.Item.Quantity - quantity));
            placements.Add(WithQuantity(destination, destination.Item.Quantity + quantity));
            if (!content.TryCreateInventory(placements, out InventoryState next, out _)) return false;
            transfers.Add(new InventoryPileTransfer(sourceInstanceId, destinationInstanceId, quantity, actions.Count));
            Layout = next;
            return true;
        }

        /// <summary>Splits a proper subset into an explicitly empty anchor with a provisional next-sequence identity.</summary>
        /// <returns>False without mutation or authoritative allocation for invalid amounts, capacity or exhaustion.</returns>
        public bool TrySplit(string sourceInstanceId, int quantity, InventoryContainer container, int column = 0, int row = 0)
        {
            if (quantity <= 0 || splitSequence == int.MaxValue ||
                !Layout.TryGetPlacement(sourceInstanceId, out InventoryPlacement source) ||
                source.Item.DefinitionId != StoneItemContent.DefinitionId || quantity >= source.Item.Quantity) return false;
            string identity = RunState.GetSplitItemId(splitSequence + 1);
            if (Layout.TryGetPlacement(identity, out _)) return false;
            var placements = Layout.Placements.Where(value => value.Item.InstanceId != sourceInstanceId).ToList();
            placements.Add(WithQuantity(source, source.Item.Quantity - quantity));
            placements.Add(new InventoryPlacement(new ItemInstanceState(identity, StoneItemContent.DefinitionId, quantity), container, column, row));
            if (!content.TryCreateInventory(placements, out InventoryState next, out _)) return false;
            transfers.Add(new InventoryPileTransfer(sourceInstanceId, identity, quantity, actions.Count));
            splitSequence++;
            Layout = next;
            return true;
        }

        private static InventoryPlacement WithQuantity(InventoryPlacement placement, int quantity) => new InventoryPlacement(
            new ItemInstanceState(placement.Item.InstanceId, placement.Item.DefinitionId, quantity),
            placement.Container, placement.Column, placement.Row);

        /// <summary>Proposes a complete rearrangement of all survivors without consuming the two-action budget.</summary>
        /// <returns>False with the same draft layout when identity, geometry or pocket compatibility is invalid.</returns>
        public bool TryRepack(IEnumerable<InventoryPlacement> placements)
        {
            if (!Layout.TryRepack(placements, out InventoryState next, out _)) return false;
            Layout = next;
            return true;
        }

        /// <summary>Copies a complete payload; it is still subject to live revision, content and state validation.</summary>
        /// <returns>An immutable proposal with only instance references, action kinds and final owners/anchors.</returns>
        public ManageInventoryCommand CreateCommand()
        {
            return new ManageInventoryCommand(ExpectedRevision, actions, Layout.Placements.Select(value =>
                new InventoryLayoutEntry(value.Item.InstanceId, value.Container == InventoryContainer.MainGrid
                    ? InventoryLayoutEntry.MainGrid : value.Container == InventoryContainer.LeftPocket
                        ? InventoryLayoutEntry.LeftPocket : InventoryLayoutEntry.RightPocket, value.Column, value.Row)), transfers);
        }
    }
}