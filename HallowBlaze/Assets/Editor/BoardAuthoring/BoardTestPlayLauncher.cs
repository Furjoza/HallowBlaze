using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HallowBlaze.Core.Generation;
using HallowBlaze.Core.World;
using HallowBlaze.Presentation.Runtime;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HallowBlaze.Editor.BoardAuthoring
{
    /// <summary>Explicit local inputs; changing these never changes template data or an already running snapshot.</summary>
    [Serializable]
    public sealed class BoardTestPlaySettings
    {
        /// <summary>Deterministic gameplay root seed for this test.</summary>
        public int Seed = 64;
        /// <summary>Positive starting health, independent of player data.</summary>
        public int Health = 100;
        /// <summary>Positive starting food, independent of player data.</summary>
        public int Food = 100;
        /// <summary>Whether the first temporary slot starts with the existing basic axe.</summary>
        public bool EquipAxe;
    }

    internal sealed class BoardRouteTestSnapshot
    {
        private readonly string worldJson;
        private readonly string edgeId;
        private readonly string[] templates;
        private readonly string[] assignments;
        private readonly string preview;
        private readonly string[] sketchPath;
        private readonly string[] coldFloorRoadIds;
        private readonly bool expedition;
        internal string MissingAssignments { get; }
        private string poolJson;
        private Dictionary<(string, int, string), string> poolLabels;

        private BoardRouteTestSnapshot(string worldJson, string edgeId, string[] templates, string[] assignments, string preview,
            string[] sketchPath = null, string[] coldFloorRoadIds = null, bool expedition = false, string missingAssignments = null)
        {
            this.worldJson = worldJson; this.edgeId = edgeId; this.templates = templates; this.assignments = assignments;
            this.preview = preview; this.sketchPath = sketchPath; this.coldFloorRoadIds = coldFloorRoadIds;
            this.expedition = expedition; MissingAssignments = missingAssignments;
        }

        internal static BoardRouteTestSnapshot Capture(BoardDocumentStore store, string root, string worldJson,
            BoardAssignment selected, string selectedPath, bool snowFloor)
        {
            WorldDefinition world = WorldDefinitionJson.Deserialize(worldJson);
            WorldEdgeDefinition edge = world.Edges.Single(candidate => candidate.EdgeId == selected.EdgeId);
            return CaptureRoads(store, root, worldJson, world, new[] { edge }, selected, selectedPath,
                snowFloor && edge.Biome == null ? new[] { edge.EdgeId } : Array.Empty<string>(), out _);
        }

        internal static BoardRouteTestSnapshot CaptureSketch(RouteSketch sketch, string origin, string[] path, string root)
        {
            if (path.Length < 2 || !sketch.MeasurePath(origin, path).ReachesGoal)
                throw new InvalidOperationException("Select at least two consecutive roads ending at the sketch goal.");
            string worldJson = sketch.ToBoardTargetJson();
            var world = WorldDefinitionJson.Deserialize(worldJson);
            var roads = path.Select(id => world.Edges.Single(edge => edge.EdgeId == id)).ToArray();
            var store = string.IsNullOrEmpty(root) ? null : new BoardDocumentStore(root, Path.GetDirectoryName(Application.dataPath));
            return CaptureRoads(store, root, worldJson, world, roads, null, null, Array.Empty<string>(), out _);
        }

        internal static string PreviewSketchRoadSupply(RouteSketch sketch, string edgeId, string root)
        {
            string worldJson = sketch.ToBoardTargetJson();
            var world = WorldDefinitionJson.Deserialize(worldJson);
            var edge = world.Edges.Single(road => road.EdgeId == edgeId);
            var store = string.IsNullOrEmpty(root) ? null : new BoardDocumentStore(root, Path.GetDirectoryName(Application.dataPath));
            CaptureRoads(store, root, worldJson, world, new[] { edge }, null, null, Array.Empty<string>(), out var hints);
            string source = store == null ? "No board library selected. Saved assignments are not included." : "Saved assignments from: " + Path.GetFileName(root);
            return "Length: " + edge.SegmentCount + (edge.SegmentCount == 1 ? " board" : " boards") + "\n" + hints[0] + "\n\n" + source;
        }

        internal static BoardRouteTestSnapshot CaptureExpedition(RouteSketch sketch, string root)
        {
            var validation = sketch.Validate();
            if (!validation.IsValid) throw new InvalidOperationException("Invalid expedition graph: " + validation.Diagnostics[0].Reason);
            if (sketch.World.StartNodeId == sketch.World.GoalNodeId)
                throw new InvalidOperationException("Set an expedition goal separate from the start.");
            string worldJson = sketch.ToBoardTargetJson();
            var world = WorldDefinitionJson.Deserialize(worldJson);
            var store = string.IsNullOrEmpty(root) ? null : new BoardDocumentStore(root, Path.GetDirectoryName(Application.dataPath));
            return CaptureRoads(store, root, worldJson, world, world.Edges.ToArray(), null, null, Array.Empty<string>(), out _, sketch);
        }

        private static BoardRouteTestSnapshot CaptureRoads(BoardDocumentStore store, string root, string worldJson,
            WorldDefinition world, WorldEdgeDefinition[] roads, BoardAssignment selected, string selectedPath, string[] coldRoads,
            out string[] atlasHints, RouteSketch expeditionSketch = null)
        {
            var catalog = OrdinaryBoardContent.CreateAuthoringCatalog();
            IReadOnlyList<string> diagnostics = Array.Empty<string>();
            var boards = store == null ? Array.Empty<BoardSavedDraft>() : store.ListBoards(world, catalog, out diagnostics);
            if (diagnostics.Count > 0) throw new InvalidOperationException("Invalid board library: " + diagnostics[0]);
            var edgeIds = new HashSet<string>(roads.Select(edge => edge.EdgeId), StringComparer.Ordinal);
            foreach (string path in store == null ? Array.Empty<string>() : Directory.GetFiles(root, "*.json", SearchOption.TopDirectoryOnly))
            {
                string fingerprint = store.CaptureFingerprint(path);
                JObject data = BoardDocumentStore.ReadLibraryFile(File.ReadAllText(path));
                if (store.CaptureFingerprint(path) != fingerprint) throw new IOException("Library changed during capture: " + path);
                if (data["variants"] != null) continue;
                if (data["segmentId"] == null && data["templateId"] == null && !path.EndsWith(".assignment.json", StringComparison.OrdinalIgnoreCase)) continue;
                if (BoardDocumentStore.IsForOtherWorld(data, world)) continue;
                if (data["segmentId"] == null || data["templateId"] == null || data["edgeId"] == null)
                    throw new InvalidOperationException("Incomplete saved assignment: " + Path.GetFileName(path));
                bool onRoute = edgeIds.Contains((string)data["edgeId"]) ||
                    world.TryGetSegment((string)data["segmentId"], out _, out var owner) && edgeIds.Contains(owner.EdgeId);
                if (onRoute && !boards.Any(board => string.Equals(board.AssignmentPath, path, StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException("Missing or incompatible template for route assignment: " + Path.GetFileName(path));
            }
            var captured = new Dictionary<string, (string Template, string Assignment, string Label)>(StringComparer.Ordinal);
            var supplies = new Dictionary<string, BoardResourceAnalysis.Supply>(StringComparer.Ordinal);
            var authored = new Dictionary<string, IReadOnlyDictionary<string, (long Minimum, long Maximum)>>(StringComparer.Ordinal);
            bool includesSelected = selected == null;
            foreach (var group in boards.Where(candidate => edgeIds.Contains(candidate.Assignment?.EdgeId))
                .GroupBy(candidate => candidate.AssignmentPath, StringComparer.OrdinalIgnoreCase))
            {
                var board = group.FirstOrDefault(candidate => string.Equals(candidate.Path, selectedPath, StringComparison.OrdinalIgnoreCase)) ?? group.First();
                var document = store.OpenTemplate(board.Path, catalog);
                string json = document.ToJson();
                foreach (var copy in group)
                    if (!JToken.DeepEquals(JObject.Parse(store.OpenTemplate(copy.Path, catalog).ToJson()), JObject.Parse(json)))
                        throw new InvalidOperationException("Conflicting saved template/version: " + board.TemplateId + "/" + board.TemplateVersion);
                var template = BoardTemplateJson.ReadCompatible(json, catalog);
                if (!template.IsShared)
                    throw new InvalidOperationException("Route snapshots must use the shared board format; legacy single-board testing is unchanged.");
                string binding = store.OpenAssignment(board.AssignmentPath, world, template).ToJson();
                var assignment = BoardAssignment.Read(binding, world, template);
                if (captured.ContainsKey(assignment.SegmentId))
                    throw new InvalidOperationException("More than one saved assignment targets segment: " + assignment.SegmentId);
                captured.Add(assignment.SegmentId, (json, binding, board.Name + " | " + template.Id + "/" + template.Version + " | " + assignment.VariantId));
                if (expeditionSketch != null) continue;
                var blueprint = BoardResourceAnalysis.CreateVariantBlueprint(template, assignment.VariantId);
                authored.Add(assignment.SegmentId, OrdinaryBoardContent.VisibleChoiceBounds(new[] { blueprint }));
                if (selected == null)
                {
                    var supply = AnalyzeSavedSupply(blueprint);
                    if (supply != null && supply.Issues.Count == 0) supplies.Add(assignment.SegmentId, supply);
                }
                includesSelected |= selected != null && string.Equals(board.Path, selectedPath, StringComparison.OrdinalIgnoreCase) && binding == selected.ToJson();
            }
            if (!includesSelected) throw new InvalidOperationException("The selected saved board assignment is missing from this route library.");
            var ordered = roads.SelectMany(edge => edge.Segments).Select(segment => segment.SegmentId)
                .Distinct(StringComparer.Ordinal).Where(captured.ContainsKey).Select(id => captured[id]).ToArray();
            if (expeditionSketch != null)
            {
                var missing = roads.SelectMany(edge => edge.Segments.Where(segment => !captured.ContainsKey(segment.SegmentId)).Select(segment =>
                    expeditionSketch.Label(edge.EdgeId) + " | " + segment.SegmentId + " | " +
                    (edge.EdgeId == RadioTowerLandmark.ArrivalEdgeId && segment.SegmentId == RadioTowerLandmark.ArrivalSegmentId ? "Built-in landmark" : "Generated"))).ToArray();
                string summary = "Start: " + expeditionSketch.Label(world.StartNodeId) + "\nGoal: " + expeditionSketch.Label(world.GoalNodeId) +
                    "\n" + roads.Length + " directed roads | " + ordered.Length + "/" + roads.Sum(road => road.SegmentCount) +
                    " boards with saved assignments | " + missing.Length + " unassigned" +
                    (store == null ? "\nNo board library selected." : "");
                atlasHints = Array.Empty<string>();
                return new BoardRouteTestSnapshot(worldJson, null, ordered.Select(entry => entry.Template).ToArray(),
                    ordered.Select(entry => entry.Assignment).ToArray(), summary, expedition: true,
                    missingAssignments: string.Join("\n", missing));
            }
            string sourceSummary = "";
            if (selected == null)
            {
                int assignedBoards = roads.Sum(edge => edge.Segments.Count(segment => captured.ContainsKey(segment.SegmentId)));
                int totalBoards = roads.Sum(edge => edge.SegmentCount);
                if (store == null) sourceSummary = "No board library selected. Saved assignments are not included.\n\n";
                sourceSummary += "Boards with saved assignments: " + assignedBoards + "/" + totalBoards + "\n" +
                    DescribeSavedSupply(roads, supplies, totalBoards) + "\n\n";
            }
            var roadHints = roads.Select(edge => BoardResourceAnalysis.DescribeAtlasHints(edge, authored)).ToArray();
            atlasHints = roadHints;
            string preview = sourceSummary + world.WorldDefinitionId + "/" + world.Version + "\n" + string.Join("\n\n", roads.Select((edge, day) =>
                (selected == null ? "Day " + (day + 1) + " | " : "") + edge.EdgeId + "\n" + edge.FromNodeId + " > " + edge.ToNodeId + "\n" +
                roadHints[day] + "\n" +
                ((edge.Biome?.CoversOrdinaryFloorWithSnow ?? coldRoads.Contains(edge.EdgeId, StringComparer.Ordinal)) ? "Floor appearance: Snow\n" : "") + "\n" +
                string.Join("\n\n", edge.Segments.Select((segment, index) => (index + 1) + "/" + edge.SegmentCount + " | " + segment.SegmentId + "\n" +
                    (captured.TryGetValue(segment.SegmentId, out var entry) ? entry.Label + (selected == null ? " | " + GenerationLabel(segment) : "") :
                        (selected == null && segment.GenerationConfigurationId == RadioTowerLandmark.ConfigurationId ? "Landmark | " : "Generated | ") +
                        GenerationLabel(segment))))));
            return new BoardRouteTestSnapshot(worldJson, roads[0].EdgeId, ordered.Select(entry => entry.Template).ToArray(),
                ordered.Select(entry => entry.Assignment).ToArray(), preview, selected == null ? roads.Select(edge => edge.EdgeId).ToArray() : null, coldRoads);
        }

        private static BoardResourceAnalysis.Supply AnalyzeSavedSupply(BoardBlueprint blueprint)
        {
            try { return BoardResourceAnalysis.Blueprint(blueprint); }
            catch (Exception exception) when (exception is ArgumentException || exception is InvalidOperationException ||
                exception is Newtonsoft.Json.JsonException || exception is OverflowException) { return null; }
        }

        private static string DescribeSavedSupply(WorldEdgeDefinition[] roads, IReadOnlyDictionary<string, BoardResourceAnalysis.Supply> supplies,
            int totalBoards)
        {
            var known = roads.SelectMany(edge => edge.Segments).Where(segment => supplies.ContainsKey(segment.SegmentId))
                .Select(segment => supplies[segment.SegmentId]).ToArray();
            string subtotal = known.Length == 0 ? "none known" :
                "Food " + known.Sum(supply => (long)supply.Food) + " | Health (nominal) " + known.Sum(supply => (long)supply.Health);
            if (known.Any(supply => supply.Notes.Any(note => note.StartsWith("Conditional cache reward", StringComparison.Ordinal))))
                subtotal += " | Includes conditional cache rewards";
            int unknown = totalBoards - known.Length;
            return "Saved-board supply: " + subtotal + (unknown == 0 ? "" : " | Unknown board visits: " + unknown);
        }

        private static string GenerationLabel(RouteSegmentDefinition segment) => segment.GenerationConfigurationId + "/" + segment.GenerationVersion;

        internal string Describe(BoardTestPlaySettings settings) => preview + "\n\nSeed " + settings.Seed + " | Health " + settings.Health +
            " | Satiety " + settings.Food + " | Axe " + (settings.EquipAxe ? "Yes" : "No") + DescribePool(settings);

        internal BoardAuthoringTestContext Prepare(BoardTestPlaySettings settings) => expedition
            ? BoardAuthoringTestContext.PrepareExpedition(worldJson, templates, assignments, settings.Seed, settings.Health, settings.Food, settings.EquipAxe, BoardAuthoringTestContext.CreateSaveRootPath())
            : sketchPath != null
            ? BoardAuthoringTestContext.PrepareSketchPath(worldJson, sketchPath, templates, assignments, settings.Seed, settings.Health, settings.Food, settings.EquipAxe, BoardAuthoringTestContext.CreateSaveRootPath(), coldFloorRoadIds)
            : poolJson == null
            ? BoardAuthoringTestContext.PrepareRoute(worldJson, edgeId, templates, assignments, settings.Seed, settings.Health, settings.Food, settings.EquipAxe, BoardAuthoringTestContext.CreateSaveRootPath(), coldFloorRoadIds)
            : BoardAuthoringTestContext.PreparePoolRoute(worldJson, poolJson, templates, settings.Seed, settings.Health, settings.Food, settings.EquipAxe, BoardAuthoringTestContext.CreateSaveRootPath());

        internal static BoardRouteTestSnapshot CapturePool(BoardPoolAuthoring authoring, BoardDocumentStore store)
        {
            var publication = authoring.CaptureSaved(store, out string[] templates);
            JObject data = JObject.Parse(publication.ToJson());
            var labels = new Dictionary<(string, int, string), string>();
            foreach (JObject entry in data["sources"].SelectMany(source => source["entries"]))
            {
                string id = (string)entry["templateId"];
                int version = (int)entry["templateVersion"];
                string variant = (string)entry["variantId"];
                labels[(id, version, variant)] = authoring.DescribeEntry(id, version, variant).text + " [" + id + "/" + version + " | " + variant + "]";
            }
            return new BoardRouteTestSnapshot(authoring.WorldJson, (string)data["edgeId"], templates, Array.Empty<string>(),
                publication.Id + "/" + publication.Version + "\n" + publication.ContentHash + "\n" +
                BoardResourceAnalysis.DescribePoolAtlasHints(authoring.WorldJson, (string)data["edgeId"], publication))
            { poolJson = publication.ToJson(), poolLabels = labels };
        }

        private string DescribePool(BoardTestPlaySettings settings)
        {
            if (poolJson == null) return "";
            var run = BoardAuthoringTestContext.PreviewPoolRoute(worldJson, poolJson, templates, settings.Seed, settings.Health, settings.Food, settings.EquipAxe);
            JObject manifest = JObject.Parse(poolJson);
            return "\n" + run.ActiveLeg.EdgeId + " | " + run.ActiveLeg.FromNodeId + " > " + run.ActiveLeg.ToNodeId + "\n" +
                string.Join("\n\n", run.ActiveLeg.Segments.Select((segment, index) =>
                {
                    JObject source = BoardPoolAuthoring.Source(manifest, segment.SegmentId);
                    var choice = run.ActiveLeg.BoardPlan.Selections.FirstOrDefault(selection => selection.SegmentId == segment.SegmentId);
                    string header = (index + 1) + "/" + run.ActiveLeg.Segments.Count + " | " + segment.SegmentId + "\n";
                    if (source == null) return header + "Generated | " + segment.GenerationConfigurationId + "/" + segment.GenerationVersion;
                    var entries = (JArray)source["entries"];
                    return header + (source["poolId"].Type == JTokenType.Null ? "Fixed" : "Pool " + (string)source["poolId"] + "/" + (int)source["poolVersion"]) +
                        " | " + (100m / entries.Count).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "% each\n" +
                        string.Join("\n", entries.Select(entry => poolLabels[((string)entry["templateId"], (int)entry["templateVersion"], (string)entry["variantId"])])) +
                        "\nSelected: " + poolLabels[(choice.TemplateId, choice.TemplateVersion, choice.VariantId)];
                }));
        }
    }

    /// <summary>Owns a single Editor test and restores its original scene setup/draft after Play Mode ends.</summary>
    [InitializeOnLoad]
    public static class BoardTestPlayLauncher
    {
        private const string RecoveryKey = "HallowBlaze.BoardAuthoring.PlayRecovery";
        private const string ObservedPlayKey = "HallowBlaze.BoardAuthoring.PlayObserved";
        private const string MainScene = "Assets/Scenes/Main.unity";
        private static bool stopping;
        private static bool launchObserved;
        private static double launchDeadline;

        static BoardTestPlayLauncher()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += CheckLifetime;
            if (HasRecovery && !EditorApplication.isPlayingOrWillChangePlaymode)
                EditorApplication.delayCall += Recover;
        }

        /// <summary>Gets whether a test or an unfinished recovery owns the launcher; another test must not replace it.</summary>
        public static bool HasRecovery => !string.IsNullOrEmpty(SessionState.GetString(RecoveryKey, string.Empty));

        internal static bool HasSketchRecovery => SessionState.GetBool(RecoveryKey + ".sketch", false) && HasRecovery;

        /// <summary>Gets the last controlled launch/recovery refusal; recovery data is retained on failure.</summary>
        public static string LastMessage { get; private set; } = string.Empty;

        /// <summary>
        /// Validates and captures one draft, resolves dirty scenes, then enters Play Mode with an isolated context.
        /// An existing Play Mode requires explicit Stop consent and a later Test after Edit Mode returns.
        /// </summary>
        /// <returns>True only when this call requests a new local test; cancellation changes no document.</returns>
        public static bool TryLaunch(BoardAuthoringWindow window, BoardTestPlaySettings settings,
            Func<bool> stopExisting, Func<bool> resolveDirtyScenes, Action enterPlay = null)
            => TryLaunchCore(window, settings, stopExisting, resolveDirtyScenes, enterPlay, null);

        internal static bool TryLaunchManualCheck(BoardAuthoringWindow window, BoardTestPlaySettings settings,
            Func<bool> stopExisting, Func<bool> resolveDirtyScenes, Func<string, bool> confirmUnverified, Action enterPlay = null)
            => TryLaunchCore(window, settings, stopExisting, resolveDirtyScenes, enterPlay, null, confirmUnverified: confirmUnverified);

        /// <summary>
        /// Captures saved assignments for the selected route, previews their exact order, then launches that immutable set.
        /// Cancellation creates no context; Start uses the captured files rather than rereading the library.
        /// The existing scene and draft recovery also owns this route session through final arrival or Stop.
        /// </summary>
        /// <param name="confirmPreview">Explicit Start/Cancel decision on the captured route and starting inputs.</param>
        /// <returns>True only after preflight succeeds and Play Mode entry is requested.</returns>
        public static bool TryLaunchRoute(BoardAuthoringWindow window, BoardTestPlaySettings settings,
            Func<string, bool> confirmPreview, Func<bool> stopExisting, Func<bool> resolveDirtyScenes, Action enterPlay = null)
            => TryLaunchCore(window, settings, stopExisting, resolveDirtyScenes, enterPlay, confirmPreview ?? (_ => false));

        /// <summary>Previews all exact candidates and starts the same saved pool plan using the existing scene/draft recovery boundary.</summary>
        public static bool TryLaunchPoolRoute(BoardAuthoringWindow window, BoardTestPlaySettings settings,
            Func<string, bool> confirmPreview, Func<bool> stopExisting, Func<bool> resolveDirtyScenes, Action enterPlay = null)
            => TryLaunchCore(window, settings, stopExisting, resolveDirtyScenes, enterPlay, confirmPreview ?? (_ => false), true);

        internal static bool TryLaunchSketch(BoardRouteTestSnapshot snapshot, BoardTestPlaySettings settings,
            Func<string, bool> confirmPreview, Func<bool> resolveDirtyScenes, Action enterPlay = null) =>
            TryLaunchCore(null, settings, null, resolveDirtyScenes, enterPlay, confirmPreview ?? (_ => false), sketch: snapshot);

        private static bool TryLaunchCore(BoardAuthoringWindow window, BoardTestPlaySettings settings,
            Func<bool> stopExisting, Func<bool> resolveDirtyScenes, Action enterPlay, Func<string, bool> confirmRoute, bool poolRoute = false,
            BoardRouteTestSnapshot sketch = null, Func<string, bool> confirmUnverified = null)
        {
            bool preparedHere = false;
            try
            {
                if ((sketch == null && (window == null || !poolRoute && window.Document == null)) || settings == null)
                    throw new InvalidOperationException("A board document and starting inputs are required.");
                if (HasRecovery) throw new InvalidOperationException("A test or recovery already owns the Editor.");
                if (EditorApplication.isCompiling || EditorApplication.isUpdating)
                    throw new InvalidOperationException("The Editor is still importing or compiling.");
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    if (stopExisting != null && stopExisting()) EditorApplication.isPlaying = false;
                    LastMessage = "Play Mode is already running.";
                    return false;
                }
                string json = poolRoute || sketch != null ? null : window.Document.ToJson();
                string variant = json == null ? null : window.SelectedVariant;
                bool snowFloor = json != null && window.Assignment.SelectedRoadUsesSnowFloor;
                if (settings.Health < 1 || settings.Food < 1)
                    throw new InvalidOperationException("Starting health and food must be positive.");
                settings = new BoardTestPlaySettings { Seed = settings.Seed, Health = settings.Health, Food = settings.Food, EquipAxe = settings.EquipAxe };
                BoardRouteTestSnapshot route = null;
                string beforeManualConfirmation = null;
                string manualWorld = null;
                string manualSegment = null;
                if (confirmRoute != null)
                {
                    route = sketch ?? (poolRoute ? window.CapturePoolRouteTest() : window.CaptureRouteTest());
                    string beforePreview = window?.CaptureTestRecovery();
                    if (!confirmRoute(route.Describe(settings))) { LastMessage = "Route preview cancelled."; return false; }
                    if (window?.CaptureTestRecovery() != beforePreview)
                        throw new InvalidOperationException("The open draft or route selection changed during preview; preview again.");
                }
                if (route == null && (int)JObject.Parse(json)["schemaVersion"] == 2)
                {
                    BoardSolverReport playable = BoardSolverAdapter.CheckPlayable(json, variant, settings, snowFloor);
                    if (playable.Status == BoardSolverReport.ManualCheckRequired && confirmUnverified != null)
                    {
                        if (window.Assignment.Enabled)
                        {
                            manualWorld = window.Assignment.WorldJson;
                            manualSegment = window.Assignment.SegmentId;
                        }
                        beforeManualConfirmation = window.CaptureTestRecovery();
                        if (!confirmUnverified(playable.Message)) { LastMessage = "Manual board test cancelled."; return false; }
                        if (window == null || window.CaptureTestRecovery() != beforeManualConfirmation)
                            throw new InvalidOperationException("The board or test settings changed during confirmation; check it again.");
                    }
                    else if (playable.Status != "Solved" || !playable.Replayed)
                        throw new InvalidOperationException("Solution not verified: " + playable.Status + ". " + playable.Message);
                }
                if (!SceneSetupIsClean() && (resolveDirtyScenes == null || !resolveDirtyScenes() || !SceneSetupIsClean()))
                { LastMessage = "Scene changes were not saved; test cancelled."; return false; }
                if (json != null && window.Assignment.SelectedRoadUsesSnowFloor != snowFloor)
                    throw new InvalidOperationException("Snow coverage changed during confirmation; check the board again.");
                if (beforeManualConfirmation != null && (window == null || window.CaptureTestRecovery() != beforeManualConfirmation ||
                    HasRecovery || EditorApplication.isPlayingOrWillChangePlaymode))
                    throw new InvalidOperationException("The board, test settings or Editor changed while resolving scenes; check it again.");
                SceneSetup[] scenes = EditorSceneManager.GetSceneManagerSetup();
                for (int index = 0; index < SceneManager.sceneCount; index++)
                {
                    Scene scene = SceneManager.GetSceneAt(index);
                    if (string.IsNullOrEmpty(scene.path) && SceneManager.sceneCount > 1)
                        throw new InvalidOperationException("Save unnamed additive scenes before a local test; a single clean unnamed scene is supported.");
                }
                if (scenes.Length == 0 && SceneManager.sceneCount == 1 && string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                    scenes = new[] { new SceneSetup { path = "", isLoaded = true, isActive = true } };
                if (scenes.Length == 0 || scenes.Any(scene => string.IsNullOrEmpty(scene.path)) && scenes.Length != 1)
                    throw new InvalidOperationException("Save unnamed additive scenes before a local test. Setup=" + scenes.Length +
                        ", loaded=" + SceneManager.sceneCount + ", paths=" + string.Join(",", scenes.Select(scene => scene.path)));
                string recovery = new JObject
                {
                    ["window"] = window?.CaptureTestRecovery(),
                    ["startScene"] = EditorSceneManager.playModeStartScene == null ? "" : AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),
                    ["preserveUnnamedContents"] = SceneManager.sceneCount == 1 && string.IsNullOrEmpty(SceneManager.GetActiveScene().path) &&
                        SceneManager.GetActiveScene().rootCount > 0,
                    ["scenes"] = new JArray(scenes.Select(scene => new JObject
                    { ["path"] = scene.path, ["loaded"] = scene.isLoaded, ["active"] = scene.isActive }))
                }.ToString(Formatting.None);
                string world = beforeManualConfirmation != null ? manualWorld : route == null && window.Assignment.Enabled ? window.Assignment.WorldJson : null;
                string segment = beforeManualConfirmation != null ? manualSegment : world != null ? window.Assignment.SegmentId : null;
                string[] coldRoads = snowFloor && world != null && window.Assignment.World.TryGetSegment(segment, out _, out var assignedRoad) && assignedRoad.Biome == null
                    ? new[] { assignedRoad.EdgeId } : null;
                var context = route != null ? route.Prepare(settings) : world != null
                    ? BoardAuthoringTestContext.PrepareAssigned(world, json, segment, variant,
                        settings.Seed, settings.Health, settings.Food, settings.EquipAxe, BoardAuthoringTestContext.CreateSaveRootPath(), coldRoads)
                    : BoardAuthoringTestContext.PrepareLocal(json, variant, settings.Seed,
                        settings.Health, settings.Food, settings.EquipAxe, BoardAuthoringTestContext.CreateSaveRootPath());
                preparedHere = true;
                JObject state = JObject.Parse(recovery);
                state["root"] = context.SaveRoot;
                SessionState.SetString(RecoveryKey, state.ToString(Formatting.None));
                SessionState.SetBool(RecoveryKey + ".sketch", sketch != null);
                SessionState.SetBool(ObservedPlayKey, false);
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene);
                if (EditorSceneManager.playModeStartScene == null) throw new InvalidOperationException("Gameplay scene is missing.");
                stopping = false;
                launchObserved = false;
                launchDeadline = EditorApplication.timeSinceStartup + 60;
                (enterPlay ?? (() => EditorApplication.isPlaying = true))();
                LastMessage = string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                LastMessage = "Test launch failed: " + exception.Message;
                if (preparedHere) BoardAuthoringTestContext.Cancel();
                if (preparedHere && HasRecovery)
                {
                    EditorApplication.delayCall += Recover;
                }
                return false;
            }
        }

        /// <summary>Stops only a launcher-owned test; the preserved recovery is restored on returning to Edit Mode.</summary>
        public static void Stop() => Stop(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo);

        /// <summary>Stops an owned test, retaining recovery if an Edit Mode scene cannot be saved or the owner cancels.</summary>
        /// <param name="resolveDirtyScenes">Explicit save/cancel decision for scenes changed after a pending or failed entry.</param>
        public static void Stop(Func<bool> resolveDirtyScenes)
        {
            if (!HasRecovery) return;
            stopping = true;
            BoardAuthoringTestContext.Cancel();
            if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = false;
            else RecoverWithDecision(resolveDirtyScenes);
        }

        private static bool SceneSetupIsClean()
        {
            for (int index = 0; index < SceneManager.sceneCount; index++)
                if (SceneManager.GetSceneAt(index).isDirty) return false;
            return true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (!HasRecovery) return;
            if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.EnteredPlayMode)
                SessionState.SetBool(ObservedPlayKey, true);
            if (state == PlayModeStateChange.ExitingEditMode) launchObserved = true;
            if (state == PlayModeStateChange.EnteredPlayMode) { launchObserved = true; launchDeadline = 0; }
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Recover;
        }

        private static void CheckLifetime()
        {
            if (!HasRecovery) return;
            if (EditorApplication.isPlaying && !BoardAuthoringTestContext.IsRequested && !stopping)
            { stopping = true; EditorApplication.isPlaying = false; }
            if (!EditorApplication.isPlayingOrWillChangePlaymode && launchDeadline > 0 &&
                EditorApplication.timeSinceStartup > launchDeadline)
            { BoardAuthoringTestContext.Cancel(); launchDeadline = 0; Recover(); }
            if (!EditorApplication.isPlayingOrWillChangePlaymode && (launchObserved || SessionState.GetBool(ObservedPlayKey, false)))
                Recover();
        }

        private static void Recover() => RecoverWithDecision(null);

        private static void RecoverWithDecision(Func<bool> resolveDirtyScenes)
        {
            if (!HasRecovery || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            try
            {
                JObject state = JObject.Parse(SessionState.GetString(RecoveryKey, string.Empty));
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>((string)state["startScene"]);
                var scenes = state["scenes"].Select(scene => new SceneSetup
                { path = (string)scene["path"], isLoaded = (bool)scene["loaded"], isActive = (bool)scene["active"] }).ToArray();
                if (!SceneSetupIsClean() && (resolveDirtyScenes == null || !resolveDirtyScenes() || !SceneSetupIsClean()))
                {
                    LastMessage = "Scene changes block recovery; no scenes were closed.";
                    launchObserved = false;
                    SessionState.SetBool(ObservedPlayKey, false);
                    launchDeadline = 0;
                    return;
                }
                SceneSetup[] current = EditorSceneManager.GetSceneManagerSetup();
                if (current.Length == 0 && SceneManager.sceneCount == 1 && string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                    current = new[] { new SceneSetup { path = "", isLoaded = true, isActive = true } };
                bool sameSetup = current.Length == scenes.Length && current.Where((scene, index) => scene.path != scenes[index].path ||
                    scene.isLoaded != scenes[index].isLoaded || scene.isActive != scenes[index].isActive).Any() == false;
                if (!sameSetup)
                {
                    if (scenes.Length == 1 && string.IsNullOrEmpty(scenes[0].path))
                    {
                        if ((bool?)state["preserveUnnamedContents"] == true)
                            throw new InvalidOperationException("The original unnamed scene must be restored by Unity before recovery; no scene was replaced.");
                        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    }
                    else EditorSceneManager.RestoreSceneManagerSetup(scenes);
                }
                string window = (string)state["window"];
                if (!string.IsNullOrEmpty(window)) BoardAuthoringWindow.RestoreTestRecovery(window);
                BoardAuthoringTestContext.Cancel();
                SessionState.EraseString(RecoveryKey);
                SessionState.EraseBool(RecoveryKey + ".sketch");
                SessionState.SetBool(ObservedPlayKey, false);
                launchDeadline = 0;
                launchObserved = false;
                stopping = false;
            }
            catch (Exception exception) { LastMessage = "Test recovery failed: " + exception.Message; }
        }
    }
}