using System.Collections.Generic;
using HallowBlaze.Core.Board.Primitives;

namespace HallowBlaze.Core.Turns.Contracts
{
    /// <summary>The two admitted item actions; rearranging remaining items does not consume this budget.</summary>
    public enum InventoryItemActionKind
    {
        /// <summary>Consumes one unit and applies its trusted restoration or targeted impact before the shared turn cost.</summary>
        Use,
        /// <summary>Destroys the entire selected item/pile without creating a ground entity or applying an effect.</summary>
        Discard
    }

    /// <summary>One ordered action on an existing carried identity, not on a definition or a board entity.</summary>
    public sealed class InventoryItemAction
    {
        /// <summary>Captures one observed use/discard; only stone Use admits a landing and consumes one pile unit.</summary>
        public InventoryItemAction(InventoryItemActionKind kind, string instanceId, GridPosition? landing = null, int expectedQuantity = 1)
        { Kind = kind; InstanceId = instanceId; Landing = landing; ExpectedQuantity = expectedQuantity; }
        /// <summary>Gets the requested action; unsupported enum values reject without effects.</summary>
        public InventoryItemActionKind Kind { get; }
        /// <summary>Gets the exact carried identity; no alternate item is selected on rejection.</summary>
        public string InstanceId { get; }
        /// <summary>Gets the exact stone landing, or null for ordinary Use/Discard.</summary>
        public GridPosition? Landing { get; }
        /// <summary>Gets the observed quantity immediately before this ordered action.</summary>
        public int ExpectedQuantity { get; }
    }

    /// <summary>One explicit stone-only quantity transfer sequenced between ordered item actions.</summary>
    public sealed class InventoryPileTransfer
    {
        /// <summary>Captures a merge or split; resolver derives content, capacity and exact fresh split identities.</summary>
        public InventoryPileTransfer(string sourceInstanceId, string destinationInstanceId, int quantity, int afterActionCount)
        { SourceInstanceId = sourceInstanceId; DestinationInstanceId = destinationInstanceId; Quantity = quantity; AfterActionCount = afterActionCount; }
        /// <summary>Gets the exact existing source at this operation's position.</summary>
        public string SourceInstanceId { get; }
        /// <summary>Gets the existing merge destination or next split-sequence identity.</summary>
        public string DestinationInstanceId { get; }
        /// <summary>Gets positive units to move without exceeding five at the destination.</summary>
        public int Quantity { get; }
        /// <summary>Gets the number of item actions before this transfer, from zero to two.</summary>
        public int AfterActionCount { get; }
    }

    /// <summary>A proposed owner and anchor, never a trusted item definition or mutable inventory snapshot.</summary>
    public sealed class InventoryLayoutEntry
    {
        /// <summary>Stable main-grid destination.</summary>
        public const string MainGrid = "main-grid";
        /// <summary>Stable left-pocket destination.</summary>
        public const string LeftPocket = "left-pocket";
        /// <summary>Stable right-pocket destination.</summary>
        public const string RightPocket = "right-pocket";
        /// <summary>Captures one proposed remaining item location; invalid references/geometry reject at resolution.</summary>
        public InventoryLayoutEntry(string instanceId, string containerId, int column = 0, int row = 0)
        { InstanceId = instanceId; ContainerId = containerId; Column = column; Row = row; }
        /// <summary>Gets the carried instance reference, not a client-supplied definition.</summary>
        public string InstanceId { get; }
        /// <summary>Gets one of the three stable destination IDs.</summary>
        public string ContainerId { get; }
        /// <summary>Gets the horizontal grid anchor; pocket anchors must be zero.</summary>
        public int Column { get; }
        /// <summary>Gets the vertical grid anchor; pocket anchors must be zero.</summary>
        public int Row { get; }
    }

    /// <summary>One immutable complete bag proposal: zero to two ordered actions and the exact layout of all survivors.</summary>
    public sealed class ManageInventoryCommand : PlayerCommand
    {
        /// <summary>Copies both sequences; malformed/null payloads remain representable for cost-free resolver rejection.</summary>
        /// <param name="expectedRevision">The committed revision observed when the draft opened.</param>
        /// <param name="actions">Ordered Use/Discard actions; repeated stone uses require the exact decremented quantity.</param>
        /// <param name="finalLayout">Exactly every remaining identity with one final owner/anchor.</param>
        /// <param name="pileTransfers">Explicit transfers ordered by their action boundary; null means none.</param>
        public ManageInventoryCommand(int expectedRevision, IEnumerable<InventoryItemAction> actions,
            IEnumerable<InventoryLayoutEntry> finalLayout, IEnumerable<InventoryPileTransfer> pileTransfers = null)
        {
            ExpectedRevision = expectedRevision;
            Actions = actions == null ? null : new List<InventoryItemAction>(actions).AsReadOnly();
            FinalLayout = finalLayout == null ? null : new List<InventoryLayoutEntry>(finalLayout).AsReadOnly();
            PileTransfers = new List<InventoryPileTransfer>(pileTransfers ?? new InventoryPileTransfer[0]).AsReadOnly();
        }
        /// <summary>Gets the inventory intent tag; quick-use modifiers are not part of this payload.</summary>
        public override string CommandType => "ManageInventory";
        /// <summary>Gets the revision that must still match; accepted no-op finishes also invalidate it.</summary>
        public int ExpectedRevision { get; }
        /// <summary>Gets detached ordered actions, or null for a malformed proposal.</summary>
        public IReadOnlyList<InventoryItemAction> Actions { get; }
        /// <summary>Gets detached final ownership, or null for a malformed proposal.</summary>
        public IReadOnlyList<InventoryLayoutEntry> FinalLayout { get; }
        /// <summary>Gets conserved transfers between actions; transfers never spend the two-action budget.</summary>
        public IReadOnlyList<InventoryPileTransfer> PileTransfers { get; }
    }
}