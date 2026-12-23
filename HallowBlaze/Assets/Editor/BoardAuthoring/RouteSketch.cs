using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using HallowBlaze.Core.Generation;
using HallowBlaze.Core.Generation.Pipeline;
using HallowBlaze.Core.World;
using HallowBlaze.Core.World.Validation;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HallowBlaze.Editor.BoardAuthoring
{
    /// <summary>An editor-only draft of an immutable world, with display labels kept separate from stable IDs.</summary>
    public sealed class RouteSketch
    {
        internal const string Extension = ".route-sketch.json";
        internal static string ForestBiome => BiomeDefinition.Forest.Id;
        internal static string ColdBiome => BiomeDefinition.ColdZone.Id;
        internal static string BiomeName(string biomeId) => BiomeDefinition.Resolve(biomeId)?.DisplayName ?? "Not selected";
        private readonly Dictionary<string, string> labels;

        private RouteSketch(WorldDefinition world, Dictionary<string, string> labels)
        {
            World = world;
            this.labels = labels;
        }

        /// <summary>Gets the current detached world without editor labels or publication side effects.</summary>
        public WorldDefinition World { get; private set; }
        /// <summary>Gets diagnostics from the same validator used by the world catalogue tooling.</summary>
        public WorldGraphValidationResult Validate() => WorldGraphValidator.Validate(World);

        /// <summary>Copies the nodes, directed edges and exact segments into a new draft-only world identity.</summary>
        public static RouteSketch Copy(WorldDefinition source) => new RouteSketch(new WorldDefinition(
            NewId("sketch"), 1, source.StartNodeId, source.GoalNodeId, source.Nodes, source.Edges),
            new Dictionary<string, string>(StringComparer.Ordinal));

        /// <summary>Gets an explicit user label or the original stable ID.</summary>
        public string Label(string id) => labels.TryGetValue(id, out string value) ? value : id;

        /// <summary>Gets the explicitly selected biome ID for a directed road, or null when unset.</summary>
        public string RoadBiome(string edgeId) => RequireEdge(edgeId).Biome?.Id;

        /// <summary>Sets or clears a directed road's draft biome without changing its segments, generation, or assignment identity.</summary>
        /// <exception cref="ArgumentException">The road or non-null biome ID is unknown.</exception>
        public void SetRoadBiome(string edgeId, string biomeId)
        {
            var edge = RequireEdge(edgeId);
            var updated = CopyRoad(edge, edge.Segments, biomeId);
            Replace(World.Nodes, World.Edges.Select(road => road.EdgeId == edgeId ? updated : road), World.GoalNodeId);
        }

        /// <summary>Changes only the author-facing label; an empty label restores the stable-ID display.</summary>
        public void Rename(string id, string label)
        {
            if (!World.TryGetNode(id, out _) && !World.TryGetEdge(id, out _) && !World.TryGetSegment(id, out _, out _))
                throw new ArgumentException("Unknown sketch element.", nameof(id));
            if (string.IsNullOrWhiteSpace(label) || label.Trim() == id) labels.Remove(id);
            else labels[id] = label.Trim();
        }

        /// <summary>Creates an unconnected node at an unused atlas cell using prototype terrain metadata.</summary>
        /// <exception cref="ArgumentException">The atlas cell is occupied.</exception>
        public string AddNode(int atlasX, int atlasY)
        {
            RequireFreeCell(atlasX, atlasY, null);
            var node = new WorldNodeDefinition(NewId("node"), atlasX, atlasY, 0, "trail", "temperate-forest");
            Replace(World.Nodes.Append(node), World.Edges, World.GoalNodeId);
            return node.NodeId;
        }

        /// <summary>Moves a node on the atlas without changing its identity, topology or travel distance.</summary>
        /// <exception cref="ArgumentException">The node does not exist or another node occupies the destination.</exception>
        public void MoveNode(string id, int atlasX, int atlasY)
        {
            RequireNode(id);
            RequireFreeCell(atlasX, atlasY, id);
            Replace(World.Nodes.Select(node => node.NodeId == id ? new WorldNodeDefinition(id, atlasX, atlasY,
                node.DistanceLayer, node.PlaceKind, node.BiomeFamily) : node), World.Edges, World.GoalNodeId);
        }

        /// <summary>Creates a directed road with one current ordinary generator segment.</summary>
        public string Connect(string fromId, string toId)
        {
            var from = RequireNode(fromId);
            var to = RequireNode(toId);
            if (fromId == toId) throw new ArgumentException("Select two different nodes.");
            var edge = new WorldEdgeDefinition(NewId("road"), fromId, toId, Direction(from, to),
                "clue.unrecorded", new[] { NewSegment() });
            Replace(World.Nodes, World.Edges.Append(edge), World.GoalNodeId, updateDistances: true);
            return edge.EdgeId;
        }

        /// <summary>Removes one directed road and its boards, retaining other roads, including any reverse connection.</summary>
        /// <returns>False without changes when the road does not exist.</returns>
        public bool RemoveRoad(string id)
        {
            if (!World.TryGetEdge(id, out var road)) return false;
            Replace(World.Nodes, World.Edges.Where(edge => edge.EdgeId != id), World.GoalNodeId, updateDistances: true);
            foreach (string removedId in road.Segments.Select(segment => segment.SegmentId).Prepend(id))
                if (!World.TryGetNode(removedId, out _) && !World.TryGetEdge(removedId, out _) && !World.TryGetSegment(removedId, out _, out _))
                    labels.Remove(removedId);
            return true;
        }

        /// <summary>Sets the draft destination without changing production victory rules.</summary>
        public void SetGoal(string id)
        {
            RequireNode(id);
            Replace(World.Nodes, World.Edges, id);
        }

        /// <summary>Appends one ordinary board and returns its permanently assigned draft segment ID.</summary>
        public string AddSegment(string edgeId)
        {
            var edge = RequireEdge(edgeId);
            var segment = NewSegment();
            ReplaceSegments(edge, edge.Segments.Append(segment));
            return segment.SegmentId;
        }

        /// <summary>Removes the selected board while retaining a nonempty route.</summary>
        public bool RemoveSegment(string edgeId, int index)
        {
            var edge = RequireEdge(edgeId);
            if (edge.SegmentCount <= 1 || index < 0 || index >= edge.SegmentCount) return false;
            ReplaceSegments(edge, edge.Segments.Where((_, position) => position != index));
            labels.Remove(edge.Segments[index].SegmentId);
            return true;
        }

        /// <summary>Reorders a board within its route without changing any segment ID or generation configuration.</summary>
        public bool MoveSegment(string edgeId, int index, int destination)
        {
            var edge = RequireEdge(edgeId);
            if (index < 0 || index >= edge.SegmentCount || destination < 0 || destination >= edge.SegmentCount || index == destination)
                return false;
            var segments = edge.Segments.ToList();
            var segment = segments[index];
            segments.RemoveAt(index);
            segments.Insert(destination, segment);
            ReplaceSegments(edge, segments);
            return true;
        }

        /// <summary>Outcome of following one explicit path, with separate macro-road and local-board totals.</summary>
        public readonly struct PathMeasure
        {
            internal PathMeasure(string end, int roads, long boards, bool reachesGoal)
            { End = end; Roads = roads; Boards = boards; ReachesGoal = reachesGoal; }
            /// <summary>Gets the last node reached by the chosen roads.</summary>
            public string End { get; }
            /// <summary>Gets the number of directed roads traversed.</summary>
            public int Roads { get; }
            /// <summary>Gets the sum of local boards across those roads.</summary>
            public long Boards { get; }
            /// <summary>Gets whether the explicit path reaches the draft goal.</summary>
            public bool ReachesGoal { get; }
        }

        /// <summary>Measures a contiguous directed path without choosing its roads or simulating travel.</summary>
        public PathMeasure MeasurePath(string origin, IEnumerable<string> edges)
        {
            RequireNode(origin);
            string end = origin;
            int roads = 0;
            long boards = 0;
            foreach (string id in edges)
            {
                var edge = RequireEdge(id);
                if (end == World.GoalNodeId || edge.FromNodeId != end)
                    throw new ArgumentException("Path must follow directed roads and stop at the draft goal.", nameof(edges));
                end = edge.ToNodeId;
                roads++;
                boards += edge.SegmentCount;
            }
            return new PathMeasure(end, roads, boards, end == World.GoalNodeId);
        }

        internal string ToJson()
        {
            var roadBiomes = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var road in World.Edges.Where(road => road.Biome != null)) roadBiomes.Add(road.EdgeId, road.Biome.Id);
            var data = new JObject
            {
                ["routeSketchVersion"] = roadBiomes.Count == 0 ? 1 : 2,
                ["world"] = JObject.Parse(WorldDefinitionJson.Serialize(WithoutBiomes())),
                ["labels"] = JObject.FromObject(new SortedDictionary<string, string>(labels, StringComparer.Ordinal))
            };
            if (roadBiomes.Count > 0) data["roadBiomes"] = JObject.FromObject(roadBiomes);
            return data.ToString(Formatting.Indented);
        }

        internal string ToBoardTargetJson()
        {
            var identityWorld = new WorldDefinition(World.WorldDefinitionId, World.Version, World.StartNodeId, World.GoalNodeId,
                World.Nodes, World.Edges.Select(road => CopyRoad(road, road.Segments.Select(segment =>
                    new RouteSegmentDefinition(segment.SegmentId, segment.GenerationConfigurationId, segment.GenerationVersion)), null)));
            using var hash = SHA256.Create();
            string fingerprint = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(WorldDefinitionJson.Serialize(identityWorld))))
                .Replace("-", "").ToLowerInvariant();
            return WorldDefinitionJson.Serialize(new WorldDefinition(World.WorldDefinitionId + "." + fingerprint, World.Version,
                World.StartNodeId, World.GoalNodeId, World.Nodes, World.Edges));
        }

        internal void SetLessons(string segmentId, SegmentLessons lessons)
        {
            if (!World.TryGetSegment(segmentId, out var selected, out var edge))
                throw new ArgumentException("Unknown segment: " + segmentId, nameof(segmentId));
            ReplaceSegments(edge, edge.Segments.Select(segment => segment == selected ?
                new RouteSegmentDefinition(segmentId, segment.GenerationConfigurationId, segment.GenerationVersion, lessons) : segment));
        }

        private WorldDefinition WithoutBiomes() => new WorldDefinition(World.WorldDefinitionId, World.Version,
            World.StartNodeId, World.GoalNodeId, World.Nodes, World.Edges.Select(road =>
                road.Biome == null ? road : CopyRoad(road, road.Segments, null)));

        internal static RouteSketch Read(string json)
        {
            using var reader = new JsonTextReader(new System.IO.StringReader(json)) { DateParseHandling = DateParseHandling.None };
            var data = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            long version = data["routeSketchVersion"]?.Type == JTokenType.Integer ? (long)data["routeSketchVersion"] : 0L;
            if (reader.Read() || (version != 1 && version != 2) || data.Count != version + 2 ||
                !(data["world"] is JObject world) || !(data["labels"] is JObject savedLabels) ||
                (version == 2 && !(data["roadBiomes"] is JObject)))
                throw new JsonSerializationException("Invalid or unsupported route sketch.");
            var definition = WorldDefinitionJson.Deserialize(world.ToString(Formatting.None));
            if (!definition.WorldDefinitionId.StartsWith("sketch.", StringComparison.Ordinal) || definition.Edges.Any(edge => edge.Biome != null))
                throw new JsonSerializationException("Route sketches need a detached world identity and separate biome choices.");
            var result = new RouteSketch(definition, new Dictionary<string, string>(StringComparer.Ordinal));
            foreach (JProperty label in savedLabels.Properties())
            {
                if (label.Value.Type != JTokenType.String) throw new JsonSerializationException("Invalid sketch label.");
                result.Rename(label.Name, (string)label.Value);
            }
            if (data["roadBiomes"] is JObject savedBiomes)
                foreach (JProperty biome in savedBiomes.Properties())
                {
                    if (biome.Value.Type != JTokenType.String || !definition.TryGetEdge(biome.Name, out _) ||
                        ((string)biome.Value != ForestBiome && (string)biome.Value != ColdBiome))
                        throw new JsonSerializationException("Invalid sketch road biome: " + biome.Name);
                    result.SetRoadBiome(biome.Name, (string)biome.Value);
                }
            return result;
        }

        private WorldNodeDefinition RequireNode(string id) => World.TryGetNode(id, out var node) ? node :
            throw new ArgumentException("Unknown node: " + id);

        private void RequireFreeCell(int atlasX, int atlasY, string except)
        {
            if (World.Nodes.Any(node => node.NodeId != except && node.AtlasX == atlasX && node.AtlasY == atlasY))
                throw new ArgumentException("Another node occupies this atlas cell.");
        }

        private WorldEdgeDefinition RequireEdge(string id) => World.TryGetEdge(id, out var edge) ? edge :
            throw new ArgumentException("Unknown road: " + id);
        private static string NewId(string kind) => kind + "." + Guid.NewGuid().ToString("N");
        private static RouteSegmentDefinition NewSegment() => new RouteSegmentDefinition(NewId("segment"),
            OrdinaryBoardGenerator.ConfigurationId, BoardGenerationPipeline.OrdinaryConfigurationVersion);

        private void ReplaceSegments(WorldEdgeDefinition edge, IEnumerable<RouteSegmentDefinition> segments) =>
            Replace(World.Nodes, World.Edges.Select(current => current.EdgeId == edge.EdgeId ?
                CopyRoad(edge, segments, edge.Biome?.Id) : current), World.GoalNodeId);

        private static WorldEdgeDefinition CopyRoad(WorldEdgeDefinition edge, IEnumerable<RouteSegmentDefinition> segments, string biomeId) =>
            new WorldEdgeDefinition(edge.EdgeId, edge.FromNodeId, edge.ToNodeId, edge.WorldDirection, edge.ClueKey, segments, biomeId);

        private void Replace(IEnumerable<WorldNodeDefinition> nodes, IEnumerable<WorldEdgeDefinition> edges, string goal, bool updateDistances = false)
        {
            var candidate = new WorldDefinition(World.WorldDefinitionId, World.Version, World.StartNodeId, goal, nodes, edges);
            if (updateDistances)
            {
                var distances = new Dictionary<string, int>(StringComparer.Ordinal) { [candidate.StartNodeId] = 0 };
                var queue = new Queue<string>();
                queue.Enqueue(candidate.StartNodeId);
                while (queue.Count > 0)
                {
                    string current = queue.Dequeue();
                    foreach (var edge in candidate.GetOutgoingEdges(current))
                        if (distances.TryAdd(edge.ToNodeId, distances[current] + 1)) queue.Enqueue(edge.ToNodeId);
                }
                candidate = new WorldDefinition(candidate.WorldDefinitionId, candidate.Version, candidate.StartNodeId, goal,
                    candidate.Nodes.Select(node => distances.TryGetValue(node.NodeId, out int layer) && layer != node.DistanceLayer
                        ? new WorldNodeDefinition(node.NodeId, node.AtlasX, node.AtlasY, layer, node.PlaceKind, node.BiomeFamily) : node), candidate.Edges);
            }
            World = candidate;
        }

        private static string Direction(WorldNodeDefinition from, WorldNodeDefinition to)
        {
            int horizontal = to.AtlasX.CompareTo(from.AtlasX);
            int vertical = to.AtlasY.CompareTo(from.AtlasY);
            string direction = (vertical > 0 ? "north" : vertical < 0 ? "south" : "") +
                (horizontal > 0 ? "east" : horizontal < 0 ? "west" : "");
            return direction.Length == 0 ? "unknown" : direction;
        }
    }
}