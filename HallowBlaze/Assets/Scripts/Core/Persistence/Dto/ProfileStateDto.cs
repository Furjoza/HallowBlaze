using System;
using Newtonsoft.Json;

namespace HallowBlaze.Core.Persistence.Dto
{
    /// <summary>
    /// Represents the versioned persisted form of durable profile state.
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public class ProfileStateDto
    {
        /// <summary>Identifies the only profile schema accepted by the current mapper.</summary>
        public const int CurrentSchemaVersion = 2;

        [JsonProperty("schemaVersion", Required = Required.Always, Order = 1)]
        public int SchemaVersion { get; set; } = CurrentSchemaVersion;

        [JsonProperty("profileId", Required = Required.Always, Order = 2)]
        public string ProfileId { get; set; } = string.Empty;

        [JsonProperty("worldDefinitionId", Required = Required.Always, Order = 3)]
        public string WorldDefinitionId { get; set; } = string.Empty;

        [JsonProperty("worldDefinitionVersion", Required = Required.Always, Order = 4)]
        public int WorldDefinitionVersion { get; set; }

        /// <summary>Gets or sets persisted node knowledge in first-discovery order.</summary>
        [JsonProperty("nodeDiscoveries", Required = Required.Always, Order = 5)]
        public NodeDiscoveryDto[] NodeDiscoveries { get; set; } =
            Array.Empty<NodeDiscoveryDto>();

        /// <summary>Gets or sets persisted edge knowledge in first-discovery order.</summary>
        [JsonProperty("edgeDiscoveries", Required = Required.Always, Order = 6)]
        public EdgeDiscoveryDto[] EdgeDiscoveries { get; set; } =
            Array.Empty<EdgeDiscoveryDto>();

        [JsonProperty("discoveredFactIds", Required = Required.Always, Order = 7)]
        public string[] DiscoveredFactIds { get; set; } = Array.Empty<string>();

        [JsonProperty("persistentNoteIds", Required = Required.Always, Order = 8)]
        public string[] PersistentNoteIds { get; set; } = Array.Empty<string>();

        [JsonProperty("runSummaries", Required = Required.Always, Order = 9)]
        public ProfileRunSummaryDto[] RunSummaries { get; set; } =
            Array.Empty<ProfileRunSummaryDto>();
    }

    [JsonObject(MemberSerialization.OptIn)]
    internal class ProfileStateV3Dto : ProfileStateDto
    {
        internal new const int CurrentSchemaVersion = 3;
        [JsonProperty("routeResourceObservations", Required = Required.Always, Order = 10)]
        public RouteResourceObservationDto[] Observations { get; set; }
    }

    [JsonObject(MemberSerialization.OptIn)]
    internal class RunStateV10Dto : RunStateV9Dto
    {
        internal new const int CurrentSchemaVersion = 10;
        [JsonProperty("activeResourceObservations", Required = Required.Always, Order = 20)]
        public SegmentResourceObservationDto[] ActiveObservations { get; set; }
        [JsonProperty("completedResourceObservations", Required = Required.Always, Order = 21)]
        public RouteResourceObservationDto[] CompletedObservations { get; set; }
    }

    [JsonObject(MemberSerialization.OptIn)]
    internal sealed class ProfileStateV4Dto : ProfileStateV3Dto
    {
        internal new const int CurrentSchemaVersion = 4;
        [JsonProperty("discoveredToolSourceIds", Required = Required.Always, Order = 11)]
        public string[] DiscoveredToolSourceIds { get; set; }
    }

    [JsonObject(MemberSerialization.OptIn)]
    internal sealed class RunStateV11Dto : RunStateV10Dto
    {
        internal new const int CurrentSchemaVersion = 11;
        [JsonProperty("takenToolSourceIds", Required = Required.Always, Order = 22)]
        public string[] TakenToolSourceIds { get; set; }
        [JsonProperty("toolSourceExchanges", Required = Required.Always, Order = 23)]
        public ToolSourceExchangeDto[] ToolSourceExchanges { get; set; }
    }

    [JsonObject(MemberSerialization.OptIn)]
    internal sealed class ToolSourceExchangeDto
    {
        [JsonProperty("sourceId", Required = Required.Always)] public string SourceId { get; set; }
        [JsonProperty("legId", Required = Required.Always)] public string LegId { get; set; }
        [JsonProperty("instanceId", Required = Required.Always)] public string InstanceId { get; set; }
        [JsonProperty("definitionId", Required = Required.Always)] public string DefinitionId { get; set; }
        [JsonProperty("charges", Required = Required.Always)] public int Charges { get; set; }
    }

    [JsonObject(MemberSerialization.OptIn)]
    internal sealed class SegmentResourceObservationDto
    {
        [JsonProperty("segmentId", Required = Required.Always)] public string SegmentId { get; set; }
        [JsonProperty("counts", Required = Required.Always)] public ResourceCountDto[] Counts { get; set; }
    }

    [JsonObject(MemberSerialization.OptIn)]
    internal sealed class RouteResourceObservationDto
    {
        [JsonProperty("runId", Required = Required.Always)] public string RunId { get; set; }
        [JsonProperty("legId", Required = Required.Always)] public string LegId { get; set; }
        [JsonProperty("edgeId", Required = Required.Always)] public string EdgeId { get; set; }
        [JsonProperty("observedBoards", Required = Required.Always)] public int ObservedBoards { get; set; }
        [JsonProperty("totalBoards", Required = Required.Always)] public int TotalBoards { get; set; }
        [JsonProperty("completed", Required = Required.Always)] public bool Completed { get; set; }
        [JsonProperty("counts", Required = Required.Always)] public ResourceCountDto[] Counts { get; set; }
    }

    [JsonObject(MemberSerialization.OptIn)]
    internal sealed class ResourceCountDto
    {
        [JsonProperty("familyId", Required = Required.Always)] public string FamilyId { get; set; }
        [JsonProperty("count", Required = Required.Always)] public int Count { get; set; }
    }

    /// <summary>
    /// Persists one known node and its monotonic discovery state.
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class NodeDiscoveryDto
    {
        /// <summary>Gets or sets the stable ID of the known world node.</summary>
        [JsonProperty("nodeId", Required = Required.Always, Order = 1)]
        public string NodeId { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable textual node discovery state.</summary>
        [JsonProperty("state", Required = Required.Always, Order = 2)]
        public string State { get; set; } = string.Empty;
    }

    /// <summary>
    /// Persists one known directed edge and its monotonic discovery state.
    /// </summary>
    [JsonObject(MemberSerialization.OptIn)]
    public sealed class EdgeDiscoveryDto
    {
        /// <summary>Gets or sets the stable ID of the known directed edge.</summary>
        [JsonProperty("edgeId", Required = Required.Always, Order = 1)]
        public string EdgeId { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable textual edge discovery state.</summary>
        [JsonProperty("state", Required = Required.Always, Order = 2)]
        public string State { get; set; } = string.Empty;
    }

    [JsonObject(MemberSerialization.OptIn)]
    public sealed class ProfileRunSummaryDto
    {
        [JsonProperty("runId", Required = Required.Always, Order = 1)]
        public string RunId { get; set; } = string.Empty;

        [JsonProperty("daysSurvived", Required = Required.Always, Order = 2)]
        public int DaysSurvived { get; set; }

        [JsonProperty("status", Required = Required.Always, Order = 3)]
        public string Status { get; set; } = string.Empty;
    }
}