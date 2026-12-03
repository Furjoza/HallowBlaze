using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace HallowBlaze.Core.State
{
    /// <summary>Durable at-most-once intro state; Consumed must be saved before rendering.</summary>
    public enum DayIntroState
    {
        /// <summary>The service has not committed consumption.</summary>
        Pending,
        /// <summary>Recovery must not render the intro again.</summary>
        Consumed
    }

    /// <summary>State-owned scalar copy of a segment's published generation identity.</summary>
    public sealed class RouteSegmentState
    {
        /// <summary>Copies validated identity without a World or Unity dependency.</summary>
        public RouteSegmentState(string segmentId, string generationConfigurationId, int generationVersion)
        {
            TravelHistoryEntry.RequireId(segmentId, nameof(segmentId));
            TravelHistoryEntry.RequireId(generationConfigurationId, nameof(generationConfigurationId));
            if (generationVersion <= 0)
                throw new ArgumentOutOfRangeException(nameof(generationVersion));
            SegmentId = segmentId;
            GenerationConfigurationId = generationConfigurationId;
            GenerationVersion = generationVersion;
        }
        /// <summary>Gets the published segment ID, not its list position.</summary>
        public string SegmentId { get; }
        /// <summary>Gets the stable generation configuration.</summary>
        public string GenerationConfigurationId { get; }
        /// <summary>Gets the positive generation version.</summary>
        public int GenerationVersion { get; }
    }

    /// <summary>
    /// Detached travel snapshot. Cursor equals completed segments; destination remains unreached.
    /// Retains the first observable resource snapshot for each visited segment.
    /// </summary>
    public sealed class ActiveRouteLegState
    {
        /// <summary>Validates and copies a whole active travel snapshot before publication.</summary>
        /// <exception cref="ArgumentException">Identity, progress or intro fields contradict each other.</exception>
        public ActiveRouteLegState(string legId, string edgeId, string fromNodeId, string toNodeId,
            IEnumerable<RouteSegmentState> segments, int dayNumber, int segmentIndex = 0,
            int completedSegmentCount = 0, DayIntroState introState = DayIntroState.Pending, RouteBoardPlan boardPlan = null,
            IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>> resourceObservations = null)
        {
            TravelHistoryEntry.RequireId(legId, nameof(legId));
            TravelHistoryEntry.RequireId(edgeId, nameof(edgeId));
            TravelHistoryEntry.RequireId(fromNodeId, nameof(fromNodeId));
            TravelHistoryEntry.RequireId(toNodeId, nameof(toNodeId));
            if (segments == null)
                throw new ArgumentNullException(nameof(segments));
            List<RouteSegmentState> copy = new List<RouteSegmentState>(segments);
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (RouteSegmentState segment in copy)
                if (segment == null || !ids.Add(segment.SegmentId))
                    throw new ArgumentException("Segments must be non-null and unique.", nameof(segments));
            if (copy.Count == 0 || dayNumber <= 0 || segmentIndex < 0 || segmentIndex >= copy.Count ||
                completedSegmentCount != segmentIndex || !Enum.IsDefined(typeof(DayIntroState), introState) ||
                (introState == DayIntroState.Pending && segmentIndex != 0))
                throw new ArgumentException("Invalid active-leg progress, day or intro state.");
            if (boardPlan != null)
            {
                if (boardPlan.LegId != legId || boardPlan.EdgeId != edgeId) throw new ArgumentException("The board plan belongs to another leg.");
                foreach (RouteBoardSelection selected in boardPlan.Selections)
                {
                    RouteSegmentState segment = copy.Find(candidate => candidate.SegmentId == selected.SegmentId);
                    if (segment == null || segment.GenerationConfigurationId != selected.ConfigurationId || segment.GenerationVersion != selected.ConfigurationVersion)
                        throw new ArgumentException("The board plan does not match the retained segment configurations.");
                }
            }
            LegId = legId;
            EdgeId = edgeId;
            FromNodeId = fromNodeId;
            ToNodeId = toNodeId;
            Segments = copy.AsReadOnly();
            DayNumber = dayNumber;
            SegmentIndex = segmentIndex;
            CompletedSegmentCount = completedSegmentCount;
            IntroState = introState;
            BoardPlan = boardPlan;
            var observations = new Dictionary<string, IReadOnlyDictionary<string, int>>(StringComparer.Ordinal);
            var totals = new Dictionary<string, int>(StringComparer.Ordinal);
            if (resourceObservations != null)
            {
                foreach (var observation in resourceObservations)
                {
                    int index = copy.FindIndex(segment => segment.SegmentId == observation.Key);
                    if (index < 0 || index > segmentIndex || introState != DayIntroState.Consumed || observation.Value == null)
                        throw new ArgumentException("Resource observations must belong to visited segments.", nameof(resourceObservations));
                    var counts = new Dictionary<string, int>(StringComparer.Ordinal);
                    foreach (var count in observation.Value)
                    {
                        TravelHistoryEntry.RequireId(count.Key, nameof(resourceObservations));
                        int previous = totals.GetValueOrDefault(count.Key);
                        if (count.Value < 0 || count.Value > int.MaxValue - previous)
                            throw new ArgumentException("Observed counts must have a nonnegative, representable total.", nameof(resourceObservations));
                        totals[count.Key] = previous + count.Value;
                        counts.Add(count.Key, count.Value);
                    }
                    observations.Add(observation.Key, new ReadOnlyDictionary<string, int>(counts));
                }
            }
            ResourceObservations = new ReadOnlyDictionary<string, IReadOnlyDictionary<string, int>>(observations);
        }
        /// <summary>Gets the unique run-local traversal identity.</summary>
        public string LegId { get; }
        /// <summary>Gets the directed road being traversed.</summary>
        public string EdgeId { get; }
        /// <summary>Gets the still-reached source checkpoint.</summary>
        public string FromNodeId { get; }
        /// <summary>Gets the unreached destination.</summary>
        public string ToNodeId { get; }
        /// <summary>Gets copied, ordered generation identities.</summary>
        public IReadOnlyList<RouteSegmentState> Segments { get; }
        /// <summary>Gets the one-based day shared by every segment.</summary>
        public int DayNumber { get; }
        /// <summary>Gets the zero-based cursor used for order, never identity.</summary>
        public int SegmentIndex { get; }
        /// <summary>Gets progress, exactly equal to the current cursor.</summary>
        public int CompletedSegmentCount { get; }
        /// <summary>Gets durable intro consumption.</summary>
        public DayIntroState IntroState { get; }
        /// <summary>Gets the frozen authored choices for this whole leg, or null for older/generated-only travel.</summary>
        public RouteBoardPlan BoardPlan { get; }
        /// <summary>Gets detached first observations by segment. An empty recorded segment differs from an unobserved one.</summary>
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>> ResourceObservations { get; }
        /// <summary>Gets the current stable segment.</summary>
        public RouteSegmentState CurrentSegment => Segments[SegmentIndex];
        /// <summary>Gets whether the current segment is final.</summary>
        public bool IsFinalSegment => SegmentIndex == Segments.Count - 1;

        /// <summary>Returns a snapshot including the current board's observable counts, or this instance on repeat observation.</summary>
        public ActiveRouteLegState ObserveCurrentResources(IReadOnlyDictionary<string, int> counts)
        {
            if (ResourceObservations.ContainsKey(CurrentSegment.SegmentId)) return this;
            var observations = new Dictionary<string, IReadOnlyDictionary<string, int>>(ResourceObservations, StringComparer.Ordinal)
            {
                [CurrentSegment.SegmentId] = counts ?? throw new ArgumentNullException(nameof(counts))
            };
            return new ActiveRouteLegState(LegId, EdgeId, FromNodeId, ToNodeId, Segments, DayNumber,
                SegmentIndex, CompletedSegmentCount, IntroState, BoardPlan, observations);
        }

        /// <summary>Summarizes only observed boards; a complete sample requires coverage of the entire leg.</summary>
        public RouteResourceObservation SummarizeResources(string runId, bool completed)
        {
            if (ResourceObservations.Count == 0 || (completed && ResourceObservations.Count != Segments.Count)) return null;
            var totals = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var board in ResourceObservations.Values)
                foreach (var count in board)
                    totals[count.Key] = checked(totals.GetValueOrDefault(count.Key) + count.Value);
            return new RouteResourceObservation(runId, LegId, EdgeId, ResourceObservations.Count, Segments.Count, completed, totals);
        }

        internal ActiveRouteLegState WithProgress(int index, DayIntroState intro) =>
            new ActiveRouteLegState(LegId, EdgeId, FromNodeId, ToNodeId, Segments, DayNumber, index, index, intro, BoardPlan, ResourceObservations);

        internal ActiveRouteLegState WithBoardPlan(RouteBoardPlan plan) =>
            new ActiveRouteLegState(LegId, EdgeId, FromNodeId, ToNodeId, Segments, DayNumber, SegmentIndex, CompletedSegmentCount, IntroState, plan, ResourceObservations);
    }

    /// <summary>Retains the exact displaced tool at one consumed source for this traversal.</summary>
    public sealed class ToolSourceExchange
    {
        /// <summary>Associates a concrete displaced tool with the taken source and current traversal.</summary>
        public ToolSourceExchange(string sourceId, string legId, ToolInstanceState tool)
        {
            TravelHistoryEntry.RequireId(sourceId, nameof(sourceId));
            TravelHistoryEntry.RequireId(legId, nameof(legId));
            SourceId = sourceId;
            LegId = legId;
            Tool = tool ?? throw new ArgumentNullException(nameof(tool));
        }
        /// <summary>Gets the fixed source key, not ownership of the displaced tool.</summary>
        public string SourceId { get; }
        /// <summary>Gets the traversal in which the exchange occurred.</summary>
        public string LegId { get; }
        /// <summary>Gets the original identity, definition and charges of the tool left behind.</summary>
        public ToolInstanceState Tool { get; }
    }

    /// <summary>Immutable observable counts for one directed traversal, not a future loot guarantee.</summary>
    public sealed class RouteResourceObservation
    {
        /// <summary>Creates a detached sample; a completed sample must cover every board.</summary>
        public RouteResourceObservation(string runId, string legId, string edgeId, int observedBoards,
            int totalBoards, bool completed, IReadOnlyDictionary<string, int> counts)
        {
            TravelHistoryEntry.RequireId(runId, nameof(runId));
            TravelHistoryEntry.RequireId(legId, nameof(legId));
            TravelHistoryEntry.RequireId(edgeId, nameof(edgeId));
            if (observedBoards < 1 || observedBoards > totalBoards || (completed && observedBoards != totalBoards))
                throw new ArgumentException("Inconsistent route observation coverage.");
            var copy = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var entry in counts ?? throw new ArgumentNullException(nameof(counts)))
            {
                TravelHistoryEntry.RequireId(entry.Key, nameof(counts));
                if (entry.Value < 0) throw new ArgumentException("Observed counts must be nonnegative.", nameof(counts));
                copy.Add(entry.Key, entry.Value);
            }
            RunId = runId;
            LegId = legId;
            EdgeId = edgeId;
            ObservedBoards = observedBoards;
            TotalBoards = totalBoards;
            Completed = completed;
            Counts = new ReadOnlyDictionary<string, int>(copy);
        }

        /// <summary>Gets the persistent run identity.</summary>
        public string RunId { get; }
        /// <summary>Gets the run-local traversal identity.</summary>
        public string LegId { get; }
        /// <summary>Gets the directed edge that was actually visited.</summary>
        public string EdgeId { get; }
        /// <summary>Gets the number of boards that provided a snapshot.</summary>
        public int ObservedBoards { get; }
        /// <summary>Gets the length retained for this traversal.</summary>
        public int TotalBoards { get; }
        /// <summary>Gets whether arrival and complete coverage were both established.</summary>
        public bool Completed { get; }
        /// <summary>Gets observable instance counts, including confirmed zeros, not buff magnitudes.</summary>
        public IReadOnlyDictionary<string, int> Counts { get; }
    }
}