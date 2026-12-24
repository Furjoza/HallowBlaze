using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Generation;
using HallowBlaze.Core.Turns.Contracts;
using HallowBlaze.Core.World;
using HallowBlaze.Editor.BoardAuthoring;
using HallowBlaze.Presentation.Runtime;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HallowBlaze.Tests.EditMode
{
    public sealed class RouteSketchTests
    {
        private static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);
        private static string Prototype => Path.Combine(Application.dataPath, "GameData/World/prototype-world.json");
        private string root;
        private string path;
        private BoardDocumentStore store;
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

        [SetUp]
        public void SetUp()
        {
            root = Path.Combine(Path.GetTempPath(), "hb-route-sketch-" + Guid.NewGuid().ToString("N"));
            path = Path.Combine(root, "journey.route-sketch.json");
            store = new BoardDocumentStore(root, ProjectRoot);
        }

        [Test]
        public void SingleOpeningRoadCanLaunchBeforeTheSketchGoal()
        {
            var draft = NewDraft();
            const string opening = "road.shelter-warm-up";
            var road = draft.World.Edges.Single(edge => edge.EdgeId == opening);
            Assert.That(draft.World.GoalNodeId, Is.Not.EqualTo(road.ToNodeId));

            var snapshotType = typeof(BoardTestPlayLauncher).Assembly.GetType("HallowBlaze.Editor.BoardAuthoring.BoardRouteTestSnapshot", true);
            var capture = snapshotType.GetMethod("CaptureSketch", BindingFlags.Static | BindingFlags.NonPublic);
            object snapshot = capture.Invoke(null, new object[] { draft, road.FromNodeId, new[] { opening }, null });
            var context = (BoardAuthoringTestContext)snapshotType.GetMethod("Prepare", Instance)
                .Invoke(snapshot, new object[] { new BoardTestPlaySettings() });
            try
            {
                Assert.That(context.World.GoalNodeId, Is.EqualTo(draft.World.GoalNodeId));
                Assert.That(context.IsSketchPath, Is.True);
                var run = context.CreateInitialRun();
                var leg = run.ActiveLeg;
                Assert.That(leg.EdgeId, Is.EqualTo(opening));
                Assert.That(leg.Segments, Has.Count.EqualTo(3));
                Assert.That(run.TryConsumeIntro(leg.LegId), Is.True);
                for (int index = 0; index < leg.Segments.Count - 1; index++)
                    Assert.That(run.TryAdvanceSegment(leg.LegId, run.ActiveLeg.CurrentSegment.SegmentId), Is.True);
                Assert.That(run.TryCompleteLeg(leg.LegId, run.ActiveLeg.CurrentSegment.SegmentId), Is.True);
                Assert.That(run.WorldNodeId, Is.EqualTo(road.ToNodeId));
                Assert.That(context.NextSketchRoad(run), Is.Null);
            }
            finally
            {
                BoardAuthoringTestContext.Cancel();
                Directory.Delete(context.RetainedSaveRoot, true);
            }
        }

        [Test]
        public void TutorialFlagsRoundTripWithoutChangingAssignmentIdentity()
        {
            var draft = NewDraft();
            var segment = draft.World.Edges.SelectMany(road => road.Segments).First(candidate => candidate.Lessons == SegmentLessons.None);
            var before = WorldDefinitionJson.Deserialize(BoardTargetJson(draft));
            typeof(RouteSketch).GetMethod("SetLessons", Instance).Invoke(draft, new object[] { segment.SegmentId, SegmentLessons.Movement | SegmentLessons.Food });
            store.SaveRouteSketch(draft, path);
            var reopened = store.OpenRouteSketch(path);
            var after = WorldDefinitionJson.Deserialize(BoardTargetJson(reopened));
            Assert.That(after.WorldDefinitionId, Is.EqualTo(before.WorldDefinitionId));
            Assert.That(after.TryGetSegment(segment.SegmentId, out var selected, out _), Is.True);
            Assert.That(selected.Lessons, Is.EqualTo(SegmentLessons.Movement | SegmentLessons.Food));
            Assert.That(after.Edges.SelectMany(road => road.Segments).Where(candidate => candidate.SegmentId != segment.SegmentId)
                .Select(candidate => candidate.Lessons), Is.EqualTo(before.Edges.SelectMany(road => road.Segments)
                .Where(candidate => candidate.SegmentId != segment.SegmentId).Select(candidate => candidate.Lessons)));
        }

        [Test]
        public void CarriesExactAssignmentsToAStructuralRevisionWithoutChangingTheSource()
        {
            var draft = NewDraft();
            string keptRoad = draft.Connect(draft.World.GoalNodeId, draft.AddNode(2, 8));
            string removedRoad = draft.Connect(draft.World.GoalNodeId, draft.AddNode(3, 8));
            store.SaveRouteSketch(draft, path);
            var previous = store.OpenRouteSketch(path);
            var world = WorldDefinitionJson.Deserialize(BoardTargetJson(previous));
            var catalog = OrdinaryBoardContent.CreateAuthoringCatalog();
            var board = BoardTemplateDocument.ReadTemplate(UnifiedBoardAuthoringTests.Minimal().ToString(), catalog);
            Assert.That(store.Save(board, store.NamedBoardPath("Draft board")).Succeeded, Is.True);
            var template = BoardTemplateJson.ReadCompatible(board.ToJson(), catalog);
            string SaveBinding(string roadId)
            {
                var segment = world.Edges.Single(edge => edge.EdgeId == roadId).Segments[0];
                var binding = new BoardAssignment(world, segment.SegmentId, template, "base");
                string assignmentPath = store.NamedAssignmentPath("Draft board", binding);
                Assert.That(store.Save(BoardTemplateDocument.ReadAssignment(binding.ToJson(), world, template), assignmentPath).Succeeded, Is.True);
                return assignmentPath;
            }
            string oldPath = SaveBinding(keptRoad);
            string original = File.ReadAllText(oldPath);
            SaveBinding(removedRoad);
            draft.RemoveRoad(removedRoad);
            draft.Connect(draft.World.GoalNodeId, draft.AddNode(4, 8));

            var carry = typeof(BoardDocumentStore).GetMethod("CarrySketchAssignments", Instance);
            string Carry(BoardDocumentStore library = null) => (string)carry.Invoke(library ?? store, new object[] { previous, draft, catalog });
            string duplicate = store.NamedBoardPath("Draft board copy");
            File.Copy(store.NamedBoardPath("Draft board"), duplicate);
            Assert.That(Carry(), Does.Contain("Copied: 1 | Already present: 0 | Skipped: 1").And.Contain("removed or incompatible"));
            File.Delete(duplicate);
            var target = WorldDefinitionJson.Deserialize(BoardTargetJson(draft));
            var copied = store.ListBoards(target, catalog, out var errors).Single();
            Assert.That(errors, Is.Empty);
            Assert.That(copied.Assignment.EdgeId, Is.EqualTo(keptRoad));
            Assert.That(copied.Assignment.VariantId, Is.EqualTo("base"));
            Assert.That(File.ReadAllText(oldPath), Is.EqualTo(original));
            Assert.That(Carry(), Does.Contain("Copied: 0 | Already present: 1 | Skipped: 1"));

            var otherJson = UnifiedBoardAuthoringTests.Minimal();
            otherJson["templateId"] = "draft.replacement";
            var otherBoard = BoardTemplateDocument.ReadTemplate(otherJson.ToString(), catalog);
            Assert.That(store.Save(otherBoard, store.NamedBoardPath("Replacement")).Succeeded, Is.True);
            var otherTemplate = BoardTemplateJson.ReadCompatible(otherBoard.ToJson(), catalog);
            var replacement = new BoardAssignment(target, copied.Assignment.SegmentId, otherTemplate, "base");
            string replacementPath = store.NamedAssignmentPath("Replacement", replacement);
            Assert.That(store.Save(BoardTemplateDocument.ReadAssignment(replacement.ToJson(), target, otherTemplate), replacementPath).Succeeded, Is.True);
            File.Delete(copied.AssignmentPath);
            Assert.That(Carry(), Does.Contain("Copied: 0 | Already present: 0 | Skipped: 2").And.Contain("destination already has an assignment"));
            Assert.That(File.ReadAllText(replacementPath), Is.EqualTo(replacement.ToJson()));
            Assert.That(File.ReadAllText(oldPath), Is.EqualTo(original));

            File.Delete(replacementPath);
            var concurrent = new BoardDocumentStore(root, ProjectRoot, writeTemporary: (temporary, bytes) =>
            {
                File.WriteAllBytes(temporary, bytes);
                File.WriteAllText(copied.AssignmentPath, "concurrent author file");
            });
            Assert.That(Carry(concurrent), Does.Contain("Copied: 0 | Already present: 0 | Skipped: 2").And.Contain("destination already has an assignment"));
            Assert.That(File.ReadAllText(copied.AssignmentPath), Is.EqualTo("concurrent author file"));
            File.Delete(copied.AssignmentPath);

            var concurrentReplacement = new BoardDocumentStore(root, ProjectRoot, writeTemporary: (temporary, bytes) =>
            {
                File.WriteAllBytes(temporary, bytes);
                File.WriteAllText(replacementPath, replacement.ToJson());
            });
            Assert.That(Carry(concurrentReplacement), Does.Contain("Copied: 0 | Already present: 0 | Skipped: 2").And.Contain("destination already has an assignment"));
            Assert.That(File.Exists(copied.AssignmentPath), Is.False);
            Assert.That(File.ReadAllText(replacementPath), Is.EqualTo(replacement.ToJson()));
        }

        [Test]
        public void ExpeditionPreviewListsUnassignedSegmentsAcrossTheGraph()
        {
            var draft = NewDraft();
            var world = WorldDefinitionJson.Deserialize(BoardTargetJson(draft));
            var segment = world.Edges.First().Segments[0];
            var catalog = OrdinaryBoardContent.CreateAuthoringCatalog();
            var document = BoardTemplateDocument.ReadTemplate(UnifiedBoardAuthoringTests.Minimal().ToString(), catalog);
            Assert.That(store.Save(document, store.NamedBoardPath("Opening board")).Succeeded, Is.True);
            var template = BoardTemplateJson.ReadCompatible(document.ToJson(), catalog);
            var assignment = new BoardAssignment(world, segment.SegmentId, template, "base");
            Assert.That(store.Save(BoardTemplateDocument.ReadAssignment(assignment.ToJson(), world, template),
                store.NamedAssignmentPath("Opening board", assignment)).Succeeded, Is.True);

            var snapshotType = typeof(BoardTestPlayLauncher).Assembly.GetType("HallowBlaze.Editor.BoardAuthoring.BoardRouteTestSnapshot", true);
            var capture = snapshotType.GetMethod("CaptureExpedition", BindingFlags.Static | BindingFlags.NonPublic);
            object snapshot = capture.Invoke(null, new object[] { draft, root });
            string missing = (string)snapshotType.GetProperty("MissingAssignments", Instance).GetValue(snapshot);
            var lines = missing.Split('\n');
            var unassigned = world.Edges.SelectMany(road => road.Segments).Where(candidate => candidate.SegmentId != segment.SegmentId).ToArray();
            Assert.That(lines.Select(line => line.Split('|')[1].Trim()), Is.EquivalentTo(unassigned.Select(candidate => candidate.SegmentId)));
            Assert.That(lines.Single(line => line.Contains(RadioTowerLandmark.ArrivalSegmentId)), Does.EndWith("Built-in landmark"));
            Assert.That(BoardAuthoringTestContext.IsRequested || BoardTestPlayLauncher.HasRecovery, Is.False);
        }

        [Test]
        public void SingleRoadSupplyUsesSavedVisibilityAndKeepsUnsupportedSegmentsUnknown()
        {
            var draft = NewDraft();
            string roadId = draft.Connect(draft.World.GoalNodeId, draft.AddNode(2, 8));
            var world = WorldDefinitionJson.Deserialize(BoardTargetJson(draft));
            var road = world.Edges.Single(edge => edge.EdgeId == roadId);
            var catalog = OrdinaryBoardContent.CreateAuthoringCatalog();
            var board = BoardTemplateDocument.ReadTemplate(UnifiedBoardAuthoringTests.Minimal().ToString(), catalog);
            var grid = new BoardGridView();
            grid.ChooseContent(OrdinaryBoardContent.BuriedCacheId);
            Assert.That(grid.Activate(board, "base", new GridPosition(1, 0)), Is.True);
            Assert.That(store.Save(board, store.NamedBoardPath("Hidden cache")).Succeeded, Is.True);
            var template = BoardTemplateJson.ReadCompatible(board.ToJson(), catalog);
            var binding = new BoardAssignment(world, road.Segments[0].SegmentId, template, "base");
            var assignment = BoardTemplateDocument.ReadAssignment(binding.ToJson(), world, template);
            Assert.That(store.Save(assignment, store.NamedAssignmentPath("Hidden cache", binding)).Succeeded, Is.True);

            var preview = typeof(BoardTestPlayLauncher).Assembly.GetType("HallowBlaze.Editor.BoardAuthoring.BoardRouteTestSnapshot", true)
                .GetMethod("PreviewSketchRoadSupply", BindingFlags.Static | BindingFlags.NonPublic);
            string Inspect(string edgeId, string library) => (string)preview.Invoke(null, new object[] { draft, edgeId, library });
            string landmarkRoot = Path.Combine(Application.dataPath, "GameData/Landmarks");
            File.Copy(Path.Combine(landmarkRoot, "radio-tower-placement.json"), Path.Combine(root, "foreign.placement.json"));
            Assert.That(Inspect(roadId, root), Does.Contain("Length: 1 board\nAtlas supply preview: No visible resource hints").And.Not.Contain("cache"));
            Assert.That(Inspect(roadId, null), Does.Contain("Food - Medium").And.Contain("No board library selected"));
            Assert.That(Inspect(RadioTowerLandmark.ArrivalEdgeId, root), Does.Contain("Unknown (unverified segment supply)"));

            var legacy = BoardTemplateDocument.ReadTemplate(File.ReadAllText(Path.Combine(landmarkRoot, "radio-tower-template.json")), catalog);
            Assert.That(store.Save(legacy, store.NamedBoardPath("Legacy tower")).Succeeded, Is.True);
            var legacyTemplate = BoardTemplateJson.ReadCompatible(legacy.ToJson(), catalog);
            Assert.That(legacyTemplate.IsShared, Is.False);
            var legacyBinding = new BoardAssignment(world, RadioTowerLandmark.ArrivalSegmentId, legacyTemplate, legacyTemplate.VariantIds.First());
            var legacyAssignment = BoardTemplateDocument.ReadAssignment(legacyBinding.ToJson(), world, legacyTemplate);
            Assert.That(store.Save(legacyAssignment, store.NamedAssignmentPath("Legacy tower", legacyBinding)).Succeeded, Is.True);
            Assert.That(() => Inspect(RadioTowerLandmark.ArrivalEdgeId, root), Throws.TypeOf<TargetInvocationException>()
                .With.InnerException.Message.Contains("Route snapshots must use the shared board format"));
            Assert.That(BoardAuthoringTestContext.IsRequested || BoardTestPlayLauncher.HasRecovery, Is.False);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        [Test]
        public void RoundTripTwoPathsBeyondRadioTower()
        {
            string original = File.ReadAllText(Prototype);
            var published = WorldDefinitionJson.Deserialize(original);
            var draft = RouteSketch.Copy(published);
            string tower = published.GoalNodeId;
            string west = draft.AddNode(-2, 7);
            string east = draft.AddNode(2, 7);
            string goal = draft.AddNode(0, 8);
            draft.MoveNode(west, -3, 7);
            string westEntry = draft.Connect(tower, west);
            string eastEntry = draft.Connect(tower, east);
            string westExit = draft.Connect(west, goal);
            string eastExit = draft.Connect(east, goal);
            draft.SetGoal(goal);
            string added = draft.AddSegment(eastEntry);
            string retained = draft.AddSegment(eastEntry);
            Assert.That(draft.MoveSegment(eastEntry, 2, 0), Is.True);
            Assert.That(draft.RemoveSegment(eastEntry, 2), Is.True);
            Assert.That(draft.RemoveSegment(westEntry, 0), Is.False);
            draft.Rename(west, "West Fork");
            draft.Rename(eastEntry, "East Road");
            draft.Rename(retained, "Approach");
            Assert.That(draft.Validate().Diagnostics.Select(item => item.Reason), Is.Empty);

            store.SaveRouteSketch(draft, path);
            var reopened = store.OpenRouteSketch(path);
            Assert.That(reopened.World.WorldDefinitionId, Is.EqualTo(draft.World.WorldDefinitionId).And.Not.EqualTo(published.WorldDefinitionId));
            Assert.That(reopened.World.GoalNodeId, Is.EqualTo(goal));
            Assert.That(reopened.World.Nodes.Select(node => node.NodeId), Is.EqualTo(draft.World.Nodes.Select(node => node.NodeId)));
            Assert.That(reopened.World.Edges.Select(edge => edge.EdgeId), Is.EqualTo(draft.World.Edges.Select(edge => edge.EdgeId)));
            Assert.That(reopened.World.TryGetNode(west, out var westNode), Is.True);
            Assert.That((westNode.AtlasX, westNode.AtlasY, westNode.DistanceLayer), Is.EqualTo((-3, 7, 7)));
            Assert.That(reopened.World.TryGetEdge(eastEntry, out var road), Is.True);
            Assert.That(road.Segments[0].SegmentId, Is.EqualTo(retained));
            Assert.That(reopened.World.TryGetSegment(added, out _, out _), Is.False);
            Assert.That(reopened.Label(west), Is.EqualTo("West Fork"));
            Assert.That(reopened.Label(eastEntry), Is.EqualTo("East Road"));
            Assert.That(reopened.Label(retained), Is.EqualTo("Approach"));
            Assert.That(WorldDefinitionJson.Serialize(reopened.World), Is.EqualTo(WorldDefinitionJson.Serialize(draft.World)));
            Assert.That(BoardTargetJson(reopened), Is.EqualTo(BoardTargetJson(draft)));
            foreach (var edge in published.Edges)
            {
                Assert.That(reopened.World.TryGetEdge(edge.EdgeId, out var copy), Is.True);
                Assert.That(copy.Segments.Select(segment => (segment.SegmentId, segment.GenerationConfigurationId, segment.GenerationVersion)),
                    Is.EqualTo(edge.Segments.Select(segment => (segment.SegmentId, segment.GenerationConfigurationId, segment.GenerationVersion))));
            }
            var first = reopened.MeasurePath(tower, new[] { westEntry, westExit });
            var second = reopened.MeasurePath(tower, new[] { eastEntry, eastExit });
            Assert.That((first.ReachesGoal, first.Roads, first.Boards), Is.EqualTo((true, 2, 2L)));
            Assert.That((second.ReachesGoal, second.Roads, second.Boards), Is.EqualTo((true, 2, 3L)));
            Assert.That(() => reopened.MeasurePath(tower, new[] { eastEntry, westExit }), Throws.ArgumentException);
            Assert.That(reopened.Validate().IsValid, Is.True);
            Assert.That(File.ReadAllText(Prototype), Is.EqualTo(original));
        }

        [Test]
        public void DraftWithUnreachableGoalKeepsExistingDiagnosticsAfterReopen()
        {
            var draft = NewDraft();
            draft.SetGoal(draft.AddNode(0, 8));
            var expected = draft.Validate().Diagnostics.Select(item => (item.Code, item.Subject, item.Reason)).ToArray();
            Assert.That(expected, Is.Not.Empty);
            store.SaveRouteSketch(draft, path);
            var reopened = store.OpenRouteSketch(path);
            Assert.That(reopened.Validate().Diagnostics.Select(item => (item.Code, item.Subject, item.Reason)), Is.EqualTo(expected));
        }

        [Test]
        public void SaveRejectsProtectedPathsAndNeverOverwritesAnExistingRevision()
        {
            var draft = NewDraft();
            Assert.That(() => store.SaveRouteSketch(draft, Path.Combine(Application.dataPath, "blocked.route-sketch.json")), Throws.TypeOf<SecurityException>());
            Assert.That(() => store.SaveRouteSketch(draft, Path.Combine(Application.persistentDataPath, "blocked.route-sketch.json")), Throws.TypeOf<SecurityException>());
            store.SaveRouteSketch(draft, path);
            Assert.That(() => store.SaveRouteSketch(NewDraft(), path), Throws.TypeOf<IOException>());
            Assert.That(store.OpenRouteSketch(path).World.WorldDefinitionId, Is.EqualTo(draft.World.WorldDefinitionId));
            string claimedPath = Path.Combine(root, "concurrent.route-sketch.json");
            var concurrent = new BoardDocumentStore(root, ProjectRoot, writeTemporary: (temporary, bytes) =>
            {
                File.WriteAllBytes(temporary, bytes);
                File.WriteAllText(claimedPath, "concurrent author file");
            });
            Assert.That(() => concurrent.SaveRouteSketch(draft, claimedPath), Throws.TypeOf<IOException>());
            Assert.That(File.ReadAllText(claimedPath), Is.EqualTo("concurrent author file"));
        }

        private static RouteSketch NewDraft() => RouteSketch.Copy(WorldDefinitionJson.Deserialize(File.ReadAllText(Prototype)));

        [Test]
        public void RoadBiomesRoundTripWithoutChangingAssignmentIdentity()
        {
            var draft = NewDraft();
            var road = draft.World.Edges.First();
            string reverse = draft.Connect(road.ToNodeId, road.FromNodeId);
            string target = BoardTargetJson(draft);
            store.SaveRouteSketch(draft, path);
            Assert.That((int)JObject.Parse(File.ReadAllText(path))["routeSketchVersion"], Is.EqualTo(1));
            draft = store.OpenRouteSketch(path);
            Assert.That(draft.RoadBiome(road.EdgeId), Is.Null);
            draft.SetRoadBiome(road.EdgeId, "cold-zone");
            draft.SetRoadBiome(reverse, "temperate-forest");
            Assert.That(() => draft.SetRoadBiome(road.EdgeId, "unknown"), Throws.ArgumentException);

            string revision = Path.Combine(root, "biomes.route-sketch.json");
            store.SaveRouteSketch(draft, revision);
            Assert.That((int)JObject.Parse(File.ReadAllText(revision))["routeSketchVersion"], Is.EqualTo(2));
            var reopened = store.OpenRouteSketch(revision);
            Assert.That(reopened.RoadBiome(road.EdgeId), Is.EqualTo("cold-zone"));
            Assert.That(reopened.RoadBiome(reverse), Is.EqualTo("temperate-forest"));
            var before = WorldDefinitionJson.Deserialize(target);
            var after = WorldDefinitionJson.Deserialize(BoardTargetJson(reopened));
            Assert.That(after.WorldDefinitionId, Is.EqualTo(before.WorldDefinitionId));
            Assert.That(after.Edges.SelectMany(edge => edge.Segments).Select(segment => segment.SegmentId),
                Is.EqualTo(before.Edges.SelectMany(edge => edge.Segments).Select(segment => segment.SegmentId)));
            Assert.That(after.Edges.Single(edge => edge.EdgeId == road.EdgeId).Biome, Is.SameAs(BiomeDefinition.ColdZone));
            Assert.That(after.Edges.Single(edge => edge.EdgeId == reverse).Biome, Is.SameAs(BiomeDefinition.Forest));
            Assert.That(reopened.RemoveRoad(reverse), Is.True);
            Assert.That(reopened.RoadBiome(road.EdgeId), Is.EqualTo("cold-zone"));
            reopened.SetRoadBiome(road.EdgeId, null);
            Assert.That(reopened.RoadBiome(road.EdgeId), Is.Null);
        }

        [Test]
        public void ExplicitRoadBiomeSupportsSavedAssignmentsRegardlessOfNodeFamilies()
        {
            var prototype = NewDraft().World;
            var source = prototype.Edges.First();
            var nodes = prototype.Nodes.Select(node => node.NodeId == source.ToNodeId ? new WorldNodeDefinition(node.NodeId,
                node.AtlasX, node.AtlasY, node.DistanceLayer, node.PlaceKind, "cold-zone") : node).ToArray();
            var template = BoardTemplateJson.ReadCompatible(UnifiedBoardAuthoringTests.Minimal().ToString(), OrdinaryBoardContent.CreateAuthoringCatalog());
            var segmentId = source.Segments[0].SegmentId;
            var legacy = new WorldDefinition(prototype.WorldDefinitionId, prototype.Version, prototype.StartNodeId,
                prototype.GoalNodeId, nodes, prototype.Edges);
            Assert.That(() => new BoardAssignment(legacy, segmentId, template, "base"), Throws.TypeOf<NotSupportedException>());
            var edge = new WorldEdgeDefinition(source.EdgeId, source.FromNodeId, source.ToNodeId, source.WorldDirection,
                source.ClueKey, source.Segments, BiomeDefinition.ColdZone.Id);
            var explicitWorld = new WorldDefinition(prototype.WorldDefinitionId, prototype.Version, prototype.StartNodeId,
                prototype.GoalNodeId, nodes, prototype.Edges.Select(road => road.EdgeId == edge.EdgeId ? edge : road));
            var binding = new BoardAssignment(explicitWorld, segmentId, template, "base");
            var document = BoardTemplateDocument.ReadAssignment(binding.ToJson(), explicitWorld, template);
            string saved = store.NamedAssignmentPath("Cold road", binding);
            Assert.That(store.Save(document, saved).Succeeded, Is.True);
            Assert.That(store.OpenAssignment(saved, explicitWorld, template).ToJson(), Is.EqualTo(binding.ToJson()));
        }

        private static Type SketchWindowType => typeof(RouteSketch).Assembly.GetType("HallowBlaze.Editor.BoardAuthoring.RouteSketchWindow", true);

        [UnityTest]
        public IEnumerator ReopenedSketchTargetShowsRoadBiomeInsteadOfDestinationBiome()
        {
            var draft = NewDraft();
            var road = draft.World.Edges.First(edge => edge.SegmentCount > 1 &&
                draft.World.TryGetNode(edge.ToNodeId, out var destination) && destination.BiomeFamily == "temperate-forest");
            var other = draft.World.Edges.First(edge => edge.EdgeId != road.EdgeId);
            draft.SetRoadBiome(road.EdgeId, "cold-zone");
            store.SaveRouteSketch(draft, path);
            var reopened = store.OpenRouteSketch(path);
            var window = ScriptableObject.CreateInstance<BoardAuthoringWindow>();
            window.ShowUtility();
            window.position = new Rect(40, 50, 640, 640);
            var label = typeof(BoardAssignmentPanel).GetMethod("BiomeLabel", Instance);
            try
            {
                var target = typeof(BoardAuthoringWindow).GetMethod("TryTargetSketch", Instance);
                var discard = (Func<BoardDocumentDecision>)(() => BoardDocumentDecision.Discard);
                foreach (var segment in road.Segments)
                {
                    Assert.That(target.Invoke(window, new object[] { reopened, segment.SegmentId, discard, null }), Is.True);
                    Assert.That(window.Assignment.SegmentId, Is.EqualTo(segment.SegmentId));
                    Assert.That(label.Invoke(window.Assignment, new object[] { road }), Is.EqualTo("Cold zone"));
                    Assert.That(label.Invoke(window.Assignment, new object[] { other }), Is.EqualTo("Not selected"));
                }
                Assert.That(window.Document, Is.Null);
                var snowFloor = typeof(BoardAssignmentPanel).GetProperty("SelectedRoadUsesSnowFloor", Instance);
                Assert.That(snowFloor.GetValue(window.Assignment), Is.True);
                yield return null;
                Draw(window);
                var row = (Rect)typeof(BoardAuthoringWindow).GetField("pendingSketchBiomeRect", Instance).GetValue(window);
                Assert.That(row.width, Is.GreaterThan(0));
                Assert.That(row.height, Is.GreaterThan(0));
                Assert.That(row.yMin, Is.GreaterThanOrEqualTo(0));
                Assert.That(row.yMax, Is.LessThanOrEqualTo(window.position.height));
                reopened.SetRoadBiome(road.EdgeId, "temperate-forest");
                var recovered = JsonUtility.FromJson<BoardAssignmentPanel>(JsonUtility.ToJson(window.Assignment));
                Assert.That(recovered.World.WorldDefinitionId, Is.EqualTo(WorldDefinitionJson.Deserialize(BoardTargetJson(draft)).WorldDefinitionId));
                Assert.That(label.Invoke(recovered, new object[] { road }), Is.EqualTo("Cold zone"));
                Assert.That(snowFloor.GetValue(recovered), Is.True);
                recovered.ClearTarget();
                Assert.That(snowFloor.GetValue(recovered), Is.False);
                Assert.That(label.Invoke(new BoardAssignmentPanel(), new object[] { road }), Is.EqualTo("temperate-forest"));
            }
            finally { window.CloseAfterDecision(BoardDocumentDecision.Discard); }
        }

        /// <summary>The preview chooses a sprite key without changing explicit floor or non-floor content.</summary>
        [TestCase("legacy.floor", true, "ordinary.floor.snow")]
        [TestCase("legacy.floor", false, "legacy.floor")]
        [TestCase("ordinary.floor.sand", true, "ordinary.floor.sand")]
        [TestCase("shovel.diggable", true, "shovel.diggable")]
        public void RoadFloorAppearancePreservesExplicitContent(string contentId, bool snowFloor, string appearanceId)
        {
            Assert.That(OrdinaryBoardContent.FloorAppearanceId(contentId, snowFloor), Is.EqualTo(appearanceId));
            Assert.That(BoardGridView.Preview(contentId), Is.Not.Null);
            Assert.That(BoardGridView.Preview(appearanceId), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator MultiRoadPreviewAndStopPreserveTheOpenSketchAndItsSelection()
        {
            const string cleanupKey = "HB.RouteSketch.MultiRoadStopTest";
            Assembly assembly = typeof(RouteSketch).Assembly;
            Type windowType = assembly.GetType("HallowBlaze.Editor.BoardAuthoring.RouteSketchWindow", true);
            var window = (EditorWindow)ScriptableObject.CreateInstance(windowType);
            window.ShowUtility();
            var draft = (RouteSketch)windowType.GetField("sketch", Instance).GetValue(window);
            string tower = draft.World.GoalNodeId;
            string middle = draft.AddNode(-2, 7);
            string goal = draft.AddNode(0, 8);
            string first = draft.Connect(tower, middle);
            string reverse = draft.Connect(middle, tower);
            string last = draft.Connect(middle, goal);
            draft.SetRoadBiome(first, "cold-zone");
            draft.SetRoadBiome(last, "temperate-forest");
            draft.Rename(tower, "Tower");
            draft.Rename(middle, "Middle");
            draft.Rename(goal, "Goal");
            string assignedSegment = draft.AddSegment(first);
            draft.SetGoal(goal);
            var selection = (System.Collections.Generic.List<string>)windowType.GetField("pathA", Instance).GetValue(window);
            selection.AddRange(new[] { first, reverse, first, last });
            windowType.GetField("originId", Instance).SetValue(window, tower);
            windowType.GetField("nodeId", Instance).SetValue(window, goal);
            windowType.GetField("roadId", Instance).SetValue(window, first);
            windowType.GetField("segmentIndex", Instance).SetValue(window, 1);
            windowType.GetMethod("Changed", Instance).Invoke(window, null);
            string before = (string)windowType.GetField("serializedSketch", Instance).GetValue(window);
            var world = WorldDefinitionJson.Deserialize(BoardTargetJson(draft));
            var catalog = OrdinaryBoardContent.CreateAuthoringCatalog();
            var board = BoardTemplateDocument.ReadTemplate(UnifiedBoardAuthoringTests.Minimal().ToString(), catalog);
            board.Edit(data =>
            {
                var variant = data["variants"][0].DeepClone();
                variant["id"] = "supplies";
                ((JArray)data["variants"]).Add(variant);
            });
            var grid = new BoardGridView();
            grid.ChooseContent(OrdinaryBoardContent.BerryFoodId);
            grid.Activate(board, "supplies", new GridPosition(1, 1));
            Assert.That(store.Save(board, store.NamedBoardPath("Path board")).Succeeded, Is.True);
            var template = BoardTemplateJson.ReadCompatible(board.ToJson(), catalog);
            var binding = new BoardAssignment(world, assignedSegment, template, "supplies");
            var assignment = BoardTemplateDocument.ReadAssignment(binding.ToJson(), world, template);
            Assert.That(store.Save(assignment, store.NamedAssignmentPath("Path board", binding)).Succeeded, Is.True);
            var capture = assembly.GetType("HallowBlaze.Editor.BoardAuthoring.BoardRouteTestSnapshot", true)
                .GetMethod("CaptureSketch", BindingFlags.Static | BindingFlags.NonPublic);
            var launch = typeof(BoardTestPlayLauncher).GetMethod("TryLaunchSketch", BindingFlags.Static | BindingFlags.NonPublic);
            try
            {
                var pathLabel = windowType.GetMethod("PathLabel", Instance);
                Assert.That(pathLabel.Invoke(window, new object[] { selection }),
                    Is.EqualTo("Middle (Cold zone) > Tower (Not selected) > Middle (Cold zone) > Goal (Forest)"));
                Assert.That(() => capture.Invoke(null, new object[] { draft, tower, new[] { first }, null }),
                    Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<InvalidOperationException>());
                const string noLibraryNotice = "No board library selected. Saved assignments are not included.";
                var settings = new BoardTestPlaySettings { Seed = 64, Food = 100, Health = 100 };
                var noLibrarySnapshot = capture.Invoke(null, new object[] { draft, tower, selection.ToArray(), null });
                string previewWithoutLibrary = null;
                Func<string, bool> declineWithoutLibrary = preview =>
                {
                    previewWithoutLibrary = preview;
                    return false;
                };
                Assert.That(launch.Invoke(null, new object[] { noLibrarySnapshot, settings, declineWithoutLibrary, null, null }), Is.False);
                Assert.That(previewWithoutLibrary, Is.Not.Null);
                Assert.That(previewWithoutLibrary, Does.StartWith(noLibraryNotice));
                Assert.That(previewWithoutLibrary, Does.Contain("Boards with saved assignments: 0/6\n"));
                Assert.That(previewWithoutLibrary, Does.Contain("Saved-board supply: none known | Unknown board visits: 6\n"));
                Assert.That(previewWithoutLibrary, Does.Contain("Atlas supply preview: Food - Medium | Medicine - Low | Stones - Low"));
                Assert.That(previewWithoutLibrary, Does.Contain("2/2 | " + assignedSegment + "\nGenerated | "));
                Assert.That(previewWithoutLibrary, Does.Not.Contain("Path board | "));
                Assert.That(BoardAuthoringTestContext.IsRequested || BoardTestPlayLauncher.HasRecovery, Is.False);
                var snapshot = capture.Invoke(null, new object[] { draft, tower, selection.ToArray(), root });
                draft.SetRoadBiome(first, null);
                draft.SetRoadBiome(reverse, "cold-zone");
                Assert.That(pathLabel.Invoke(window, new object[] { selection }),
                    Is.EqualTo("Middle (Not selected) > Tower (Cold zone) > Middle (Not selected) > Goal (Forest)"));
                string previewWithLibrary = null;
                Func<string, bool> decline = preview =>
                {
                    previewWithLibrary = preview;
                    return false;
                };
                Assert.That(launch.Invoke(null, new object[] { snapshot, settings, decline, null, null }), Is.False);
                Assert.That(previewWithLibrary, Is.Not.Null);
                Assert.That(previewWithLibrary, Does.Not.Contain(noLibraryNotice));
                Assert.That(previewWithLibrary, Does.StartWith("Boards with saved assignments: 2/6\n"));
                Assert.That(previewWithLibrary, Does.Contain("Saved-board supply: Food 20 | Health (nominal) 0 | Unknown board visits: 4\n"));
                var lines = previewWithLibrary.Split('\n');
                Assert.That(lines.Where(line => line.StartsWith("Day ", StringComparison.Ordinal)), Is.EqualTo(new[]
                { "Day 1 | " + first, "Day 2 | " + reverse, "Day 3 | " + first, "Day 4 | " + last }));
                Assert.That(lines.Count(line => line == "2/2 | " + assignedSegment), Is.EqualTo(2));
                Assert.That(lines.Count(line => line == "Path board | " + template.Id + "/" + template.Version +
                    " | supplies | ordinary.board.v1/7"), Is.EqualTo(2));
                Assert.That(lines.Count(line => line == "Floor appearance: Snow"), Is.EqualTo(2));
                Assert.That(lines.Count(line => line == "Atlas supply preview: Food - Medium | Medicine - Low | Stones - Low"), Is.EqualTo(4));
                Assert.That(BoardAuthoringTestContext.IsRequested || BoardTestPlayLauncher.HasRecovery, Is.False);

                var menu = EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity", OpenSceneMode.Single);
                EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Additive);
                SceneManager.SetActiveScene(menu);
                Assert.That(launch.Invoke(null, new object[] { snapshot, settings, (Func<string, bool>)(_ => true), null, (Action)(() => { }) }),
                    Is.True, BoardTestPlayLauncher.LastMessage);
                Assert.That(BoardAuthoringTestContext.Active.UsesSnowFloor(first), Is.True);
                Assert.That(BoardAuthoringTestContext.Active.UsesSnowFloor(reverse), Is.False);
                draft.SetRoadBiome(first, "cold-zone");
                draft.SetRoadBiome(reverse, null);
                SessionState.SetString(cleanupKey, new JObject
                {
                    ["root"] = BoardAuthoringTestContext.Active.SaveRoot, ["document"] = before,
                    ["origin"] = tower, ["path"] = new JArray(selection), ["road"] = first, ["node"] = goal, ["library"] = root
                }.ToString());
                yield return new EnterPlayMode();
                yield return null;
                Assert.That(BoardAuthoringTestContext.Active?.IsSketchPath, Is.True);
                BoardTestPlayLauncher.Stop();
                double deadline = EditorApplication.timeSinceStartup + 10;
                while (BoardTestPlayLauncher.HasRecovery && EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert.That(BoardTestPlayLauncher.HasRecovery || BoardAuthoringTestContext.IsRequested || EditorApplication.isPlaying, Is.False);
                AssertRecoveredSelection(cleanupKey);
            }
            finally
            {
                BoardTestPlayLauncher.Stop();
                var cleanup = JObject.Parse(SessionState.GetString(cleanupKey, "{}"));
                var cleanupType = SketchWindowType;
                foreach (var candidate in Resources.FindObjectsOfTypeAll(cleanupType).OfType<EditorWindow>())
                    if (!string.IsNullOrEmpty((string)cleanup["document"]) &&
                        (string)cleanupType.GetField("serializedSketch", Instance).GetValue(candidate) == (string)cleanup["document"])
                    { candidate.DiscardChanges(); candidate.Close(); }
                if (window != null) { window.DiscardChanges(); window.Close(); }
                string launchRoot = (string)cleanup["root"];
                if (Directory.Exists(launchRoot)) Directory.Delete(launchRoot, true);
                string library = (string)cleanup["library"];
                if (Directory.Exists(library)) Directory.Delete(library, true);
                SessionState.EraseString(cleanupKey);
            }
        }

        private static void AssertRecoveredSelection(string key)
        {
            var expected = JObject.Parse(SessionState.GetString(key, ""));
            var type = SketchWindowType;
            var recovered = Resources.FindObjectsOfTypeAll(type).OfType<EditorWindow>().Single(candidate =>
                (string)type.GetField("serializedSketch", Instance).GetValue(candidate) == (string)expected["document"]);
            Assert.That(type.GetField("originId", Instance).GetValue(recovered), Is.EqualTo((string)expected["origin"]));
            Assert.That(type.GetField("pathA", Instance).GetValue(recovered), Is.EqualTo(expected["path"].Values<string>()));
            Assert.That(type.GetField("nodeId", Instance).GetValue(recovered), Is.EqualTo((string)expected["node"]));
            Assert.That(type.GetField("roadId", Instance).GetValue(recovered), Is.EqualTo((string)expected["road"]));
            Assert.That(type.GetField("segmentIndex", Instance).GetValue(recovered), Is.EqualTo(1));
            Assert.That(recovered.hasUnsavedChanges, Is.True);
        }

        [Test]
        public void NodeMarkerHitWinsEvenWhenAnotherCenterIsCloser()
        {
            var nodes = NewDraft().World.Nodes.Take(2).ToArray();
            var type = typeof(RouteSketch).Assembly.GetType("HallowBlaze.Editor.BoardAuthoring.RouteSketchWindow", true);
            var pick = type.GetMethod("PickNode", BindingFlags.Static | BindingFlags.NonPublic);
            Func<WorldNodeDefinition, Vector2> position = node => node == nodes[0] ? Vector2.zero : new Vector2(8f, 4f);
            Vector2 point = new Vector2(2.8f, 4.8f);
            var area = new Rect(0f, 0f, 50f, 50f);
            Assert.That(pick.Invoke(null, new object[] { point, area, nodes, position, false }), Is.SameAs(nodes[1]));
            Assert.That(pick.Invoke(null, new object[] { point, area, nodes, position, true }), Is.SameAs(nodes[0]));

            position = node => node == nodes[0] ? new Vector2(6f, 20f) : new Vector2(-2f, 20f);
            point = new Vector2(1.5f, 20f);
            Assert.That(pick.Invoke(null, new object[] { point, area, nodes, position, true }), Is.SameAs(nodes[0]));
            Assert.That(pick.Invoke(null, new object[] { point, area, nodes, position, false }), Is.SameAs(nodes[0]));
        }

        [Test]
        public void RemovingReverseRoadLeavesForwardPathAndBoardsIntact()
        {
            var draft = NewDraft();
            string tower = draft.World.GoalNodeId;
            string goal = draft.AddNode(0, 7);
            draft.SetGoal(goal);
            string forward = draft.Connect(tower, goal);
            string reverse = draft.Connect(goal, tower);
            string removedBoard = draft.AddSegment(reverse);
            draft.Rename(removedBoard, "Removed board");
            Assert.That(draft.RemoveRoad(reverse), Is.True);
            Assert.That(draft.RemoveRoad(reverse), Is.False);
            Assert.That(draft.World.TryGetSegment(removedBoard, out _, out _), Is.False);
            store.SaveRouteSketch(draft, path);
            var reopened = store.OpenRouteSketch(path);
            var result = reopened.MeasurePath(tower, new[] { forward });
            Assert.That((result.ReachesGoal, result.Roads, result.Boards), Is.EqualTo((true, 1, 1L)));
            Assert.That(reopened.World.TryGetEdge(reverse, out _), Is.False);
            Assert.That(reopened.Validate().IsValid, Is.True);
        }

        [UnityTest]
        public IEnumerator CanvasConnectsAndDragsNodesAndWindowReopensItsOwnDraft()
        {
            Type type = typeof(RouteSketch).Assembly.GetType("HallowBlaze.Editor.BoardAuthoring.RouteSketchWindow", true);
            var window = (EditorWindow)ScriptableObject.CreateInstance(type);
            window.ShowUtility();
            try
            {
                var draft = (RouteSketch)type.GetField("sketch", Instance).GetValue(window);
                string tower = draft.World.GoalNodeId;
                foreach (int width in new[] { 1050, 700 })
                {
                    window.position = new Rect(40, 50, width, 640);
                    yield return null;
                    Draw(window);
                    Rect canvas = (Rect)type.GetField("canvasRect", Instance).GetValue(window);
                    Assert.That(canvas.width, Is.GreaterThan(220f));
                    Assert.That(canvas.xMax + 280f, Is.LessThanOrEqualTo(width));
                    Assert.That(canvas.yMax, Is.LessThan(window.position.height));
                }

                Vector2 anchor = AtlasPoint(window, 0, 4);
                float scale = (float)type.GetField("atlasScale", Instance).GetValue(window);
                window.SendEvent(new Event { type = EventType.ScrollWheel, mousePosition = anchor, delta = new Vector2(0, -2f) });
                Draw(window);
                Assert.That((float)type.GetField("atlasScale", Instance).GetValue(window), Is.GreaterThan(scale));
                Assert.That(Vector2.Distance(AtlasPoint(window, 0, 4), anchor), Is.LessThan(1f));
                window.SendEvent(new Event { type = EventType.ScrollWheel, mousePosition = anchor, delta = new Vector2(0, 30f) });
                Draw(window);
                Assert.That((float)type.GetField("atlasScale", Instance).GetValue(window), Is.EqualTo(scale / 2f).Within(0.01f));
                Vector2 shelter = AtlasPoint(window, 0, 0);
                Vector2 forest = AtlasPoint(window, 0, 1);
                Click(window, (shelter + forest) / 2f + Vector2.right * 7f);
                Assert.That(type.GetField("roadId", Instance).GetValue(window), Is.EqualTo("road.shelter-warm-up"));
                Click(window, shelter);
                Assert.That(type.GetField("roadId", Instance).GetValue(window), Is.Null);
                type.GetMethod("ResetView", Instance).Invoke(window, null);
                Draw(window);

                SetTool(window, "Add");
                Click(window, AtlasPoint(window, -2, 7));
                Draw(window);
                string west = draft.World.Nodes.Single(node => node.AtlasX == -2 && node.AtlasY == 7).NodeId;
                Send(window, EventType.MouseDown, AtlasPoint(window, -2, 7));
                Send(window, EventType.MouseDrag, AtlasPoint(window, -3, 7));
                Send(window, EventType.MouseUp, AtlasPoint(window, -3, 7));
                Assert.That(draft.World.TryGetNode(west, out var moved), Is.True);
                Assert.That((moved.AtlasX, moved.AtlasY), Is.EqualTo((-3, 7)));
                Assert.That(() => draft.MoveNode(west, 0, 6), Throws.ArgumentException);
                Assert.That(() => draft.AddNode(0, 6), Throws.ArgumentException);
                SetTool(window, "Connect");
                Draw(window);
                Click(window, AtlasPoint(window, 0, 6));
                Click(window, AtlasPoint(window, -3, 7));
                string road = draft.World.GetOutgoingEdges(tower).Single().EdgeId;
                Assert.That(draft.World.TryGetEdge(road, out var connected) && connected.ToNodeId == west, Is.True);
                draft.SetGoal(west);
                type.GetMethod("SaveDocument", Instance).Invoke(window, new object[] { path });
                type.GetMethod("CopyPrototype", Instance).Invoke(window, null);
                type.GetMethod("OpenDocument", Instance).Invoke(window, new object[] { path });
                var reopened = (RouteSketch)type.GetField("sketch", Instance).GetValue(window);
                Assert.That(reopened.World.GoalNodeId, Is.EqualTo(west));
                Assert.That(reopened.World.TryGetEdge(road, out var after), Is.True);
                Assert.That(after.Segments[0].SegmentId, Is.EqualTo(connected.Segments[0].SegmentId));
                Assert.That(reopened.Validate().IsValid, Is.True);
                Draw(window);
                LogAssert.NoUnexpectedReceived();
            }
            finally { window.DiscardChanges(); window.Close(); }
        }

        [UnityTest]
        public IEnumerator SavedSketchRoadTraversesExistingSandbox()
        {
            const string cleanupKey = "HB.RouteSketch.SandboxTest";
            var draft = NewDraft();
            string west = draft.AddNode(-2, 7);
            string goal = draft.AddNode(0, 8);
            string entry = draft.Connect(draft.World.GoalNodeId, west);
            string exit = draft.Connect(west, goal);
            draft.SetGoal(goal);
            string removed = draft.AddSegment(exit);
            var oldRevision = WorldDefinitionJson.Deserialize(BoardTargetJson(draft));
            Assert.That(draft.RemoveSegment(exit, 1), Is.True);
            store.SaveRouteSketch(draft, path);
            var reopened = store.OpenRouteSketch(path);
            var edge = reopened.World.Edges.Single(item => item.EdgeId == entry);
            string segment = edge.Segments[0].SegmentId;
            var board = BoardTemplateDocument.ReadTemplate(UnifiedBoardAuthoringTests.Minimal().ToString(), OrdinaryBoardContent.CreateAuthoringCatalog());
            Assert.That(store.Save(board, store.NamedBoardPath("Sandbox board")).Succeeded, Is.True);
            var prototype = WorldDefinitionJson.Deserialize(File.ReadAllText(Prototype));
            var template = BoardTemplateJson.ReadCompatible(board.ToJson(), OrdinaryBoardContent.CreateAuthoringCatalog());
            string worldJson = BoardTargetJson(reopened);
            var targetWorld = WorldDefinitionJson.Deserialize(worldJson);
            Assert.That(targetWorld.WorldDefinitionId, Is.Not.EqualTo(oldRevision.WorldDefinitionId));
            string other = targetWorld.GetOutgoingEdges(west).Single().Segments[0].SegmentId;
            SaveBinding(prototype, prototype.Edges[0].Segments[0].SegmentId);
            SaveBinding(oldRevision, removed);
            SaveBinding(targetWorld, other);
            var window = ScriptableObject.CreateInstance<BoardAuthoringWindow>();
            SessionState.SetString(cleanupKey, new JObject { ["draftRoot"] = root }.ToString());
            try
            {
                var menu = EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity", OpenSceneMode.Single);
                EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Additive);
                SceneManager.SetActiveScene(menu);
                Assert.That(window.TryConfigureRoot(root), Is.True);
                var target = typeof(BoardAuthoringWindow).GetMethod("TryTargetSketch", Instance);
                var discard = (Func<BoardDocumentDecision>)(() => BoardDocumentDecision.Discard);
                var cancel = (Func<BoardDocumentDecision>)(() => BoardDocumentDecision.Cancel);
                Assert.That(target.Invoke(window, new object[] { reopened, segment, discard, null }), Is.True);
                string stale = SaveBinding(targetWorld, segment);
                var selectedEntry = store.ListBoards(targetWorld, OrdinaryBoardContent.CreateAuthoringCatalog(), out _)
                    .Single(item => item.Assignment.SegmentId == segment);
                File.WriteAllText(stale, new BoardAssignment(targetWorld, other, template, "base").ToJson());
                Assert.That(window.TryOpenSaved(selectedEntry, discard), Is.False);
                Assert.That(window.Document, Is.Null);
                Assert.That(window.Assignment.SegmentId, Is.EqualTo(segment));
                File.Delete(stale);
                var existing = store.ListBoards(targetWorld, OrdinaryBoardContent.CreateAuthoringCatalog(), out var diagnostics).Single();
                Assert.That(diagnostics, Is.Empty);
                Assert.That(existing.Assignment.SegmentId, Is.EqualTo(other));
                Assert.That(window.TryOpenSaved(existing, discard), Is.True, window.LastError);
                Assert.That(window.Assignment.SegmentId, Is.EqualTo(segment));
                Assert.That(target.Invoke(window, new object[] { reopened, other, cancel, null }), Is.False);
                Assert.That(window.Assignment.SegmentId, Is.EqualTo(segment));
                Assert.That(window.TrySaveNamed("Sandbox board"), Is.True, window.LastError);
                var settings = new BoardTestPlaySettings { Seed = 64, Food = 100, Health = 100 };
                string duplicate = Path.Combine(root, "duplicate.assignment.json");
                string valid = new BoardAssignment(targetWorld, other, template, "base").ToJson();
                File.WriteAllText(duplicate, valid.Insert(valid.LastIndexOf('}'), ",\"worldDefinitionId\":\"different-world\""));
                Assert.That(BoardTestPlayLauncher.TryLaunchRoute(window, settings, _ => { Assert.Fail("Ambiguous assignment reached preview."); return true; },
                    () => false, () => true, () => Assert.Fail("Ambiguous assignment reached Play Mode.")), Is.False);
                Assert.That(BoardTestPlayLauncher.LastMessage, Does.Contain("duplicate.assignment.json"));
                File.Delete(duplicate);
                Assert.That(BoardTestPlayLauncher.TryLaunchRoute(window, settings, preview =>
                {
                    Assert.That(preview, Does.Contain(entry).And.Contain(segment));
                    return true;
                }, () => false, () => true, () => { }), Is.True, BoardTestPlayLauncher.LastMessage);
                Assert.That(() => target.Invoke(window, new object[] { reopened, other, discard, null }),
                    Throws.TypeOf<TargetInvocationException>().With.InnerException.TypeOf<InvalidOperationException>());
                string launchRoot = BoardAuthoringTestContext.Active.SaveRoot;
                SessionState.SetString(cleanupKey, new JObject
                {
                    ["launchRoot"] = launchRoot, ["draftRoot"] = root, ["from"] = edge.FromNodeId,
                    ["to"] = west, ["segment"] = segment
                }.ToString());
                yield return new EnterPlayMode();
                yield return null;
                yield return null;
                var expected = JObject.Parse(SessionState.GetString(cleanupKey, ""));
                var context = BoardAuthoringTestContext.Active;
                Assert.That(context, Is.Not.Null, "Gameplay did not claim the isolated sketch.");
                Assert.That(context.SaveRoot, Is.EqualTo((string)expected["launchRoot"]));
                var managerType = AppDomain.CurrentDomain.GetAssemblies().Single(assembly => assembly.GetName().Name == "Assembly-CSharp").GetType("GameManager", true);
                var manager = (Component)managerType.GetField("instance", BindingFlags.Public | BindingFlags.Static).GetValue(null);
                Assert.That(manager, Is.Not.Null);
                managerType.GetMethod("HideLevelImage", Instance | BindingFlags.Public).Invoke(manager, null);
                yield return null;
                var runtime = (BoardRuntime)managerType.GetProperty("ActiveBoardRuntime").GetValue(manager);
                Assert.That(runtime, Is.Not.Null, "The isolated scene did not open an active route board.");
                Assert.That(runtime.Request.Address.SegmentId, Is.EqualTo((string)expected["segment"]));
                Assert.That(runtime.RunState.WorldNodeId, Is.EqualTo((string)expected["from"]));
                var presenter = (BoardEventPresenter)managerType.GetProperty("ActiveBoardPresenter", Instance | BindingFlags.Public).GetValue(manager);
                presenter.AnimationsEnabled = false;
                foreach (var direction in Enumerable.Repeat(Direction.East, 7).Concat(Enumerable.Repeat(Direction.North, 7)))
                {
                    var move = presenter.Coordinator.SubmitAsync(new MoveCommand(direction));
                    while (!move.IsCompleted) yield return null;
                    Assert.That(move.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented), move.Result.Diagnostic?.Error?.ToString());
                }
                Assert.That(runtime.RunState.CompletedDayCount, Is.EqualTo(1));
                Assert.That(runtime.RunState.WorldNodeId, Is.EqualTo((string)expected["to"]));
                Assert.That(runtime.RunState.ActiveLeg, Is.Null);
                Assert.That(context.IsDisposed, Is.True);
                double deadline = EditorApplication.timeSinceStartup + 10;
                while (BoardTestPlayLauncher.HasRecovery && EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert.That(BoardTestPlayLauncher.HasRecovery, Is.False, BoardTestPlayLauncher.LastMessage);
                Assert.That(BoardAuthoringTestContext.IsRequested, Is.False);
            }
            finally
            {
                BoardTestPlayLauncher.Stop();
                var cleanup = JObject.Parse(SessionState.GetString(cleanupKey, "{}"));
                foreach (var recovered in Resources.FindObjectsOfTypeAll<BoardAuthoringWindow>())
                    if (recovered != null && string.Equals(Path.GetDirectoryName(recovered.Document?.SourcePath), (string)cleanup["draftRoot"], StringComparison.OrdinalIgnoreCase) &&
                        cleanup["draftRoot"] != null)
                        recovered.CloseAfterDecision(BoardDocumentDecision.Discard);
                foreach (string temporary in new[] { (string)cleanup["launchRoot"], (string)cleanup["draftRoot"] })
                    if (Directory.Exists(temporary)) Directory.Delete(temporary, true);
                SessionState.EraseString(cleanupKey);
            }

            string SaveBinding(WorldDefinition world, string segmentId)
            {
                var assignment = new BoardAssignment(world, segmentId, template, "base");
                var binding = BoardTemplateDocument.ReadAssignment(assignment.ToJson(), world, template);
                string bindingPath = store.NamedAssignmentPath("Sandbox board", assignment);
                Assert.That(store.Save(binding, bindingPath).Succeeded, Is.True);
                return bindingPath;
            }
        }

        private static string BoardTargetJson(RouteSketch draft) =>
            (string)typeof(RouteSketch).GetMethod("ToBoardTargetJson", Instance).Invoke(draft, null);

        private static void Draw(EditorWindow window)
        {
            window.Focus();
            window.SendEvent(new Event { type = EventType.Layout });
            window.SendEvent(new Event { type = EventType.Repaint });
        }

        private static void SetTool(EditorWindow window, string name)
        {
            var tool = window.GetType().GetField("tool", Instance);
            tool.SetValue(window, Enum.Parse(tool.FieldType, name));
        }

        private static Vector2 AtlasPoint(EditorWindow window, int horizontal, int vertical) =>
            (Vector2)window.GetType().GetField("atlasOrigin", Instance).GetValue(window) +
            (float)window.GetType().GetField("atlasScale", Instance).GetValue(window) * new Vector2(horizontal, -vertical);

        private static void Click(EditorWindow window, Vector2 point)
        {
            Send(window, EventType.MouseDown, point);
            Send(window, EventType.MouseUp, point);
        }

        private static void Send(EditorWindow window, EventType type, Vector2 point) =>
            window.SendEvent(new Event { type = type, button = 0, mousePosition = point });
    }
}