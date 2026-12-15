using System;
using System.Collections.Generic;
using System.Linq;
using HallowBlaze.Core.Persistence;
using HallowBlaze.Core.Persistence.Storage;
using HallowBlaze.Core.Session;
using HallowBlaze.Core.State;
using HallowBlaze.Core.World;
using NUnit.Framework;

namespace HallowBlaze.Tests.EditMode
{
    public sealed class WorldMapServiceTests
    {
        [Test]
        public void ResourceHintsAreScopedToKnownRoadsAndDetachedFromTheSource()
        {
            var profile = CreateProfile();
            profile.AdvanceNodeDiscovery(StartNodeId, NodeDiscoveryState.Visited);
            profile.AdvanceNodeDiscovery(EastNodeId, NodeDiscoveryState.Sighted);
            profile.AdvanceNodeDiscovery(WestNodeId, NodeDiscoveryState.Sighted);
            profile.AdvanceEdgeDiscovery(StartEastEdgeId, EdgeDiscoveryState.Sighted);
            var published = new Dictionary<string, string>(StringComparer.Ordinal) { ["food"] = "Medium", ["stones"] = null };
            var queried = new List<string>();
            var service = new WorldMapService(CreateWorld(), CreateSession(profile), new FakeSaveStore(), resourceHints: edge =>
            {
                queried.Add(edge.EdgeId);
                return edge.EdgeId == StartEastEdgeId ? published : null;
            });

            WorldMapEdgeView east = service.GetAtlasSnapshot().Edges.Single();
            Assert.That(queried, Is.EqualTo(new[] { StartEastEdgeId }));
            Assert.That(east.Resources, Is.Empty);
            Assert.That(east.ResourceHints["stones"], Is.Null);
            published["food"] = "High";
            Assert.That(east.ResourceHints["food"], Is.EqualTo("Medium"));
            profile.AdvanceEdgeDiscovery(StartWestEdgeId, EdgeDiscoveryState.Sighted);
            Assert.That(service.GetAtlasSnapshot().Edges.Single(edge => edge.EdgeId == StartWestEdgeId).ResourceHints, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ReplayOfLegacyOrPinnedRouteDoesNotPromisePublishedSupply(bool legacyRandom)
        {
            var profile = CreateProfile();
            profile.AdvanceNodeDiscovery(StartNodeId, NodeDiscoveryState.Visited);
            profile.AdvanceNodeDiscovery(EastNodeId, NodeDiscoveryState.Sighted);
            profile.AdvanceEdgeDiscovery(StartEastEdgeId, EdgeDiscoveryState.Sighted);
            profile.RecordResourceObservation(new RouteResourceObservation("past", "leg.1", StartEastEdgeId, 1, 1,
                true, new Dictionary<string, int> { ["food"] = 2 }));
            var session = new GameSession(profile);
            var config = new RunStateConfiguration(100, 100, 0, StartNodeId);
            var run = legacyRandom ? new RunState("legacy", 7, config, RunState.LegacyRandomAlgorithmId, RunState.LegacyRandomAlgorithmVersion)
                : new RunState("pinned", 7, config);
            if (!legacyRandom)
                run.StartLeg(StartEastEdgeId, StartNodeId, EastNodeId,
                    new[] { new RouteSegmentState("older.segment", "legacy.board.v1", 1) });
            session.ContinueRun(run);
            var service = new WorldMapService(CreateWorld(), session, new FakeSaveStore(),
                resourceHints: _ => new Dictionary<string, string> { ["food"] = "Medium" });
            WorldMapEdgeView edge = service.GetAtlasSnapshot().Edges.Single();
            Assert.That(edge.ResourceHints, Is.Empty);
            Assert.That(edge.Resources.Single().Minimum, Is.EqualTo(2));
        }

        [Test]
        public void ConstructorRequiresDependenciesAndMatchingValidWorld()
        {
            WorldDefinition world = CreateWorld();
            GameSession session = CreateSession();
            FakeSaveStore store = new FakeSaveStore();

            Assert.DoesNotThrow(() => new WorldMapService(world, session, store));
            Assert.Throws<ArgumentNullException>(() => new WorldMapService(null, session, store));
            Assert.Throws<ArgumentNullException>(() => new WorldMapService(world, null, store));
            Assert.Throws<ArgumentNullException>(() => new WorldMapService(world, session, null));

            GameSession wrongWorldSession = CreateSession(
                new ProfileState("profile", "another-world", 1));
            GameSession wrongVersionSession = CreateSession(
                new ProfileState("profile", WorldId, 2));
            Assert.Throws<InvalidOperationException>(
                () => new WorldMapService(world, wrongWorldSession, store));
            Assert.Throws<InvalidOperationException>(
                () => new WorldMapService(world, wrongVersionSession, store));

            ProfileState invalidNodeProfile = CreateProfile();
            invalidNodeProfile.AdvanceNodeDiscovery("node.missing", NodeDiscoveryState.Sighted);
            Assert.Throws<InvalidOperationException>(
                () => new WorldMapService(
                    world,
                    CreateSession(invalidNodeProfile),
                    store));

            ProfileState invalidEdgeProfile = CreateProfile();
            invalidEdgeProfile.AdvanceEdgeDiscovery("road.missing", EdgeDiscoveryState.Sighted);
            Assert.Throws<InvalidOperationException>(
                () => new WorldMapService(
                    world,
                    CreateSession(invalidEdgeProfile),
                    store));

            WorldDefinition unresolvedWorld = new WorldDefinition(
                WorldId,
                WorldVersion,
                StartNodeId,
                GoalNodeId,
                CreateNodes(),
                new[]
                {
                    new WorldEdgeDefinition(
                        "road.invalid",
                        StartNodeId,
                        "node.missing",
                        "north",
                        "clue.invalid")
                });
            Assert.Throws<InvalidOperationException>(
                () => new WorldMapService(unresolvedWorld, session, store));
        }

        [Test]
        public void AtlasSnapshotHonorsKnowledgeLevelsAndHidesUnknownTopology()
        {
            ProfileState profile = CreateProfile();
            profile.AdvanceNodeDiscovery(StartNodeId, NodeDiscoveryState.Rumored);
            profile.AdvanceNodeDiscovery(WestNodeId, NodeDiscoveryState.Sighted);
            profile.AdvanceNodeDiscovery(EastNodeId, NodeDiscoveryState.Visited);
            profile.AdvanceEdgeDiscovery(StartEastEdgeId, EdgeDiscoveryState.Sighted);
            profile.AdvanceEdgeDiscovery(StartWestEdgeId, EdgeDiscoveryState.Sighted);
            profile.AdvanceEdgeDiscovery(WestGoalEdgeId, EdgeDiscoveryState.Traversed);
            WorldMapService service = CreateService(profile);

            WorldMapSnapshot snapshot = service.GetAtlasSnapshot();

            Assert.That(
                snapshot.Nodes.Select(node => node.NodeId),
                Is.EqualTo(new[] { EastNodeId, StartNodeId, WestNodeId }));
            Assert.That(
                snapshot.Edges.Select(edge => edge.EdgeId),
                Is.EqualTo(new[] { StartEastEdgeId, StartWestEdgeId }));
            Assert.That(snapshot.Nodes.Any(node => node.NodeId == GoalNodeId), Is.False);
            Assert.That(snapshot.Edges.Any(edge => edge.EdgeId == WestGoalEdgeId), Is.False);

            WorldMapNodeView rumored = GetNode(snapshot, StartNodeId);
            Assert.That(rumored.DiscoveryState, Is.EqualTo(NodeDiscoveryState.Rumored));
            Assert.That(rumored.AtlasX, Is.Null);
            Assert.That(rumored.AtlasY, Is.Null);
            Assert.That(rumored.DistanceLayer, Is.Null);
            Assert.That(rumored.PlaceKind, Is.Null);
            Assert.That(rumored.BiomeFamily, Is.Null);

            WorldMapNodeView sighted = GetNode(snapshot, WestNodeId);
            Assert.That(sighted.DiscoveryState, Is.EqualTo(NodeDiscoveryState.Sighted));
            Assert.That(sighted.AtlasX, Is.EqualTo(-1));
            Assert.That(sighted.AtlasY, Is.EqualTo(1));
            Assert.That(sighted.DistanceLayer, Is.EqualTo(1));
            Assert.That(sighted.PlaceKind, Is.Null);
            Assert.That(sighted.BiomeFamily, Is.Null);

            WorldMapNodeView visited = GetNode(snapshot, EastNodeId);
            Assert.That(visited.DiscoveryState, Is.EqualTo(NodeDiscoveryState.Visited));
            Assert.That(visited.PlaceKind, Is.EqualTo("creek"));
            Assert.That(visited.BiomeFamily, Is.EqualTo("wet-forest"));

            Assert.Throws<NotSupportedException>(
                () => ((IList<WorldMapNodeView>)snapshot.Nodes).Clear());
            Assert.Throws<NotSupportedException>(
                () => ((IList<WorldMapEdgeView>)snapshot.Edges).Clear());

            profile.AdvanceNodeDiscovery(GoalNodeId, NodeDiscoveryState.Visited);
            Assert.That(snapshot.Nodes, Has.Count.EqualTo(3));
            Assert.That(service.GetAtlasSnapshot().Nodes, Has.Count.EqualTo(4));
        }

        [Test]
        public void LegalExitsAreUnambiguousAndDoNotMutateDiscovery()
        {
            ProfileState profile = CreateProfile();
            FakeSaveStore store = new FakeSaveStore();
            WorldMapService service = CreateService(profile, store);

            WorldMapExitQueryResult result = service.GetLegalExits();

            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.ErrorMessage, Is.Null);
            Assert.That(
                result.Exits.Select(exit => exit.EdgeId),
                Is.EqualTo(new[] { StartEastEdgeId, StartWestEdgeId }));
            Assert.That(result.Exits.Select(exit => exit.EdgeId), Is.Unique);
            Assert.That(result.Exits[0].WorldDirection, Is.EqualTo("northeast"));
            Assert.That(result.Exits[0].ClueKey, Is.EqualTo("clue.running-water"));
            Assert.Throws<NotSupportedException>(
                () => ((IList<WorldMapExitOption>)result.Exits).Clear());
            Assert.That(profile.NodeDiscoveries, Is.Empty);
            Assert.That(profile.EdgeDiscoveries, Is.Empty);
            Assert.That(store.SaveProfileCallCount, Is.Zero);
        }

        [Test]
        public void EnterCurrentNodeSavesAndPublishesOnceWithoutChangingRun()
        {
            ProfileState profile = CreateProfile();
            profile.AdvanceNodeDiscovery(StartNodeId, NodeDiscoveryState.Rumored);
            FakeSaveStore store = new FakeSaveStore();
            GameSession session = CreateSession(profile);
            WorldMapService service = new WorldMapService(CreateWorld(), session, store);
            List<WorldDiscoveryEvent> events = Subscribe(service);
            RunState run = session.GetCurrentRun();
            string originalNodeId = run.WorldNodeId;
            int originalDay = run.CurrentDay;
            string[] originalRoute = run.Route.ToArray();

            WorldMapCommandResult first = service.EnterCurrentNode();
            WorldMapCommandResult second = service.EnterCurrentNode();

            Assert.That(first.Status, Is.EqualTo(WorldMapCommandStatus.Applied));
            Assert.That(first.IsSuccess, Is.True);
            Assert.That(second.Status, Is.EqualTo(WorldMapCommandStatus.NoChange));
            Assert.That(profile.GetNodeDiscoveryState(StartNodeId), Is.EqualTo(NodeDiscoveryState.Visited));
            Assert.That(store.SaveProfileCallCount, Is.EqualTo(1));
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0], Is.SameAs(first.DiscoveryEvent));
            Assert.That(events[0].Operation, Is.EqualTo(WorldDiscoveryOperation.EnteredNode));
            Assert.That(events[0].OperationId, Is.EqualTo(StartNodeId));
            Assert.That(events[0].Changes, Has.Count.EqualTo(1));
            Assert.That(events[0].Changes[0].NodeId, Is.EqualTo(StartNodeId));
            Assert.That(events[0].Changes[0].NodeState, Is.EqualTo(NodeDiscoveryState.Visited));
            AssertRunUnchanged(run, originalNodeId, originalDay, originalRoute);
        }

        [Test]
        public void ObserveCurrentExitsAggregatesChangesAndIsIdempotent()
        {
            ProfileState profile = CreateProfile();
            profile.AdvanceNodeDiscovery(StartNodeId, NodeDiscoveryState.Visited);
            FakeSaveStore store = new FakeSaveStore();
            GameSession session = CreateSession(profile);
            WorldMapService service = new WorldMapService(CreateWorld(), session, store);
            List<WorldDiscoveryEvent> events = Subscribe(service);
            RunState run = session.GetCurrentRun();

            WorldMapCommandResult first = service.ObserveCurrentExits();
            WorldMapCommandResult second = service.ObserveCurrentExits();

            Assert.That(first.Status, Is.EqualTo(WorldMapCommandStatus.Applied));
            Assert.That(second.Status, Is.EqualTo(WorldMapCommandStatus.NoChange));
            Assert.That(profile.GetEdgeDiscoveryState(StartEastEdgeId), Is.EqualTo(EdgeDiscoveryState.Sighted));
            Assert.That(profile.GetEdgeDiscoveryState(StartWestEdgeId), Is.EqualTo(EdgeDiscoveryState.Sighted));
            Assert.That(profile.GetNodeDiscoveryState(EastNodeId), Is.EqualTo(NodeDiscoveryState.Sighted));
            Assert.That(profile.GetNodeDiscoveryState(WestNodeId), Is.EqualTo(NodeDiscoveryState.Sighted));
            Assert.That(store.SaveProfileCallCount, Is.EqualTo(1));
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0].Operation, Is.EqualTo(WorldDiscoveryOperation.ObservedExits));
            Assert.That(events[0].Changes, Has.Count.EqualTo(4));
            Assert.That(events[0].Changes.Count(change => change.EdgeId != null), Is.EqualTo(2));
            Assert.That(events[0].Changes.Count(change => change.NodeId != null), Is.EqualTo(2));
            Assert.That(service.GetAtlasSnapshot().Edges, Has.Count.EqualTo(2));
            AssertRunUnchanged(run, StartNodeId, 0, Array.Empty<string>());
        }

        [Test]
        public void CompleteTraversalRequiresCurrentOutgoingEdgeAndDoesNotMoveRun()
        {
            ProfileState profile = CreateProfile();
            profile.AdvanceEdgeDiscovery(StartEastEdgeId, EdgeDiscoveryState.Sighted);
            FakeSaveStore store = new FakeSaveStore();
            GameSession session = CreateSession(profile);
            WorldMapService service = new WorldMapService(CreateWorld(), session, store);
            List<WorldDiscoveryEvent> events = Subscribe(service);
            RunState run = session.GetCurrentRun();

            WorldMapCommandResult unknown = service.CompleteTraversal("road.missing");
            WorldMapCommandResult illegal = service.CompleteTraversal(WestGoalEdgeId);
            WorldMapCommandResult first = service.CompleteTraversal(StartEastEdgeId);
            WorldMapCommandResult second = service.CompleteTraversal(StartEastEdgeId);

            Assert.That(unknown.Status, Is.EqualTo(WorldMapCommandStatus.Rejected));
            Assert.That(illegal.Status, Is.EqualTo(WorldMapCommandStatus.Rejected));
            Assert.That(first.Status, Is.EqualTo(WorldMapCommandStatus.Applied));
            Assert.That(second.Status, Is.EqualTo(WorldMapCommandStatus.NoChange));
            Assert.That(profile.GetEdgeDiscoveryState(StartEastEdgeId), Is.EqualTo(EdgeDiscoveryState.Traversed));
            Assert.That(profile.GetEdgeDiscoveryState(WestGoalEdgeId), Is.EqualTo(EdgeDiscoveryState.Unknown));
            Assert.That(store.SaveProfileCallCount, Is.EqualTo(1));
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0].Operation, Is.EqualTo(WorldDiscoveryOperation.TraversedEdge));
            Assert.That(events[0].OperationId, Is.EqualTo(StartEastEdgeId));
            Assert.That(events[0].Changes, Has.Count.EqualTo(1));
            Assert.That(events[0].Changes[0].EdgeState, Is.EqualTo(EdgeDiscoveryState.Traversed));
            AssertRunUnchanged(run, StartNodeId, 0, Array.Empty<string>());
        }

        [Test]
        public void PersistenceFailureRequiresIdenticalRetryAndPublishesAfterSave()
        {
            ProfileState profile = CreateProfile();
            FakeSaveStore store = new FakeSaveStore { FailProfileSave = true };
            WorldMapService service = CreateService(profile, store);
            List<WorldDiscoveryEvent> events = Subscribe(service);

            WorldMapCommandResult failed = service.EnterCurrentNode();
            WorldMapCommandResult blocked = service.ObserveCurrentExits();

            Assert.That(failed.Status, Is.EqualTo(WorldMapCommandStatus.PersistenceFailed));
            Assert.That(failed.PersistenceResultType, Is.EqualTo(SaveStoreResultType.IoError));
            Assert.That(failed.ErrorMessage, Is.EqualTo("Profile save failed."));
            Assert.That(blocked.Status, Is.EqualTo(WorldMapCommandStatus.Rejected));
            Assert.That(profile.GetNodeDiscoveryState(StartNodeId), Is.EqualTo(NodeDiscoveryState.Visited));
            Assert.That(profile.EdgeDiscoveries, Is.Empty);
            Assert.That(store.SaveProfileCallCount, Is.EqualTo(1));
            Assert.That(events, Is.Empty);

            store.FailProfileSave = false;
            WorldMapCommandResult retry = service.EnterCurrentNode();
            WorldMapCommandResult repeated = service.EnterCurrentNode();

            Assert.That(retry.Status, Is.EqualTo(WorldMapCommandStatus.Applied));
            Assert.That(repeated.Status, Is.EqualTo(WorldMapCommandStatus.NoChange));
            Assert.That(store.SaveProfileCallCount, Is.EqualTo(2));
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0], Is.SameAs(retry.DiscoveryEvent));
        }

        /// <summary>Recovery retries the original pending discovery before another operation without advancing the run.</summary>
        [Test]
        public void PendingDiscoveryRecoveryPublishesOnceAndUnblocksOtherOperations()
        {
            ProfileState profile = CreateProfile();
            GameSession session = CreateSession(profile);
            FakeSaveStore store = new FakeSaveStore { FailProfileSave = true };
            WorldMapService service = new WorldMapService(CreateWorld(), session, store);
            List<WorldDiscoveryEvent> events = Subscribe(service);

            Assert.That(service.RetryPendingDiscovery().Status, Is.EqualTo(WorldMapCommandStatus.NoChange));
            Assert.That(store.SaveProfileCallCount, Is.Zero);
            Assert.That(service.ObserveCurrentExits().Status, Is.EqualTo(WorldMapCommandStatus.PersistenceFailed));
            Assert.That(service.EnterCurrentNode().Status, Is.EqualTo(WorldMapCommandStatus.Rejected));
            Assert.That(service.RetryPendingDiscovery().Status, Is.EqualTo(WorldMapCommandStatus.PersistenceFailed));
            Assert.That(events, Is.Empty);

            store.FailProfileSave = false;
            WorldMapCommandResult recovered = service.RetryPendingDiscovery();
            Assert.That(recovered.Status, Is.EqualTo(WorldMapCommandStatus.Applied));
            Assert.That(recovered.DiscoveryEvent.Operation, Is.EqualTo(WorldDiscoveryOperation.ObservedExits));
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0], Is.SameAs(recovered.DiscoveryEvent));
            Assert.That(service.RetryPendingDiscovery().Status, Is.EqualTo(WorldMapCommandStatus.NoChange));
            Assert.That(store.SaveProfileCallCount, Is.EqualTo(3));
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(service.EnterCurrentNode().Status, Is.EqualTo(WorldMapCommandStatus.Applied));
            AssertRunUnchanged(session.ActiveRun, StartNodeId, 0, Array.Empty<string>());
        }

        [Test]
        public void DiscoveriesRemainAvailableAcrossRunsWithoutDuplicateSave()
        {
            ProfileState profile = CreateProfile();
            FakeSaveStore firstStore = new FakeSaveStore();
            GameSession firstSession = CreateSession(profile, "run-first");
            WorldMapService firstService = new WorldMapService(CreateWorld(), firstSession, firstStore);

            Assert.That(firstService.EnterCurrentNode().Status, Is.EqualTo(WorldMapCommandStatus.Applied));
            Assert.That(firstService.ObserveCurrentExits().Status, Is.EqualTo(WorldMapCommandStatus.Applied));
            firstSession.AbandonRun();

            FakeSaveStore secondStore = new FakeSaveStore();
            GameSession secondSession = CreateSession(profile, "run-second");
            WorldMapService secondService = new WorldMapService(CreateWorld(), secondSession, secondStore);
            List<WorldDiscoveryEvent> secondRunEvents = Subscribe(secondService);

            Assert.That(secondService.EnterCurrentNode().Status, Is.EqualTo(WorldMapCommandStatus.NoChange));
            Assert.That(secondService.ObserveCurrentExits().Status, Is.EqualTo(WorldMapCommandStatus.NoChange));
            Assert.That(secondService.GetAtlasSnapshot().Nodes, Has.Count.EqualTo(3));
            Assert.That(secondService.GetAtlasSnapshot().Edges, Has.Count.EqualTo(2));
            Assert.That(secondStore.SaveProfileCallCount, Is.Zero);
            Assert.That(secondRunEvents, Is.Empty);
        }

        [Test]
        public void MissingOrUnknownRunPositionReturnsControlledRejection()
        {
            ProfileState profile = CreateProfile();
            FakeSaveStore store = new FakeSaveStore();
            GameSession session = new GameSession(profile);
            WorldMapService service = new WorldMapService(CreateWorld(), session, store);

            Assert.That(service.GetLegalExits().IsSuccess, Is.False);
            Assert.That(service.EnterCurrentNode().Status, Is.EqualTo(WorldMapCommandStatus.Rejected));
            Assert.That(service.ObserveCurrentExits().Status, Is.EqualTo(WorldMapCommandStatus.Rejected));
            Assert.That(service.CompleteTraversal(StartEastEdgeId).Status, Is.EqualTo(WorldMapCommandStatus.Rejected));

            session.StartNewRun(
                "run-missing-node",
                7,
                new RunStateConfiguration(100, 80, 0, "node.missing"));

            Assert.That(service.GetLegalExits().IsSuccess, Is.False);
            Assert.That(service.EnterCurrentNode().Status, Is.EqualTo(WorldMapCommandStatus.Rejected));
            Assert.That(service.ObserveCurrentExits().Status, Is.EqualTo(WorldMapCommandStatus.Rejected));
            Assert.That(service.CompleteTraversal(StartEastEdgeId).Status, Is.EqualTo(WorldMapCommandStatus.Rejected));
            Assert.That(profile.NodeDiscoveries, Is.Empty);
            Assert.That(profile.EdgeDiscoveries, Is.Empty);
            Assert.That(store.SaveProfileCallCount, Is.Zero);
        }

        [TestCase(StartEastEdgeId, EastNodeId)]
        [TestCase(StartWestEdgeId, WestNodeId)]
        public void ChooseRouteCommitsOneLegalEdgeAndPublishesAfterRunSave(
            string edgeId,
            string destinationNodeId)
        {
            ProfileState profile = CreateProfile();
            FakeSaveStore store = new FakeSaveStore();
            GameSession session = CreateSession(profile);
            WorldMapService service = new WorldMapService(CreateWorld(), session, store);
            List<RouteChosenEvent> events = new List<RouteChosenEvent>();
            service.OnRouteChosen += routeEvent => events.Add(routeEvent);
            RunState run = session.GetCurrentRun();
            run.EquipTool(0, new ToolSlotState("tool.axe", 3));

            WorldMapCommandResult begin = service.BeginRouteChoice();
            WorldMapExitQueryResult choices = service.GetRouteChoices();
            RouteChoiceCommandResult chosen = service.ChooseRoute(edgeId);
            RouteChoiceCommandResult repeated = service.ChooseRoute(edgeId);

            Assert.That(begin.IsSuccess, Is.True);
            Assert.That(service.ChoiceState, Is.EqualTo(RouteChoiceState.Committed));
            Assert.That(choices.IsSuccess, Is.True);
            Assert.That(choices.Exits.Select(exit => exit.EdgeId),
                Is.EqualTo(new[] { StartEastEdgeId, StartWestEdgeId }));
            Assert.That(chosen.Status, Is.EqualTo(RouteChoiceCommandStatus.Applied));
            Assert.That(repeated.Status, Is.EqualTo(RouteChoiceCommandStatus.NoChange));
            Assert.That(repeated.RouteEvent, Is.SameAs(chosen.RouteEvent));
            Assert.That(run.CurrentDay, Is.EqualTo(1));
            Assert.That(run.WorldNodeId, Is.EqualTo(StartNodeId));
            Assert.That(run.ActiveLeg.ToNodeId, Is.EqualTo(destinationNodeId));
            Assert.That(run.ActiveLeg.IntroState, Is.EqualTo(DayIntroState.Pending));
            Assert.That(run.Route, Is.Empty);
            Assert.That(run.CompletedDayCount, Is.Zero);
            Assert.That(run.Satiety, Is.EqualTo(80));
            Assert.That(run.ToolSlots[0].RemainingUses, Is.EqualTo(3));
            Assert.That(profile.GetEdgeDiscoveryState(edgeId),
                Is.EqualTo(EdgeDiscoveryState.Sighted));
            Assert.That(store.SaveProfileCallCount, Is.EqualTo(1));
            Assert.That(store.SaveRunCallCount, Is.EqualTo(1));
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0], Is.SameAs(chosen.RouteEvent));
            Assert.That(events[0].FromNodeId, Is.EqualTo(StartNodeId));
            Assert.That(events[0].ToNodeId, Is.EqualTo(destinationNodeId));
            Assert.That(events[0].CurrentDay, Is.EqualTo(1));
        }

        [Test]
        public void ChooseRouteRejectsMissingUnknownIllegalAndStaleChoicesWithoutMutation()
        {
            ProfileState profile = CreateProfile();
            FakeSaveStore store = new FakeSaveStore();
            GameSession session = CreateSession(profile);
            WorldMapService service = new WorldMapService(CreateWorld(), session, store);
            RunState run = session.GetCurrentRun();

            Assert.That(service.ChooseRoute(StartEastEdgeId).Status,
                Is.EqualTo(RouteChoiceCommandStatus.Rejected));
            Assert.That(service.BeginRouteChoice().IsSuccess, Is.True);
            Assert.That(service.ChooseRoute("road.missing").Status,
                Is.EqualTo(RouteChoiceCommandStatus.Rejected));
            Assert.That(service.ChooseRoute(WestGoalEdgeId).Status,
                Is.EqualTo(RouteChoiceCommandStatus.Rejected));
            AssertRunUnchanged(run, StartNodeId, 0, Array.Empty<string>());
            Assert.That(profile.GetEdgeDiscoveryState(StartEastEdgeId),
                Is.EqualTo(EdgeDiscoveryState.Sighted));
            Assert.That(store.SaveRunCallCount, Is.Zero);

            session.AdvanceToWorldNode(WestNodeId);
            RouteChoiceCommandResult stale = service.ChooseRoute(StartWestEdgeId);

            Assert.That(stale.Status, Is.EqualTo(RouteChoiceCommandStatus.Rejected));
            Assert.That(run.CurrentDay, Is.EqualTo(1));
            Assert.That(run.WorldNodeId, Is.EqualTo(WestNodeId));
            Assert.That(run.Route, Is.EqualTo(new[] { WestNodeId }));
            Assert.That(profile.GetEdgeDiscoveryState(StartWestEdgeId),
                Is.EqualTo(EdgeDiscoveryState.Sighted));
            Assert.That(store.SaveRunCallCount, Is.Zero);
        }

        [Test]
        public void ArrivalProfileSaveFailureRetriesWithoutCompletingRunTwice()
        {
            ProfileState profile = CreateProfile();
            FakeSaveStore store = new FakeSaveStore();
            GameSession session = CreateSession(profile);
            WorldMapService service = new WorldMapService(CreateWorld(), session, store);
            RunState run = session.GetCurrentRun();
            Assert.That(service.BeginRouteChoice().IsSuccess, Is.True);
            Assert.That(service.ChooseRoute(StartEastEdgeId).IsSuccess, Is.True);
            RouteTravelService travel = new RouteTravelService(session, CreateWorld(), store);
            travel.ConsumeIntro(out _);
            BoardRequest request = BoardRequest.CreateFromRun(run, CreateWorld());
            Assert.That(run.TryObserveRouteResources(run.ActiveLeg.LegId, run.ActiveLeg.CurrentSegment.SegmentId,
                new Dictionary<string, int> { ["food"] = 10 }), Is.True);
            Assert.That(travel.TryCompleteSegment(request, out SaveStoreResult checkpoint, out bool arrived), Is.True);
            Assert.That(checkpoint.IsSuccess && arrived, Is.True);
            Assert.That(profile.ResourceObservations, Is.Empty);
            store.FailProfileSave = true;

            WorldMapCommandResult failed = service.ReconcileCompletedTravel();

            Assert.That(failed.Status, Is.EqualTo(WorldMapCommandStatus.PersistenceFailed));
            Assert.That(failed.DiscoveryEvent, Is.Null);
            AssertRunUnchanged(run, EastNodeId, 1, new[] { EastNodeId });
            Assert.That(service.BeginRouteChoice().IsSuccess, Is.False);
            Assert.That(travel.TryCompleteSegment(request, out _, out _), Is.False);

            store.FailProfileSave = false;
            WorldMapCommandResult retry = service.ReconcileCompletedTravel();

            Assert.That(retry.Status, Is.EqualTo(WorldMapCommandStatus.Applied));
            Assert.That(retry.DiscoveryEvent.ResourceObservations.Single().Counts["food"], Is.EqualTo(10));
            Assert.That(run.CurrentDay, Is.EqualTo(1));
            Assert.That(run.WorldNodeId, Is.EqualTo(EastNodeId));
            Assert.That(run.Route, Is.EqualTo(new[] { EastNodeId }));
            Assert.That(profile.GetNodeDiscoveryState(EastNodeId), Is.EqualTo(NodeDiscoveryState.Visited));
            Assert.That(profile.GetEdgeDiscoveryState(StartEastEdgeId), Is.EqualTo(EdgeDiscoveryState.Traversed));
            Assert.That(store.SaveRunCallCount, Is.EqualTo(3));
            Assert.That(service.ReconcileCompletedTravel().Status, Is.EqualTo(WorldMapCommandStatus.NoChange));
            Assert.That(profile.ResourceObservations.Single().Counts["food"], Is.EqualTo(10));
        }

        [Test]
        public void RunSaveFailureRetriesCheckpointWithoutMutatingRunTwice()
        {
            ProfileState profile = CreateProfile();
            FakeSaveStore store = new FakeSaveStore { FailRunSave = true };
            GameSession session = CreateSession(profile);
            WorldMapService service = new WorldMapService(CreateWorld(), session, store);
            List<RouteChosenEvent> events = new List<RouteChosenEvent>();
            service.OnRouteChosen += routeEvent => events.Add(routeEvent);
            Assert.That(service.BeginRouteChoice().IsSuccess, Is.True);

            RouteChoiceCommandResult failed = service.ChooseRoute(StartEastEdgeId);
            RouteChoiceCommandResult blocked = service.ChooseRoute(StartWestEdgeId);

            Assert.That(failed.Status, Is.EqualTo(RouteChoiceCommandStatus.PersistenceFailed));
            Assert.That(failed.PersistenceTarget, Is.EqualTo(RouteChoicePersistenceTarget.Run));
            Assert.That(service.ChoiceState, Is.EqualTo(RouteChoiceState.RunSavePending));
            Assert.That(blocked.Status, Is.EqualTo(RouteChoiceCommandStatus.Rejected));
            Assert.That(session.ActiveRun.CurrentDay, Is.Zero);
            Assert.That(session.ActiveRun.ActiveLeg, Is.Null);
            Assert.That(session.ActiveRun.Route, Is.Empty);
            Assert.That(events, Is.Empty);

            store.FailRunSave = false;
            RouteChoiceCommandResult retry = service.ChooseRoute(StartEastEdgeId);

            Assert.That(retry.Status, Is.EqualTo(RouteChoiceCommandStatus.Applied));
            Assert.That(session.ActiveRun.CurrentDay, Is.EqualTo(1));
            Assert.That(session.ActiveRun.ActiveLeg.LegId, Is.EqualTo("leg.1"));
            Assert.That(session.ActiveRun.Route, Is.Empty);
            Assert.That(store.SaveProfileCallCount, Is.EqualTo(1));
            Assert.That(store.SaveRunCallCount, Is.EqualTo(2));
            Assert.That(events, Has.Count.EqualTo(1));
        }

        [Test]
        public void ANewBoardExitMustBeginAnotherChoiceAndCanReachTheNextNode()
        {
            ProfileState profile = CreateProfile();
            FakeSaveStore store = new FakeSaveStore();
            GameSession session = CreateSession(profile);
            WorldMapService service = new WorldMapService(CreateWorld(), session, store);

            Assert.That(service.BeginRouteChoice().IsSuccess, Is.True);
            Assert.That(service.ChooseRoute(StartWestEdgeId).IsSuccess, Is.True);
            Assert.That(service.ChooseRoute(WestGoalEdgeId).Status,
                Is.EqualTo(RouteChoiceCommandStatus.Rejected));
            Assert.That(service.BeginRouteChoice().IsSuccess, Is.False);
            CompleteTravel(session, store, service);
            Assert.That(service.BeginRouteChoice().IsSuccess, Is.True);
            Assert.That(service.GetRouteChoices().Exits.Select(exit => exit.EdgeId),
                Is.EqualTo(new[] { WestGoalEdgeId }));
            Assert.That(service.ChooseRoute(WestGoalEdgeId).IsSuccess, Is.True);
            CompleteTravel(session, store, service);

            Assert.That(session.ActiveRun.CurrentDay, Is.EqualTo(2));
            Assert.That(session.ActiveRun.WorldNodeId, Is.EqualTo(GoalNodeId));
            Assert.That(session.ActiveRun.Route, Is.EqualTo(new[] { WestNodeId, GoalNodeId }));
            Assert.That(profile.GetEdgeDiscoveryState(StartWestEdgeId),
                Is.EqualTo(EdgeDiscoveryState.Traversed));
            Assert.That(profile.GetEdgeDiscoveryState(WestGoalEdgeId),
                Is.EqualTo(EdgeDiscoveryState.Traversed));
            Assert.That(store.SaveRunCallCount, Is.EqualTo(6));
        }

        [Test]
        public void SavedRouteCheckpointRestoresChosenNodeDayAndRouteAfterCrash()
        {
            ProfileState profile = CreateProfile();
            FakeSaveStore store = new FakeSaveStore();
            GameSession session = CreateSession(profile);
            WorldMapService service = new WorldMapService(CreateWorld(), session, store);
            Assert.That(service.BeginRouteChoice().IsSuccess, Is.True);
            Assert.That(service.ChooseRoute(StartEastEdgeId).IsSuccess, Is.True);

            GameSession restoredSession = new GameSession(profile);
            restoredSession.ContinueRun(store.LoadRun().Data);
            WorldMapService restoredService = new WorldMapService(
                CreateWorld(),
                restoredSession,
                store);

            Assert.That(restoredSession.ActiveRun.CurrentDay, Is.EqualTo(1));
            Assert.That(restoredSession.ActiveRun.WorldNodeId, Is.EqualTo(StartNodeId));
            Assert.That(restoredSession.ActiveRun.ActiveLeg.EdgeId, Is.EqualTo(StartEastEdgeId));
            Assert.That(restoredSession.ActiveRun.ActiveLeg.IntroState, Is.EqualTo(DayIntroState.Pending));
            Assert.That(restoredSession.ActiveRun.Route, Is.Empty);
            Assert.That(restoredService.GetLegalExits().IsSuccess, Is.False);
            Assert.That(profile.GetEdgeDiscoveryState(StartEastEdgeId),
                Is.EqualTo(EdgeDiscoveryState.Sighted));
        }

        private static void CompleteTravel(GameSession session, FakeSaveStore store, WorldMapService map)
        {
            RouteTravelService travel = new RouteTravelService(session, CreateWorld(), store);
            Assert.That(travel.ConsumeIntro(out _).IsSuccess, Is.True);
            BoardRequest request = BoardRequest.CreateFromRun(session.ActiveRun, CreateWorld());
            Assert.That(travel.TryCompleteSegment(request, out SaveStoreResult checkpoint, out bool arrived), Is.True);
            Assert.That(checkpoint.IsSuccess && arrived, Is.True);
            Assert.That(map.ReconcileCompletedTravel().IsSuccess, Is.True);
        }

        [Test]
        public void ArrivalCrashRecoversDiscoveryFromCompletedHistoryWithoutAnotherRunSave()
        {
            FakeSaveStore store = new FakeSaveStore();
            GameSession session = CreateSession();
            WorldMapService map = new WorldMapService(CreateWorld(), session, store);
            map.BeginRouteChoice();
            map.ChooseRoute(StartEastEdgeId);
            string previousProfile = PersistenceJsonSerializer.SerializeProfile(session.Profile);
            map.Travel.ConsumeIntro(out _);
            BoardRequest request = BoardRequest.CreateFromRun(session.ActiveRun, CreateWorld());
            Assert.That(map.Travel.TryCompleteSegment(request, out var checkpoint, out bool arrived), Is.True);
            Assert.That(checkpoint.IsSuccess && arrived, Is.True);
            int saves = store.SaveRunCallCount;
            GameSession recovered = new GameSession(PersistenceJsonSerializer.DeserializeProfile(previousProfile));
            recovered.ContinueRun(store.LoadRun().Data);
            WorldMapService recoveredMap = new WorldMapService(CreateWorld(), recovered, store);
            Assert.That(recoveredMap.ReconcileCompletedTravel().IsSuccess, Is.True);
            Assert.That(recoveredMap.BeginRouteChoice().IsSuccess, Is.True);
            Assert.That(recovered.ActiveRun.WorldNodeId, Is.EqualTo(EastNodeId));
            Assert.That(recovered.ActiveRun.CompletedDayCount, Is.EqualTo(1));
            Assert.That(recovered.ActiveRun.TravelHistory, Has.Count.EqualTo(1));
            Assert.That(recovered.Profile.GetNodeDiscoveryState(EastNodeId), Is.EqualTo(NodeDiscoveryState.Visited));
            Assert.That(recovered.Profile.GetEdgeDiscoveryState(StartEastEdgeId), Is.EqualTo(EdgeDiscoveryState.Traversed));
            Assert.That(store.SaveRunCallCount, Is.EqualTo(saves));
            int profileSaves = store.SaveProfileCallCount;
            Assert.That(recoveredMap.ReconcileCompletedTravel().Status, Is.EqualTo(WorldMapCommandStatus.NoChange));
            Assert.That(store.SaveProfileCallCount, Is.EqualTo(profileSaves));
        }

        [Test]
        public void SessionAssemblyStillHasNoUnityDependency()
        {
            string[] referencedAssemblies = typeof(WorldMapService).Assembly
                .GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .ToArray();

            Assert.That(
                referencedAssemblies.Any(
                    name => name.StartsWith("Unity", StringComparison.Ordinal)),
                Is.False);
        }

        private const string WorldId = "world-test";
        private const int WorldVersion = 1;
        private const string StartNodeId = "node.start";
        private const string WestNodeId = "node.west";
        private const string EastNodeId = "node.east";
        private const string GoalNodeId = "node.goal";
        private const string StartEastEdgeId = "road.start-east";
        private const string StartWestEdgeId = "road.start-west";
        private const string WestGoalEdgeId = "road.west-goal";

        [Test]
        public void FixedSourcesAreIndependentAndOnlyDiscoveredOnTheirPhysicalBoard()
        {
            WorldDefinition world = CreateWorld();
            Assert.That(world.TryGetEdge(StartEastEdgeId, out WorldEdgeDefinition owner), Is.True);
            string segmentId = owner.Segments.Single().SegmentId;
            var first = new ToolSourceDefinition("source.axe.first", "axe.basic", owner.EdgeId, segmentId);
            var second = new ToolSourceDefinition("source.axe.second", "axe.basic", owner.EdgeId, segmentId);
            var shovel = new ToolSourceDefinition("source.shovel", "shovel.basic", owner.EdgeId, segmentId);
            GameSession session = CreateSession();
            var store = new FakeSaveStore();
            Assert.Throws<ArgumentException>(() => new WorldMapService(world, session, store, new[] { first, first }));
            Assert.Throws<ArgumentException>(() => new WorldMapService(world, session, store,
                new[] { new ToolSourceDefinition("source.wrong", "axe.basic", StartWestEdgeId, segmentId) }));
            var map = new WorldMapService(world, session, store, new[] { first, second, shovel });
            Assert.That(map.EnterCurrentNode().IsSuccess, Is.True);
            Assert.That(map.BeginRouteChoice().IsSuccess, Is.True);
            Assert.That(map.ObserveCurrentExits().IsSuccess, Is.True);
            Assert.That(map.ChooseRoute(owner.EdgeId).IsSuccess, Is.True);
            map.Travel.ConsumeIntro(out _);
            BoardRequest request = BoardRequest.CreateFromRun(session.ActiveRun, world);
            Assert.That(map.ObserveToolSource(request, first.SourceId, shovel.ToolDefinitionId).IsSuccess, Is.False);
            Assert.That(map.GetAtlasSnapshot().Edges.Single(edge => edge.EdgeId == owner.EdgeId).ToolSources, Is.Empty);
            store.FailProfileSave = true;
            Assert.That(map.ObserveToolSource(request, first.SourceId, first.ToolDefinitionId).DiscoveryEvent, Is.Null);
            store.FailProfileSave = false;
            var discovered = map.ObserveToolSource(request, first.SourceId, first.ToolDefinitionId);
            Assert.That(discovered.DiscoveryEvent.Operation, Is.EqualTo(WorldDiscoveryOperation.ToolSourceSighted));
            Assert.That(discovered.DiscoveryEvent.OperationId, Is.EqualTo(first.SourceId));
            Assert.That(map.ObserveToolSource(request, first.SourceId, first.ToolDefinitionId).Status, Is.EqualTo(WorldMapCommandStatus.NoChange));
            Assert.That(map.ObserveToolSource(request, second.SourceId, second.ToolDefinitionId).IsSuccess, Is.True);
            Assert.That(map.ObserveToolSource(request, shovel.SourceId, shovel.ToolDefinitionId).IsSuccess, Is.True);
            session.ActiveRun.MarkToolSourceTaken(first.SourceId);
            var edges = map.GetAtlasSnapshot().Edges;
            var sources = edges.Single(edge => edge.EdgeId == owner.EdgeId).ToolSources;
            Assert.That(sources.Select(source => source.Definition.SourceId), Is.EqualTo(new[] { first.SourceId, second.SourceId, shovel.SourceId }));
            Assert.That(sources.Where(source => source.Taken).Single().Definition.SourceId, Is.EqualTo(first.SourceId));
            Assert.That(edges.Single(edge => edge.EdgeId == StartWestEdgeId).ToolSources, Is.Empty);
        }

        private static WorldMapService CreateService(
            ProfileState profile,
            FakeSaveStore store = null)
        {
            return new WorldMapService(
                CreateWorld(),
                CreateSession(profile),
                store ?? new FakeSaveStore());
        }

        private static GameSession CreateSession(
            ProfileState profile = null,
            string runId = "run-test")
        {
            GameSession session = new GameSession(profile ?? CreateProfile());
            session.StartNewRun(
                runId,
                7,
                new RunStateConfiguration(100, 80, 0, StartNodeId));
            return session;
        }

        private static ProfileState CreateProfile()
        {
            return new ProfileState("profile-test", WorldId, WorldVersion);
        }

        private static WorldDefinition CreateWorld()
        {
            return new WorldDefinition(
                WorldId,
                WorldVersion,
                StartNodeId,
                GoalNodeId,
                CreateNodes(),
                new[]
                {
                    new WorldEdgeDefinition(
                        StartWestEdgeId,
                        StartNodeId,
                        WestNodeId,
                        "northwest",
                        "clue.dense-trees"),
                    new WorldEdgeDefinition(
                        StartEastEdgeId,
                        StartNodeId,
                        EastNodeId,
                        "northeast",
                        "clue.running-water"),
                    new WorldEdgeDefinition(
                        WestGoalEdgeId,
                        WestNodeId,
                        GoalNodeId,
                        "northeast",
                        "clue.distant-metal"),
                    new WorldEdgeDefinition(
                        "road.east-goal",
                        EastNodeId,
                        GoalNodeId,
                        "northwest",
                        "clue.cold-wind")
                });
        }

        private static WorldNodeDefinition[] CreateNodes()
        {
            return new[]
            {
                new WorldNodeDefinition(
                    StartNodeId,
                    0,
                    0,
                    0,
                    "shelter",
                    "temperate-forest"),
                new WorldNodeDefinition(
                    WestNodeId,
                    -1,
                    1,
                    1,
                    "trail",
                    "temperate-forest"),
                new WorldNodeDefinition(
                    EastNodeId,
                    1,
                    1,
                    1,
                    "creek",
                    "wet-forest"),
                new WorldNodeDefinition(
                    GoalNodeId,
                    0,
                    2,
                    2,
                    "landmark",
                    "rocky-foothills")
            };
        }

        private static WorldMapNodeView GetNode(
            WorldMapSnapshot snapshot,
            string nodeId)
        {
            return snapshot.Nodes.Single(node => node.NodeId == nodeId);
        }

        private static List<WorldDiscoveryEvent> Subscribe(WorldMapService service)
        {
            List<WorldDiscoveryEvent> events = new List<WorldDiscoveryEvent>();
            service.OnDiscovery += discoveryEvent => events.Add(discoveryEvent);
            return events;
        }

        private static void AssertRunUnchanged(
            RunState run,
            string worldNodeId,
            int currentDay,
            IReadOnlyCollection<string> route)
        {
            Assert.That(run.WorldNodeId, Is.EqualTo(worldNodeId));
            Assert.That(run.CurrentDay, Is.EqualTo(currentDay));
            Assert.That(run.Route, Is.EqualTo(route));
        }

        private sealed class FakeSaveStore : ISaveStore
        {
            public ProfileState Profile { get; private set; }
            public RunState Run { get; private set; }
            public bool FailProfileSave { get; set; }
            public bool FailRunSave { get; set; }
            public int SaveProfileCallCount { get; private set; }
            public int SaveRunCallCount { get; private set; }

            public SaveStoreResult SaveProfile(ProfileState profile)
            {
                SaveProfileCallCount++;
                if (FailProfileSave)
                    return SaveStoreResult.IoError("Profile save failed.");

                Profile = profile;
                return SaveStoreResult.Success();
            }

            public SaveStoreResult ResetGame(ProfileState profile, RunState run)
            {
                Profile = profile;
                Run = run;
                return SaveStoreResult.Success();
            }

            public SaveStoreResult<ProfileState> LoadProfile()
            {
                return Profile == null
                    ? SaveStoreResultExtensions.Missing<ProfileState>()
                    : SaveStoreResultExtensions.Success(Profile);
            }

            public SaveStoreResult SaveRun(RunState run)
            {
                SaveRunCallCount++;
                if (FailRunSave)
                    return SaveStoreResult.IoError("Run save failed.");

                Run = PersistenceJsonSerializer.DeserializeRun(
                    PersistenceJsonSerializer.SerializeRun(run));
                return SaveStoreResult.Success();
            }

            public SaveStoreResult<RunState> LoadRun()
            {
                return Run == null
                    ? SaveStoreResultExtensions.Missing<RunState>()
                    : SaveStoreResultExtensions.Success(Run);
            }

            public SaveStoreResult DeleteRun()
            {
                Run = null;
                return SaveStoreResult.Success();
            }
        }
    }
}