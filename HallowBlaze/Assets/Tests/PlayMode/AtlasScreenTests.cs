using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HallowBlaze.Core.Session;
using HallowBlaze.Core.State;
using HallowBlaze.Core.World;
using HallowBlaze.Presentation.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HallowBlaze.Tests.PlayMode
{
    public sealed class AtlasScreenTests
    {
        private const BindingFlags InstanceFlags =
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private Type atlasControllerType;
        private Type gameManagerType;
        private string persistenceRoot;

        [SetUp]
        public void SetUp()
        {
            Assembly gameAssembly = AppDomain.CurrentDomain.GetAssemblies()
                .First(assembly => assembly.GetName().Name == "Assembly-CSharp");
            atlasControllerType = RequireType(
                gameAssembly,
                "HallowBlaze.Presentation.Atlas.AtlasScreenController");
            gameManagerType = RequireType(gameAssembly, "GameManager");

            DestroyAll(atlasControllerType);
            DestroyGameManagerSingleton();
            persistenceRoot = Path.Combine(
                Path.GetTempPath(),
                "HallowBlaze-M2.6-Atlas-" + Guid.NewGuid().ToString("N"));
            SetStaticField(gameManagerType, "PersistenceRootOverride", persistenceRoot);
            InvokeStatic(gameManagerType, "RequestNewRun");
        }

        [TearDown]
        public void TearDown()
        {
            DestroyAll(atlasControllerType);
            DestroyGameManagerSingleton();
            SetStaticField(gameManagerType, "PersistenceRootOverride", null);
            if (Directory.Exists(persistenceRoot))
                Directory.Delete(persistenceRoot, true);
        }

        /// <summary>Route inspection combines real current capacity/resources with known length, never invented history or future supply.</summary>
        [UnityTest]
        public IEnumerator RouteInspectionShowsCurrentInventoryWithoutInventingHistory()
        {
            GameObject prefab = Resources.Load<GameObject>("Atlas/AtlasScreen");
            Component manager = CreateManager(GetField<TextAsset>(prefab.GetComponent(atlasControllerType), "worldDefinitionJson"));
            GameSession session = GetProperty<GameSession>(manager, "Session");
            RunState run = session.ActiveRun;
            run.RestoreInventoryState(GroundPickupContent.Load(), 0, new[]
            {
                new InventoryPlacement(new ItemInstanceState("berry", "legacy.food"), InventoryContainer.LeftPocket),
                new InventoryPlacement(new ItemInstanceState("medicine", "legacy.aid"), InventoryContainer.MainGrid, 1, 1)
            });
            run.ConsumeSatiety(run.Satiety - 1);
            run.EquipTool(0, run.CreateToolInstance(ToolContentCatalog.Load()["shovel.basic"]));
            Component atlas = UnityEngine.Object.Instantiate(prefab).GetComponent(atlasControllerType);
            Assert.That((bool)Invoke(manager, "BeginRouteChoice"), Is.True);
            yield return null;
            string edgeId = GetProperty<System.Collections.Generic.IReadOnlyList<WorldMapExitOption>>(manager, "RouteChoices")[0].EdgeId;
            string before = HallowBlaze.Core.Persistence.PersistenceJsonSerializer.SerializeRun(run);
            Assert.That((bool)Invoke(atlas, "InspectEdge", edgeId), Is.True);
            string details = GetProperty<string>(atlas, "InspectedDetails");
            Assert.That(details, Does.Contain("Length: ").And.Contain(" boards").And.Contain("Resource observations: Unrecorded")
                .And.Contain("Supply hints (published route)").And.Contain("Food - Medium")
                .And.Contain("Medicine - Low").And.Contain("Stones - Low")
                .And.Contain("Fixed sources: Unknown").And.Contain("Food 1/200").And.Contain("Bag: 8/9 free cells")
                .And.Contain("Left: Raspberries").And.Contain("Tool 1: Shovel / 3 charges").And.Contain("WARNING:"));
            Assert.That(HallowBlaze.Core.Persistence.PersistenceJsonSerializer.SerializeRun(run), Is.EqualTo(before));

            int boards = GetField<WorldMapSnapshot>(atlas, "snapshot").Edges.Single(edge => edge.EdgeId == edgeId).SegmentCount;
            session.Profile.RecordResourceObservation(new RouteResourceObservation("first", "leg.1", edgeId, boards, boards,
                true, new Dictionary<string, int> { ["food"] = 10, ["stones"] = 0, ["tools"] = 1 }));
            Invoke(atlas, "RefreshAtlas");
            Assert.That((bool)Invoke(atlas, "InspectEdge", edgeId), Is.True);
            Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Does.Contain("Observed: 10"));
            Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Does.Contain("Tools - Observed: 1"));
            session.Profile.RecordResourceObservation(new RouteResourceObservation("second", "leg.1", edgeId, boards, boards,
                true, new Dictionary<string, int> { ["food"] = 9, ["stones"] = 2 }));
            session.Profile.RecordResourceObservation(new RouteResourceObservation("partial", "leg.1", edgeId, 1, boards,
                false, new Dictionary<string, int> { ["food"] = 6, ["missing.family"] = 1, ["medical"] = 0 }));
            Invoke(atlas, "RefreshAtlas");
            Assert.That((bool)Invoke(atlas, "InspectEdge", edgeId), Is.True);
            Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Does.Contain("Observed so far: 9\u201310 \u00b7 2 visits")
                .And.Contain("Stones - Observed so far: 0\u20132 \u00b7 2 visits")
                .And.Contain("At least 6 \u00b7 observed 1/" + boards).And.Contain("Unknown resource").And.Not.Contain("Medicine - Observed"));
        }

        /// <summary>Checks atlas presentation and retained discovery using compatible pre-opening checkpoint runs.</summary>
        [UnityTest]
        public IEnumerator AtlasRendersKnownInformationAndCarriesDiscoveryIntoSecondRun()
        {
            GameObject prefab = Resources.Load<GameObject>("Atlas/AtlasScreen");
            Assert.That(prefab, Is.Not.Null);
            Component prefabController = prefab.GetComponent(atlasControllerType);
            Assert.That(prefabController, Is.Not.Null);
            TextAsset worldDefinition = GetField<TextAsset>(prefabController, "worldDefinitionJson");
            Assert.That(worldDefinition, Is.Not.Null);

            Component manager = CreateManager(worldDefinition);
            GameSession session = GetProperty<GameSession>(manager, "Session");
            ProfileState profile = session.Profile;
            Assert.That(
                profile.AdvanceNodeDiscovery("forest.old-road", NodeDiscoveryState.Rumored),
                Is.True);

            GameObject atlasObject = UnityEngine.Object.Instantiate(prefab);
            atlasObject.name = "AtlasScreen";
            Component atlas = atlasObject.GetComponent(atlasControllerType);
            Assert.That(atlas, Is.Not.Null);

            int profileNodesBeforeOpen = profile.NodeDiscoveries.Count;
            int profileEdgesBeforeOpen = profile.EdgeDiscoveries.Count;
            RunState run = session.ActiveRun;
            Assert.That((bool)Invoke(manager, "BeginRouteChoice"), Is.True);
            yield return null;

            Assert.That(GetProperty<bool>(atlas, "IsOpen"), Is.True);
            Assert.That(GetProperty<bool>(atlas, "AnimationsEnabled"), Is.False);
            Assert.That(GetProperty<int>(atlas, "RenderedNodeCount"), Is.EqualTo(2));
            Assert.That(GetProperty<int>(atlas, "RenderedEdgeCount"), Is.EqualTo(2));
            Assert.That(GetProperty<int>(atlas, "RouteButtonCount"), Is.EqualTo(2));
            Assert.That(GetProperty<string>(atlas, "LastDiscoveryMessage"),
                Is.EqualTo("DISCOVERY: ROUTES OBSERVED"));

            AssertNamedObjectCount(atlasObject, "AtlasNode-Rumored-", 1);
            AssertNamedObjectCount(atlasObject, "AtlasNode-Sighted-", 0);
            AssertNamedObjectCount(atlasObject, "AtlasNode-Visited-", 1);
            AssertNamedObjectCount(atlasObject, "AtlasEdge-Sighted-", 2);
            AssertNamedObjectCount(atlasObject, "AtlasEdge-Traversed-", 0);
            AssertNamedObjectCount(atlasObject, "AtlasRouteButton-", 2);

            string initialText = GetVisibleText(atlasObject);
            StringAssert.Contains("RUMORED PLACE", initialText);
            StringAssert.DoesNotContain("SIGHTED PLACE", initialText);
            StringAssert.Contains("SHELTER", initialText);
            StringAssert.Contains("VISITED / SOLID", initialText);
            StringAssert.DoesNotContain("MAP KEY", initialText);
            StringAssert.Contains("CURRENT", initialText);
            StringAssert.DoesNotContain("FOREST.", initialText);
            StringAssert.DoesNotContain("CROSSROADS", initialText);
            StringAssert.DoesNotContain("WET-FOREST", initialText);
            StringAssert.DoesNotContain("QUARRY", initialText);
            StringAssert.DoesNotContain("RIDGE", initialText);
            StringAssert.DoesNotContain("RADIO", initialText);
            StringAssert.DoesNotContain("GROVE", initialText);

            RectTransform sightedEdge = FindByPrefix(atlasObject, "AtlasEdge-Sighted-");
            Assert.That(sightedEdge, Is.Not.Null);
            Assert.That(sightedEdge.rect.width, Is.EqualTo(44f).Within(0.01f));
            Assert.That(
                sightedEdge.Cast<Transform>().Count(child => child.name.StartsWith("Dash-")),
                Is.EqualTo(7));
            RectTransform currentNode = FindByPrefix(atlasObject, "AtlasNode-Visited-");
            Assert.That(currentNode, Is.Not.Null);
            Assert.That(currentNode.GetComponent<Outline>(), Is.Not.Null);
            StringAssert.Contains("CURRENT", currentNode.GetComponentInChildren<Text>(true).text);

            CanvasScaler scaler = atlasObject.GetComponent<CanvasScaler>();
            Assert.That(scaler, Is.Not.Null);
            Assert.That(scaler.uiScaleMode, Is.EqualTo(CanvasScaler.ScaleMode.ConstantPixelSize));
            Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1920f, 1080f)));

            WorldMapExitOption[] choices = GetProperty<System.Collections.Generic.IReadOnlyList<WorldMapExitOption>>(
                manager,
                "RouteChoices").ToArray();
            Button[] routeButtons = atlasObject.GetComponentsInChildren<Button>(true)
                .Where(button => button.name.StartsWith("AtlasRouteButton-"))
                .OrderBy(button => button.name)
                .ToArray();
            Assert.That(routeButtons, Has.Length.EqualTo(choices.Length));
            Assert.That(routeButtons.All(button => button.interactable), Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(routeButtons[0].gameObject));
            choices = routeButtons.Select(button => choices.Single(choice =>
                button.GetComponentInChildren<Text>(true).text ==
                FormatToken(choice.WorldDirection) + "\n" + FormatToken(choice.ClueKey))).ToArray();
            WorldMapSnapshot initialSnapshot = GetField<WorldMapSnapshot>(atlas, "snapshot");
            for (int index = 0; index < routeButtons.Length; index++)
            {
                string label = routeButtons[index].GetComponentInChildren<Text>(true).text;
                StringAssert.Contains(FormatToken(choices[index].WorldDirection), label);
                StringAssert.Contains(FormatToken(choices[index].ClueKey), label);
                StringAssert.DoesNotContain("FOREST", label);
                string destination = initialSnapshot.Edges.Single(edge => edge.EdgeId == choices[index].EdgeId).ToNodeId;
                Assert.That((bool)Invoke(atlas, "InspectNode", destination), Is.False);
                Assert.That((bool)Invoke(atlas, "InspectEdge", choices[index].EdgeId), Is.True);
                Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Does.Contain("Length:").And.Not.Contain("\nTo:"));
            }

            int nodesAfterDiscovery = profile.NodeDiscoveries.Count;
            int edgesAfterDiscovery = profile.EdgeDiscoveries.Count;
            string profileJsonBeforeRefresh = File.ReadAllText(Path.Combine(persistenceRoot, "profile.json"));
            Invoke(atlas, "RefreshAtlas");
            Invoke(atlas, "RefreshAtlas");
            Assert.That(profile.NodeDiscoveries.Count, Is.EqualTo(nodesAfterDiscovery));
            Assert.That(profile.EdgeDiscoveries.Count, Is.EqualTo(edgesAfterDiscovery));
            Assert.That(run.CurrentDay, Is.Zero);
            Assert.That(run.WorldNodeId, Is.EqualTo("forest.start"));
            Assert.That(run.Route, Is.Empty);
            Assert.That(
                File.ReadAllText(Path.Combine(persistenceRoot, "profile.json")),
                Is.EqualTo(profileJsonBeforeRefresh));
            Assert.That(profileNodesBeforeOpen, Is.EqualTo(2));
            Assert.That(profileEdgesBeforeOpen, Is.Zero);

            string stableProfile = File.ReadAllText(Path.Combine(persistenceRoot, "profile.json"));
            foreach (Button mapObject in atlasObject.GetComponentsInChildren<Button>().Where(button =>
                button.name.StartsWith("AtlasNode-") || button.name.StartsWith("AtlasEdge-")))
            {
                ExecuteEvents.Execute(mapObject.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.selectHandler);
                Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Is.Not.Empty);
                mapObject.onClick.Invoke();
                Assert.That(GetProperty<bool>(atlas, "IsOpen"), Is.True);
                Assert.That(run.ActiveLeg, Is.Null);
                Assert.That(run.CurrentDay, Is.Zero);
            }
            Assert.That((bool)Invoke(atlas, "InspectNode", "landmark.radio-tower"), Is.False);
            Assert.That((bool)Invoke(atlas, "InspectEdge", "unknown.edge"), Is.False);
            Assert.That(File.ReadAllText(Path.Combine(persistenceRoot, "profile.json")), Is.EqualTo(stableProfile));
            Button[] mapChoices = atlasObject.GetComponentsInChildren<Button>().Where(button =>
                button.name.StartsWith("AtlasNode-") || button.name.StartsWith("AtlasEdge-")).ToArray();
            var reached = new System.Collections.Generic.HashSet<GameObject>();
            KeyboardMenuFocus mapFocus = atlasObject.GetComponent<KeyboardMenuFocus>();
            for (int step = 0; step < atlasObject.GetComponentsInChildren<Selectable>().Length; step++)
            {
                mapFocus.HandleKey(KeyCode.Tab);
                GameObject selected = EventSystem.current.currentSelectedGameObject;
                if (!mapChoices.Any(button => button.gameObject == selected)) continue;
                reached.Add(selected);
                mapFocus.HandleKey(KeyCode.Return);
                Assert.That(run.ActiveLeg, Is.Null);
            }
            Assert.That(reached.Count, Is.EqualTo(mapChoices.Length), "Every known node and road must be keyboard reachable.");

            string chosenEdgeId = choices[0].EdgeId;
            ExecuteEvents.Execute(
                routeButtons[0].gameObject,
                new BaseEventData(EventSystem.current),
                ExecuteEvents.submitHandler);
            yield return null;

            Assert.That(GetProperty<string>(atlas, "SelectedRouteEdgeId"), Is.EqualTo(chosenEdgeId));
            Assert.That(run.CurrentDay, Is.EqualTo(1));
            Assert.That(run.Route, Is.Empty);
            Assert.That(run.WorldNodeId, Is.EqualTo("forest.start"));
            Assert.That(run.ActiveLeg.EdgeId, Is.EqualTo(chosenEdgeId));
            Assert.That(profile.GetEdgeDiscoveryState(chosenEdgeId), Is.EqualTo(EdgeDiscoveryState.Sighted));
            Assert.That(GetProperty<bool>(atlas, "IsOpen"), Is.False);

            WorldMapService map = GetField<WorldMapService>(manager, "worldMap");
            Assert.That(map.BeginRouteChoice().IsSuccess, Is.False);
            Assert.That(map.Travel.ConsumeIntro(out _).IsSuccess, Is.True);
            var world = GetField<HallowBlaze.Core.World.WorldDefinition>(manager, "worldDefinition");
            while (run.ActiveLeg != null)
            {
                BoardRequest request = BoardRequest.CreateFromRun(run, world);
                Assert.That(map.Travel.TryCompleteSegment(request, out var checkpoint, out _), Is.True);
                Assert.That(checkpoint.IsSuccess, Is.True);
            }
            Assert.That(map.ReconcileCompletedTravel().IsSuccess, Is.True);
            Assert.That(run.Route, Has.Count.EqualTo(1));
            Assert.That(run.WorldNodeId, Is.EqualTo(run.Route[0]));
            Invoke(manager, "SetGameplayInputBlocked", false);
            Assert.That((bool)Invoke(manager, "TryEnterCurrentWorldNode"), Is.True);
            Assert.That((bool)Invoke(manager, "BeginRouteChoice"), Is.True);
            yield return null;

            Assert.That(GetProperty<bool>(atlas, "IsOpen"), Is.True);
            AssertNamedObjectCount(atlasObject, "AtlasEdge-Traversed-", 1);
            string advancedText = GetVisibleText(atlasObject);
            StringAssert.Contains("CURRENT ROUTE / SOLID", advancedText);
            Assert.That((bool)Invoke(atlas, "InspectEdge", chosenEdgeId), Is.True);
            Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Does.Contain("Knowledge: Traversed").And.Contain("\nTo:"));
            Assert.That((bool)Invoke(atlas, "InspectNode", run.WorldNodeId), Is.True);
            AssertNamedObjectCount(atlasObject, "AtlasNode-Visited-", 2);
            Assert.That(GetProperty<int>(atlas, "RouteButtonCount"), Is.GreaterThan(0));

            session.StartNewRun("atlas-second-checkpoint", 8,
                new RunStateConfiguration(100, 100, 0, "forest.start"));
            RunState secondRun = session.ActiveRun;
            Assert.That(secondRun, Is.Not.SameAs(run));
            Assert.That(session.Profile, Is.SameAs(profile));
            Assert.That((bool)Invoke(manager, "BeginRouteChoice"), Is.True);
            yield return null;

            Assert.That(GetProperty<bool>(atlas, "IsOpen"), Is.True);
            Assert.That(profile.GetEdgeDiscoveryState(chosenEdgeId),
                Is.EqualTo(EdgeDiscoveryState.Traversed));
            Assert.That(profile.GetNodeDiscoveryState(run.WorldNodeId),
                Is.EqualTo(NodeDiscoveryState.Visited));
            AssertNamedObjectCount(atlasObject, "AtlasEdge-Traversed-", 1);
            AssertNamedObjectCount(atlasObject, "AtlasNode-Visited-", 2);
            Assert.That(GetProperty<int>(atlas, "RouteButtonCount"), Is.EqualTo(2));
            session.StartNewRun("atlas-final-checkpoint", 7,
                new RunStateConfiguration(100, 100, 5, "landmark.radio-tower"));
            Assert.That((bool)Invoke(manager, "TryEnterCurrentWorldNode"), Is.True);
            Assert.That((bool)Invoke(manager, "BeginRouteChoice"), Is.True);
            yield return null;
            Assert.That(GetProperty<bool>(atlas, "IsOpen"), Is.True, "Final arrival must show the atlas even without outgoing roads.");
            Assert.That(GetProperty<int>(atlas, "RouteButtonCount"), Is.Zero);
        }

        /// <summary>Route geography, focus and committed identity do not depend on incoming edge order.</summary>
        [UnityTest]
        public IEnumerator RouteChoicesKeepGeographyAndIdentityWhenInputIsReversed()
        {
            GameObject prefab = Resources.Load<GameObject>("Atlas/AtlasScreen");
            TextAsset worldDefinition = GetField<TextAsset>(prefab.GetComponent(atlasControllerType), "worldDefinitionJson");
            Component manager = CreateManager(worldDefinition);
            GameSession session = GetProperty<GameSession>(manager, "Session");
            GameObject atlasObject = UnityEngine.Object.Instantiate(prefab);
            Component atlas = atlasObject.GetComponent(atlasControllerType);
            Assert.That((bool)Invoke(manager, "BeginRouteChoice"), Is.True);
            WorldMapExitOption[] choices = GetProperty<System.Collections.Generic.IReadOnlyList<WorldMapExitOption>>(
                manager, "RouteChoices").ToArray();
            WorldMapExitOption west = choices.Single(choice => choice.WorldDirection.EndsWith("west", StringComparison.Ordinal));
            WorldMapExitOption east = choices.Single(choice => choice.WorldDirection.EndsWith("east", StringComparison.Ordinal));

            foreach (WorldMapExitOption[] permutation in new[] { new[] { east, west }, new[] { west, east } })
            {
                Invoke(atlas, "HandleRouteChoicesChanged", (object)permutation);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Button[] buttons = atlasObject.GetComponentsInChildren<Button>()
                    .Where(button => button.name.StartsWith("AtlasRouteButton-", StringComparison.Ordinal)).ToArray();
                Assert.That(buttons, Has.Length.EqualTo(2));
                string leftLabel = buttons[0].GetComponentInChildren<Text>().text;
                string rightLabel = buttons[1].GetComponentInChildren<Text>().text;
                StringAssert.Contains(FormatToken(west.WorldDirection), leftLabel);
                StringAssert.Contains(FormatToken(west.ClueKey), leftLabel);
                StringAssert.Contains(FormatToken(east.WorldDirection), rightLabel);
                StringAssert.Contains(FormatToken(east.ClueKey), rightLabel);
                Assert.That(buttons[0].transform.position.x, Is.LessThan(buttons[1].transform.position.x));
                KeyboardMenuFocus focus = atlasObject.GetComponent<KeyboardMenuFocus>();
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(buttons[0].gameObject));
                AssertRoutePreview(atlas, west.EdgeId);
                focus.HandleKey(KeyCode.RightArrow);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(buttons[1].gameObject));
                AssertRoutePreview(atlas, east.EdgeId);
                focus.HandleKey(KeyCode.LeftArrow);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(buttons[0].gameObject));
                focus.HandleKey(KeyCode.D);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(buttons[1].gameObject));
                Assert.That(PcInputBindings.MenuKeys.Contains(KeyCode.W), Is.True);
                Assert.That(PcInputBindings.MenuKeys.Contains(KeyCode.S), Is.True);
                focus.HandleKey(KeyCode.W);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(buttons[0].gameObject));
                focus.HandleKey(KeyCode.S);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(buttons[1].gameObject));
                focus.HandleKey(KeyCode.A);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(buttons[0].gameObject));
                AssertRoutePreview(atlas, west.EdgeId);
                Assert.That(session.ActiveRun.ActiveLeg, Is.Null);
                Assert.That(session.ActiveRun.CurrentDay, Is.Zero);
                Assert.That(GetProperty<string>(atlas, "SelectedRouteEdgeId"), Is.Null);
                var pointer = new PointerEventData(EventSystem.current);
                ExecuteEvents.Execute(buttons[1].gameObject, pointer, ExecuteEvents.pointerEnterHandler);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(buttons[1].gameObject));
                AssertRoutePreview(atlas, east.EdgeId);
                ExecuteEvents.Execute(buttons[0].gameObject, pointer, ExecuteEvents.pointerEnterHandler);
                AssertRoutePreview(atlas, west.EdgeId);
            }

            atlasObject.GetComponent<KeyboardMenuFocus>().HandleKey(KeyCode.RightArrow);
            atlasObject.GetComponent<KeyboardMenuFocus>().HandleKey(KeyCode.Return);
            yield return null;
            Assert.That(session.ActiveRun.ActiveLeg.EdgeId, Is.EqualTo(east.EdgeId));
            Assert.That(GetProperty<string>(atlas, "SelectedRouteEdgeId"), Is.EqualTo(east.EdgeId));
            Assert.That(atlasObject.GetComponentsInChildren<Transform>(true).Any(child => child.name == "RouteDirection"), Is.False);
        }

        [UnityTest]
        public IEnumerator UntraversedConnectionDoesNotIdentifyAnAlreadyVisitedPlace()
        {
            GameObject prefab = Resources.Load<GameObject>("Atlas/AtlasScreen");
            Component manager = CreateManager(GetField<TextAsset>(prefab.GetComponent(atlasControllerType), "worldDefinitionJson"));
            GameSession session = GetProperty<GameSession>(manager, "Session");
            var world = GetField<WorldDefinition>(manager, "worldDefinition");
            const string sharedDestination = "forest.old-road";
            const string westOrigin = "forest.west-trail";
            const string eastOrigin = "forest.east-creek";
            string westEdge = world.GetOutgoingEdges(westOrigin).Single(edge => edge.ToNodeId == sharedDestination).EdgeId;
            string eastEdge = world.GetOutgoingEdges(eastOrigin).Single(edge => edge.ToNodeId == sharedDestination).EdgeId;
            session.Profile.AdvanceNodeDiscovery(westOrigin, NodeDiscoveryState.Visited);
            session.Profile.AdvanceNodeDiscovery(sharedDestination, NodeDiscoveryState.Visited);
            session.Profile.AdvanceEdgeDiscovery(westEdge, EdgeDiscoveryState.Traversed);
            session.StartNewRun("atlas-convergence", 8, new RunStateConfiguration(100, 100, 1, eastOrigin));
            Assert.That((bool)Invoke(manager, "TryEnterCurrentWorldNode"), Is.True);
            Component atlas = UnityEngine.Object.Instantiate(prefab).GetComponent(atlasControllerType);
            Assert.That((bool)Invoke(manager, "BeginRouteChoice"), Is.True);
            yield return null;

            Assert.That((bool)Invoke(atlas, "InspectEdge", westEdge), Is.True);
            Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Does.Contain("\nTo:"));
            Assert.That((bool)Invoke(atlas, "InspectEdge", eastEdge), Is.True);
            Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Does.Not.Contain("\nTo:"));
            AssertRoutePreview(atlas, eastEdge);
            AssertNamedObjectCount(atlas.gameObject, "AtlasEdge-Traversed-", 1);
            AssertNamedObjectCount(atlas.gameObject, "AtlasEdge-Sighted-", 1);
            Assert.That(session.ActiveRun.ActiveLeg, Is.Null);

            session.Profile.AdvanceEdgeDiscovery(eastEdge, EdgeDiscoveryState.Traversed);
            Invoke(atlas, "RefreshAtlas");
            yield return null;
            Assert.That((bool)Invoke(atlas, "InspectEdge", eastEdge), Is.True);
            Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Does.Contain("\nTo:"));
            AssertRoutePreview(atlas, eastEdge);
            AssertNamedObjectCount(atlas.gameObject, "AtlasEdge-Traversed-", 2);
            AssertNamedObjectCount(atlas.gameObject, "AtlasEdge-Sighted-", 0);
            foreach (Vector2 size in new[] { new Vector2(320, 480), new Vector2(640, 480) })
            {
                Invoke(atlas, "Resize", size);
                AssertPreviewFitsViewport(atlas);
            }
        }

        [UnityTest]
        public IEnumerator UntraversedBranchStaysClearOfPreviouslyVisitedPlaces()
        {
            GameObject prefab = Resources.Load<GameObject>("Atlas/AtlasScreen");
            Component manager = CreateManager(GetField<TextAsset>(prefab.GetComponent(atlasControllerType), "worldDefinitionJson"));
            GameSession session = GetProperty<GameSession>(manager, "Session");
            const string crossroads = "forest.old-road";
            foreach (string visited in new[] { "shelter.warm-up", "forest.west-trail", crossroads,
                "forest.west-grove", "forest.ridge", "landmark.radio-tower" })
                session.Profile.AdvanceNodeDiscovery(visited, NodeDiscoveryState.Visited);
            session.StartNewRun("atlas-western-history", 9, new RunStateConfiguration(100, 100, 2, crossroads));
            Assert.That((bool)Invoke(manager, "TryEnterCurrentWorldNode"), Is.True);
            Component atlas = UnityEngine.Object.Instantiate(prefab).GetComponent(atlasControllerType);
            Assert.That((bool)Invoke(manager, "BeginRouteChoice"), Is.True);
            yield return null;

            var nodes = GetField<Dictionary<string, Button>>(atlas, "nodeButtons");
            var roads = GetField<Dictionary<string, Button>>(atlas, "edgeButtons");
            var snapshot = GetField<WorldMapSnapshot>(atlas, "snapshot");
            var branch = snapshot.Edges.Single(edge => edge.FromNodeId == crossroads && edge.ToNodeId == "forest.east-quarry");
            RectTransform map = GetField<RectTransform>(atlas, "mapContent");
            Bounds branchBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(map, roads[branch.EdgeId].transform);
            Assert.That(nodes.ContainsKey(branch.ToNodeId), Is.False);
            foreach (var node in nodes.Where(node => node.Key != crossroads))
            {
                Bounds nodeBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(map, node.Value.transform);
                Assert.That(branchBounds.Intersects(nodeBounds), Is.False, "Branch overlaps " + node.Key);
            }
        }

        [UnityTest]
        public IEnumerator RoadsWithAmbiguousMapPositionsHaveDistinctPreviews([Values("north", "riverward")] string secondDirection)
        {
            GameObject prefab = Resources.Load<GameObject>("Atlas/AtlasScreen");
            var source = GetField<TextAsset>(prefab.GetComponent(atlasControllerType), "worldDefinitionJson");
            WorldDefinition world = WorldDefinitionJson.Deserialize(source.text);
            const string origin = "forest.start";
            var choices = world.GetOutgoingEdges(origin);
            var edges = world.Edges.Select(edge => edge.FromNodeId != origin ? edge : new WorldEdgeDefinition(
                edge.EdgeId, edge.FromNodeId, edge.ToNodeId, edge.EdgeId == choices[0].EdgeId ? "north" : secondDirection,
                edge.ClueKey, edge.Segments, edge.Biome?.Id));
            var revised = new WorldDefinition(world.WorldDefinitionId, world.Version, world.StartNodeId, world.GoalNodeId, world.Nodes, edges);
            var asset = new TextAsset(WorldDefinitionJson.Serialize(revised));
            try
            {
                Component manager = CreateManager(asset);
                GameObject atlasObject = UnityEngine.Object.Instantiate(prefab);
                atlasObject.SetActive(false);
                Component atlas = atlasObject.GetComponent(atlasControllerType);
                SetField(atlas, "worldDefinitionJson", asset);
                atlasObject.SetActive(true);
                Assert.That((bool)Invoke(manager, "BeginRouteChoice"), Is.True);
                yield return null;

                var options = GetField<Dictionary<Button, string>>(atlas, "routeButtonEdges");
                foreach (Vector2 size in new[] { new Vector2(320, 480), new Vector2(640, 480) })
                {
                    Invoke(atlas, "Resize", size);
                    var roads = GetField<Dictionary<string, Button>>(atlas, "edgeButtons");
                    foreach (var option in options)
                    {
                        option.Key.Select();
                        AssertPreviewFitsViewport(atlas);
                        Button road = roads[option.Value];
                        bool hasUniqueBearing = secondDirection != "north" && option.Value == choices[0].EdgeId;
                        Assert.That(road.transform.parent.name, Is.EqualTo(hasUniqueBearing ? "AtlasEdges" : "AtlasRumors"));
                        Assert.That(road.transform.Find("RouteDirection"), Is.Not.Null);
                        Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Does.Not.Contain("\nTo:"));
                    }
                    RectTransform map = GetField<RectTransform>(atlas, "mapContent");
                    Bounds firstRoad = RectTransformUtility.CalculateRelativeRectTransformBounds(map, roads[choices[0].EdgeId].transform);
                    Bounds secondRoad = RectTransformUtility.CalculateRelativeRectTransformBounds(map, roads[choices[1].EdgeId].transform);
                    Assert.That(firstRoad.Intersects(secondRoad), Is.False);
                    Assert.That(GetProperty<int>(atlas, "RenderedEdgeCount"), Is.EqualTo(2));
                }

                if (secondDirection == "north")
                {
                    var profile = GetProperty<GameSession>(manager, "Session").Profile;
                    profile.AdvanceNodeDiscovery(choices[1].ToNodeId, NodeDiscoveryState.Visited);
                    profile.AdvanceEdgeDiscovery(choices[1].EdgeId, EdgeDiscoveryState.Traversed);
                    Invoke(atlas, "Resize", new Vector2(640, 480));
                    var roads = GetField<Dictionary<string, Button>>(atlas, "edgeButtons");
                    Button untraversed = roads[choices[0].EdgeId];
                    Button traversed = roads[choices[1].EdgeId];
                    Assert.That(traversed.name, Does.StartWith("AtlasEdge-Traversed-"));
                    Assert.That(untraversed.name, Does.StartWith("AtlasEdge-Unpositioned-"));
                    RectTransform map = GetField<RectTransform>(atlas, "mapContent");
                    Bounds note = RectTransformUtility.CalculateRelativeRectTransformBounds(map, untraversed.transform);
                    Bounds fullRoad = RectTransformUtility.CalculateRelativeRectTransformBounds(map, traversed.transform);
                    Assert.That(note.Intersects(fullRoad), Is.False);
                    var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
                    ExecuteEvents.Execute(traversed.gameObject, pointer, ExecuteEvents.pointerClickHandler);
                    Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Does.Contain("Knowledge: Traversed").And.Contain("\nTo:"));
                    ExecuteEvents.Execute(untraversed.gameObject, pointer, ExecuteEvents.pointerClickHandler);
                    Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Does.Contain("Knowledge: Sighted").And.Not.Contain("\nTo:"));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        /// <summary>All cardinal/diagonal directions and unrecognized alternatives have an input-independent order.</summary>
        [Test]
        public void RouteDirectionMatrixIsStableAcrossPermutations()
        {
            string[] directions = { "west", "northwest", "southwest", "north", "south", "northeast", "east", "southeast", "riverward" };
            WorldMapExitOption[] options = directions.Select((direction, index) => CreateOption(direction, "edge." + index)).ToArray();
            MethodInfo order = atlasControllerType.GetMethod("OrderRouteChoices", BindingFlags.Static | BindingFlags.NonPublic);
            for (int offset = 0; offset < options.Length; offset++)
            {
                WorldMapExitOption[] permutation = options.Skip(offset).Concat(options.Take(offset)).Reverse().ToArray();
                var actual = (System.Collections.Generic.IReadOnlyList<WorldMapExitOption>)order.Invoke(null, new object[] { permutation });
                Assert.That(actual, Is.EqualTo(options));
                Assert.That(permutation, Is.EqualTo(options.Skip(offset).Concat(options.Take(offset)).Reverse()), "Input is read-only.");
            }
            WorldMapExitOption first = CreateOption("west", "a");
            WorldMapExitOption second = CreateOption("west", "b");
            Assert.That(order.Invoke(null, new object[] { new[] { second, first } }), Is.EqualTo(new[] { first, second }));
        }

        /// <summary>Menus without an explicit reading area retain quarter-range keyboard paging.</summary>
        [Test]
        public void DefaultMenuPagingStillUsesQuarterOfScrollRange()
        {
            var root = new GameObject("Default keyboard paging test");
            var previousEvents = EventSystem.current;
            try
            {
                var scroll = new GameObject("Details", typeof(RectTransform), typeof(ScrollRect), typeof(Selectable)).GetComponent<ScrollRect>();
                scroll.transform.SetParent(root.transform, false);
                scroll.viewport = (RectTransform)scroll.transform;
                scroll.viewport.sizeDelta = new Vector2(200, 100);
                scroll.content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
                scroll.content.SetParent(scroll.transform, false);
                scroll.content.sizeDelta = new Vector2(200, 1000);
                var focus = KeyboardMenuFocus.Attach(root);
                focus.HandleKey(KeyCode.Home);
                focus.HandleKey(KeyCode.PageDown);
                Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(0.75f).Within(0.01f));
                focus.HandleKey(KeyCode.End);
                Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(0f).Within(0.01f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                if (previousEvents == null && EventSystem.current != null)
                    UnityEngine.Object.DestroyImmediate(EventSystem.current.gameObject);
            }
        }

        /// <summary>Single, paired and extra alternatives remain readable, focused and identity-safe in narrow layouts.</summary>
        [UnityTest]
        public IEnumerator RouteLayoutsRevealEveryAlternativeAndSkipUnavailableButtons()
        {
            GameObject prefab = Resources.Load<GameObject>("Atlas/AtlasScreen");
            Component manager = CreateManager(GetField<TextAsset>(prefab.GetComponent(atlasControllerType), "worldDefinitionJson"));
            GameObject atlasObject = UnityEngine.Object.Instantiate(prefab);
            Component atlas = atlasObject.GetComponent(atlasControllerType);
            Assert.That((bool)Invoke(manager, "BeginRouteChoice"), Is.True);
            WorldMapExitOption[] legal = GetProperty<System.Collections.Generic.IReadOnlyList<WorldMapExitOption>>(
                manager, "RouteChoices").ToArray();
            WorldMapExitOption[] extra = legal.Concat(new[] { CreateOption("north", "north"),
                CreateOption("south", "south"), CreateOption("riverward", "unmarked") }).ToArray();
            Canvas canvas = atlasObject.GetComponent<Canvas>();
            GameObject cameraObject = new GameObject("Atlas capture camera", typeof(Camera));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            try
            {
                foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(640, 480), new Vector2Int(320, 480) })
                foreach (WorldMapExitOption[] options in new[] { legal.Take(1).ToArray(), legal, extra })
                {
                    RenderTexture target = new RenderTexture(size.x, size.y, 24);
                    RenderTexture previous = RenderTexture.active;
                    target.Create();
                    camera.targetTexture = target;
                    Texture2D capture = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                    try
                    {
                        Invoke(atlas, "HandleRouteChoicesChanged", (object)options);
                        Invoke(atlas, "InspectEdge", options[0].EdgeId);
                        yield return null;
                        Canvas.ForceUpdateCanvases();
                        ScrollRect details = GetField<ScrollRect>(atlas, "inspectorScroll");
                        Text detailsBody = GetField<Text>(atlas, "inspectorBody");
                        Text context = GetField<Text>(atlas, "runContextText");
                        Assert.That(details.viewport.rect.height, Is.GreaterThanOrEqualTo(64), "Full inspector rows at " + size);
                        Assert.That(details.viewport.rect.height, Is.GreaterThanOrEqualTo(detailsBody.fontSize * 3 + 8));
                        Assert.That(context.gameObject.activeSelf, Is.True);
                        Assert.That(context.preferredHeight, Is.LessThanOrEqualTo(context.rectTransform.rect.height + 1), context.text);
                        details.verticalNormalizedPosition = 1;
                        KeyboardMenuFocus focus = atlasObject.GetComponent<KeyboardMenuFocus>();
                        Button[] buttons = atlasObject.GetComponentsInChildren<Button>().Where(button =>
                            button.name.StartsWith("AtlasRouteButton-", StringComparison.Ordinal)).ToArray();
                        Assert.That(buttons, Has.Length.EqualTo(options.Length));
                        ScrollRect scroll = atlasObject.transform.Find("AtlasRouteBand/AtlasRouteViewport").GetComponent<ScrollRect>();
                        Text routeTitle = atlasObject.transform.Find("AtlasRouteBand/RouteTitle").GetComponent<Text>();
                        Assert.That(routeTitle.cachedTextGenerator.lineCount, Is.EqualTo(2),
                            "The route heading must keep CHOOSE and ROUTE intact at " + size);
                        int secondLineStart = routeTitle.cachedTextGenerator.lines[1].startCharIdx;
                        Assert.That(routeTitle.text.Substring(0, secondLineStart).Trim(), Is.EqualTo("CHOOSE"));
                        Assert.That(routeTitle.text.Substring(secondLineStart).Trim(), Is.EqualTo("ROUTE"));
                        Assert.That(routeTitle.preferredHeight, Is.LessThanOrEqualTo(routeTitle.rectTransform.rect.height + 1f));
                        Bounds titleBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                            scroll.viewport, routeTitle.rectTransform);
                        Assert.That(titleBounds.max.x, Is.LessThanOrEqualTo(scroll.viewport.rect.xMin - 1f),
                            "The heading must not overlap route controls at " + size);
                        foreach (Button button in buttons)
                        {
                            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(button.gameObject));
                            Invoke(atlas, "LateUpdate");
                            yield return null;
                            Canvas.ForceUpdateCanvases();
                            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, (RectTransform)button.transform);
                            Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(scroll.viewport.rect.xMin - 1f));
                            Assert.That(bounds.max.x, Is.LessThanOrEqualTo(scroll.viewport.rect.xMax + 1f));
                            Text label = button.GetComponentInChildren<Text>();
                            Assert.That(label.fontSize * canvas.scaleFactor, Is.InRange(14f, 16f));
                            Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(label.rectTransform.rect.height + 1f), label.text);
                            Assert.That(label.cachedTextGenerator.vertexCount, Is.GreaterThan(0), label.text + " at " + size);
                            focus.HandleKey(KeyCode.RightArrow);
                        }
                        Invoke(atlas, "LateUpdate");
                        if (options.Length > 2)
                        {
                            scroll.horizontalNormalizedPosition = 1f;
                            Invoke(atlas, "LateUpdate");
                            Assert.That(scroll.horizontalNormalizedPosition, Is.EqualTo(1f).Within(0.01f), "Retained focus must not undo pointer scrolling.");
                            focus.HandleKey(KeyCode.RightArrow);
                            Invoke(atlas, "LateUpdate");
                            scroll.velocity = new Vector2(-1000f, 0f);
                            buttons[0].Select();
                            Invoke(atlas, "LateUpdate");
                            Assert.That(scroll.velocity, Is.EqualTo(Vector2.zero));
                            for (int frame = 0; frame < 3; frame++) yield return null;
                            Bounds retainedBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                                scroll.viewport, (RectTransform)buttons[0].transform);
                            Assert.That(retainedBounds.min.x, Is.GreaterThanOrEqualTo(scroll.viewport.rect.xMin - 1f));
                            Assert.That(retainedBounds.max.x, Is.LessThanOrEqualTo(scroll.viewport.rect.xMax + 1f));
                        }
                        buttons[0].Select();
                        Invoke(atlas, "LateUpdate");
                        AssertRoutePreview(atlas, GetField<System.Collections.Generic.Dictionary<Button, string>>(atlas,
                            "routeButtonEdges")[buttons[0]]);
                        AssertPreviewFitsViewport(atlas);
                        AssertPreviewClearsSource(atlas, "forest.start");
                        Canvas.ForceUpdateCanvases();
                        if (size.x == 320 && options.Length == legal.Length)
                        {
                            EventSystem.current.SetSelectedGameObject(details.viewport.gameObject);
                            Assert.That(FindByPrefix(atlasObject, "RouteDirection"), Is.Null);
                            Invoke(atlas, "Resize", new Vector2(360, 480));
                            Assert.That(FindByPrefix(atlasObject, "RouteDirection"), Is.Null);
                            Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(details.viewport.gameObject));
                            Invoke(atlas, "Resize", (Vector2)size);
                            buttons[0].Select();
                            Assert.That(detailsBody.text, Does.Contain("Food - Medium").And.Contain("Medicine - Low").And.Contain("Stones - Low"));
                            float viewportHeight = details.viewport.rect.height;
                            float scrollRange = details.content.rect.height - viewportHeight;
                            Assert.That(scrollRange, Is.GreaterThan(4 * viewportHeight), "The inspector must have enough text to expose skipped pages.");
                            focus.HandleKey(KeyCode.Home);
                            Assert.That(details.verticalNormalizedPosition, Is.EqualTo(1f).Within(0.001f));
                            for (int pageIndex = 0; pageIndex < 40 && details.verticalNormalizedPosition > 0.001f; pageIndex++)
                            {
                                float beforePage = details.verticalNormalizedPosition;
                                focus.HandleKey(KeyCode.PageDown);
                                float distance = (beforePage - details.verticalNormalizedPosition) * scrollRange;
                                Assert.That(distance, Is.GreaterThan(0f).And.LessThanOrEqualTo(viewportHeight - 20f));
                                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(buttons[0].gameObject));
                            }
                            Assert.That(details.verticalNormalizedPosition, Is.EqualTo(0f).Within(0.001f));
                            focus.HandleKey(KeyCode.PageUp);
                            Assert.That(details.verticalNormalizedPosition * scrollRange,
                                Is.GreaterThan(0f).And.LessThanOrEqualTo(viewportHeight - 20f));
                            focus.HandleKey(KeyCode.Home);
                            Assert.That(GetProperty<GameSession>(manager, "Session").ActiveRun.ActiveLeg, Is.Null);
                        }
                        camera.Render();
                        Assert.That(detailsBody.canvasRenderer.cull, Is.False);
                        Assert.That(detailsBody.cachedTextGenerator.characterCountVisible, Is.GreaterThan(20));
                        RenderTexture.active = target;
                        capture.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                        capture.Apply();
                        Assert.That(capture.GetPixels32().Distinct().Count(), Is.GreaterThan(12));
                        RectTransform activeRect = (RectTransform)buttons[0].transform;
                        Vector2 activeSample = RectTransformUtility.WorldToScreenPoint(camera,
                            activeRect.TransformPoint(new Vector3(activeRect.rect.xMin + 12, activeRect.rect.yMin + 8)));
                        Color activeColor = capture.GetPixel(Mathf.FloorToInt(activeSample.x), Mathf.FloorToInt(activeSample.y));
                        Assert.That(Vector4.Distance(activeColor, (Color)new Color32(218, 166, 67, 255)), Is.LessThan(0.04f),
                            "The selected option must render its contrasting background at " + size);
                        File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "HB-M725-routes-" + options.Length + "-" + size.x + "x" + size.y + ".png"), capture.EncodeToPNG());
                        if (buttons.Length > 1)
                        {
                            buttons[0].interactable = false;
                            buttons[1].Select();
                            focus.HandleKey(KeyCode.LeftArrow);
                            Assert.That(EventSystem.current.currentSelectedGameObject, Is.Not.SameAs(buttons[0].gameObject));
                        }
                        Assert.That(GetProperty<GameSession>(manager, "Session").ActiveRun.ActiveLeg, Is.Null);
                    }
                    finally
                    {
                        camera.targetTexture = null;
                        RenderTexture.active = previous;
                        UnityEngine.Object.DestroyImmediate(capture);
                        target.Release();
                        UnityEngine.Object.DestroyImmediate(target);
                    }
                }
            }
            finally
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                UnityEngine.Object.DestroyImmediate(cameraObject);
            }
        }

        private static void AssertRoutePreview(Component atlas, string edgeId)
        {
            WorldMapSnapshot snapshot = GetField<WorldMapSnapshot>(atlas, "snapshot");
            WorldMapEdgeView edge = snapshot.Edges.Single(candidate => candidate.EdgeId == edgeId);
            var nodes = GetField<Dictionary<string, Button>>(atlas, "nodeButtons");
            var roads = GetField<Dictionary<string, Button>>(atlas, "edgeButtons");
            bool traversed = edge.DiscoveryState == EdgeDiscoveryState.Traversed;
            Button target = traversed ? nodes[edge.ToNodeId] : roads[edgeId];
            Assert.That(target.image.color, Is.EqualTo((Color)new Color32(218, 166, 67, 255)));
            Assert.That(nodes[edge.FromNodeId].image.color, Is.Not.EqualTo(target.image.color));
            if (!traversed)
            {
                Assert.That(atlas.GetComponentsInChildren<Transform>(true).Any(child => child.name == "RouteDestination"), Is.False);
                RectTransform stub = (RectTransform)target.transform;
                Assert.That(stub.rect.width, Is.EqualTo(44f).Within(0.01f));
                Vector3 heading = stub.localRotation * Vector3.right;
                if (edge.WorldDirection.EndsWith("west", StringComparison.Ordinal)) Assert.That(heading.x, Is.LessThan(0f));
                if (edge.WorldDirection.EndsWith("east", StringComparison.Ordinal)) Assert.That(heading.x, Is.GreaterThan(0f));
            }
            CanvasGroup pulse = target.transform.Find(traversed ? "RouteDestination" : "RouteDirection").GetComponent<CanvasGroup>();
            Assert.That(pulse.gameObject.activeSelf && !pulse.blocksRaycasts, Is.True);
            Vector3 scale = pulse.transform.localScale;
            SetField(atlas, "animationsEnabled", false);
            Invoke(atlas, "UpdateRouteDestinationPulse", 0.5f);
            Assert.That(pulse.alpha, Is.EqualTo(1));
            SetField(atlas, "animationsEnabled", true);
            Invoke(atlas, "UpdateRouteDestinationPulse", 0f);
            float initial = pulse.alpha;
            Invoke(atlas, "UpdateRouteDestinationPulse", 0.5f);
            Assert.That(pulse.alpha, Is.GreaterThan(initial));
            Assert.That(pulse.transform.localScale, Is.EqualTo(scale), "Pulsing must not move or resize map content.");
            SetField(atlas, "animationsEnabled", false);
            Invoke(atlas, "UpdateRouteDestinationPulse", 0f);
            Button selected = EventSystem.current.currentSelectedGameObject.GetComponent<Button>();
            Assert.That(selected.image.color, Is.EqualTo((Color)new Color32(218, 166, 67, 255)));
            Assert.That(selected.GetComponent<Outline>().enabled, Is.True);
            Assert.That(selected.transform.Find("RouteSelectionMark").gameObject.activeSelf, Is.True);
            foreach (Button alternative in selected.transform.parent.GetComponentsInChildren<Button>().Where(button => button != selected))
            {
                Assert.That(alternative.image.color, Is.EqualTo((Color)new Color32(39, 45, 42, 255)));
                Assert.That(alternative.GetComponent<Outline>().enabled, Is.False);
                Assert.That(alternative.transform.Find("RouteSelectionMark").gameObject.activeSelf, Is.False);
            }
        }

        private static WorldMapExitOption CreateOption(string direction, string edgeId)
        {
            return (WorldMapExitOption)Activator.CreateInstance(typeof(WorldMapExitOption), InstanceFlags,
                null, new object[] { new WorldEdgeDefinition(edgeId, "source", "destination", direction, "clue.fallen-trees") }, null);
        }

        private static void AssertPreviewFitsViewport(Component atlas)
        {
            Canvas.ForceUpdateCanvases();
            RectTransform viewport = GetField<RectTransform>(atlas, "mapArea");
            var frame = GetField<GameObject>(atlas, "routeDestinationMarker");
            Assert.That(frame, Is.Not.Null);
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, frame.transform);
            Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(viewport.rect.xMin - 1f));
            Assert.That(bounds.max.x, Is.LessThanOrEqualTo(viewport.rect.xMax + 1f));
            Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(viewport.rect.yMin - 1f));
            Assert.That(bounds.max.y, Is.LessThanOrEqualTo(viewport.rect.yMax + 1f));
        }

        private static void AssertPreviewClearsSource(Component atlas, string sourceId)
        {
            RectTransform map = GetField<RectTransform>(atlas, "mapContent");
            var nodes = GetField<Dictionary<string, Button>>(atlas, "nodeButtons");
            var frame = GetField<GameObject>(atlas, "routeDestinationMarker");
            Bounds source = RectTransformUtility.CalculateRelativeRectTransformBounds(map, nodes[sourceId].transform);
            Bounds preview = RectTransformUtility.CalculateRelativeRectTransformBounds(map, frame.transform);
            Assert.That(preview.Intersects(source), Is.False);
        }

        [UnityTest]
        public IEnumerator DiscoveredFixedSourceMarkerBelongsToOneRoadAndRetainsTakenState()
        {
            GameObject prefab = Resources.Load<GameObject>("Atlas/AtlasScreen");
            Component manager = CreateManager(GetField<TextAsset>(prefab.GetComponent(atlasControllerType), "worldDefinitionJson"));
            GameSession session = GetProperty<GameSession>(manager, "Session");
            const string edgeId = "road.ridge-radio-tower";
            string markerName = "AtlasToolSource-" + RadioTowerLandmark.AxeSourceId;
            session.Profile.AdvanceNodeDiscovery("forest.ridge", NodeDiscoveryState.Visited);
            session.Profile.AdvanceNodeDiscovery("landmark.radio-tower", NodeDiscoveryState.Sighted);
            session.Profile.AdvanceEdgeDiscovery(edgeId, EdgeDiscoveryState.Sighted);
            Component atlas = UnityEngine.Object.Instantiate(prefab).GetComponent(atlasControllerType);
            Invoke(atlas, "OpenReader");
            yield return null;
            Assert.That(FindByPrefix(atlas.gameObject, markerName), Is.Null);

            session.Profile.DiscoverToolSource(RadioTowerLandmark.AxeSourceId);
            Invoke(atlas, "RefreshAtlas");
            AssertNamedObjectCount(atlas.gameObject, markerName, 1);
            RectTransform available = FindByPrefix(atlas.gameObject, markerName);
            Assert.That(available.parent.name, Does.StartWith("AtlasEdge-Sighted-"));
            Assert.That((bool)Invoke(atlas, "InspectEdge", edgeId), Is.True);
            Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Does.Contain("Axe - board 5 - Available"));
            Color availableColor = available.GetComponent<Image>().color;

            session.ActiveRun.MarkToolSourceTaken(RadioTowerLandmark.AxeSourceId);
            Invoke(atlas, "RefreshAtlas");
            yield return null;
            AssertNamedObjectCount(atlas.gameObject, markerName, 1);
            Assert.That(FindByPrefix(atlas.gameObject, markerName).GetComponent<Image>().color, Is.Not.EqualTo(availableColor));
            Assert.That(GetProperty<string>(atlas, "InspectedDetails"), Does.Contain("Axe - board 5 - Taken"));
        }

        private Component CreateManager(TextAsset worldDefinition)
        {
            GameObject managerObject = new GameObject("M2.6 Atlas Manager");
            Component manager = managerObject.AddComponent(gameManagerType);
            SetField(manager, "worldDefinitionJson", worldDefinition);
            SetField(manager, "sceneLoader", (Action<string>)(_ => { }));
            Invoke(manager, "EnsurePersistence");
            GetProperty<GameSession>(manager, "Session").StartNewRun("atlas-first-checkpoint", 7,
                new RunStateConfiguration(100, 100, 0, "forest.start"));
            Assert.That((bool)Invoke(manager, "TryEnterCurrentWorldNode"), Is.True);
            return manager;
        }

        private void DestroyGameManagerSingleton()
        {
            object manager = GetStaticField(gameManagerType, "instance");
            if (manager is Component component)
                UnityEngine.Object.DestroyImmediate(component.gameObject);
            SetStaticField(gameManagerType, "instance", null);
        }

        private static void DestroyAll(Type componentType)
        {
            UnityEngine.Object[] components = UnityEngine.Object.FindObjectsByType(
                componentType,
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            foreach (UnityEngine.Object component in components)
                UnityEngine.Object.DestroyImmediate(((Component)component).gameObject);
        }

        private static void AssertNamedObjectCount(GameObject root, string prefix, int expected)
        {
            int count = root.GetComponentsInChildren<Transform>(true)
                .Count(child => child.name.StartsWith(prefix));
            Assert.That(count, Is.EqualTo(expected), prefix);
        }

        private static RectTransform FindByPrefix(GameObject root, string prefix)
        {
            Transform match = root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(child => child.name.StartsWith(prefix));
            return match as RectTransform;
        }

        private static string GetVisibleText(GameObject root)
        {
            return string.Join(
                "\n",
                root.GetComponentsInChildren<Text>(true).Select(text => text.text));
        }

        private static string FormatToken(string token)
        {
            int separator = token.LastIndexOf('.');
            string visible = separator >= 0 ? token.Substring(separator + 1) : token;
            return visible.Replace('-', ' ').Replace('_', ' ').ToUpperInvariant();
        }

        private static Type RequireType(Assembly assembly, string name)
        {
            Type type = assembly.GetType(name);
            Assert.That(type, Is.Not.Null, name + " must exist in Assembly-CSharp.");
            return type;
        }

        private static object Invoke(Component target, string methodName, params object[] arguments)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, InstanceFlags);
            Assert.That(method, Is.Not.Null, methodName + " must exist.");
            return method.Invoke(target, arguments);
        }

        private static T GetField<T>(Component target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, InstanceFlags);
            Assert.That(field, Is.Not.Null, fieldName + " must exist.");
            return (T)field.GetValue(target);
        }

        private static void SetField(Component target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, InstanceFlags);
            Assert.That(field, Is.Not.Null, fieldName + " must exist.");
            field.SetValue(target, value);
        }

        private static T GetProperty<T>(Component target, string propertyName)
        {
            PropertyInfo property = target.GetType().GetProperty(propertyName, InstanceFlags);
            Assert.That(property, Is.Not.Null, propertyName + " must exist.");
            return (T)property.GetValue(target, null);
        }

        private static object GetStaticField(Type type, string fieldName)
        {
            FieldInfo field = type.GetField(
                fieldName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(field, Is.Not.Null, fieldName + " must exist.");
            return field.GetValue(null);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(
                fieldName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(field, Is.Not.Null, fieldName + " must exist.");
            field.SetValue(null, value);
        }

        private static object InvokeStatic(Type type, string methodName)
        {
            MethodInfo method = type.GetMethod(
                methodName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(method, Is.Not.Null, methodName + " must exist.");
            return method.Invoke(null, null);
        }
    }
}