namespace HallowBlaze.Core.State
{
    /// <summary>Immutable run-local item identity; shared definitions never own inventory placement.</summary>
    public sealed class ItemInstanceState
    {
        /// <summary>Materializes a detached identity without allocating, placing, or consuming an item.</summary>
        /// <param name="instanceId">Stable run-local ID; the containing inventory rejects duplicates.</param>
        /// <param name="definitionId">Stable content reference; the containing inventory verifies catalogue membership.</param>
        /// <param name="quantity">Positive unit count; the trusted definition validates its maximum on ownership.</param>
        /// <exception cref="InventoryValidationException">An ID is invalid or quantity is nonpositive.</exception>
        public ItemInstanceState(string instanceId, string definitionId, int quantity = 1)
        {
            ItemDefinition.RequireId(instanceId, nameof(instanceId));
            ItemDefinition.RequireId(definitionId, nameof(definitionId));
            if (quantity <= 0)
                throw new InventoryValidationException(
                    new InventoryDiagnostic(InventoryErrorCode.InvalidQuantity, instanceId, definitionId), nameof(quantity));
            InstanceId = instanceId;
            DefinitionId = definitionId;
            Quantity = quantity;
        }

        /// <summary>Gets the stable identity within its run, distinct from the content ID.</summary>
        public string InstanceId { get; }
        /// <summary>Gets the referenced shared content ID.</summary>
        public string DefinitionId { get; }
        /// <summary>Gets the owned unit count; consuming the last unit removes the instance rather than retaining zero.</summary>
        public int Quantity { get; }
    }
}