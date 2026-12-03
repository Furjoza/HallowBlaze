using Newtonsoft.Json;

namespace HallowBlaze.Core.Persistence.Dto
{
    /// <summary>Complete resource/travel boundary with required item quantities and committed split identity allocation.</summary>
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class RunStateV9Dto : RunStateV7Dto
    {
        /// <summary>Quantity-aware schema; older items migrate to one without a supply grant.</summary>
        public new const int CurrentSchemaVersion = 9;
        /// <summary>Creates an explicitly versioned quantity document.</summary>
        public RunStateV9Dto() { SchemaVersion = CurrentSchemaVersion; }
        /// <summary>Gets or sets complete carried ownership; drafts and ground state are not checkpoint snapshots.</summary>
        [JsonProperty("inventory", Required = Required.Always, Order = 20)] public InventoryV9Dto Inventory { get; set; }
    }

    /// <summary>Exact single-container ownership and durable revision/allocation state.</summary>
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class InventoryV9Dto
    {
        /// <summary>Gets or sets the nonnegative committed inventory revision.</summary>
        [JsonProperty("revision", Required = Required.Always)] public int Revision { get; set; }
        /// <summary>Gets or sets the nonnegative high-water mark of accepted split identities.</summary>
        [JsonProperty("splitSequence", Required = Required.Always)] public int SplitSequence { get; set; }
        /// <summary>Gets or sets unique instances with required positive, content-bounded quantities.</summary>
        [JsonProperty("items", Required = Required.Always)] public ItemInstanceV9Dto[] Items { get; set; }
        /// <summary>Gets or sets one anchor for each grid-owned instance.</summary>
        [JsonProperty("mainGrid", Required = Required.Always)] public InventoryAnchorDto[] MainGrid { get; set; }
        /// <summary>Gets or sets the exact left-pocket owner, explicitly null when empty.</summary>
        [JsonProperty("leftPocket", Required = Required.AllowNull)] public string LeftPocket { get; set; }
        /// <summary>Gets or sets the exact right-pocket owner, explicitly null when empty.</summary>
        [JsonProperty("rightPocket", Required = Required.AllowNull)] public string RightPocket { get; set; }
    }

    /// <summary>Stable run-local identity with quantity, never trusted effect data.</summary>
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class ItemInstanceV9Dto
    {
        /// <summary>Gets or sets the unique run-local textual identity.</summary>
        [JsonProperty("instanceId", Required = Required.Always)] public string InstanceId { get; set; }
        /// <summary>Gets or sets the exact caller-trusted content reference.</summary>
        [JsonProperty("definitionId", Required = Required.Always)] public string DefinitionId { get; set; }
        /// <summary>Gets or sets the required unit count; only stones may exceed one, up to five.</summary>
        [JsonProperty("quantity", Required = Required.Always)] public int Quantity { get; set; }
    }
}