using System;

namespace HallowBlaze.Core.World
{
    /// <summary>Identifies the lessons allowed on a segment without affecting generation identity.</summary>
    [Flags]
    public enum SegmentLessons
    {
        /// <summary>No tutorial cards are observed on the segment.</summary>
        None = 0,
        /// <summary>Explain the satiety cost of a successful step.</summary>
        Movement = 1,
        /// <summary>Explain an actual satiety gain from food.</summary>
        Food = 2
    }

    /// <summary>Identifies one authored board position on a road independently of its list index.</summary>
    public sealed class RouteSegmentDefinition
    {
        /// <summary>Creates a segment with migration-sensitive textual generation identity.</summary>
        /// <exception cref="ArgumentException">An identifier is blank or has surrounding whitespace.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The generation version is not positive.</exception>
        public RouteSegmentDefinition(string segmentId, string generationConfigurationId, int generationVersion,
            SegmentLessons lessons = SegmentLessons.None)
        {
            RequireId(segmentId, nameof(segmentId));
            RequireId(generationConfigurationId, nameof(generationConfigurationId));
            if (generationVersion <= 0)
                throw new ArgumentOutOfRangeException(nameof(generationVersion));
            SegmentId = segmentId;
            GenerationConfigurationId = generationConfigurationId;
            GenerationVersion = generationVersion;
            if ((lessons & ~(SegmentLessons.Movement | SegmentLessons.Food)) != 0)
                throw new ArgumentOutOfRangeException(nameof(lessons));
            Lessons = lessons;
        }

        /// <summary>Gets the globally unique published segment ID, never an ordinal cursor.</summary>
        public string SegmentId { get; }
        /// <summary>Gets the stable generator configuration key, not an asset reference.</summary>
        public string GenerationConfigurationId { get; }
        /// <summary>Gets the positive version of the generation contract.</summary>
        public int GenerationVersion { get; }
        /// <summary>Gets the opt-in cards eligible to appear on this board.</summary>
        public SegmentLessons Lessons { get; }

        private static void RequireId(string value, string parameter)
        {
            if (string.IsNullOrWhiteSpace(value) || !string.Equals(value, value.Trim(), StringComparison.Ordinal))
                throw new ArgumentException("A stable ID without surrounding whitespace is required.", parameter);
        }
    }

    /// <summary>Identifies a guaranteed tool independently of the entity or instance created in a run.</summary>
    public sealed class ToolSourceDefinition
    {
        /// <summary>Binds a stable source and tool definition to one physical directed segment.</summary>
        public ToolSourceDefinition(string sourceId, string toolDefinitionId, string edgeId, string segmentId)
        {
            SourceId = RequireId(sourceId, nameof(sourceId));
            ToolDefinitionId = RequireId(toolDefinitionId, nameof(toolDefinitionId));
            EdgeId = RequireId(edgeId, nameof(edgeId));
            SegmentId = RequireId(segmentId, nameof(segmentId));
        }

        /// <summary>Gets the persistent discovery and depletion key.</summary>
        public string SourceId { get; }
        /// <summary>Gets the tool type, not a run instance.</summary>
        public string ToolDefinitionId { get; }
        /// <summary>Gets the directed road owning the source.</summary>
        public string EdgeId { get; }
        /// <summary>Gets the exact physical segment owning the source.</summary>
        public string SegmentId { get; }

        private static string RequireId(string value, string parameter) =>
            string.IsNullOrWhiteSpace(value) || value != value.Trim()
                ? throw new ArgumentException("A stable ID without surrounding whitespace is required.", parameter)
                : value;
    }
}