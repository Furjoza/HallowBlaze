#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HallowBlaze.Core.Generation;
using HallowBlaze.Core.Generation.Landmarks;
using HallowBlaze.Core.Session;
using HallowBlaze.Core.State;
using HallowBlaze.Core.World;
using HallowBlaze.Core.World.Validation;
using UnityEditor;
using UnityEngine;

namespace HallowBlaze.Presentation.Runtime
{
    /// <summary>
    /// Owns one Editor-only, immutable authoring publication and external save root.
    /// A pending launch survives Play Mode entry; a running sandbox never survives an assembly reload.
    /// </summary>
    [InitializeOnLoad]
    public sealed class BoardAuthoringTestContext
    {
        private const string StateKey = "HallowBlaze.BoardAuthoring.PendingLaunch";
        private const string RootPrefix = "HallowBlaze-BoardTest-";
        private const string MarkerName = ".authoring-owner";
        private static BoardAuthoringTestContext current;
        private readonly LaunchData data;
        private readonly LandmarkPlacement placement;
        private readonly BoardAssignment assignment;
        private readonly Dictionary<string, BoardAssignment> routeAssignments;
        private readonly LandmarkTemplate sketchTowerTemplate;
        private readonly LandmarkPlacement sketchTowerPlacement;
        private readonly BoardPoolPublication poolPublication;
        private readonly RouteBoardPlan poolPlan;
        private readonly Dictionary<string, IReadOnlyDictionary<string, string>> routeResourceHints =
            new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
        private readonly Func<string, RunState> readRun;
        private object owner;
        private string expectedScene;
        private bool disposed;

        [Serializable]
        private sealed class LaunchData
        {
            public string WorldJson;
            public string TemplateJson;
            public string RunJson;
            public string SegmentId;
            public string VariantId;
            public string Root;
            public string Token;
            public bool Started;
            public bool Local;
            public string RunId;
            public int Seed;
            public int Health;
            public int Food;
            public bool EquipAxe;
            public bool Assigned;
            public string RouteEdgeId;
            public string[] SketchPath;
            public bool Expedition;
            public string[] ColdFloorRoadIds;
            public RouteEntry[] RouteEntries;
            public string PoolJson;
            public string[] PoolTemplates;
        }

        [Serializable]
        private sealed class PoolRouteIdentity { public string edgeId; }

        [Serializable]
        private sealed class RouteEntry
        {
            public string TemplateJson;
            public string AssignmentJson;
        }

        [Serializable]
        private sealed class LocalWorld
        {
            public string worldDefinitionId = "authoring.world";
            public int version = 1;
            public string startNodeId = "authoring.start";
            public string goalNodeId = "authoring.goal";
            public LocalNode[] nodes = { new LocalNode(), new LocalNode { nodeId = "authoring.goal", atlasY = 1, distanceLayer = 1, placeKind = "landmark" } };
            public LocalEdge[] edges = { new LocalEdge() };
        }

        [Serializable]
        private sealed class LocalNode
        {
            public string nodeId = "authoring.start";
            public int atlasX;
            public int atlasY;
            public int distanceLayer;
            public string placeKind = "shelter";
            public string biomeFamilyKey = "temperate-forest";
        }

        [Serializable]
        private sealed class LocalEdge
        {
            public string edgeId = "authoring.route";
            public string fromNodeId = "authoring.start";
            public string toNodeId = "authoring.goal";
            public string direction = "north";
            public string clueKey = "authoring.clue";
            public LocalSegment[] segments = { new LocalSegment() };
        }

        [Serializable]
        private sealed class LocalSegment
        {
            public string segmentId = "authoring.segment";
            public string generationConfigurationId;
            public int generationVersion;
        }

        static BoardAuthoringTestContext()
        {
            AssemblyReloadEvents.beforeAssemblyReload += BeforeAssemblyReload;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private BoardAuthoringTestContext(LaunchData data, Func<string, RunState> readRun)
        {
            this.data = data;
            this.readRun = readRun;
            if (!data.Local && readRun == null) throw new ArgumentNullException(nameof(readRun));
            World = WorldDefinitionJson.Deserialize(data.WorldJson);
            if (data.ColdFloorRoadIds?.Length > 0)
            {
                string targetRoad = World.TryGetSegment(data.SegmentId, out _, out var edge) ? edge.EdgeId : null;
                string[] allowedRoads = data.SketchPath?.Length > 0 ? data.SketchPath : new[] { data.RouteEdgeId ?? targetRoad };
                if (!data.Local || !World.WorldDefinitionId.StartsWith("sketch.", StringComparison.Ordinal) ||
                    data.ColdFloorRoadIds.Any(id => !World.TryGetEdge(id, out _) || !allowedRoads.Contains(id, StringComparer.Ordinal)))
                    throw new ArgumentException("Cold floor appearance must target a road in this sketch launch.");
            }
            if (!string.IsNullOrEmpty(data.PoolJson))
            {
                poolPublication = BoardPoolPublication.Read(data.WorldJson, data.PoolJson, data.PoolTemplates, OrdinaryBoardContent.CreateAuthoringCatalog());
                poolPlan = ReadInitialRun().ActiveLeg.BoardPlan;
                Template = data.PoolTemplates.Length == 0 ? null : BoardTemplateJson.ReadCompatible(data.PoolTemplates[0], OrdinaryBoardContent.CreateAuthoringCatalog());
                return;
            }
            if (data.Expedition || !string.IsNullOrEmpty(data.RouteEdgeId))
            {
                if (data.Expedition || IsSketchPath)
                {
                    var path = data.Expedition ? ValidateExpedition() : ValidateSketchPath();
                    RadioTowerLandmark.CreateToolSources(World);
                    if (path.Any(edge => edge.Segments.Any(segment => segment.GenerationConfigurationId == RadioTowerLandmark.ConfigurationId)))
                    {
                        if (!World.TryGetSegment(RadioTowerLandmark.ArrivalSegmentId, out var towerSegment, out var inbound) ||
                            inbound.EdgeId != RadioTowerLandmark.ArrivalEdgeId || inbound.ToNodeId != "landmark.radio-tower" ||
                            inbound.Segments[inbound.SegmentCount - 1].SegmentId != towerSegment.SegmentId ||
                            !RadioTowerLandmark.MatchesAxeSource(new BoardAddress(data.RunId, "preflight.tower", inbound.EdgeId,
                                towerSegment.SegmentId, 1, towerSegment.GenerationConfigurationId, towerSegment.GenerationVersion, data.Seed),
                                RadioTowerLandmark.AxeSourceId, "axe.basic"))
                            throw new ArgumentException("The landmark must use the exact prototype Radio Tower approach.");
                        sketchTowerTemplate = RadioTowerLandmark.Load().ReadTemplate();
                        sketchTowerPlacement = new LandmarkPlacement(World, RadioTowerLandmark.ArrivalSegmentId,
                            sketchTowerTemplate, sketchTowerTemplate.VariantIds[0]);
                    }
                    routeAssignments = ValidateRoute(path);
                    Template = data.RouteEntries.Length > 0
                        ? BoardTemplateJson.ReadCompatible(data.RouteEntries[0].TemplateJson, OrdinaryBoardContent.CreateAuthoringCatalog()) : null;
                    return;
                }
                routeAssignments = ValidateRoute();
                Template = BoardTemplateJson.ReadCompatible(data.RouteEntries[0].TemplateJson, OrdinaryBoardContent.CreateAuthoringCatalog());
                return;
            }
            Template = BoardTemplateJson.ReadCompatible(data.TemplateJson, OrdinaryBoardContent.CreateAuthoringCatalog());
            if (Template.IsShared || data.Assigned) assignment = new BoardAssignment(World, data.SegmentId, Template, data.VariantId);
            else placement = new LandmarkPlacement(World, data.SegmentId, Template, data.VariantId);
            RunState run = ReadInitialRun();
            string edgeId = assignment?.EdgeId ?? placement.EdgeId;
            if (run.Status != RunStatus.Active || run.ActiveLeg == null || run.ActiveLeg.EdgeId != edgeId)
                throw new ArgumentException("Authoring launch requires an active leg on the assigned road.");
            BoardAddressFactory.Create(run, World);
            run.TryConsumeIntro(run.ActiveLeg.LegId);
            while (run.ActiveLeg.CurrentSegment.SegmentId != data.SegmentId)
                if (!run.TryAdvanceSegment(run.ActiveLeg.LegId, run.ActiveLeg.CurrentSegment.SegmentId))
                    throw new ArgumentException("Authoring target is not a remaining route segment.");
            var address = BoardAddressFactory.Create(run, World);
            foreach (string variant in Template.VariantIds)
                if (!(assignment == null ? Template.CreateBoard(address, variant) : Template.AsShared().CreateBoard(address, variant))
                    .Validate(OrdinaryBoardContent.CreateAuthoringCatalog()).IsValid)
                    throw new ArgumentException("Authoring template contains an invalid variant: " + variant);
            if (run.ActiveLandmark != null && (run.ActiveLandmark.TemplateId != Template.Id ||
                run.ActiveLandmark.TemplateVersion != Template.Version || run.ActiveLandmark.VariantId != data.VariantId))
                throw new ArgumentException("The saved landmark selection conflicts with the authoring snapshot.");
        }

        /// <summary>Gets whether bootstrap must use the authoring boundary, even if its payload is invalid.</summary>
        public static bool IsRequested => current != null || !string.IsNullOrEmpty(SessionState.GetString(StateKey, string.Empty));

        /// <summary>Gets the live context for Editor-only view composition; bootstrap must claim it before use.</summary>
        public static BoardAuthoringTestContext Active => current;

        /// <summary>Gets the immutable world used for bootstrap and all controlled travel reloads.</summary>
        public WorldDefinition World { get; }

        /// <summary>Gets the detached selected template, or the first captured route template; runtime selection uses the exact segment mapping.</summary>
        public LandmarkTemplate Template { get; }

        /// <summary>Gets the external sandbox path after checking its ownership marker and ancestors.</summary>
        public string SaveRoot
        {
            get { RequireActive(); ValidateRoot(data.Root, true, data.Token); return data.Root; }
        }

        /// <summary>
        /// Gets the still-validated isolated root for menu inspection after revocation.
        /// This never reactivates the context or authorizes another runtime; it fences a retained bootstrap from real storage.
        /// </summary>
        public string RetainedSaveRoot
        {
            get { ValidateRoot(data.Root, true, data.Token); return data.Root; }
        }

        /// <summary>Gets the single-board explicit variant, or null for a route whose variants belong to its exact assignments; no selection RNG is consumed.</summary>
        public string VariantId => data.VariantId;

        /// <summary>Gets whether this publication was revoked; a retained reference cannot resume normal storage.</summary>
        public bool IsDisposed => disposed;

        /// <summary>Reports whether the frozen sketch launch requests a snow appearance for the given road, without changing board content.</summary>
        public bool UsesSnowFloor(string edgeId) => !disposed && World.TryGetEdge(edgeId, out var edge) &&
            (edge.Biome?.CoversOrdinaryFloorWithSnow ?? (data.ColdFloorRoadIds?.Contains(edgeId, StringComparer.Ordinal) == true));

        /// <summary>Gets or sets the sandbox-only high score, never the player's local record.</summary>
        public int HighScore { get; set; }

        /// <summary>Returns a fresh external path; it does not create a directory or access player data.</summary>
        public static string CreateSaveRootPath() => Path.Combine(Path.GetTempPath(), RootPrefix + Guid.NewGuid().ToString("N"));

        /// <summary>
        /// Validates the full snapshot before reserving a fresh sandbox root and publishing a pending launch.
        /// Existing roots, unsupported layouts and a second pending/running launch are refused without replacement.
        /// </summary>
        public static BoardAuthoringTestContext Prepare(string worldJson, string templateJson, string runJson,
            string segmentId, string variantId, string saveRoot, Func<string, RunState> readRun)
        {
            if (IsRequested) throw new InvalidOperationException("An authoring launch already owns the Editor context.");
            ValidateRoot(saveRoot, false, null);
            var data = new LaunchData
            {
                WorldJson = worldJson, TemplateJson = templateJson, RunJson = runJson,
                SegmentId = segmentId, VariantId = variantId, Root = Path.GetFullPath(saveRoot),
                Token = Guid.NewGuid().ToString("N")
            };
            var candidate = new BoardAuthoringTestContext(data, readRun);
            return Publish(candidate);
        }

        /// <summary>
        /// Captures a landmark draft into a minimal isolated world with explicit resources, seed and optional axe.
        /// The generated world is Editor recovery data, never a campaign asset or a new authoring schema.
        /// </summary>
        public static BoardAuthoringTestContext PrepareLocal(string templateJson, string variantId, int seed,
            int health, int food, bool equipAxe, string saveRoot, bool includeApproach = false)
        {
            if (IsRequested) throw new InvalidOperationException("An authoring launch already owns the Editor context.");
            ValidateRoot(saveRoot, false, null);
            if (health < 1 || food < 1) throw new ArgumentOutOfRangeException(nameof(health), "Local resources must be positive.");
            LandmarkTemplate template = BoardTemplateJson.ReadCompatible(templateJson, OrdinaryBoardContent.CreateAuthoringCatalog());
            var world = new LocalWorld();
            if (template.IsShared) world.nodes[1].placeKind = "shelter";
            world.edges[0].segments[0].generationConfigurationId = template.Config.Id;
            world.edges[0].segments[0].generationVersion = template.Config.Version;
            if (includeApproach)
                world.edges[0].segments = new[]
                {
                    new LocalSegment { segmentId = "authoring.approach", generationConfigurationId = "ordinary.board.v1", generationVersion = 3 },
                    world.edges[0].segments[0]
                };
            var data = new LaunchData
            {
                Local = true, WorldJson = JsonUtility.ToJson(world), TemplateJson = templateJson,
                SegmentId = "authoring.segment", VariantId = variantId, Root = Path.GetFullPath(saveRoot),
                Token = Guid.NewGuid().ToString("N"), RunId = "authoring-" + Guid.NewGuid().ToString("N"),
                Seed = seed, Health = health, Food = food, EquipAxe = equipAxe
            };
            return Publish(new BoardAuthoringTestContext(data, null));
        }

        /// <summary>Starts at the chosen real segment in an isolated copy of the published world, never rewriting campaign configuration.</summary>
        /// <param name="coldFloorRoadIds">Optional detached sketch road IDs for snow visuals only; must match the launch target.</param>
        public static BoardAuthoringTestContext PrepareAssigned(string worldJson, string templateJson, string segmentId, string variantId,
            int seed, int health, int food, bool equipAxe, string saveRoot, string[] coldFloorRoadIds = null)
        {
            if (IsRequested) throw new InvalidOperationException("An authoring launch already owns the Editor context.");
            ValidateRoot(saveRoot, false, null);
            if (health < 1 || food < 1) throw new ArgumentException("Starting resources must be positive.");
            var data = new LaunchData { Local = true, Assigned = true, WorldJson = worldJson, TemplateJson = templateJson,
                SegmentId = segmentId, VariantId = variantId, Root = Path.GetFullPath(saveRoot), Token = Guid.NewGuid().ToString("N"),
                RunId = "authoring-" + Guid.NewGuid().ToString("N"), Seed = seed, Health = health, Food = food, EquipAxe = equipAxe,
                ColdFloorRoadIds = coldFloorRoadIds?.ToArray() };
            return Publish(new BoardAuthoringTestContext(data, null));
        }

        /// <summary>
        /// Captures a complete route mapping before reserving a fresh sandbox root, then starts at its first segment.
        /// Duplicate segments, conflicting exact template/version payloads and unsupported unassigned configurations fail before I/O.
        /// </summary>
        /// <param name="worldJson">The immutable existing world publication; topology is not edited.</param>
        /// <param name="edgeId">The exact directed route to travel from its first segment.</param>
        /// <param name="templateJsons">Detached shared snapshots parallel to the assignments; repeated identities require identical serialized content.</param>
        /// <param name="assignmentJsons">Exact versioned segment assignments, copied independently of the caller's arrays.</param>
        /// <param name="seed">Deterministic run seed, also used by unassigned generated segments.</param>
        /// <param name="health">Positive starting Health.</param>
        /// <param name="food">Positive starting Food.</param>
        /// <param name="equipAxe">Whether the isolated run begins with the existing basic axe.</param>
        /// <param name="saveRoot">A new marked root directly under the system temporary directory, never player storage.</param>
        /// <param name="coldFloorRoadIds">Optional detached sketch road IDs for snow visuals only; must match the launch target.</param>
        public static BoardAuthoringTestContext PrepareRoute(string worldJson, string edgeId, string[] templateJsons, string[] assignmentJsons,
            int seed, int health, int food, bool equipAxe, string saveRoot, string[] coldFloorRoadIds = null)
        {
            if (IsRequested) throw new InvalidOperationException("An authoring launch already owns the Editor context.");
            ValidateRoot(saveRoot, false, null);
            if (health < 1 || food < 1) throw new ArgumentException("Starting resources must be positive.");
            if (templateJsons == null || assignmentJsons == null || templateJsons.Length == 0 || templateJsons.Length != assignmentJsons.Length)
                throw new ArgumentException("At least one template and an exact parallel assignment set are required.");
            var entries = templateJsons.Select((json, index) => new RouteEntry { TemplateJson = json, AssignmentJson = assignmentJsons[index] }).ToArray();
            var data = new LaunchData { Local = true, WorldJson = worldJson, RouteEdgeId = edgeId, RouteEntries = entries,
                Root = Path.GetFullPath(saveRoot), Token = Guid.NewGuid().ToString("N"), RunId = "authoring-" + Guid.NewGuid().ToString("N"),
                Seed = seed, Health = health, Food = food, EquipAxe = equipAxe, ColdFloorRoadIds = coldFloorRoadIds?.ToArray() };
            return Publish(new BoardAuthoringTestContext(data, null));
        }

        /// <summary>Validates an exact, ordered path and its board sources before creating an isolated authoring run.</summary>
        /// <param name="worldJson">The detached sketch world including the explicit goal.</param>
        /// <param name="edgeIds">At least two contiguous directed roads ending at the goal, copied before validation.</param>
        /// <param name="templateJsons">Captured shared templates in parallel with the assignments; may be empty.</param>
        /// <param name="assignmentJsons">Captured exact segment assignments on the selected path; may be empty.</param>
        /// <param name="seed">The run seed shared by every road.</param>
        /// <param name="health">Positive initial Health.</param>
        /// <param name="food">Positive initial Food.</param>
        /// <param name="equipAxe">Whether the sandbox starts with a basic axe.</param>
        /// <param name="saveRoot">A new isolated temporary directory created only after validation succeeds.</param>
        /// <param name="coldFloorRoadIds">Optional detached sketch road IDs for snow visuals only; must belong to the selected path.</param>
        public static BoardAuthoringTestContext PrepareSketchPath(string worldJson, string[] edgeIds, string[] templateJsons, string[] assignmentJsons,
            int seed, int health, int food, bool equipAxe, string saveRoot, string[] coldFloorRoadIds = null)
        {
            if (IsRequested) throw new InvalidOperationException("An authoring launch already owns the Editor context.");
            ValidateRoot(saveRoot, false, null);
            if (edgeIds == null || edgeIds.Length < 2 || string.IsNullOrWhiteSpace(edgeIds[0]) ||
                templateJsons == null || assignmentJsons == null || templateJsons.Length != assignmentJsons.Length)
                throw new ArgumentException("A multi-road path and parallel assignment inputs are required.");
            var data = new LaunchData
            {
                Local = true, WorldJson = worldJson, RouteEdgeId = edgeIds[0], SketchPath = edgeIds.ToArray(), ColdFloorRoadIds = coldFloorRoadIds?.ToArray(),
                RouteEntries = templateJsons.Select((json, index) => new RouteEntry { TemplateJson = json, AssignmentJson = assignmentJsons[index] }).ToArray(),
                Root = Path.GetFullPath(saveRoot), Token = Guid.NewGuid().ToString("N"), RunId = "authoring-" + Guid.NewGuid().ToString("N"),
                Seed = seed, Health = health, Food = food, EquipAxe = equipAxe
            };
            return Publish(new BoardAuthoringTestContext(data, null));
        }

        /// <summary>Starts an isolated sketch at its start node with free route choice and frozen exact segment assignments.</summary>
        /// <param name="worldJson">The detached world with its start and goal nodes.</param>
        /// <param name="templateJsons">Captured shared templates in parallel with the assignments; may be empty.</param>
        /// <param name="assignmentJsons">Captured exact segment bindings for any road in the sketch.</param>
        /// <param name="seed">The run seed shared by every road.</param>
        /// <param name="health">Positive initial Health.</param>
        /// <param name="food">Positive initial Food.</param>
        /// <param name="equipAxe">Whether the sandbox starts with a basic axe.</param>
        /// <param name="saveRoot">A new isolated temporary directory created only after preflight succeeds.</param>
        public static BoardAuthoringTestContext PrepareExpedition(string worldJson, string[] templateJsons, string[] assignmentJsons,
            int seed, int health, int food, bool equipAxe, string saveRoot)
        {
            if (IsRequested) throw new InvalidOperationException("An authoring launch already owns the Editor context.");
            ValidateRoot(saveRoot, false, null);
            if (templateJsons == null || assignmentJsons == null || templateJsons.Length != assignmentJsons.Length)
                throw new ArgumentException("Parallel template and assignment inputs are required.");
            var data = new LaunchData
            {
                Local = true, WorldJson = worldJson, Expedition = true,
                RouteEntries = templateJsons.Select((json, index) => new RouteEntry { TemplateJson = json, AssignmentJson = assignmentJsons[index] }).ToArray(),
                Root = Path.GetFullPath(saveRoot), Token = Guid.NewGuid().ToString("N"), RunId = "authoring-" + Guid.NewGuid().ToString("N"),
                Seed = seed, Health = health, Food = food, EquipAxe = equipAxe
            };
            return Publish(new BoardAuthoringTestContext(data, null));
        }

        /// <summary>Builds the exact seeded pool plan without reserving a root, publishing a context or consuming shared RNG.</summary>
        /// <returns>A detached Pending run whose stable sandbox identity is derived from the immutable publication hash.</returns>
        public static RunState PreviewPoolRoute(string worldJson, string publicationJson, string[] templateJsons,
            int seed, int health, int food, bool equipAxe)
            => new BoardAuthoringTestContext(PoolData(worldJson, publicationJson, templateJsons, seed, health, food, equipAxe), null).ReadInitialRun();

        /// <summary>Starts the same full preflighted plan shown by PreviewPoolRoute, retaining exact artifacts in a fresh isolated diagnostic root.</summary>
        /// <param name="saveRoot">A new owned temporary root; it never authorizes post-Stop resume or player-store access.</param>
        public static BoardAuthoringTestContext PreparePoolRoute(string worldJson, string publicationJson, string[] templateJsons,
            int seed, int health, int food, bool equipAxe, string saveRoot)
        {
            if (IsRequested) throw new InvalidOperationException("An authoring launch already owns the Editor context.");
            ValidateRoot(saveRoot, false, null);
            LaunchData data = PoolData(worldJson, publicationJson, templateJsons, seed, health, food, equipAxe);
            data.Root = Path.GetFullPath(saveRoot);
            data.Token = Guid.NewGuid().ToString("N");
            return Publish(new BoardAuthoringTestContext(data, null));
        }

        private static LaunchData PoolData(string worldJson, string publicationJson, string[] templateJsons, int seed, int health, int food, bool equipAxe)
        {
            if (health < 1 || food < 1) throw new ArgumentException("Starting resources must be positive.");
            string[] templates = templateJsons?.ToArray() ?? throw new ArgumentNullException(nameof(templateJsons));
            var publication = BoardPoolPublication.Read(worldJson, publicationJson, templates, OrdinaryBoardContent.CreateAuthoringCatalog());
            return new LaunchData { Local = true, WorldJson = worldJson, PoolJson = publication.ToJson(), PoolTemplates = templates,
                RouteEdgeId = JsonUtility.FromJson<PoolRouteIdentity>(publication.ToJson()).edgeId,
                RunId = "authoring-pool-" + publication.ContentHash.Substring(0, 24), Seed = seed, Health = health, Food = food, EquipAxe = equipAxe };
        }

        private WorldEdgeDefinition[] ValidateSketchPath()
        {
            string from = null;
            var path = new WorldEdgeDefinition[data.SketchPath.Length];
            for (int index = 0; index < path.Length; index++)
            {
                if (!World.TryGetEdge(data.SketchPath[index], out var edge) ||
                    !World.TryGetNode(edge.FromNodeId, out _) || !World.TryGetNode(edge.ToNodeId, out _) ||
                    (index == 0 ? edge.EdgeId != data.RouteEdgeId : edge.FromNodeId != from) || edge.FromNodeId == World.GoalNodeId)
                    throw new ArgumentException("Path must follow known directed roads and stop at the sketch goal.");
                path[index] = edge;
                from = edge.ToNodeId;
            }
            if (from != World.GoalNodeId) throw new ArgumentException("The path does not reach the sketch goal.");
            return path;
        }

        private WorldEdgeDefinition[] ValidateExpedition()
        {
            if (!data.Local || !World.WorldDefinitionId.StartsWith("sketch.", StringComparison.Ordinal) || World.StartNodeId == World.GoalNodeId)
                throw new ArgumentException("An expedition requires a detached sketch with a separate start and goal.");
            var graph = WorldGraphValidator.Validate(World);
            if (!graph.IsValid) throw new ArgumentException("Invalid expedition graph: " + graph.Diagnostics[0].Reason);
            return World.Edges.ToArray();
        }

        private Dictionary<string, BoardAssignment> ValidateRoute(WorldEdgeDefinition[] sketchRoads = null)
        {
            if (!data.Local || data.RouteEntries == null || (sketchRoads == null && data.RouteEntries.Length == 0) || data.Health < 1 || data.Food < 1)
                throw new ArgumentException("Invalid captured route inputs.");
            var path = sketchRoads ?? new[] { World.Edges.SingleOrDefault(candidate => candidate.EdgeId == data.RouteEdgeId)
                ?? throw new ArgumentException("Unknown route.") };
            var edgeIds = new HashSet<string>(path.Select(candidate => candidate.EdgeId), StringComparer.Ordinal);
            var mappings = new Dictionary<string, BoardAssignment>(StringComparer.Ordinal);
            var publications = new Dictionary<(string, int), string>();
            foreach (RouteEntry entry in data.RouteEntries)
            {
                LandmarkTemplate template = BoardTemplateJson.ReadCompatible(entry.TemplateJson, OrdinaryBoardContent.CreateAuthoringCatalog());
                if (!template.IsShared) throw new ArgumentException("Route snapshots must use the shared board format; legacy single-board testing is unchanged.");
                var key = (template.Id, template.Version);
                if (publications.TryGetValue(key, out string captured) && captured != entry.TemplateJson)
                    throw new ArgumentException("Conflicting captured template/version: " + template.Id + "/" + template.Version);
                publications[key] = entry.TemplateJson;
                BoardAssignment mapping = BoardAssignment.Read(entry.AssignmentJson, World, template);
                if (!edgeIds.Contains(mapping.EdgeId) || mappings.ContainsKey(mapping.SegmentId))
                    throw new ArgumentException("Wrong route or duplicate segment assignment: " + mapping.SegmentId);
                mappings.Add(mapping.SegmentId, mapping);
            }
            if (sketchRoads != null)
            {
                for (int day = 0; day < path.Length; day++)
                {
                    var leg = path[day];
                    foreach (var segment in leg.Segments)
                    {
                        var address = new BoardAddress(data.RunId, "preflight." + (day + 1), leg.EdgeId, segment.SegmentId,
                            day + 1, segment.GenerationConfigurationId, segment.GenerationVersion, data.Seed);
                        if (mappings.TryGetValue(segment.SegmentId, out var mapping))
                        {
                            if (!mapping.CreateBoard(address).Validate(OrdinaryBoardContent.CreateAuthoringCatalog()).IsValid)
                                throw new ArgumentException("Invalid captured board for segment: " + segment.SegmentId);
                        }
                        else if (IsSketchTower(address)) sketchTowerPlacement.CreateBoard(address);
                        else OrdinaryBoardContent.CreateConfiguration(address);
                    }
                }
                return mappings;
            }
            var edge = path[0];
            RunState run = ReadInitialRun();
            run.TryConsumeIntro(run.ActiveLeg.LegId);
            for (int index = 0; index < edge.SegmentCount; index++)
            {
                var address = BoardAddressFactory.Create(run, World);
                if (mappings.TryGetValue(address.SegmentId, out BoardAssignment mapping))
                {
                    if (!mapping.CreateBoard(address).Validate(OrdinaryBoardContent.CreateAuthoringCatalog()).IsValid)
                        throw new ArgumentException("Invalid captured board for segment: " + address.SegmentId);
                }
                else OrdinaryBoardContent.CreateConfiguration(address);
                if (index + 1 < edge.SegmentCount && !run.TryAdvanceSegment(run.ActiveLeg.LegId, address.SegmentId))
                    throw new ArgumentException("The captured route cannot advance in its published order.");
            }
            return mappings;
        }

        /// <summary>Gets whether this addressed board uses a shared assignment, not a persisted legacy landmark selection.</summary>
        public bool IsSharedBoard(BoardRequest request) => poolPlan != null
            ? request?.Address?.EdgeId == data.RouteEdgeId && poolPlan.Selections.Any(selection => selection.SegmentId == request.Address.SegmentId)
            : routeAssignments != null
            ? MatchesRouteAddress(request?.Address) && routeAssignments.ContainsKey(request.Address.SegmentId)
            : assignment != null && request?.Address?.SegmentId == data.SegmentId;

        private static BoardAuthoringTestContext Publish(BoardAuthoringTestContext candidate)
        {
            LaunchData data = candidate.data;
            Directory.CreateDirectory(data.Root);
            using (var marker = new StreamWriter(new FileStream(Path.Combine(data.Root, MarkerName), FileMode.CreateNew, FileAccess.Write, FileShare.None)))
                marker.Write(data.Token);
            ValidateRoot(data.Root, true, data.Token);
            if (candidate.poolPublication != null)
            {
                File.WriteAllText(Path.Combine(data.Root, "pool-publication.json"), data.PoolJson);
                File.WriteAllText(Path.Combine(data.Root, "pool-world.json"), data.WorldJson);
                for (int index = 0; index < data.PoolTemplates.Length; index++)
                    File.WriteAllText(Path.Combine(data.Root, "pool-template-" + index + ".json"), data.PoolTemplates[index]);
            }
            current = candidate;
            SessionState.SetString(StateKey, JsonUtility.ToJson(data));
            return candidate;
        }

        /// <summary>
        /// Acquires the pending context before stores exist, or revalidates its existing bootstrap owner.
        /// Invalid recovery fails closed; callers must not retry with normal persistence.
        /// </summary>
        public static BoardAuthoringTestContext Claim(object bootstrapOwner, Func<string, RunState> readRun = null)
        {
            if (bootstrapOwner == null) throw new ArgumentNullException(nameof(bootstrapOwner));
            if (current == null)
            {
                string json = SessionState.GetString(StateKey, string.Empty);
                if (string.IsNullOrEmpty(json)) throw new InvalidOperationException("No authoring launch is pending.");
                LaunchData restored = JsonUtility.FromJson<LaunchData>(json);
                if (restored == null || restored.Started)
                    throw new InvalidOperationException("A running authoring test cannot resume after assembly reload.");
                current = new BoardAuthoringTestContext(restored, readRun);
            }
            current.RequireActive();
            ValidateRoot(current.data.Root, true, current.data.Token);
            if (current.owner != null && !ReferenceEquals(current.owner, bootstrapOwner))
                throw new InvalidOperationException("Another bootstrap owns this authoring session.");
            current.owner = bootstrapOwner;
            current.data.Started = true;
            SessionState.SetString(StateKey, JsonUtility.ToJson(current.data));
            return current;
        }

        /// <summary>Creates a fresh run snapshot; no mutable state is shared with the draft or a previous test.</summary>
        public RunState CreateInitialRun()
        {
            RequireActive();
            return ReadInitialRun();
        }

        /// <summary>Creates an isolated profile that knows only the starting road and its endpoints for a route launch.</summary>
        public ProfileState CreateInitialProfile()
        {
            RequireActive();
            var profile = new ProfileState("authoring-profile", World.WorldDefinitionId, World.Version);
            if (data.RouteEdgeId != null && World.TryGetEdge(data.RouteEdgeId, out var edge))
            {
                profile.AdvanceNodeDiscovery(edge.FromNodeId, NodeDiscoveryState.Sighted);
                profile.AdvanceNodeDiscovery(edge.ToNodeId, NodeDiscoveryState.Sighted);
                profile.AdvanceEdgeDiscovery(edge.EdgeId, EdgeDiscoveryState.Sighted);
            }
            return profile;
        }

        private RunState ReadInitialRun()
        {
            if (!data.Local) return readRun(data.RunJson);
            if (data.Expedition)
            {
                var expedition = new RunState(data.RunId, data.Seed, new RunStateConfiguration(data.Health, data.Food, 0, World.StartNodeId));
                if (data.EquipAxe) expedition.EquipTool(0, expedition.CreateToolInstance(ToolContentCatalog.Load()["axe.basic"]));
                return expedition;
            }
            WorldEdgeDefinition edge = World.Edges[0];
            if (!string.IsNullOrEmpty(data.RouteEdgeId)) edge = World.Edges.Single(candidate => candidate.EdgeId == data.RouteEdgeId);
            if (data.Assigned && !World.TryGetSegment(data.SegmentId, out _, out edge)) throw new ArgumentException("Unknown assigned segment.");
            var run = new RunState(data.RunId, data.Seed, new RunStateConfiguration(data.Health, data.Food, 0, edge.FromNodeId));
            var segments = new System.Collections.Generic.List<RouteSegmentState>();
            foreach (RouteSegmentDefinition segment in edge.Segments)
                segments.Add(new RouteSegmentState(segment.SegmentId, segment.GenerationConfigurationId, segment.GenerationVersion));
            run.StartLeg(edge.EdgeId, edge.FromNodeId, edge.ToNodeId, segments);
            if (poolPublication != null) run.PinBoardPlan(poolPublication.Select(run.RunId, run.RunSeed, run.ActiveLeg));
            if (data.Assigned)
            {
                if (run.ActiveLeg.CurrentSegment.SegmentId != data.SegmentId) run.TryConsumeIntro(run.ActiveLeg.LegId);
                while (run.ActiveLeg.CurrentSegment.SegmentId != data.SegmentId)
                    if (!run.TryAdvanceSegment(run.ActiveLeg.LegId, run.ActiveLeg.CurrentSegment.SegmentId)) throw new ArgumentException("Assigned segment not found.");
            }
            if (data.EquipAxe) run.EquipTool(0, run.CreateToolInstance(ToolContentCatalog.Load()["axe.basic"]));
            return run;
        }

        /// <summary>Returns a strict legacy selection, or null for shared/generated boards; route requests must match the captured publication.</summary>
        public LandmarkRecord GetSelection(BoardRequest request)
        {
            RequireActive();
            if (request?.Address == null) throw new ArgumentException("An addressed authoring board is required.");
            if (poolPublication != null) { ValidateRouteAddress(request.Address); return null; }
            if (routeAssignments != null)
            {
                ValidateRouteAddress(request.Address);
                return IsSketchTower(request.Address) && !routeAssignments.ContainsKey(request.Address.SegmentId)
                    ? sketchTowerPlacement.SelectVariant(request.Address, request.RunSeed) : null;
            }
            if (assignment != null) return null;
            if (request.Address.SegmentId != placement.SegmentId)
            {
                if (request.Address.GenerationConfigurationId == Template.Config.Id)
                    throw new InvalidOperationException("The snapshot does not assign this landmark segment.");
                return null;
            }
            placement.CreateBoard(request.Address);
            return new LandmarkRecord(request.Address, Template.Id, Template.Version, VariantId);
        }

        /// <summary>Creates fresh state from an exact shared assignment or checkpointed legacy landmark; unassigned route segments return null for normal generation.</summary>
        public LandmarkBoard CreateBoard(BoardRequest request, RunState run)
        {
            RequireActive();
            if (poolPublication != null)
            {
                if (!BoardAddressFactory.Create(run, World).Equals(request?.Address))
                    throw new ArgumentException("Pool request does not match the current full run address.");
                return poolPublication.Resolve(run, request.Address);
            }
            if (routeAssignments != null)
            {
                ValidateRouteAddress(request?.Address);
                if (routeAssignments.TryGetValue(request.Address.SegmentId, out BoardAssignment mapped)) return mapped.CreateBoard(request.Address);
                if (!IsSketchTower(request.Address)) return null;
                LandmarkRecord towerSelection = run.ActiveLandmark;
                if (towerSelection == null || !towerSelection.Address.Equals(request.Address) || towerSelection.TemplateId != sketchTowerTemplate.Id ||
                    towerSelection.TemplateVersion != sketchTowerTemplate.Version)
                    throw new InvalidOperationException("The sketch landmark selection is not checkpointed.");
                return new LandmarkPlacement(World, request.Address.SegmentId, sketchTowerTemplate, towerSelection.VariantId).CreateBoard(request.Address);
            }
            if (assignment != null) return IsSharedBoard(request) ? assignment.CreateBoard(request.Address) : null;
            LandmarkRecord selection = GetSelection(request);
            if (selection == null) return null;
            LandmarkRecord saved = run.ActiveLandmark;
            if (saved == null || !saved.Address.Equals(selection.Address) || saved.TemplateId != selection.TemplateId ||
                saved.TemplateVersion != selection.TemplateVersion || saved.VariantId != selection.VariantId)
                throw new InvalidOperationException("Authoring selection is not checkpointed.");
            return placement.CreateBoard(request.Address);
        }

        private bool IsSketchTower(BoardAddress address) => sketchTowerPlacement != null && address.EdgeId == sketchTowerPlacement.EdgeId &&
            address.SegmentId == sketchTowerPlacement.SegmentId && address.GenerationConfigurationId == RadioTowerLandmark.ConfigurationId;

        /// <summary>Gets qualitative supply proved by the complete captured road; a null result means no verified forecast.</summary>
        /// <param name="edge">The exact road in this sandbox world, not a road in another publication or outside the captured route.</param>
        /// <param name="plan">The active pinned plan when present. Its identity and choices must match the captured plan; the forecast never exposes its selected variants.</param>
        public IReadOnlyDictionary<string, string> GetRouteResourceHints(WorldEdgeDefinition edge, RouteBoardPlan plan = null)
        {
            if (disposed || edge == null || !World.TryGetEdge(edge.EdgeId, out var captured) || !ReferenceEquals(captured, edge) ||
                (routeAssignments == null && poolPublication == null) ||
                (!data.Expedition && (IsSketchPath ? !data.SketchPath.Contains(edge.EdgeId, StringComparer.Ordinal) : edge.EdgeId != data.RouteEdgeId))) return null;
            if (plan != null && !BoardPoolPublication.MatchesPlan(plan, poolPlan)) return null;
            if (routeResourceHints.TryGetValue(edge.EdgeId, out var hints)) return hints;

            hints = OrdinaryBoardContent.GetRouteResourceHints(edge, segment =>
            {
                var candidates = poolPublication?.GetCandidateBlueprints(segment);
                if (candidates?.Count > 0) return OrdinaryBoardContent.VisibleChoiceBounds(candidates);
                if (routeAssignments != null && routeAssignments.TryGetValue(segment.SegmentId, out var mapping))
                {
                    var address = new BoardAddress("supply", "supply", edge.EdgeId, segment.SegmentId, 1,
                        segment.GenerationConfigurationId, segment.GenerationVersion, 0);
                    return OrdinaryBoardContent.VisibleChoiceBounds(new[] { mapping.CreateBoard(address).Blueprint });
                }
                return OrdinaryBoardContent.GetGeneratedSegmentSupply(edge.EdgeId, segment);
            });
            routeResourceHints.Add(edge.EdgeId, hints);
            return hints;
        }

        private string ExpectedEdge(int day) => data.SketchPath?.Length > 0
            ? day >= 1 && day <= data.SketchPath.Length ? data.SketchPath[day - 1] : null : data.RouteEdgeId;

        /// <summary>Gets whether arrival should follow the captured sketch path instead of ending a one-road test.</summary>
        public bool IsSketchPath => data.SketchPath?.Length > 0;

        /// <summary>Gets whether travel exposes all sketch route choices and ends only at the goal or death.</summary>
        public bool IsExpedition => data.Expedition;

        /// <summary>Returns the next exact road at a committed arrival, or null only at the captured goal.</summary>
        public string NextSketchRoad(RunState run)
        {
            RequireActive();
            if (!IsSketchPath || run == null || run.RunId != data.RunId || run.ActiveLeg != null ||
                run.CompletedDayCount < 1 || run.CompletedDayCount > data.SketchPath.Length ||
                !World.TryGetEdge(data.SketchPath[run.CompletedDayCount - 1], out var arrived) || arrived.ToNodeId != run.WorldNodeId)
                throw new InvalidOperationException("The run is not at a captured sketch arrival.");
            return run.CompletedDayCount == data.SketchPath.Length ? null : data.SketchPath[run.CompletedDayCount];
        }

        private void ValidateRouteAddress(BoardAddress address)
        {
            if (!MatchesRouteAddress(address))
                throw new ArgumentException("Board address does not match the captured route publication.");
        }

        private bool MatchesRouteAddress(BoardAddress address) => address != null &&
            (data.Expedition ? address.RunId == data.RunId : ExpectedEdge(address.DayNumber) == address.EdgeId) &&
            World.TryGetSegment(address.SegmentId, out var segment, out var edge) && edge.EdgeId == address.EdgeId &&
            segment.GenerationConfigurationId == address.GenerationConfigurationId && segment.GenerationVersion == address.GenerationVersion;

        /// <summary>Marks the single expected gameplay scene reload without releasing publication or root ownership.</summary>
        public void ExpectSceneReload(string sceneName)
        {
            RequireActive();
            if (owner == null || string.IsNullOrEmpty(sceneName)) throw new InvalidOperationException("No owned gameplay scene can reload.");
            expectedScene = sceneName;
        }

        /// <summary>Admits initial entry or the exact controlled reload; unexpected scene changes revoke the context.</summary>
        public void EnterScene(string sceneName, bool initialEntry)
        {
            RequireActive();
            if (!initialEntry && !string.Equals(expectedScene, sceneName, StringComparison.Ordinal))
            {
                Cancel();
                throw new InvalidOperationException("Unexpected authoring scene reload.");
            }
            expectedScene = null;
            ValidateRoot(data.Root, true, data.Token);
        }

        /// <summary>Revokes only this bootstrap's context, never a newer test owned by another bootstrap.</summary>
        public void End(object bootstrapOwner)
        {
            if (ReferenceEquals(current, this) && ReferenceEquals(owner, bootstrapOwner)) Cancel();
        }

        /// <summary>Revokes the sandbox without deleting its diagnostic files or changing real player storage.</summary>
        public static void Cancel()
        {
            if (current != null) { current.disposed = true; current.owner = null; }
            current = null;
            SessionState.EraseString(StateKey);
        }

        private void RequireActive()
        {
            if (disposed) throw new InvalidOperationException("This authoring session has ended.");
        }

        private static void ValidateRoot(string path, bool owned, string token)
        {
            ValidateRootAtTemporaryDirectory(path, owned, token, Path.GetTempPath());
        }

        private static void ValidateRootAtTemporaryDirectory(string path, bool owned, string token, string temporaryDirectory)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path))
                throw new ArgumentException("An explicit external authoring root is required.", nameof(path));
            string fullPath = Path.GetFullPath(path);
            string temporary = Path.GetFullPath(temporaryDirectory).TrimEnd(Path.DirectorySeparatorChar);
            string project = Directory.GetParent(Path.GetFullPath(Application.dataPath)).FullName;
            if (Application.platform != RuntimePlatform.WindowsEditor ||
                IsWithin(fullPath, project) || IsWithin(fullPath, Application.persistentDataPath))
                throw new IOException("Authoring storage requires an external Windows Editor temporary directory.");
            string name = Path.GetFileName(fullPath);
            if (!string.Equals(Path.GetDirectoryName(fullPath), temporary, StringComparison.OrdinalIgnoreCase) ||
                !name.StartsWith(RootPrefix, StringComparison.Ordinal) ||
                !Guid.TryParseExact(name.Substring(RootPrefix.Length), "N", out _))
                throw new ArgumentException("Only a fresh authoring root directly under the system temporary directory is supported.", nameof(path));
            for (DirectoryInfo directory = new DirectoryInfo(fullPath); directory != null; directory = directory.Parent)
                if (directory.Exists && (directory.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Authoring roots cannot traverse reparse points.");
            if (owned)
            {
                if (string.IsNullOrEmpty(token) || !Directory.Exists(fullPath) ||
                    File.ReadAllText(Path.Combine(fullPath, MarkerName)) != token)
                    throw new IOException("Authoring save root ownership is missing or changed.");
            }
            else if (Directory.Exists(fullPath) || File.Exists(fullPath))
                throw new IOException("Authoring launch cannot reuse an existing path.");
        }

        private static bool IsWithin(string path, string root)
        {
            string boundary = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return string.Equals(path, boundary, StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith(boundary + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }

        private static void BeforeAssemblyReload()
        {
            if (current?.owner != null)
            {
                Cancel();
                EditorApplication.isPlaying = false;
            }
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
                Cancel();
        }
    }
}
#endif