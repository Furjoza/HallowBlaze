using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.Generation;
using HallowBlaze.Core.Generation.Landmarks;
using HallowBlaze.Core.Generation.Pipeline;
using HallowBlaze.Core.Generation.Validation;
using HallowBlaze.Core.Persistence;
using HallowBlaze.Core.Persistence.Storage;
using HallowBlaze.Core.Session;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;
using HallowBlaze.Core.Turns.Resolution;
using HallowBlaze.Core.World;
using HallowBlaze.Presentation.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif
using EntityId = HallowBlaze.Core.Board.Primitives.EntityId;

namespace HallowBlaze.Tests.PlayMode
{
    internal sealed class BoardRuntimeStartupTests
    {
        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();
        private Type boardManagerType;
        private Type gameManagerType;
        private object previousPersistenceRoot;
        private string persistenceRoot;
        private float previousTimeScale;
        private bool hadHighScore;
        private int previousHighScore;

        [SetUp]
        public void SetUp()
        {
            Assembly gameAssembly = AppDomain.CurrentDomain.GetAssemblies().Single(
                assembly => assembly.GetName().Name == "Assembly-CSharp");
            boardManagerType = gameAssembly.GetType("BoardManager", true);
            gameManagerType = gameAssembly.GetType("GameManager", true);
            previousPersistenceRoot = gameManagerType.GetField("PersistenceRootOverride", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            previousTimeScale = Time.timeScale;
            hadHighScore = PlayerPrefs.HasKey("HighScore");
            previousHighScore = PlayerPrefs.GetInt("HighScore");
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = createdObjects.Count - 1; index >= 0; index--)
            {
                if (createdObjects[index] != null)
                    UnityEngine.Object.DestroyImmediate(createdObjects[index]);
            }
            createdObjects.Clear();
            foreach (UnityEngine.Object asset in createdAssets)
                if (asset != null)
                    UnityEngine.Object.DestroyImmediate(asset);
            createdAssets.Clear();
            gameManagerType.GetField("PersistenceRootOverride", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, previousPersistenceRoot);
            if (persistenceRoot != null && Directory.Exists(persistenceRoot))
                Directory.Delete(persistenceRoot, true);
            persistenceRoot = null;
            Time.timeScale = previousTimeScale;
            if (hadHighScore)
                PlayerPrefs.SetInt("HighScore", previousHighScore);
            else
                PlayerPrefs.DeleteKey("HighScore");
        }

        [UnityTest]
        public IEnumerator SuccessfulSetupPublishesCompleteRuntimeWithModelViewParity()
        {
            Component manager = CreateBoardManager();
            GameObject player = CreateObject("Player", 0, 0);
            RunState run = CreateRun();
            BoardRequest request = CreateRequest(run);

            BoardRuntime runtime = InvokeSetup(manager, request, run, player);

            Assert.That(runtime, Is.SameAs(GetProperty<BoardRuntime>(manager, "ActiveRuntime")));
            Assert.That(GetProperty<BoardRequest>(manager, "ActiveRequest"), Is.SameAs(request));
            Assert.That(runtime.RunState, Is.SameAs(run));
            Assert.That(runtime.Controller, Is.Not.Null);
            Assert.That(runtime.BoardState.Count, Is.EqualTo(6));
            Assert.That(runtime.Views, Has.Count.EqualTo(runtime.BoardState.Count));
            foreach (var entity in runtime.BoardState.GetEntities())
            {
                Vector3 viewPosition = runtime.Views[entity.Id].transform.position;
                Assert.That(viewPosition.x, Is.EqualTo(entity.Position.X));
                Assert.That(viewPosition.y, Is.EqualTo(entity.Position.Y));
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator AddressedRngRecreatesFullLayoutAfterCosmeticDrawsAndSavedContinue()
        {
            UnityEngine.Random.State previousRandom = UnityEngine.Random.state;
            try
            {
                Component manager = CreateBoardManager();
                SetField(manager, "columns", 8);
                SetField(manager, "rows", 8);
                SetCount(manager, "wallCount", 5, 9);
                SetCount(manager, "foodCount", 1, 5);
                SetCount(manager, "buriedCount", 0, 1);
                SetCount(manager, "aidCount", 0, 1);
                SetField(manager, "floorTiles", new[] { CreateObject("Floor A", 0, 0), CreateObject("Floor B", 0, 0) });
                SetField(manager, "outerWallTiles", new[] { CreateObject("Outer A", 0, 0), CreateObject("Outer B", 0, 0) });
                RunState run = CreateRun();
                run.StartLeg("edge", run.WorldNodeId, "destination", new[]
                {
                    new RouteSegmentState("segment.1", "legacy.board.v1", 1),
                    new RouteSegmentState("segment.2", "legacy.board.v1", 1)
                });
                run.TryConsumeIntro(run.ActiveLeg.LegId);
                var request = new BoardRequest(BoardAddressFactory.CreateFromState(run), run.RunSeed,
                    run.WorldNodeId, "forest", "temperate", 1);
                GameObject player = CreateObject("RNG Player", 0, 0);
                UnityEngine.Random.InitState(101);
                UnityEngine.Random.State beforeSetup = UnityEngine.Random.state;
                BoardRuntime first = InvokeSetup(manager, request, run, player);
                Assert.That(UnityEngine.Random.state, Is.EqualTo(beforeSetup), "Generation must not consume global RNG.");
                string[] baseline = GeneratedLayout(manager);
                string[] authoritative = GameplayLayout(first);
                for (int draw = 0; draw < 200; draw++)
                    UnityEngine.Random.Range(0, 1000);
                BoardRuntime second = InvokeSetup(manager, request, run, player);
                Assert.That(GeneratedLayout(manager), Is.EqualTo(baseline));
                Assert.That(GameplayLayout(second), Is.EqualTo(authoritative));
                SetField(manager, "floorTiles", new[] { CreateObject("Additional Cosmetic Variant", 0, 0) });
                BoardRuntime alteredCosmetics = InvokeSetup(manager, request, run, player);
                Assert.That(GameplayLayout(alteredCosmetics), Is.EqualTo(authoritative),
                    "Changing floor choices must not consume the gameplay stream.");
                SetField(manager, "floorTiles", new[] { CreateObject("Floor A", 0, 0), CreateObject("Floor B", 0, 0) });
                RunState restored = PersistenceJsonSerializer.DeserializeRun(PersistenceJsonSerializer.SerializeRun(run));
                var continued = new BoardRequest(BoardAddressFactory.CreateFromState(restored), restored.RunSeed,
                    restored.WorldNodeId, "forest", "temperate", 1);
                Assert.That(continued.Address, Is.EqualTo(request.Address));
                BoardRuntime resumed = InvokeSetup(manager, continued, restored, player);
                Assert.That(GeneratedLayout(manager), Is.EqualTo(baseline));
                Assert.That(GameplayLayout(resumed), Is.EqualTo(authoritative));
                yield return null;
            }
            finally
            {
                UnityEngine.Random.state = previousRandom;
            }
        }

        [UnityTest]
        public IEnumerator LegacyRngPreservesSeededPlacementAfterV3RoundTrip()
        {
            Component manager = CreateBoardManager();
            SetField(manager, "columns", 8);
            SetField(manager, "rows", 8);
            SetCount(manager, "foodCount", 3, 3);
            SetField(manager, "groundFoodTiles", new[] { CreateObject("Legacy Food", 0, 0) });
            RunState run = new RunState("legacy-layout", 54321,
                new RunStateConfiguration(100, 100, 0, "forest.start"),
                RunState.LegacyRandomAlgorithmId, RunState.LegacyRandomAlgorithmVersion);
            BoardRequest request = CreateRequest(run);
            var reference = new System.Random(request.BoardSeed);
            var available = new List<GridPosition>();
            for (int column = 1; column < 7; column++)
                for (int row = 1; row < 7; row++)
                    available.Add(new GridPosition(column, row));
            reference.Next(0, 1);
            reference.Next(3, 4);
            var expected = new List<GridPosition>();
            for (int index = 0; index < 3; index++)
            {
                int selected = reference.Next(0, available.Count);
                expected.Add(available[selected]);
                available.RemoveAt(selected);
                reference.Next(0, 1);
            }
            GameObject player = CreateObject("Legacy Player", 0, 0);
            foreach (RunState boundary in new[] { run,
                PersistenceJsonSerializer.DeserializeRun(PersistenceJsonSerializer.SerializeRun(run)) })
            {
                BoardRuntime runtime = InvokeSetup(manager, request, boundary, player);
                Assert.That(runtime.BoardState.GetEntities()
                    .Where(entity => runtime.Views[entity.Id].name.StartsWith("Legacy Food", StringComparison.Ordinal))
                    .Select(entity => entity.Position), Is.EquivalentTo(expected));
            }
            yield return null;
        }

        /// <summary>Ordinary setup retains blueprint identity, initial state, enemy rules and view parity across Continue and cosmetic changes.</summary>
        [UnityTest]
        public IEnumerator OrdinarySetupBuildsViewsFromValidatedBlueprintAndContinuesIdentically([Values(1, 2, 3, 4, 5, 6)] int version)
        {
            UnityEngine.Random.State previousRandom = UnityEngine.Random.state;
            try
            {
                Component manager = CreateOrdinaryBoardManager();
                RunState run = CreateRun();
                run.StartLeg("edge", run.WorldNodeId, "destination", new[]
                {
                    new RouteSegmentState("ordinary.segment", OrdinaryBoardGenerator.ConfigurationId, version)
                });
                var request = new BoardRequest(BoardAddressFactory.CreateFromState(run), run.RunSeed,
                    run.WorldNodeId, "forest", "temperate", 1);
                GameObject player = CreateObject("Ordinary Player", 0, 0);
                UnityEngine.Random.InitState(987);
                UnityEngine.Random.State beforeSetup = UnityEngine.Random.state;
                BoardRuntime first = InvokeSetup(manager, request, run, player);
                BoardBlueprint blueprint = GetProperty<BoardBlueprint>(manager, "ActiveBlueprint");
                Assert.That(blueprint, Is.Not.Null);
                Assert.That(BoardValidator.Validate(blueprint, OrdinaryBoardContent.CreateCatalog()).IsValid, Is.True);
                Assert.That(UnityEngine.Random.state, Is.EqualTo(beforeSetup));
                Assert.That(first.BoardState.GetEntities(), Is.EqualTo(blueprint.Entities));
                Assert.That(first.Views.Count, Is.EqualTo(blueprint.Entities.Count));
                foreach (var entity in blueprint.Entities)
                {
                    Assert.That(first.Views[entity.Id].transform.position,
                        Is.EqualTo(new Vector3(entity.Position.X, entity.Position.Y, 0)));
                    if (entity.Definition.Kind.Equals(EntityKind.Enemy))
                        Assert.That(first.Enemies.Single(enemy => enemy.ActorId.Equals(entity.Id)).Definition.Damage,
                            Is.EqualTo(entity.Definition.ContentId == OrdinaryBoardContent.Enemy10Id ? 10 : 20));
                }
                string fingerprint = blueprint.ContentHash;
                UnityEngine.Random.Range(0, 9999);
                SetField(manager, "floorTiles", new[] { CreateObject("Cosmetic floor alternative", 0, 0) });
                RunState restored = PersistenceJsonSerializer.DeserializeRun(PersistenceJsonSerializer.SerializeRun(run));
                BoardRuntime resumed = InvokeSetup(manager, request, restored, player);
                Assert.That(first.IsDisposed, Is.True);
                Assert.That(GetProperty<BoardBlueprint>(manager, "ActiveBlueprint").ContentHash, Is.EqualTo(fingerprint));
                Assert.That(resumed.BoardState.GetEntities(), Is.EqualTo(blueprint.Entities));
                Assert.That(run.Health, Is.EqualTo(100));
                Assert.That(run.Satiety, Is.EqualTo(100));
                yield return null;
            }
            finally { UnityEngine.Random.state = previousRandom; }
        }

        /// <summary>Missing ordinary mappings restore the player and cannot publish a blueprint, runtime or partial board.</summary>
        [UnityTest]
        public IEnumerator OrdinaryMappingFailureDoesNotPublishOrMovePlayer()
        {
            Component manager = CreateOrdinaryBoardManager();
            RunState run = CreateRun();
            run.StartLeg("edge", run.WorldNodeId, "destination", new[]
            {
                new RouteSegmentState("ordinary.segment", OrdinaryBoardGenerator.ConfigurationId, 1)
            });
            var request = new BoardRequest(BoardAddressFactory.CreateFromState(run), run.RunSeed,
                run.WorldNodeId, "forest", "temperate", 1);
            GameObject player = CreateObject("Player on failed setup", 2, 2);
            SetField(manager, "wallTiles", Array.Empty<GameObject>());
            TargetInvocationException failure = Assert.Throws<TargetInvocationException>(() => InvokeSetup(manager, request, run, player));
            Assert.That(failure.InnerException, Is.TypeOf<BoardRuntimeCompositionException>());
            Assert.That(GetProperty<BoardBlueprint>(manager, "ActiveBlueprint"), Is.Null);
            Assert.That(GetProperty<BoardRuntime>(manager, "ActiveRuntime"), Is.Null);
            Assert.That(GetProperty<BoardRequest>(manager, "ActiveRequest"), Is.Null);
            Assert.That(player.transform.position, Is.EqualTo(new Vector3(2, 2, 0)));
            Assert.That(run.Health, Is.EqualTo(100));
            Assert.That(run.Satiety, Is.EqualTo(100));
            yield return null;
            Assert.That(manager.transform.childCount, Is.Zero);
        }

        private Component CreateOrdinaryBoardManager()
        {
            Component manager = CreateBoardManager();
            SetField(manager, "columns", 8);
            SetField(manager, "rows", 8);
            GameObject food = CreateObject("Ordinary food prefab", 0, 0);
            GameObject soda = CreateObject("Ordinary soda prefab", 0, 0);
            soda.tag = "Soda";
            SetField(manager, "groundFoodTiles", new[] { food, soda });
            SetField(manager, "bushFoodTiles", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tiles/Blueberries.prefab"));
            SetField(manager, "buriedFoodTiles", new[] { AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tiles/Carrot.prefab") });
            SetField(manager, "aidTiles", new[] { AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tiles/AidKit.prefab") });
            var enemies = new List<GameObject>();
            foreach (int damage in new[] { 10, 20 })
            {
                GameObject enemy = CreateObject("Ordinary enemy " + damage, 0, 0);
                SetField(enemy.AddComponent(boardManagerType.Assembly.GetType("Enemy", true)), "playerDamage", damage);
                enemies.Add(enemy);
            }
            SetField(manager, "enemyTiles", enemies.ToArray());
            return manager;
        }

        /// <summary>Food gains/removal agree in both replay modes; new berries require clearing a blocking bush before collection.</summary>
        [UnityTest]
        public IEnumerator ProductionFoodVarietiesCollectOnceWithExactHudGains([Values(4, 6)] int version)
        {
            foreach (bool animations in new[] { true, false })
                foreach (string foodId in new[] { OrdinaryBoardContent.BerryFoodId, OrdinaryBoardContent.CarrotFoodId })
                {
                    Component manager = CreateOrdinaryBoardManager();
                    Component authored = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GameManager.prefab").GetComponent(boardManagerType);
                    foreach (string field in new[] { "floorTiles", "outerWallTiles", "wallTiles", "groundFoodTiles", "enemyTiles" })
                        SetField(manager, field, GetManagerField<GameObject[]>(authored, field));
                    SetField(manager, "exit", GetManagerField<GameObject>(authored, "exit"));
                    GameObject player = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab"));
                    createdObjects.Add(player);
                    Component hud = player.GetComponent(boardManagerType.Assembly.GetType("PlayerScript", true));
                    var foodText = CreateObject("Food gain", 0, 0).AddComponent<UnityEngine.UI.Text>();
                    SetField(hud, "foodText", foodText);
                    BoardRuntime runtime = null;
                    BoardEntityState item = null;
                    for (int seed = 0; seed < 32 && item == null; seed++)
                    {
                        var run = new RunState("resource-view-" + seed, seed, new RunStateConfiguration(100, 100, 0, "forest.start"));
                        run.StartLeg("edge", run.WorldNodeId, "destination", new[]
                        {
                            new RouteSegmentState("ordinary.segment", OrdinaryBoardGenerator.ConfigurationId, version)
                        });
                        var request = new BoardRequest(BoardAddressFactory.CreateFromState(run), run.RunSeed,
                            run.WorldNodeId, "forest", "temperate", 1);
                        runtime = InvokeSetup(manager, request, run, player);
                        item = runtime.BoardState.GetEntities().FirstOrDefault(entity => entity.Definition.ContentId == foodId);
                    }
                    Assert.That(item, Is.Not.Null, foodId);
                    GameObject itemView = runtime.Views[item.Id];
                    string prefab = foodId == OrdinaryBoardContent.BerryFoodId ? "Blueberries" : "Carrot";
                    Assert.That(itemView.GetComponent<SpriteRenderer>().sprite,
                        Is.SameAs(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tiles/" + prefab + ".prefab").GetComponent<SpriteRenderer>().sprite));
                    if (foodId == OrdinaryBoardContent.BerryFoodId && version < 6)
                    {
                        Transform bush = itemView.transform.Find("Berry bush");
                        Assert.That(bush, Is.Not.Null);
                        SpriteRenderer foliage = bush.GetComponent<SpriteRenderer>();
                        Assert.That(foliage.sprite, Is.SameAs(GetManagerField<GameObject[]>(authored, "wallTiles")[0].GetComponent<SpriteRenderer>().sprite));
                        Assert.That(foliage.sortingOrder, Is.LessThan(itemView.GetComponent<SpriteRenderer>().sortingOrder));
                        Assert.That(bush.GetComponentsInChildren<Collider2D>(), Is.Empty);
                        Assert.That(runtime.BoardState.TryGetEntity(BoardLayer.Obstacle, item.Position, out _), Is.False);
                    }
                    Direction step = Direction.East;
                    bool positioned = false;
                    foreach (Direction direction in new[] { Direction.East, Direction.West, Direction.North, Direction.South })
                    {
                        GridPosition cell = item.Position.Move(direction);
                        if (!runtime.BoardState.TryGetEntity(BoardLayer.Terrain, cell, out _) ||
                            runtime.BoardState.TryGetEntity(BoardLayer.Obstacle, cell, out _) ||
                            runtime.BoardState.TryGetEntity(BoardLayer.Item, cell, out _)) continue;
                        positioned = runtime.BoardState.TryMove(runtime.PlayerId, cell);
                        if (!positioned) continue;
                        step = direction.Equals(Direction.East) ? Direction.West : direction.Equals(Direction.West) ? Direction.East :
                            direction.Equals(Direction.North) ? Direction.South : Direction.North;
                        break;
                    }
                    Assert.That(positioned, Is.True);
                    var sinks = new ResourceFeedback();
                    using (var presenter = new BoardEventPresenter(runtime, (IRunHud)hud, sinks, sinks,
                        diagnostic => Assert.Fail(diagnostic.ToString())))
                    {
                        presenter.AnimationsEnabled = animations;
                        presenter.SynchronizeFromState();
                        presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Setup, false);
                        if (foodId == OrdinaryBoardContent.BerryFoodId && version >= 6)
                        {
                            Assert.That(itemView.transform.Find("Berry bush"), Is.Null, "The bush must be a real domain obstacle, not item decoration.");
                            Assert.That(runtime.BoardState.TryGetEntity(BoardLayer.Obstacle, item.Position, out BoardEntityState bush), Is.True);
                            GameObject bushView = runtime.Views[bush.Id];
                            Assert.That(bushView.activeSelf, Is.True);
                            CommandSubmission blocked = presenter.Coordinator.SubmitAsync(new MoveCommand(step)).Result;
                            Assert.That(blocked.Status, Is.EqualTo(CommandSubmissionStatus.Rejected));
                            Assert.That(runtime.RunState.Satiety, Is.EqualTo(100));
                            Assert.That(runtime.BoardState.TryGetEntity(item.Id, out _), Is.True);
                            Assert.That(runtime.BoardState.TryGetEntity(runtime.PlayerId, out BoardEntityState playerState), Is.True);
                            Assert.That(playerState.Position, Is.Not.EqualTo(item.Position));
                            Assert.That(sinks.Events.OfType<FoodRestoredEvent>(), Is.Empty);
                            int frame = 1000000;
                            for (int work = 0; work < runtime.ClearingRules.RequiredWork; work++)
                            {
                                var picker = presenter.InteractionDisplay;
                                picker.SampleInputAsync(key => key == KeyCode.F, frame++);
                                Assert.That(picker.IsOpen, Is.True);
                                Assert.That(picker.Options.Any(option => option.TargetId.Equals(item.Id)), Is.False, "Berries cannot be collected through the bush.");
                                int clear = picker.Options.ToList().FindIndex(option => option.TargetId.Equals(bush.Id) && option.ActionId == "clear");
                                Assert.That(picker.Select(clear), Is.True);
                                Task<CommandSubmission> clearing = picker.SampleInputAsync(key => key == KeyCode.Space, frame++);
                                while (!clearing.IsCompleted) yield return null;
                                Assert.That(clearing.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                                Assert.That(runtime.BoardState.TryGetEntity(item.Id, out _), Is.True);
                                Assert.That(sinks.Events.OfType<FoodRestoredEvent>(), Is.Empty);
                                yield return null;
                            }
                            Assert.That(runtime.BoardState.TryGetEntity(bush.Id, out _), Is.False);
                            Assert.That(bushView.activeSelf, Is.False);
                            Assert.That(itemView.activeSelf, Is.True);
                            presenter.SynchronizeFromState();
                            Assert.That(bushView.activeSelf, Is.False);
                        }
                        int beforePickup = runtime.RunState.Satiety;
                        player.GetComponent<Animator>().Update(0f);
                        CaptureLandmark(runtime, new Vector2Int(1280, 720), prefab + "-before-" + animations, "HB-M715");
                        Task<CommandSubmission> pending = presenter.Coordinator.SubmitAsync(new MoveCommand(step));
                        while (!pending.IsCompleted) yield return null;
                        Assert.That(pending.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                        int reward = foodId == OrdinaryBoardContent.BerryFoodId ? 10 : 15;
                        Assert.That(runtime.RunState.Satiety, Is.EqualTo(beforePickup + reward - 1));
                        Assert.That(foodText.text, Is.EqualTo("Satiety: " + (beforePickup + reward - 1) + " +" + reward));
                        Assert.That(itemView.activeSelf, Is.False);
                        Assert.That(runtime.BoardState.TryGetEntity(item.Id, out _), Is.False);
                        Assert.That(sinks.Events.OfType<FoodRestoredEvent>().Single().Amount, Is.EqualTo(reward));
                        int before = runtime.RunState.Satiety;
                        Assert.That(presenter.Coordinator.SubmitAsync(new InteractCommand(item.Id)).Result.Status,
                            Is.EqualTo(CommandSubmissionStatus.Rejected));
                        presenter.SynchronizeFromState();
                        Assert.That(runtime.RunState.Satiety, Is.EqualTo(before));
                        Assert.That(itemView.activeSelf, Is.False);
                        Assert.That(foodText.text, Is.EqualTo("Satiety: " + before));
                        CaptureLandmark(runtime, new Vector2Int(1280, 720), prefab + "-after-" + animations, "HB-M715");
                    }
                }
        }

        /// <summary>Production medical items are used only through a conscious keyboard command and replay once within the checkpoint boundary.</summary>
        [UnityTest]
        public IEnumerator ProductionFirstAidKeyboardUseAndCheckpointRecovery([Values(95, 100)] int initialHealth)
        {
            foreach (bool animations in new[] { true, false })
            {
                Component manager = CreateOrdinaryBoardManager();
                Component authored = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GameManager.prefab").GetComponent(boardManagerType);
                foreach (string field in new[] { "floorTiles", "outerWallTiles", "wallTiles", "groundFoodTiles", "enemyTiles", "aidTiles" })
                    SetField(manager, field, GetManagerField<GameObject[]>(authored, field));
                SetField(manager, "exit", GetManagerField<GameObject>(authored, "exit"));
                GameObject player = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab"));
                createdObjects.Add(player);
                Component hud = player.GetComponent(boardManagerType.Assembly.GetType("PlayerScript", true));
                var healthText = CreateObject("Medical gain", 0, 0).AddComponent<UnityEngine.UI.Text>();
                SetField(hud, "healthText", healthText);
                BoardRuntime runtime = null;
                BoardEntityState kit = null;
                for (int seed = 0; seed < 32 && kit == null; seed++)
                {
                    var run = new RunState("medical-view-" + seed, seed, new RunStateConfiguration(initialHealth, 100, 0, "forest.start"));
                    run.StartLeg("edge", run.WorldNodeId, "destination", new[]
                    {
                        new RouteSegmentState("medical.segment", OrdinaryBoardGenerator.ConfigurationId, 5)
                    });
                    var request = new BoardRequest(BoardAddressFactory.CreateFromState(run), run.RunSeed,
                        run.WorldNodeId, "forest", "temperate", 1);
                    runtime = InvokeSetup(manager, request, run, player);
                    kit = runtime.BoardState.GetEntities().FirstOrDefault(entity => entity.Definition.ContentId == FirstAidInteractionAction.ContentId);
                }
                Assert.That(kit, Is.Not.Null);
                Assert.That(runtime.Views[kit.Id].GetComponent<SpriteRenderer>().sprite,
                    Is.SameAs(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tiles/AidKit.prefab").GetComponent<SpriteRenderer>().sprite));
                Assert.That(runtime.BoardState.TryMove(runtime.PlayerId, kit.Position), Is.True);
                string boundaryJson = PersistenceJsonSerializer.SerializeRun(runtime.RunState);
                BoardRequest boundaryRequest = runtime.Request;
                BoardBlueprint blueprint = GetProperty<BoardBlueprint>(manager, "ActiveBlueprint");
                string appliedStateJson = null;
                var sinks = new ResourceFeedback();
                using (var presenter = new BoardEventPresenter(runtime, (IRunHud)hud, sinks, sinks,
                    diagnostic => Assert.Fail(diagnostic.ToString())))
                {
                    presenter.AnimationsEnabled = animations;
                    presenter.SynchronizeFromState();
                    presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Setup, false);
                    var picker = presenter.InteractionDisplay;
                    int frame = 1000000;
                    Assert.That(picker.SampleInputAsync(key => key == KeyCode.F, frame++).Result.Status, Is.EqualTo(CommandSubmissionStatus.NoCommand));
                    Assert.That(picker.IsOpen, Is.True);
                    picker.SampleInputAsync(key => key == KeyCode.E, frame++);
                    if (initialHealth >= 100)
                    {
                        Assert.That(picker.Options.Single(option => option.TargetId.Equals(kit.Id)).IsAvailable, Is.False);
                        int kitIndex = picker.Options.ToList().FindIndex(option => option.TargetId.Equals(kit.Id));
                        Assert.That(picker.GetUnavailableReason(kitIndex), Is.EqualTo("Health is full - first aid is not needed."));
                        Assert.That(picker.SelectedIndex < 0 || !picker.Options[picker.SelectedIndex].TargetId.Equals(kit.Id), Is.True);
                        picker.Cancel();
                        yield return null;
                        Assert.That(presenter.Coordinator.SubmitAsync(new InteractCommand(kit.Id, kit.Position, FirstAidInteractionAction.ActionId)).Result.Status,
                            Is.EqualTo(CommandSubmissionStatus.Rejected));
                        Assert.That(runtime.RunState.Health, Is.EqualTo(initialHealth));
                        Assert.That(runtime.RunState.Satiety, Is.EqualTo(100));
                        Assert.That(runtime.BoardState.TryGetEntity(kit.Id, out _), Is.True);
                        Assert.That(runtime.Views[kit.Id].activeSelf, Is.True);
                        Assert.That(sinks.Events, Is.Empty);
                        Assert.That(presenter.Coordinator.CanSubmit, Is.True);
                        continue;
                    }
                    Assert.That(picker.SelectedIndex, Is.GreaterThanOrEqualTo(0));
                    Assert.That(picker.Options[picker.SelectedIndex].ActionId, Is.EqualTo(FirstAidInteractionAction.ActionId));
                    Assert.That(picker.GetOptionLabel(picker.SelectedIndex), Does.Contain("Health").And.Contain("Satiety -1").And.Contain("Noise 4"));
                    Assert.That(runtime.RunState.Health, Is.EqualTo(95));
                    player.GetComponent<Animator>().Update(0f);
                    CaptureLandmark(runtime, new Vector2Int(1280, 720), "aid-before-" + animations, "HB-M716");
                    Task<CommandSubmission> pending = picker.SampleInputAsync(key => key == KeyCode.Space, frame++);
                    while (!pending.IsCompleted) yield return null;
                    Assert.That(pending.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                    Assert.That(runtime.RunState.Health, Is.EqualTo(100));
                    Assert.That(runtime.RunState.Satiety, Is.EqualTo(99));
                    Assert.That(healthText.text, Is.EqualTo("Health: 100 +5"));
                    Assert.That(runtime.Views[kit.Id].activeSelf, Is.False);
                    Assert.That(runtime.BoardState.TryGetEntity(kit.Id, out _), Is.False);
                    Assert.That(sinks.Events.OfType<HealthRestoredEvent>().Single().Amount, Is.EqualTo(5));
                    Assert.That(picker.SampleInputAsync(key => key == KeyCode.Space, frame++).Result.Status, Is.EqualTo(CommandSubmissionStatus.NoCommand));
                    yield return null;
                    CommandSubmission duplicate = presenter.Coordinator.SubmitAsync(new InteractCommand(kit.Id, kit.Position, FirstAidInteractionAction.ActionId)).Result;
                    Assert.That(duplicate.Status, Is.EqualTo(CommandSubmissionStatus.Rejected));
                    presenter.SynchronizeFromState();
                    Assert.That(healthText.text, Is.EqualTo("Health: 100"));
                    Assert.That(runtime.RunState.Health, Is.EqualTo(100));
                    Assert.That(runtime.RunState.Satiety, Is.EqualTo(99));
                    CaptureLandmark(runtime, new Vector2Int(1280, 720), "aid-after-" + animations, "HB-M716");
                    appliedStateJson = PersistenceJsonSerializer.SerializeRun(runtime.RunState);
                }
                RunState restored = PersistenceJsonSerializer.DeserializeRun(boundaryJson);
                BoardRuntime resumed = InvokeSetup(manager, boundaryRequest, restored, player);
                Assert.That(GetProperty<BoardBlueprint>(manager, "ActiveBlueprint"), Is.EqualTo(blueprint));
                Assert.That(restored.Health, Is.EqualTo(95), "Continue restores the pre-board checkpoint, not uncommitted healing.");
                Assert.That(restored.Satiety, Is.EqualTo(100));
                Assert.That(resumed.BoardState.TryGetEntity(kit.Id, out _), Is.True);
                RunState applied = PersistenceJsonSerializer.DeserializeRun(appliedStateJson);
                BoardRuntime appliedReload = InvokeSetup(manager, boundaryRequest, applied, player);
                Assert.That(applied.Health, Is.EqualTo(100), "Loading serialized totals cannot apply another healing effect.");
                Assert.That(applied.Satiety, Is.EqualTo(99));
                Assert.That(appliedReload.BoardState.TryMove(appliedReload.PlayerId, kit.Position), Is.True);
                Assert.That(appliedReload.Controller.Resolve(new InteractCommand(kit.Id, kit.Position, FirstAidInteractionAction.ActionId)).Accepted, Is.False);
                Assert.That(applied.Health, Is.EqualTo(100));
                Assert.That(applied.Satiety, Is.EqualTo(99));
            }
        }

        private sealed class ResourceFeedback : ITurnFeedback, IBoardOutcomeSink
        {
            public readonly List<GameEvent> Events = new List<GameEvent>();
            public void ShowRejection(CommandRejectionCode reason) { }
            public void ShowEvent(GameEvent gameEvent) => Events.Add(gameEvent);
            public bool TryNotify(BoardRequest request, GameEvent outcome) => true;
        }

        /// <summary>Version-2 runtime retains blueprint and recovery diagnostics across a serialized Continue boundary.</summary>
        [UnityTest]
        public IEnumerator OrdinaryPipelineVersionTwoContinuesWithIdenticalSelection()
        {
            Component manager = CreateOrdinaryBoardManager();
            var run = new RunState("pipeline-runtime", 77, new RunStateConfiguration(100, 100, 3, "forest.start"));
            run.StartLeg("edge", run.WorldNodeId, "destination", new[]
            {
                new RouteSegmentState("pipeline.segment", OrdinaryBoardGenerator.ConfigurationId, 2)
            });
            var request = new BoardRequest(BoardAddressFactory.CreateFromState(run), run.RunSeed, run.WorldNodeId, "forest", "temperate", 4);
            GameObject player = CreateObject("Pipeline player", 0, 0);
            BoardRuntime first = InvokeSetup(manager, request, run, player);
            BoardGenerationResult result = GetProperty<BoardGenerationResult>(manager, "ActiveGenerationResult");
            Assert.That(result, Is.Not.Null);
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Attempts.Count, Is.InRange(1, 10));
            Assert.That(first.BoardState.GetEntities(), Is.EqualTo(result.Blueprint.Entities));
            foreach (var entity in result.Blueprint.Entities)
                Assert.That(first.Views[entity.Id].transform.position, Is.EqualTo(new Vector3(entity.Position.X, entity.Position.Y, 0)));
            RunState restored = PersistenceJsonSerializer.DeserializeRun(PersistenceJsonSerializer.SerializeRun(run));
            BoardRuntime second = InvokeSetup(manager, request, restored, player);
            BoardGenerationResult continued = GetProperty<BoardGenerationResult>(manager, "ActiveGenerationResult");
            Assert.That(continued.Blueprint, Is.EqualTo(result.Blueprint));
            Assert.That(continued.ToString(), Is.EqualTo(result.ToString()));
            Assert.That(first.IsDisposed, Is.True);
            Assert.That(second.Request.Address, Is.EqualTo(request.Address));
            Assert.That(run.Satiety, Is.EqualTo(100));
            Assert.That(run.Health, Is.EqualTo(100));
            yield return null;
        }

        /// <summary>A forced authored fallback composes the same independent runtime and view bindings as a generated result.</summary>
        [UnityTest]
        public IEnumerator ForcedFallbackBuildsRuntimeWithoutLosingModelData()
        {
            var run = new RunState("fallback-runtime", 77, new RunStateConfiguration(100, 100, 3, "forest.start"));
            run.StartLeg("edge", run.WorldNodeId, "destination", new[]
            {
                new RouteSegmentState("fallback.segment", OrdinaryBoardGenerator.ConfigurationId, 2)
            });
            var request = new BoardRequest(BoardAddressFactory.CreateFromState(run), run.RunSeed, run.WorldNodeId, "forest", "temperate", 4);
            var input = new BoardGenerationRequest(request.Address, OrdinaryBoardContent.CreateConfiguration(request.Address),
                OrdinaryBoardContent.CreateCatalog(), run.RunSeed);
            BoardGenerationResult result = BoardGenerationPipeline.Generate(input, (_, __) => null, OrdinaryBoardFallbacks.CreateLibrary());
            Assert.That(result.UsedFallback, Is.True, result.ToString());
            Assert.That(result.Attempts.Count, Is.EqualTo(9));
            var views = result.Blueprint.Entities.ToDictionary(entity => entity.Id,
                entity => CreateObject(entity.Definition.ContentId, entity.Position.X, entity.Position.Y));
            using (BoardRuntime runtime = BlueprintBoardRuntimeComposer.Compose(request, run, result.Blueprint, input.Catalog, views))
            {
                Assert.That(runtime.BoardState.GetEntities(), Is.EqualTo(result.Blueprint.Entities));
                Assert.That(runtime.Views.Count, Is.EqualTo(result.Blueprint.Entities.Count));
                Assert.That(runtime.Enemies.Count, Is.EqualTo(2));
                Assert.That(runtime.Enemies.All(enemy => enemy.LockedIntent != null), Is.True);
                Assert.That(runtime.Controller.Resolve(new WaitCommand()).Accepted, Is.True);
                Assert.That(run.Satiety, Is.EqualTo(99));
            }
            yield return null;
        }

        /// <summary>Ordinary enemy variants retain their initial intent and execute only through the one runtime controller.</summary>
        [UnityTest]
        public IEnumerator OrdinaryEnemiesUseBlueprintRulesAndOneTurnController()
        {
            Component manager = CreateOrdinaryBoardManager();
            GameObject player = CreateObject("Ordinary enemy-test player", 0, 0);
            foreach (int day in new[] { 2, 4, 10 })
            {
                var run = new RunState("ordinary-day-" + day, 77,
                    new RunStateConfiguration(100, 100, day - 1, "forest.start"));
                run.StartLeg("edge", run.WorldNodeId, "destination", new[]
                {
                    new RouteSegmentState("ordinary.segment", OrdinaryBoardGenerator.ConfigurationId, 1)
                });
                var request = new BoardRequest(BoardAddressFactory.CreateFromState(run), run.RunSeed,
                    run.WorldNodeId, "forest", "temperate", day);
                BoardRuntime runtime = InvokeSetup(manager, request, run, player);
                BoardBlueprint blueprint = GetProperty<BoardBlueprint>(manager, "ActiveBlueprint");
                string hash = blueprint.ContentHash;
                Assert.That(runtime.Enemies.Count, Is.EqualTo(OrdinaryBoardContent.CreateConfiguration(request.Address).EnemyCount.Minimum));
                foreach (ShamblerState enemy in runtime.Enemies)
                {
                    var entity = blueprint.Entities.Single(candidate => candidate.Id.Equals(enemy.ActorId));
                    Component artwork = runtime.Views[enemy.ActorId].GetComponent(boardManagerType.Assembly.GetType("Enemy", true));
                    Assert.That(artwork.GetType().GetField("playerDamage").GetValue(artwork), Is.EqualTo(enemy.Definition.Damage));
                    Assert.That(enemy.Definition.Damage, Is.EqualTo(entity.Definition.ContentId == OrdinaryBoardContent.Enemy10Id ? 10 : 20));
                    Assert.That(enemy.LockedIntent, Is.Not.Null);
                }
                TurnController controller = runtime.Controller;
                Assert.That(controller.Resolve(new WaitCommand()).Accepted, Is.True);
                Assert.That(run.Satiety, Is.EqualTo(99));
                Assert.That(run.Health, Is.EqualTo(100));
                Assert.That(runtime.Enemies.All(enemy => enemy.Phase == ShamblerPhase.Rest), Is.True);
                Assert.That(runtime.Controller, Is.SameAs(controller));
                Assert.That(blueprint.ContentHash, Is.EqualTo(hash));
                yield return null;
            }
        }

        /// <summary>A future generation version is rejected without leaving the previous runtime or its blueprint published.</summary>
        [UnityTest]
        public IEnumerator OrdinaryUnsupportedVersionReleasesThePreviousRuntime()
        {
            Component manager = CreateOrdinaryBoardManager();
            RunState run = CreateRun();
            run.StartLeg("edge", run.WorldNodeId, "destination", new[]
            {
                new RouteSegmentState("ordinary.segment", OrdinaryBoardGenerator.ConfigurationId, 1)
            });
            var request = new BoardRequest(BoardAddressFactory.CreateFromState(run), run.RunSeed,
                run.WorldNodeId, "forest", "temperate", 1);
            GameObject player = CreateObject("Version-test player", 0, 0);
            BoardRuntime previous = InvokeSetup(manager, request, run, player);
            var address = new BoardAddress(request.Address.RunId, request.Address.LegId, request.Address.EdgeId,
                request.Address.SegmentId, request.Address.DayNumber, OrdinaryBoardGenerator.ConfigurationId, 3, request.BoardSeed);
            var unsupported = new BoardRequest(address, run.RunSeed, run.WorldNodeId, "forest", "temperate", 1);
            Assert.Throws<TargetInvocationException>(() => InvokeSetup(manager, unsupported, run, player));
            Assert.That(previous.IsDisposed, Is.True);
            Assert.That(GetProperty<BoardBlueprint>(manager, "ActiveBlueprint"), Is.Null);
            Assert.That(GetProperty<BoardRuntime>(manager, "ActiveRuntime"), Is.Null);
            Assert.That(GetProperty<BoardRequest>(manager, "ActiveRequest"), Is.Null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ProductionEnemyBatch_InitializesBeforeInputAndUsesSoleController()
        {
            foreach (int damage in new[] { 10, 20 })
            {
                Component manager = CreateBoardManager();
                SetField(manager, "columns", 4);
                SetField(manager, "rows", 4);
                GameObject prefab = CreateObject("Enemy " + damage + " Prefab", 0, 0);
                Component artwork = prefab.AddComponent(boardManagerType.Assembly.GetType("Enemy", true));
                SetField(artwork, "playerDamage", damage);
                SetField(manager, "enemyTiles", new[] { prefab });
                GameObject player = CreateObject("Player " + damage, 0, 0);
                RunState run = CreateRun();
                BoardRequest request = CreateRequest(run, 2);
                BoardRuntime runtime = InvokeSetup(manager, request, run, player);
                TurnController controller = runtime.Controller;
                IReadOnlyList<ShamblerState> oldRoster = runtime.Enemies;
                Assert.That(oldRoster, Has.Count.EqualTo(1));
                ShamblerState enemy = oldRoster[0];
                Assert.That(enemy.Definition.Damage, Is.EqualTo(damage));
                Assert.That(enemy.Phase, Is.EqualTo(ShamblerPhase.Active));
                Assert.That(enemy.LockedIntent.Kind, Is.EqualTo(EnemyIntentKind.Move));
                Assert.That(enemy.LockedIntent.ActorId, Is.EqualTo(enemy.ActorId));
                Assert.That(runtime.Views[enemy.ActorId].activeInHierarchy, Is.True);
                GridPosition source = runtime.BoardState.GetEntities().Single(entity => entity.Id.Equals(enemy.ActorId)).Position;
                GridPosition target = enemy.LockedIntent.TargetPosition.Value;
                EnemyIntent initialPlan = enemy.LockedIntent;
                yield return null;
                Assert.That(enemy.LockedIntent, Is.SameAs(initialPlan));
                Assert.That(run.Health, Is.EqualTo(100));
                Assert.That(run.Satiety, Is.EqualTo(100));

                Assert.That(controller.Resolve(new MoveCommand(Direction.West)).Accepted, Is.False);
                Assert.That(enemy.LockedIntent, Is.SameAs(initialPlan));
                TurnResult turn = controller.Resolve(new WaitCommand());
                Assert.That(turn.Accepted, Is.True);
                Assert.That(turn.Events.OfType<ActionCostAppliedEvent>().Count(), Is.EqualTo(1));
                Assert.That(runtime.BoardState.GetEntities().Single(entity => entity.Id.Equals(enemy.ActorId)).Position,
                    Is.EqualTo(target));
                Assert.That(enemy.Phase, Is.EqualTo(ShamblerPhase.Rest));
                Assert.That(enemy.LockedIntent.Kind, Is.EqualTo(EnemyIntentKind.Wait));
                Assert.That(run.Satiety, Is.EqualTo(99));
                Assert.That(runtime.Controller, Is.SameAs(controller));
                Assert.That(runtime.Views[enemy.ActorId].transform.position,
                    Is.EqualTo(new Vector3(source.X, source.Y, 0f)), "Legacy artwork must not execute its own movement.");

                BoardRuntime replacement = InvokeSetup(manager, request, run, player);
                Assert.That(runtime.IsDisposed, Is.True);
                Assert.That(oldRoster, Is.Empty);
                Assert.That(replacement.Controller, Is.Not.SameAs(controller));
                Assert.That(replacement.Enemies[0], Is.Not.SameAs(enemy));
                Assert.That(replacement.Enemies[0].ActorId, Is.EqualTo(enemy.ActorId));
                Assert.That(replacement.Enemies[0].Phase, Is.EqualTo(ShamblerPhase.Active));
                Assert.That(replacement.Enemies[0].LockedIntent, Is.Not.Null);
                Assert.That(player, Is.Not.Null);
                TestContext.WriteLine("Production enemy damage=" + damage + "; initial plan before input; one controller; fresh replacement.");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator InvalidEnemyVariant_DoesNotPublishPartialRuntime()
        {
            foreach (bool missing in new[] { true, false })
            {
                Component manager = CreateBoardManager();
                SetField(manager, "columns", 4);
                SetField(manager, "rows", 4);
                GameObject prefab = CreateObject("Invalid Enemy Prefab", 0, 0);
                if (!missing)
                    SetField(prefab.AddComponent(boardManagerType.Assembly.GetType("Enemy", true)), "playerDamage", 15);
                SetField(manager, "enemyTiles", new[] { prefab });
                RunState run = CreateRun();
                GameObject player = CreateObject("Player", 0, 0);
                TargetInvocationException invocation = Assert.Throws<TargetInvocationException>(() =>
                    InvokeSetup(manager, CreateRequest(run, 2), run, player));
                var diagnostic = invocation.InnerException as BoardRuntimeCompositionException;
                Assert.That(diagnostic, Is.Not.Null);
                Assert.That(diagnostic.Code, Is.EqualTo(BoardRuntimeDiagnosticCode.InvalidInput));
                Assert.That(diagnostic.Context, Does.StartWith("prefab:Enemy:"));
                Assert.That(GetProperty<BoardRuntime>(manager, "ActiveRuntime"), Is.Null);
                Assert.That(GetProperty<BoardRequest>(manager, "ActiveRequest"), Is.Null);
                Assert.That(run.Health, Is.EqualTo(100));
                Assert.That(run.Satiety, Is.EqualTo(100));
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator FailedSetupPublishesNeitherRequestNorPartialRuntime()
        {
            Component manager = CreateBoardManager();
            RunState run = CreateRun();

            TargetInvocationException invocation = Assert.Throws<TargetInvocationException>(() =>
                InvokeSetup(manager, CreateRequest(run), run, null));
            var diagnostic = invocation.InnerException as BoardRuntimeCompositionException;

            Assert.That(diagnostic, Is.Not.Null);
            Assert.That(diagnostic.Code, Is.EqualTo(BoardRuntimeDiagnosticCode.MissingPlayer));
            Assert.That(GetProperty<BoardRequest>(manager, "ActiveRequest"), Is.Null);
            Assert.That(GetProperty<BoardRuntime>(manager, "ActiveRuntime"), Is.Null);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReloadDisposesOldRuntimeAndDoesNotLeakGeneratedViews()
        {
            Component manager = CreateBoardManager();
            GameObject player = CreateObject("Player", 0, 0);
            RunState run = CreateRun();
            BoardRequest request = CreateRequest(run);

            BoardRuntime first = InvokeSetup(manager, request, run, player);
            IReadOnlyDictionary<EntityId, GameObject> firstRegistry = first.Views;
            List<GameObject> firstGeneratedViews = firstRegistry.Values
                .Where(view => view != player)
                .ToList();
            object firstController = first.Controller;

            BoardRuntime second = InvokeSetup(manager, request, run, player);

            Assert.That(first.IsDisposed, Is.True);
            Assert.That(firstRegistry, Is.Empty);
            Assert.That(second, Is.Not.SameAs(first));
            Assert.That(second.Controller, Is.Not.SameAs(firstController));
            Assert.That(GetProperty<BoardRuntime>(manager, "ActiveRuntime"), Is.SameAs(second));
            Assert.That(
                second.Views.Values.Where(view => view != player),
                Has.None.Matches<GameObject>(view => firstGeneratedViews.Contains(view)));

            yield return null;
            Assert.That(
                firstGeneratedViews,
                Has.All.Matches<GameObject>(view => view == null));
        }

        [Test]
        public void GameManagerExposesTheAtomicRuntimePublicationSeam()
        {
            Assembly gameAssembly = boardManagerType.Assembly;
            Type gameManagerType = gameAssembly.GetType("GameManager", true);
            PropertyInfo property = gameManagerType.GetProperty(
                "ActiveBoardRuntime",
                BindingFlags.Instance | BindingFlags.Public);

            Assert.That(property, Is.Not.Null);
            Assert.That(property.PropertyType, Is.EqualTo(typeof(BoardRuntime)));
            Assert.That(property.CanWrite, Is.False);
        }

        /// <summary>Production setup prepares hidden intents during the day transition, reveals them before input and preserves one command path.</summary>
        [UnityTest]
        public IEnumerator ProductionIntents_AppearBeforeInputAndRespectBoardLifetime()
        {
            persistenceRoot = Path.Combine(Path.GetTempPath(), "HB-M3912-" + Guid.NewGuid().ToString("N"));
            gameManagerType.GetField("PersistenceRootOverride", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, persistenceRoot);
            Time.timeScale = 1;
            Component board = CreateBoardManager();
            SetField(board, "columns", 4);
            SetField(board, "rows", 4);
            GameObject enemyPrefab = CreateObject("Production Enemy Prefab", 0, 0);
            SetField(enemyPrefab.AddComponent(boardManagerType.Assembly.GetType("Enemy", true)), "playerDamage", 10);
            SetField(board, "enemyTiles", new[] { enemyPrefab });
            Component manager = board.gameObject.AddComponent(gameManagerType);
            var world = new TextAsset(File.ReadAllText(Path.Combine(Application.dataPath, "GameData/World/prototype-world.json")));
            createdAssets.Add(world);
            SetField(manager, "worldDefinitionJson", world);
            SetField(manager, "levelStartDelay", 100f);
            Assert.That((bool)InvokeManager(manager, "TryEnsureWorldMap"), Is.True);
            GameSession session = GetProperty<GameSession>(manager, "Session");
            session.StartNewRun("production-intents", 54321, new RunStateConfiguration(100, 100, 2, "forest.start"));
            GameObject playerObject = CreateObject("Production Player", 0, 0);
            playerObject.tag = "Player";
            Component player = playerObject.AddComponent(boardManagerType.Assembly.GetType("PlayerScript", true));
            SetField(player, "animationsEnabled", false);
            GameObject transition = CreateObject("LevelImage", 0, 0);
            InvokeManager(manager, "InitGame");
            BoardRuntime runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
            Assert.That(runtime, Is.Not.Null);
            BoardEventPresenter presenter = GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter");
            EnemyIntentPresenter display = GetManagerField<EnemyIntentPresenter>(manager, "activeIntents");
            EnemyIntentLegend legend = GetManagerField<EnemyIntentLegend>(manager, "activeIntentLegend");
            Assert.That(display.Views.Count, Is.EqualTo(runtime.Enemies.Count).And.EqualTo(1));
            ShamblerState enemy = runtime.Enemies.Single();
            EnemyIntent initial = enemy.LockedIntent;
            EnemyIntentView marker = display.Views[enemy.ActorId];
            Assert.That(marker.gameObject.activeSelf, Is.True, "Retained markers must already be prepared during setup.");
            Assert.That(marker.gameObject.activeInHierarchy, Is.False, "Day transition must hide all intent markers.");
            Assert.That(legend.Root.activeInHierarchy, Is.False, "Day transition must hide the legend canvas.");
            Assert.That(legend.Control.gameObject.activeInHierarchy, Is.False, "Day transition must hide the legend control.");
            Assert.That(transition.activeSelf, Is.True);
            Assert.That(display.Projections.Single(), Is.EqualTo(EnemyIntentProjection.FromRetainedIntent(initial,
                runtime.BoardState.GetEntities().Single(entity => entity.Id.Equals(enemy.ActorId)).Position)));
            Assert.That(display.Projections.Single().AttackOnPlayerEntry, Is.True);
            Assert.That(presenter.Coordinator.Gate.Blocks.HasFlag(PresentationInputBlock.Setup), Is.True);
            Assert.That(GetProperty<bool>(manager, "IsGameplayInputEnabled"), Is.False);
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            yield return null;
            Assert.That(transition.activeSelf, Is.True);
            Assert.That(display.gameObject.activeInHierarchy, Is.False);
            Assert.That(enemy.LockedIntent, Is.SameAs(initial));
            ((Behaviour)manager).enabled = false;
            ((Behaviour)manager).enabled = true;
            Assert.That(display.Views.Count, Is.EqualTo(1));
            Assert.That(display.gameObject.activeInHierarchy, Is.False, "Enable during setup must not reveal the UI.");
            Assert.That(legend.Root.activeInHierarchy, Is.False);
            Assert.That(enemy.LockedIntent, Is.SameAs(initial));
            Assert.That(enemy.Phase, Is.EqualTo(ShamblerPhase.Active));
            Assert.That(session.ActiveRun.Health, Is.EqualTo(100));
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(100));
            Assert.That(presenter.Coordinator.ResolutionCount, Is.Zero);
            marker = display.Views[enemy.ActorId];
            InvokeManager(manager, "HideLevelImage");
            Assert.That(transition.activeSelf, Is.False);
            Assert.That(marker.gameObject.activeInHierarchy, Is.True);
            Assert.That(legend.Root.activeInHierarchy, Is.True);
            Assert.That(legend.Control.gameObject.activeInHierarchy, Is.True);
            Assert.That(enemy.LockedIntent, Is.SameAs(initial));
            yield return null;
            Assert.That(TrySubmit(manager, new MoveCommand(Direction.West), out Task<CommandSubmission> rejected), Is.True);
            Assert.That(rejected.Result.Status, Is.EqualTo(CommandSubmissionStatus.Rejected));
            Assert.That(display.Views[enemy.ActorId], Is.SameAs(marker));
            int count = presenter.Coordinator.ResolutionCount;
            legend.Control.onClick.Invoke();
            Assert.That(legend.IsVisible, Is.True);
            legend.Control.onClick.Invoke();
            Assert.That(legend.IsVisible, Is.False);
            InvokeManager(manager, "SetGameplayInputBlocked", true);
            Time.timeScale = 0;
            yield return null;
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            Assert.That(enemy.LockedIntent, Is.SameAs(initial));
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(100));
            Assert.That(presenter.Coordinator.ResolutionCount, Is.EqualTo(count));
            Time.timeScale = 1;
            InvokeManager(manager, "SetGameplayInputBlocked", false);
            yield return null;
            Assert.That(TrySubmit(manager, new WaitCommand(), out Task<CommandSubmission> accepted), Is.True);
            while (!accepted.IsCompleted)
                yield return null;
            Assert.That(accepted.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(99));
            Assert.That(presenter.Coordinator.ResolutionCount, Is.EqualTo(count + 1));
            Assert.That(GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter"), Is.SameAs(presenter));
            Assert.That(display.Projections.Single().Symbol, Is.EqualTo(EnemyIntentSymbol.Wait));
            EnemyIntent rest = enemy.LockedIntent;
            ((Behaviour)manager).enabled = false;
            Assert.That(display.Views, Is.Empty);
            Assert.That(legend.Root.activeInHierarchy, Is.False);
            ((Behaviour)manager).enabled = true;
            Assert.That(enemy.LockedIntent, Is.SameAs(rest));
            Assert.That(display.Views.Count, Is.EqualTo(1));
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(99));

            EntityId oldId = enemy.ActorId;
            var oldControl = legend.Control;
            GameObject oldOwner = display.gameObject;
            InvokeManager(manager, "BlockBoardStartup");
            Assert.That(runtime.IsDisposed, Is.True);
            Assert.That(display.IsDisposed, Is.True);
            Assert.That(display.Views, Is.Empty);
            Assert.That(oldOwner.activeSelf, Is.False);
            oldControl.onClick.Invoke();
            Assert.That(legend.IsVisible, Is.False);
            transition.SetActive(true);
            InvokeManager(manager, "InitGame");
            BoardRuntime replacement = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
            Assert.That(replacement.Enemies.Single().ActorId, Is.EqualTo(oldId));
            Assert.That(GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter"), Is.Not.SameAs(presenter));
            EnemyIntentPresenter nextDisplay = GetManagerField<EnemyIntentPresenter>(manager, "activeIntents");
            EnemyIntentLegend nextLegend = GetManagerField<EnemyIntentLegend>(manager, "activeIntentLegend");
            Assert.That(nextDisplay.Views.Count, Is.EqualTo(1));
            Assert.That(nextDisplay, Is.Not.SameAs(display));
            Assert.That(transition.activeSelf, Is.True);
            Assert.That(nextDisplay.gameObject.activeInHierarchy, Is.False, "Replacement setup must hide the new board UI.");
            Assert.That(nextLegend.Root.activeInHierarchy, Is.False);
            InvokeManager(manager, "HideLevelImage");
            Assert.That(nextDisplay.Views.Values.All(view => view.gameObject.activeInHierarchy), Is.True);
            Assert.That(nextLegend.Control.gameObject.activeInHierarchy, Is.True);
            yield return null;
            Assert.That(oldOwner == null, Is.True);
            session.ConsumeSatiety(session.ActiveRun.Satiety - 1);
            var terminalControl = nextLegend.Control;
            Assert.That(TrySubmit(manager, new WaitCommand(), out Task<CommandSubmission> terminal), Is.True);
            while (!terminal.IsCompleted)
                yield return null;
            Assert.That(terminal.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
            Assert.That(nextDisplay.IsDisposed, Is.True);
            Assert.That(nextDisplay.Views, Is.Empty);
            Assert.That(nextLegend.Root.activeSelf, Is.False);
            terminalControl.onClick.Invoke();
            Assert.That(nextLegend.IsVisible, Is.False);
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            Assert.That(Directory.Exists(persistenceRoot), Is.True, "Terminal checkpoint must stay in the isolated root.");

            ((Behaviour)manager).enabled = true;
            session.StartNewRun("production-intent-failure", 54321, new RunStateConfiguration(100, 100, 2, "forest.start"));
            Camera camera = CreateObject("Intent overlap camera", 0, 0).AddComponent<Camera>();
            camera.gameObject.tag = "MainCamera";
            camera.transform.position = new Vector3(1.5f, 1.5f, -10);
            camera.orthographic = false;
            camera.orthographicSize = 1;
            camera.fieldOfView = 1;
            camera.pixelRect = new Rect(0, 0, Screen.width, Screen.height);
            LogAssert.Expect(LogType.Error, new Regex("Board startup failed: Legend must leave the supplied inspected board area visible"));
            InvokeManager(manager, "InitGame");
            Assert.That(GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime"), Is.Null);
            Assert.That(GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter"), Is.Null);
            Assert.That(GetProperty<BoardRuntime>(board, "ActiveRuntime"), Is.Null);
            Assert.That(GetProperty<bool>(manager, "IsGameplayInputEnabled"), Is.False);
            InvokeManager(manager, "HideLevelImage");
            yield return null;
            Assert.That(GetProperty<bool>(manager, "IsGameplayInputEnabled"), Is.False);
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(100));
            TestContext.WriteLine("P1 production roster; markers/legend hidden during day transition including re-enable/replacement; prepared plans revealed before input without AI or cost; one coordinator; terminal/failure cleanup; isolated save root.");
        }

        /// <summary>Day-one startup with the production camera framing leaves the transition and enables the sole command path.</summary>
        [UnityTest]
        public IEnumerator DayOneStartup_WithCenteredCameraReleasesTransition()
        {
            persistenceRoot = Path.Combine(Path.GetTempPath(), "HB-LegendStartup-" + Guid.NewGuid().ToString("N"));
            gameManagerType.GetField("PersistenceRootOverride", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, persistenceRoot);
            Time.timeScale = 1;
            Component board = CreateOrdinaryBoardManager();
            SetField(board, "columns", 8);
            SetField(board, "rows", 8);
            Component manager = board.gameObject.AddComponent(gameManagerType);
            var world = new TextAsset(File.ReadAllText(Path.Combine(Application.dataPath, "GameData/World/prototype-world.json")));
            createdAssets.Add(world);
            SetField(manager, "worldDefinitionJson", world);
            SetField(manager, "levelStartDelay", 0.05f);
            Assert.That((bool)InvokeManager(manager, "TryEnsureWorldMap"), Is.True);
            GameSession session = GetProperty<GameSession>(manager, "Session");
            session.StartNewRun("day-one-legend-regression", 54321, new RunStateConfiguration(100, 100, 0, "forest.start"));
            Assert.That((bool)InvokeManager(manager, "TryEnsureWorldMap"), Is.True);
            WorldMapService map = GetManagerField<WorldMapService>(manager, "worldMap");
            Assert.That(map.BeginRouteChoice().IsSuccess, Is.True);
            Assert.That(map.ChooseRoute("road.start-east-creek").IsSuccess, Is.True);
            Camera camera = CreateObject("Production camera framing", 0, 0).AddComponent<Camera>();
            camera.gameObject.tag = "MainCamera";
            camera.transform.position = new Vector3(3.5f, 3.5f, -10);
            camera.orthographic = true;
            camera.orthographicSize = 5;
            GameObject playerObject = CreateObject("Day-one player", 0, 0);
            playerObject.tag = "Player";
            Component player = playerObject.AddComponent(boardManagerType.Assembly.GetType("PlayerScript", true));
            SetField(player, "animationsEnabled", false);
            GameObject transition = CreateObject("LevelImage", 0, 0);
            GameObject textObject = CreateObject("LevelText", 0, 0);
            textObject.transform.SetParent(transition.transform, false);
            var dayText = textObject.AddComponent<UnityEngine.UI.Text>();

            Rect originalRect = camera.rect;
            float originalSize = camera.orthographicSize;
            TestContext.WriteLine("Day-one test viewport=" + Screen.width + "x" + Screen.height);
            InvokeManager(manager, "InitGame");
            BoardRuntime runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
            Assert.That(runtime, Is.Not.Null);
            Assert.That(GetProperty<BoardBlueprint>(board, "ActiveBlueprint"), Is.Not.Null);
            Assert.That(runtime.Enemies, Is.Empty);
            Assert.That(dayText.text, Is.EqualTo("Day: 1"));
            Assert.That(new HallowBlaze.Core.Persistence.Storage.FileSystemSaveStore(persistenceRoot).LoadRun().Data.ActiveLeg.IntroState,
                Is.EqualTo(DayIntroState.Consumed), "Consumed must be durable before Day 1 is rendered.");
            Assert.That(transition.activeSelf, Is.True);
            Assert.That(GetProperty<bool>(manager, "IsGameplayInputEnabled"), Is.False);
            EnemyIntentLegend legend = GetManagerField<EnemyIntentLegend>(manager, "activeIntentLegend");
            Assert.That(legend, Is.Not.Null);
            Assert.That(legend.Root.activeInHierarchy, Is.False, "Day 1 must not show a legend over its loading overlay.");
            ToolHudPresenter toolHud = GetProperty<ToolHudPresenter>(manager, "ActiveToolHud");
            Assert.That(toolHud.Root.activeInHierarchy, Is.False, "Day N hides equipment as well as resources.");
            Assert.That(legend.Control.gameObject.activeInHierarchy, Is.False);
            float deadline = Time.realtimeSinceStartup + 2;
            while (transition.activeSelf && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(transition.activeSelf, Is.False, "The completed board must release the Day: 1 overlay.");
            Assert.That(GetProperty<bool>(manager, "IsGameplayInputEnabled"), Is.True);
            Assert.That(legend.Root.activeInHierarchy, Is.True);
            Assert.That(legend.Control.gameObject.activeInHierarchy, Is.True);
            var inspected = (Rect)InvokeManager(manager, "InspectedBoardArea");
            Assert.That(toolHud.Root.activeInHierarchy, Is.True);
            Assert.That(toolHud.GetSlotText(0), Is.EqualTo("Empty"));
            Assert.That(toolHud.GetSlotText(1), Is.EqualTo("Empty"));
            Assert.That(toolHud.Bounds.Overlaps(inspected), Is.False, "Equipment must not cover inspectable board pixels.");
            ToolInstanceState equipped = session.ActiveRun.CreateToolInstance(ToolContentCatalog.Load()["axe.basic"]);
            session.ActiveRun.EquipTool(1, equipped);
            yield return null;
            Assert.That(toolHud.GetSlotText(1), Is.EqualTo("Axe  3"));
            Assert.That(session.ActiveRun.TrySpendToolCharge(1, equipped.InstanceId), Is.True);
            yield return null;
            Assert.That(toolHud.GetSlotText(1), Is.EqualTo("Axe  2"));
            Assert.That(legend.PanelBounds.Overlaps(inspected) || legend.ControlBounds.Overlaps(inspected), Is.False);
            legend.Control.onClick.Invoke();
            Assert.That(legend.IsVisible, Is.True);
            legend.Control.onClick.Invoke();
            Assert.That(legend.IsVisible, Is.False);
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(100));
            Assert.That(TrySubmit(manager, new WaitCommand(), out Task<CommandSubmission> pending), Is.True);
            while (!pending.IsCompleted)
                yield return null;
            Assert.That(pending.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(99));
            Assert.That(GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").Coordinator.ResolutionCount, Is.EqualTo(1));
            InvokeManager(manager, "BlockBoardStartup");
            Assert.That(toolHud.IsDisposed, Is.True);
            Assert.That(camera.rect, Is.EqualTo(originalRect));
            Assert.That(camera.orthographicSize, Is.EqualTo(originalSize));
            TestContext.WriteLine("Day: 1 released; production camera (3.5,3.5,-10), size5; viewport=" + Screen.width + "x" + Screen.height + "; nonoverlapping legend; one command/cost.");
        }

        private static object InvokeManager(Component manager, string name, params object[] arguments)
        {
            return manager.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .Invoke(manager, arguments);
        }

        [UnityTest]
        public IEnumerator ForeignBoardAddress_CannotReachProductionOutcomeEffects()
        {
            persistenceRoot = Path.Combine(Path.GetTempPath(), "HB-M311-guard-" + Guid.NewGuid().ToString("N"));
            gameManagerType.GetField("PersistenceRootOverride", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, persistenceRoot);
            Component board = CreateBoardManager();
            Component manager = board.gameObject.AddComponent(gameManagerType);
            var authored = new TextAsset(File.ReadAllText(Path.Combine(Application.dataPath, "GameData/World/prototype-world.json")));
            createdAssets.Add(authored);
            SetField(manager, "worldDefinitionJson", authored);
            SetField(manager, "levelStartDelay", 100f);
            Assert.That((bool)InvokeManager(manager, "TryEnsureWorldMap"), Is.True);
            GameSession session = GetProperty<GameSession>(manager, "Session");
            session.StartNewRun("production-address-guard", 54321, new RunStateConfiguration(100, 100, 0, "forest.start"));
            RunState run = session.ActiveRun;
            run.StartLeg("road.start-east-creek", "forest.start", "forest.east-creek",
                new[] { "entry", "stretch", "clearing", "approach", "arrival" }.Select(name =>
                    new RouteSegmentState("segment.start-east-creek." + name, "legacy.board.v1", 1)));
            run.TryConsumeIntro(run.ActiveLeg.LegId);
            GameObject playerObject = CreateObject("Address guard player", 0, 0);
            playerObject.tag = "Player";
            playerObject.AddComponent(boardManagerType.Assembly.GetType("PlayerScript", true));
            CreateObject("LevelImage", 0, 0);
            InvokeManager(manager, "InitGame");
            BoardRuntime runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
            Assert.That(runtime, Is.Not.Null);
            BoardRequest expected = runtime.Request;
            BoardAddress address = expected.Address;
            Assert.That(address, Is.Not.Null);
            var beforeFiles = Directory.Exists(persistenceRoot)
                ? Directory.GetFiles(persistenceRoot, "*", SearchOption.AllDirectories).ToDictionary(path => path, path => Convert.ToBase64String(File.ReadAllBytes(path)))
                : new Dictionary<string, string>();
            ProfileState profile = session.Profile;
            NodeDiscovery[] nodes = profile.NodeDiscoveries.ToArray();
            EdgeDiscovery[] edges = profile.EdgeDiscoveries.ToArray();
            for (int field = 0; field < 8; field++)
            {
                BoardAddress foreign = new BoardAddress(field == 0 ? "foreign" : address.RunId,
                    field == 1 ? "foreign" : address.LegId, field == 2 ? "foreign" : address.EdgeId,
                    field == 3 ? "foreign" : address.SegmentId, field == 4 ? address.DayNumber + 1 : address.DayNumber,
                    field == 5 ? "foreign" : address.GenerationConfigurationId,
                    field == 6 ? address.GenerationVersion + 1 : address.GenerationVersion,
                    field == 7 ? address.BoardSeed + 1 : address.BoardSeed);
                BoardRequest wrong = new BoardRequest(foreign, run.RunSeed, run.WorldNodeId, expected.PlaceKind,
                    expected.BiomeFamily, expected.LegacyDifficultyLevel);
                foreach (BoardOutcome outcome in new[] { BoardOutcome.ExitReached(wrong), BoardOutcome.PlayerDied(wrong, DeathReason.Starvation) })
                    Assert.That((bool)InvokeManager(manager, "HandleBoardOutcome", outcome), Is.False, foreign.ToString());
            }
            Assert.That(run.Status, Is.EqualTo(RunStatus.Active));
            Assert.That(run.Satiety, Is.EqualTo(100));
            Assert.That(run.Health, Is.EqualTo(100));
            Assert.That(run.CompletedDayCount, Is.Zero);
            Assert.That(run.ActiveLeg.SegmentIndex, Is.Zero);
            Assert.That(profile.NodeDiscoveries, Is.EqualTo(nodes));
            Assert.That(profile.EdgeDiscoveries, Is.EqualTo(edges));
            Assert.That(GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime"), Is.SameAs(runtime));
            Assert.That(GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").Coordinator.ResolutionCount, Is.Zero);
            var afterFiles = Directory.Exists(persistenceRoot)
                ? Directory.GetFiles(persistenceRoot, "*", SearchOption.AllDirectories).ToDictionary(path => path, path => Convert.ToBase64String(File.ReadAllBytes(path)))
                : new Dictionary<string, string>();
            Assert.That(afterFiles, Is.EquivalentTo(beforeFiles));
            SetField(manager, "sceneLoader", new Action<string>(_ => { }));
            Assert.That((bool)InvokeManager(manager, "HandleBoardOutcome", BoardOutcome.ExitReached(expected)), Is.True);
            Assert.That(run.ActiveLeg.SegmentIndex, Is.EqualTo(1));
            Assert.That(GetProperty<bool>(manager, "IsRouteChoiceActive"), Is.False);
            yield return null;
        }

        private static T GetManagerField<T>(Component manager, string name)
        {
            return (T)manager.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(manager);
        }

        [UnityTest]
        public IEnumerator RouteTravel_TwoSegmentsHaveOneDayAndFinalDiscovery() => ExerciseProductionTravel(2);

        [UnityTest]
        public IEnumerator RouteTravel_FiveSegmentsHaveOneDayAndFinalDiscovery() => ExerciseProductionTravel(5);

        [UnityTest]
        public IEnumerator RouteTravel_StartAndIntroFailuresKeepInputBlockedUntilDurableRetry()
        {
            Component manager = CreateTravelManager(2, out GameSession session, out TravelFaultStore store,
                out UnityEngine.UI.Text dayText, out _);
            InvokeManager(manager, "BeginRouteChoice");
            store.FailRun = true;
            LogAssert.Expect(LogType.Error, "Route choice save failed for Run: IoError");
            Assert.That((bool)InvokeManager(manager, "ChooseRoute", "road.start-east-creek"), Is.False);
            Assert.That(session.ActiveRun.ActiveLeg, Is.Null);
            Assert.That(session.ActiveRun.TraversalSequence, Is.Zero);
            Assert.That(store.LoadRun().Data.ActiveLeg, Is.Null);
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            store.FailRun = false;
            Assert.That((bool)InvokeManager(manager, "RetryTravelCheckpoint"), Is.True);
            Assert.That(session.ActiveRun.ActiveLeg.LegId, Is.EqualTo("leg.1"));
            store.FailRun = true;
            LogAssert.Expect(LogType.Error, "Day intro checkpoint failed: IoError");
            InvokeManager(manager, "InitGame");
            Assert.That(GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime"), Is.Null);
            Assert.That(session.ActiveRun.ActiveLeg.IntroState, Is.EqualTo(DayIntroState.Pending));
            Assert.That(store.LoadRun().Data.ActiveLeg.IntroState, Is.EqualTo(DayIntroState.Pending));
            Assert.That(GetManagerField<GameObject>(manager, "levelImage").activeSelf, Is.False);
            InvokeManager(manager, "HideLevelImage");
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            store.FailRun = false;
            Assert.That((bool)InvokeManager(manager, "RetryTravelCheckpoint"), Is.True);
            Assert.That(store.LoadRun().Data.ActiveLeg.IntroState, Is.EqualTo(DayIntroState.Consumed));
            Assert.That(dayText.text, Is.EqualTo("Day: 1"));
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            InvokeManager(manager, "HideLevelImage");
            yield return null;
            Assert.That(TrySubmit(manager, new WaitCommand(), out Task<CommandSubmission> command), Is.True);
            while (!command.IsCompleted)
                yield return null;
            Assert.That(command.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(99));
        }

        [UnityTest]
        public IEnumerator RouteTravel_ContinuePendingAndConsumedKeepsAddressAndSkipsRepeatedIntro()
        {
            Component manager = CreateTravelManager(5, out GameSession session, out TravelFaultStore store,
                out _, out _);
            InvokeManager(manager, "BeginRouteChoice");
            InvokeManager(manager, "ChooseRoute", "road.start-east-creek");
            WorldDefinition world = GetManagerField<WorldDefinition>(manager, "worldDefinition");
            BoardAddress address = BoardAddressFactory.Create(session.ActiveRun, world);
            RunLifecycleService lifecycle = GetManagerField<RunLifecycleService>(manager, "lifecycle");
            lifecycle.ExitToMenu();
            Assert.That(lifecycle.ContinueRun().IsSuccess, Is.True);
            InvokeManager(manager, "InitGame");
            Assert.That(GetProperty<BoardRequest>(manager, "ActiveBoardRequest").Address, Is.EqualTo(address));
            Assert.That(GetManagerField<GameObject>(manager, "levelImage").activeSelf, Is.True);
            Assert.That(store.LoadRun().Data.ActiveLeg.IntroState, Is.EqualTo(DayIntroState.Consumed));
            lifecycle.ExitToMenu();
            Assert.That(lifecycle.ContinueRun().IsSuccess, Is.True);
            InvokeManager(manager, "InitGame");
            Assert.That(GetManagerField<GameObject>(manager, "levelImage").activeSelf, Is.False,
                "Crash after Consumed and before rendering must skip rather than repeat the intro.");
            Assert.That(GetProperty<BoardRequest>(manager, "ActiveBoardRequest").Address, Is.EqualTo(address));
            yield return null;
            Assert.That(TrySubmit(manager, new WaitCommand(), out Task<CommandSubmission> command), Is.True);
            while (!command.IsCompleted)
                yield return null;
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(99));
            lifecycle.ExitToMenu();
            Assert.That(lifecycle.ContinueRun().IsSuccess, Is.True);
            InvokeManager(manager, "InitGame");
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(100), "Unsaved mid-board action restarts the same boundary.");
            Assert.That(GetProperty<BoardRequest>(manager, "ActiveBoardRequest").Address, Is.EqualTo(address));
            Assert.That(GetManagerField<GameObject>(manager, "levelImage").activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator RouteTravel_SegmentAndArrivalFailuresRetryWithoutAnotherTurnOrArrivalSave()
        {
            Component manager = CreateTravelManager(2, out GameSession session, out TravelFaultStore store,
                out _, out _);
            InvokeManager(manager, "BeginRouteChoice");
            InvokeManager(manager, "ChooseRoute", "road.start-east-creek");
            InvokeManager(manager, "InitGame");
            InvokeManager(manager, "HideLevelImage");
            yield return null;
            BoardRequest first = GetProperty<BoardRequest>(manager, "ActiveBoardRequest");
            store.FailRun = true;
            LogAssert.Expect(LogType.Error, "Segment checkpoint failed: IoError");
            yield return MoveToTravelExit(manager);
            Assert.That(session.ActiveRun.ActiveLeg.SegmentIndex, Is.Zero);
            Assert.That(store.LoadRun().Data.ActiveLeg.SegmentIndex, Is.Zero);
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            int resolutions = GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").Coordinator.ResolutionCount;
            store.FailRun = false;
            Assert.That((bool)InvokeManager(manager, "RetryTravelCheckpoint"), Is.True);
            Assert.That(GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").Coordinator.ResolutionCount, Is.EqualTo(resolutions));
            Assert.That(session.ActiveRun.ActiveLeg.SegmentIndex, Is.EqualTo(1));
            Assert.That((bool)InvokeManager(manager, "HandleBoardOutcome", BoardOutcome.ExitReached(first)), Is.False);
            InvokeManager(manager, "BlockBoardStartup");
            InvokeManager(manager, "InitGame");
            yield return null;
            store.FailProfile = true;
            LogAssert.Expect(LogType.Error, "Arrival discovery checkpoint failed: Injected discovery checkpoint failure.");
            yield return MoveToTravelExit(manager);
            Assert.That(session.ActiveRun.ActiveLeg, Is.Null);
            Assert.That(store.LoadRun().Data.TravelHistory, Has.Count.EqualTo(1));
            Assert.That(store.LoadProfile().Data.GetEdgeDiscoveryState("road.start-east-creek"), Is.EqualTo(EdgeDiscoveryState.Sighted));
            Assert.That(GetProperty<bool>(manager, "IsRouteChoiceActive"), Is.False);
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            int runSaves = store.RunSaves;
            store.FailProfile = false;
            Assert.That((bool)InvokeManager(manager, "RetryTravelCheckpoint"), Is.True);
            Assert.That(store.RunSaves, Is.EqualTo(runSaves), "Discovery retry must not checkpoint final arrival twice.");
            Assert.That(session.ActiveRun.TravelHistory, Has.Count.EqualTo(1));
            Assert.That(GetProperty<bool>(manager, "IsRouteChoiceActive"), Is.True);
            Assert.That(store.LoadProfile().Data.GetNodeDiscoveryState("forest.east-creek"), Is.EqualTo(NodeDiscoveryState.Visited));
        }

        [UnityTest]
        public IEnumerator RouteTravel_DeathOnIntermediateBoardCountsOnlyCompletedDays()
        {
            Component manager = CreateTravelManager(5, out GameSession session, out TravelFaultStore store,
                out UnityEngine.UI.Text dayText, out _);
            InvokeManager(manager, "BeginRouteChoice");
            InvokeManager(manager, "ChooseRoute", "road.start-east-creek");
            InvokeManager(manager, "InitGame");
            InvokeManager(manager, "HideLevelImage");
            yield return null;
            yield return MoveToTravelExit(manager);
            InvokeManager(manager, "BlockBoardStartup");
            InvokeManager(manager, "InitGame");
            yield return null;
            RunState run = session.ActiveRun;
            session.ConsumeSatiety(run.Satiety - 1);
            Assert.That(TrySubmit(manager, new WaitCommand(), out Task<CommandSubmission> death), Is.True);
            while (!death.IsCompleted)
                yield return null;
            Assert.That(run.ActiveLeg.SegmentIndex, Is.EqualTo(1));
            Assert.That(run.Status, Is.EqualTo(RunStatus.Dead));
            Assert.That(session.ActiveRun, Is.Null);
            Assert.That(store.LoadRun().Type, Is.EqualTo(SaveStoreResultType.Missing));
            Assert.That(store.LoadProfile().Data.RunSummaries.Single().DaysSurvived, Is.Zero);
            Assert.That(dayText.text, Does.Contain("Day 1").And.Contain("Completed days: 0"));
            Assert.That(session.Profile.GetEdgeDiscoveryState("road.start-east-creek"), Is.EqualTo(EdgeDiscoveryState.Sighted));
            Assert.That(session.Profile.GetNodeDiscoveryState("forest.east-creek"), Is.EqualTo(NodeDiscoveryState.Sighted));
            Assert.That(GetProperty<bool>(manager, "IsRouteChoiceActive"), Is.False);
        }

        private static IEnumerator MoveToTravelExit(Component manager)
        {
            GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").AnimationsEnabled = false;
            foreach (Direction direction in new[] { Direction.North, Direction.East })
            {
                Assert.That(TrySubmit(manager, new MoveCommand(direction), out Task<CommandSubmission> command), Is.True);
                while (!command.IsCompleted)
                    yield return null;
                Assert.That(command.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                yield return null;
            }
        }

        /// <summary>The production picker survives gate refreshes and consumes cancel without also opening pause.</summary>
        [UnityTest]
        public IEnumerator ProductionInteractionPicker_BlocksMovementAndPauseUntilCancelFrameEnds()
        {
            Component manager = CreateTravelManager(2, out GameSession session, out _, out _, out _);
            Assert.That((bool)InvokeManager(manager, "BeginRouteChoice"), Is.True);
            Assert.That((bool)InvokeManager(manager, "ChooseRoute", "road.start-east-creek"), Is.True);
            InvokeManager(manager, "InitGame");
            InvokeManager(manager, "HideLevelImage");
            yield return null;
            BoardRuntime runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
            BoardEventPresenter presenter = GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter");
            Assert.That(runtime.BoardState.TryGetEntity(runtime.PlayerId, out BoardEntityState player), Is.True);
            var target = new BoardEntityState(new EntityId(50000),
                new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item, "test.interaction",
                    new BoardEntityTraits(false, false, true)), player.Position);
            Assert.That(runtime.BoardState.TryAdd(target), Is.True);
            Assert.That(GetProperty<bool>(manager, "CanPauseGameplay"), Is.True);
            Assert.That(presenter.InteractionDisplay.Open(), Is.True);
            Assert.That(GetProperty<bool>(manager, "CanPauseGameplay"), Is.False);
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            Assert.That(presenter.InteractionDisplay.IsOpen, Is.True, "The production gate must not clear the picker owner's block.");
            presenter.InteractionDisplay.Cancel();
            Assert.That(GetProperty<bool>(manager, "CanPauseGameplay"), Is.False);
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            yield return null;
            Assert.That(GetProperty<bool>(manager, "CanPauseGameplay"), Is.True);
            Assert.That(GetProperty<bool>(manager, "IsGameplayInputEnabled"), Is.True);
            Assert.That(runtime.BoardState.TryGetEntity(target.Id, out BoardEntityState retained), Is.True);
            Assert.That(retained, Is.SameAs(target));
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(100));
            Assert.That(presenter.Coordinator.ResolutionCount, Is.Zero);
        }

#if UNITY_EDITOR
        /// <summary>New decisions are addressed and saved before publication; failed selection and Continue cannot reroll or duplicate the checkpoint.</summary>
        [UnityTest]
        public IEnumerator LandmarkProduction_NewVariantSelectionIsCheckpointedAndRepeatable()
        {
            var observed = new HashSet<string>();
            for (int seed = 0; seed < 8; seed++)
            {
                Component manager = CreateLandmarkManager(out GameSession session, out TravelFaultStore store, null, seed);
                WorldDefinition world = GetManagerField<WorldDefinition>(manager, "worldDefinition");
                BoardRequest request = BoardRequest.CreateFromRun(session.ActiveRun, world);
                LandmarkRecord expected = RadioTowerLandmark.Load().CreatePlacement(world).SelectVariant(request.Address, seed);
                store.FailRun = true;
                LogAssert.Expect(LogType.Error, "Landmark selection checkpoint failed: IoError");
                InvokeManager(manager, "InitGame");
                Assert.That(session.ActiveRun.ActiveLandmark, Is.Null);
                Assert.That(store.LoadRun().Data.ActiveLandmark, Is.Null);
                Assert.That(GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime"), Is.Null);
                Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
                store.FailRun = false;
                int before = store.RunSaves;
                InvokeManager(manager, "InitGame");
                BoardRuntime first = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
                Assert.That(first, Is.Not.Null);
                Assert.That(store.RunSaves, Is.EqualTo(before + 2), "Selection and the first visible-supply observation are checkpointed.");
                var persisted = store.LoadRun().Data;
                Assert.That(persisted.ActiveLeg.ResourceObservations[request.Address.SegmentId]["tools"], Is.EqualTo(1));
                Assert.That(persisted.ToolInstanceSequence, Is.LessThan(session.ActiveRun.ToolInstanceSequence));
                LandmarkRecord selected = store.LoadRun().Data.ActiveLandmark;
                Assert.That(selected.VariantId, Is.EqualTo(expected.VariantId));
                Assert.That(selected.Address, Is.EqualTo(expected.Address));
                observed.Add(selected.VariantId);
                string hash = GetProperty<BoardBlueprint>(GetManagerField<Component>(manager, "boardScript"), "ActiveBlueprint").ContentHash;
                first.BoardState.TryGetGroundTool(new EntityId(20), out GroundToolState firstAxe);
                RunLifecycleService lifecycle = GetManagerField<RunLifecycleService>(manager, "lifecycle");
                Assert.That(lifecycle.ExitToMenu().IsSuccess, Is.True);
                Assert.That(lifecycle.ContinueRun().IsSuccess, Is.True);
                before = store.RunSaves;
                InvokeManager(manager, "InitGame");
                BoardRuntime restored = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
                Assert.That(restored, Is.Not.Null);
                Assert.That(store.RunSaves, Is.EqualTo(before), "Continue must not save another selection.");
                Assert.That(session.ActiveRun.ActiveLandmark.VariantId, Is.EqualTo(selected.VariantId));
                Assert.That(GetProperty<BoardBlueprint>(GetManagerField<Component>(manager, "boardScript"), "ActiveBlueprint").ContentHash, Is.EqualTo(hash));
                restored.BoardState.TryGetGroundTool(new EntityId(20), out GroundToolState restoredAxe);
                Assert.That(restoredAxe.InstanceId, Is.EqualTo(firstAxe.InstanceId));
                Assert.That(session.ActiveRun.Satiety, Is.EqualTo(100));
                Assert.That(GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").Coordinator.ResolutionCount, Is.Zero);
                UnityEngine.Object.DestroyImmediate(manager.gameObject);
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) UnityEngine.Object.DestroyImmediate(player);
                yield return null;
            }
            Assert.That(observed, Is.EquivalentTo(RadioTowerLandmark.Load().ReadTemplate().VariantIds));
        }

        /// <summary>Saved explicit variants, including old base decisions, survive Continue and commit only their actually resolved outcome.</summary>
        [UnityTest]
        public IEnumerator LandmarkProduction_CuratedVariantsExecuteSolverPathsAndPreserveSavedSelection()
        {
            foreach (string variantId in RadioTowerLandmark.Load().ReadTemplate().VariantIds)
                foreach (string outcomeId in new[] { "tower.arrival", "tower.supplies" })
                {
                    Component manager = CreateLandmarkManager(out GameSession session, out TravelFaultStore store, variantId);
                    InvokeManager(manager, "InitGame");
                    Assert.That(session.ActiveRun.ActiveLandmark.VariantId, Is.EqualTo(variantId));
                    RunLifecycleService lifecycle = GetManagerField<RunLifecycleService>(manager, "lifecycle");
                    Assert.That(lifecycle.ExitToMenu().IsSuccess, Is.True);
                    Assert.That(lifecycle.ContinueRun().IsSuccess, Is.True);
                    InvokeManager(manager, "InitGame");
                    InvokeManager(manager, "HideLevelImage");
                    yield return null;
                    BoardRuntime runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
                    Assert.That(session.ActiveRun.ActiveLandmark.VariantId, Is.EqualTo(variantId));
                    RunState durable = session.ActiveRun;
                    LandmarkSolverResult solution = SolveLandmark(runtime, outcomeId);
                    yield return ExecuteLandmarkSteps(manager, solution.SolutionPath);
                    Assert.That(session.ActiveRun, Is.Null);
                    Assert.That(durable.Status, Is.EqualTo(RunStatus.Won));
                    Assert.That(store.LoadRun().IsSuccess, Is.False);
                    Assert.That(store.LoadProfile().Data.WonRunCount, Is.EqualTo(1));
                    LandmarkRecord completed = durable.CompletedLandmarks.Single();
                    Assert.That(completed.VariantId, Is.EqualTo(variantId));
                    Assert.That(completed.OutcomeId, Is.EqualTo(outcomeId));
                    Assert.That(durable.Satiety, Is.EqualTo(100 + (outcomeId == "tower.supplies" ? 20 : 0) - solution.SolutionPath.Count));
                    Assert.That(durable.CompletedDayCount, Is.EqualTo(5));
                    Assert.That(store.LoadProfile().Data.GetNodeDiscoveryState("landmark.radio-tower"), Is.EqualTo(NodeDiscoveryState.Visited));
                    Assert.That(durable.ActiveLandmark, Is.Null);
                    Assert.That(durable.Health, Is.GreaterThan(0));
                    UnityEngine.Object.DestroyImmediate(manager.gameObject);
                    GameObject player = GameObject.FindGameObjectWithTag("Player");
                    if (player != null) UnityEngine.Object.DestroyImmediate(player);
                    yield return null;
                }
        }

        /// <summary>The real final-segment runtime preserves template/tool identity on Continue and commits exact exit results plus profile discovery.</summary>
        [UnityTest]
        public IEnumerator LandmarkProduction_BothOutcomesPersistWithoutRerollOrDuplicateRewards()
        {
            foreach (bool supplies in new[] { false, true })
            {
                Component manager = CreateLandmarkManager(out GameSession session, out TravelFaultStore store);
                InvokeManager(manager, "InitGame");
                BoardRuntime first = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
                Assert.That(first, Is.Not.Null);
                LandmarkRecord selected = store.LoadRun().Data.ActiveLandmark;
                Assert.That(selected.TemplateId, Is.EqualTo("landmark.radio-tower"));
                Assert.That(selected.VariantId, Is.EqualTo("base"));
                string hash = GetProperty<BoardBlueprint>(GetManagerField<Component>(manager, "boardScript"), "ActiveBlueprint").ContentHash;
                first.BoardState.TryGetGroundTool(new EntityId(20), out GroundToolState firstAxe);
                RunLifecycleService lifecycle = GetManagerField<RunLifecycleService>(manager, "lifecycle");
                Assert.That(lifecycle.ExitToMenu().IsSuccess, Is.True);
                Assert.That(lifecycle.ContinueRun().IsSuccess, Is.True);
                InvokeManager(manager, "InitGame");
                BoardRuntime runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
                Assert.That(runtime.Request.Address, Is.EqualTo(selected.Address));
                Assert.That(GetProperty<BoardBlueprint>(GetManagerField<Component>(manager, "boardScript"), "ActiveBlueprint").ContentHash, Is.EqualTo(hash));
                runtime.BoardState.TryGetGroundTool(new EntityId(20), out GroundToolState restoredAxe);
                Assert.That(restoredAxe.InstanceId, Is.EqualTo(firstAxe.InstanceId));
                Assert.That((bool)InvokeManager(manager, "HandleBoardOutcome", BoardOutcome.ExitReached(runtime.Request)), Is.False);
                InvokeManager(manager, "HideLevelImage");
                yield return null;
                RunState durable = session.ActiveRun;
                yield return ExecuteLandmark(manager, supplies ? "NNPNEECCCENE" : "NNNNNEE");
                Assert.That(session.ActiveRun, Is.Null);
                Assert.That(durable.Status, Is.EqualTo(RunStatus.Won));
                Assert.That(store.LoadRun().IsSuccess, Is.False);
                Assert.That(store.LoadProfile().Data.WonRunCount, Is.EqualTo(1));
                Assert.That(durable.CompletedLandmarks.Single().OutcomeId, Is.EqualTo(supplies ? "tower.supplies" : "tower.arrival"));
                Assert.That(durable.CompletedDayCount, Is.EqualTo(5));
                Assert.That(durable.Satiety, Is.EqualTo(supplies ? 108 : 93));
                Assert.That(durable.ActiveLandmark, Is.Null);
                Assert.That(store.LoadProfile().Data.GetNodeDiscoveryState("landmark.radio-tower"), Is.EqualTo(NodeDiscoveryState.Visited));
                int saves = store.RunSaves;
                Assert.That((bool)InvokeManager(manager, "HandleBoardOutcome", BoardOutcome.ExitReached(runtime.Request)), Is.False);
                Assert.That(store.RunSaves, Is.EqualTo(saves));
                UnityEngine.Object.DestroyImmediate(manager.gameObject);
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) UnityEngine.Object.DestroyImmediate(player);
                yield return null;
            }
        }

        /// <summary>Selection failure blocks first publication; completion and discovery retries never resolve again or replay resource rewards.</summary>
        [UnityTest]
        public IEnumerator LandmarkProduction_SaveAndDiscoveryFailuresRemainRetryableAndExactlyOnce()
        {
            Component manager = CreateLandmarkManager(out GameSession session, out TravelFaultStore store, null);
            store.FailRun = true;
            LogAssert.Expect(LogType.Error, "Landmark selection checkpoint failed: IoError");
            InvokeManager(manager, "InitGame");
            Assert.That(session.ActiveRun.ActiveLandmark, Is.Null);
            Assert.That(GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime"), Is.Null);
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            store.FailRun = false;
            InvokeManager(manager, "InitGame");
            InvokeManager(manager, "HideLevelImage");
            yield return null;
            LandmarkSolverResult solution = SolveLandmark(GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime"), "tower.supplies");
            int expectedFood = 120 - solution.SolutionPath.Count;
            yield return ExecuteLandmarkSteps(manager, solution.SolutionPath.Take(solution.SolutionPath.Count - 1));
            store.FailRun = true;
            LogAssert.Expect(LogType.Error, "Segment checkpoint failed: IoError");
            yield return ExecuteLandmarkSteps(manager, solution.SolutionPath.Skip(solution.SolutionPath.Count - 1));
            Assert.That(session.ActiveRun.CompletedLandmarks, Is.Empty);
            Assert.That(session.ActiveRun.ActiveLandmark, Is.Not.Null);
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(expectedFood));
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            int resolutions = GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").Coordinator.ResolutionCount;
            store.FailRun = false;
            store.FailProfile = true;
            LogAssert.Expect(LogType.Error, "Arrival discovery checkpoint failed: Injected discovery checkpoint failure.");
            Assert.That((bool)InvokeManager(manager, "RetryTravelCheckpoint"), Is.False);
            Assert.That(store.LoadRun().Data.CompletedLandmarks.Single().OutcomeId, Is.EqualTo("tower.supplies"));
            Assert.That(store.LoadProfile().Data.GetNodeDiscoveryState("landmark.radio-tower"), Is.Not.EqualTo(NodeDiscoveryState.Visited));
            int saves = store.RunSaves;
            store.FailProfile = false;
            RunState completed = session.ActiveRun;
            store.FailTerminalProfile = true;
            LogAssert.Expect(LogType.Error, "Run completion save failed: IoError");
            Assert.That((bool)InvokeManager(manager, "RetryTravelCheckpoint"), Is.False);
            Assert.That(session.ActiveRun, Is.SameAs(completed));
            Assert.That(completed.Status, Is.EqualTo(RunStatus.Won));
            Assert.That(completed.Satiety, Is.EqualTo(expectedFood));
            Assert.That(session.Profile.WonRunCount, Is.EqualTo(1));
            store.FailTerminalProfile = false;
            Assert.That((bool)InvokeManager(manager, "RetryTravelCheckpoint"), Is.True);
            Assert.That(store.RunSaves, Is.EqualTo(saves));
            Assert.That(session.ActiveRun, Is.Null);
            Assert.That(completed.Status, Is.EqualTo(RunStatus.Won));
            Assert.That(completed.CompletedLandmarks.Count, Is.EqualTo(1));
            Assert.That(completed.Satiety, Is.EqualTo(expectedFood));
            Assert.That(store.LoadProfile().Data.WonRunCount, Is.EqualTo(1));
            Assert.That(GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").Coordinator.ResolutionCount, Is.EqualTo(resolutions));
            Assert.That(store.LoadProfile().Data.GetNodeDiscoveryState("landmark.radio-tower"), Is.EqualTo(NodeDiscoveryState.Visited));
        }

        /// <summary>Real starvation terminalization preserves completed-day accounting but cannot record landmark success or arrival discovery.</summary>
        [UnityTest]
        public IEnumerator LandmarkProduction_DeathNeverRecordsOutcomeOrVisitedDestination()
        {
            Component manager = CreateLandmarkManager(out GameSession session, out TravelFaultStore store);
            InvokeManager(manager, "InitGame");
            InvokeManager(manager, "HideLevelImage");
            yield return null;
            RunState run = session.ActiveRun;
            run.ConsumeSatiety(99);
            GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").AnimationsEnabled = false;
            Assert.That(TrySubmit(manager, new WaitCommand(), out Task<CommandSubmission> pending), Is.True);
            while (!pending.IsCompleted) yield return null;
            Assert.That(pending.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
            Assert.That(run.Status, Is.EqualTo(RunStatus.Dead));
            Assert.That(run.CompletedLandmarks, Is.Empty);
            Assert.That(session.ActiveRun, Is.Null);
            Assert.That(store.LoadRun().Type, Is.EqualTo(SaveStoreResultType.Missing));
            Assert.That(store.LoadProfile().Data.RunSummaries.Single().DaysSurvived, Is.EqualTo(4));
            Assert.That(store.LoadProfile().Data.GetNodeDiscoveryState("landmark.radio-tower"), Is.Not.EqualTo(NodeDiscoveryState.Visited));
        }

        /// <summary>Actual production prefab art and labels are framed on desktop/portrait renders; opening the gate changes visible pixels.</summary>
        [UnityTest]
        public IEnumerator LandmarkProduction_DesktopAndPortraitShowAuthoredArtAndReadableLinks()
        {
            Component manager = CreateLandmarkManager(out _, out _);
            InvokeManager(manager, "InitGame");
            InvokeManager(manager, "HideLevelImage");
            yield return null;
            BoardRuntime runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
            var sizes = new[] { new Vector2Int(1280, 720), new Vector2Int(320, 640) };
            var closed = sizes.Select(size => CaptureLandmark(runtime, size, "closed")).ToArray();
            yield return ExecuteLandmark(manager, "NNP");
            for (int index = 0; index < sizes.Length; index++)
            {
                Color32[] opened = CaptureLandmark(runtime, sizes[index], "open");
                Assert.That(opened.Zip(closed[index], (left, right) => !left.Equals(right)).Count(changed => changed), Is.GreaterThan(100));
            }
        }

        /// <summary>Every curated layout renders real prefabs at both viewport shapes and exports neutral before images without solution instructions.</summary>
        [UnityTest]
        public IEnumerator LandmarkProduction_CuratedVariantsRenderAndExportNeutralPreviews()
        {
            int caseNumber = 0;
            foreach (string variantId in RadioTowerLandmark.Load().ReadTemplate().VariantIds)
            {
                caseNumber++;
                Component manager = CreateLandmarkManager(out _, out _, variantId);
                InvokeManager(manager, "InitGame");
                InvokeManager(manager, "HideLevelImage");
                yield return null;
                BoardRuntime runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
                var sizes = new[] { new Vector2Int(1280, 720), new Vector2Int(320, 640) };
                var closed = sizes.Select(size => CaptureLandmark(runtime, size, "case" + caseNumber + "-before", "HB-M66")).ToArray();
                yield return ExecuteLandmark(manager, variantId == "north-push" ? "NNNNEEP" : "NNP");
                for (int index = 0; index < sizes.Length; index++)
                {
                    Color32[] opened = CaptureLandmark(runtime, sizes[index], "case" + caseNumber + "-after", "HB-M66-moderator");
                    Assert.That(opened.Zip(closed[index], (left, right) => !left.Equals(right)).Count(changed => changed), Is.GreaterThan(100));
                }
                UnityEngine.Object.DestroyImmediate(manager.gameObject);
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) UnityEngine.Object.DestroyImmediate(player);
                yield return null;
            }
        }

        private static Color32[] CaptureLandmark(BoardRuntime runtime, Vector2Int size, string state, string prefix = "HB-M64")
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
            var owner = new GameObject("Landmark capture camera");
            var target = new RenderTexture(size.x, size.y, 24);
            var texture = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                Camera camera = owner.AddComponent<Camera>();
                camera.enabled = false;
                camera.orthographic = true;
                camera.orthographicSize = Mathf.Max(5, 5f * size.y / size.x);
                camera.transform.position = new Vector3(3.5f, 3.5f, -10);
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color32(12, 28, 20, 255);
                camera.targetTexture = target;
                foreach (var entity in runtime.BoardState.GetEntities())
                {
                    GameObject view = runtime.Views[entity.Id];
                    Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(view), Is.Zero);
                    Assert.That(view.GetComponent<SpriteRenderer>().sprite, Is.Not.Null, entity.Id + ":" + entity.Definition.ContentId);
                    foreach (TextMesh label in view.GetComponentsInChildren<TextMesh>())
                    {
                        Bounds bounds = label.GetComponent<MeshRenderer>().bounds;
                        Assert.That(bounds.size.x, Is.LessThanOrEqualTo(0.93f));
                        Assert.That(bounds.size.y, Is.LessThanOrEqualTo(0.35f));
                        foreach (Vector3 corner in new[] { bounds.min, bounds.max })
                        {
                            Vector3 point = camera.WorldToViewportPoint(corner);
                            Assert.That(point.x, Is.InRange(0.01f, 0.99f));
                            Assert.That(point.y, Is.InRange(0.01f, 0.99f));
                        }
                    }
                }
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                texture.Apply();
                Color32[] pixels = texture.GetPixels32();
                Assert.That(pixels.Count(color => color.r > 120 && color.g > 100), Is.GreaterThan(1000));
                File.WriteAllBytes(Path.Combine(Path.GetTempPath(), prefix + "-" + state + "-" + size.x + "x" + size.y + ".png"), texture.EncodeToPNG());
                return pixels;
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(owner);
                UnityEngine.Object.DestroyImmediate(target);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private Component CreateLandmarkManager(out GameSession session, out TravelFaultStore store, string pinnedVariant = "base", int rootSeed = 64)
        {
            Component manager = CreateTravelManager(5, out session, out store, out _, out _);
            WorldDefinition world = WorldDefinitionJson.Deserialize(File.ReadAllText(Path.Combine(Application.dataPath, "GameData/World/prototype-world.json")));
            SetField(manager, "worldDefinition", world);
            var run = new RunState("radio-tower-production", rootSeed, new RunStateConfiguration(100, 100, 4, "forest.ridge"));
            world.TryGetEdge("road.ridge-radio-tower", out WorldEdgeDefinition edge);
            run.StartLeg(edge.EdgeId, edge.FromNodeId, edge.ToNodeId, edge.Segments.Select(segment =>
                new RouteSegmentState(segment.SegmentId, segment.GenerationConfigurationId, segment.GenerationVersion)));
            run.TryConsumeIntro(run.ActiveLeg.LegId);
            for (int index = 0; index < 4; index++) run.TryAdvanceSegment(run.ActiveLeg.LegId, run.ActiveLeg.CurrentSegment.SegmentId);
            if (pinnedVariant != null)
                Assert.That(run.TrySelectLandmark(new LandmarkRecord(BoardAddressFactory.Create(run, world), "landmark.radio-tower", 1, pinnedVariant)), Is.True);
            session.ContinueRun(run);
            SetField(manager, "worldMap", new WorldMapService(world, session, store, RadioTowerLandmark.CreateToolSources(world)));
            Assert.That(store.SaveRun(run).IsSuccess, Is.True);
            Assert.That(store.SaveProfile(session.Profile).IsSuccess, Is.True);
            Component board = GetManagerField<Component>(manager, "boardScript");
            SetField(board, "columns", 8);
            SetField(board, "rows", 8);
            SetField(board, "floorTiles", new[] { AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tiles/Floor1.prefab") });
            SetField(board, "outerWallTiles", new[] { AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tiles/OuterWall1.prefab") });
            SetField(board, "wallTiles", new[] { AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tiles/Bush01.prefab") });
            SetField(board, "groundFoodTiles", new[] { AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tiles/Raspberries.prefab") });
            SetField(board, "enemyTiles", new[] { AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Shambler10.prefab") });
            SetField(board, "exit", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tiles/Exit.prefab"));
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            SpriteRenderer playerRenderer = player.GetComponent<SpriteRenderer>();
            if (playerRenderer == null) playerRenderer = player.AddComponent<SpriteRenderer>();
            playerRenderer.sortingLayerName = "Units";
            Animator animator = player.GetComponent<Animator>();
            if (animator == null) animator = player.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab").GetComponent<Animator>().runtimeAnimatorController;
            animator.Rebind();
            animator.Update(0);
            return manager;
        }

        [UnityTest]
        public IEnumerator FixedAxeIsKnownAfterSightAndDoesNotRespawnAfterPickup()
        {
            Component manager = CreateLandmarkManager(out GameSession session, out TravelFaultStore store);
            var lifecycle = GetManagerField<RunLifecycleService>(manager, "lifecycle");
            var map = GetManagerField<WorldMapService>(manager, "worldMap");
            const string edgeId = "road.ridge-radio-tower";
            const string sourceId = RadioTowerLandmark.AxeSourceId;
            session.Profile.AdvanceNodeDiscovery("forest.ridge", NodeDiscoveryState.Visited);
            session.Profile.AdvanceNodeDiscovery("landmark.radio-tower", NodeDiscoveryState.Sighted);
            session.Profile.AdvanceEdgeDiscovery(edgeId, EdgeDiscoveryState.Sighted);
            Assert.That(map.GetAtlasSnapshot().Edges.Single(edge => edge.EdgeId == edgeId).ToolSources, Is.Empty);
            var beforeSight = store.LoadProfile();
            Assert.That(beforeSight.IsSuccess, Is.True, beforeSight.Type.ToString());
            Assert.That(beforeSight.Data.DiscoveredToolSourceIds, Is.Empty);
            var oldTool = session.ActiveRun.CreateToolInstance(ToolContentCatalog.Load()["shovel.basic"]);
            session.ActiveRun.EquipTool(0, oldTool);
            session.ActiveRun.EquipTool(1, session.ActiveRun.CreateToolInstance(ToolContentCatalog.Load()["shovel.basic"]));
            session.ActiveRun.ConsumeSatiety(20);
            Assert.That(store.SaveRun(session.ActiveRun).IsSuccess, Is.True);
            store.FailProfile = true;
            LogAssert.Expect(LogType.Error, "Board startup failed: Tool source profile checkpoint failed: IoError");
            InvokeManager(manager, "InitGame");
            Assert.That(map.GetAtlasSnapshot().Edges.Single(edge => edge.EdgeId == edgeId).ToolSources, Is.Empty);
            Assert.That(GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime"), Is.Null);
            store.FailProfile = false;
            ClickSourceSaveRetry();
            InvokeManager(manager, "HideLevelImage");
            yield return null;
            Assert.That(store.LoadProfile().Data.DiscoveredToolSourceIds, Is.EqualTo(new[] { sourceId }));
            Assert.That(map.GetAtlasSnapshot().Edges.Single(edge => edge.EdgeId == edgeId).ToolSources.Single().Taken, Is.False);
            var runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
            var ration = runtime.BoardState.GetEntities().Single(entity => entity.Definition.ContentId == RadioTowerLandmark.RationsId);
            Assert.That(runtime.BoardState.TryRemove(ration.Id), Is.True);
            session.ActiveRun.RestoreSatiety(OrdinaryBoardContent.RaspberryFoodReward);
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(80 + OrdinaryBoardContent.RaspberryFoodReward));
            var axeId = new EntityId(20);
            Assert.That(runtime.BoardState.TryGetEntity(axeId, out BoardEntityState axe), Is.True);
            Assert.That(runtime.BoardState.TryMove(runtime.PlayerId, axe.Position), Is.True);
            var pickup = new ToolPickupQuery().GetOptions(runtime.BoardState, runtime.RunState, runtime.PlayerId)
                .Single(option => option.Tool.SourceId == sourceId).Choices.Single(choice => choice.SlotIndex == 0);
            var enemy = runtime.Enemies.Single();
            enemy.ResetForBoard();
            enemy.LockIntent(new EnemyIntent(enemy.ActorId, EnemyIntentKind.Move, new GridPosition(6, 4),
                runtime.PlayerId, attackOnPlayerEntry: true));
            GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").AnimationsEnabled = true;
            store.FailRun = true;
            LogAssert.Expect(LogType.Error, "Tool source pickup checkpoint failed: IoError");
            Assert.That(TrySubmit(manager, pickup, out Task<CommandSubmission> pending), Is.True);
            Assert.That(pending.IsCompleted, Is.False, "The enemy move must still be presenting.");
            LogAssert.Expect(LogType.Error, "Tool source pickup checkpoint failed: IoError");
            Assert.That((bool)InvokeManager(manager, "ExitToMenu"), Is.False);
            Assert.That(session.ActiveRun, Is.SameAs(runtime.RunState));
            while (!pending.IsCompleted) yield return null;
            Assert.That(pending.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
            Assert.That(store.LoadRun().Data.TakenToolSourceIds, Is.Empty);
            Assert.That(map.GetAtlasSnapshot().Edges.Single(edge => edge.EdgeId == edgeId).ToolSources.Single().Taken, Is.False);
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            int satiety = session.ActiveRun.Satiety;
            store.FailRun = false;
            ClickSourceSaveRetry();
            Assert.That(session.ActiveRun.Satiety, Is.EqualTo(satiety));
            Assert.That(store.LoadRun().Data.TakenToolSourceIds, Is.EqualTo(new[] { sourceId }));
            Assert.That(store.LoadRun().Data.Satiety, Is.EqualTo(80), "Earlier local ration effects must not leak into the source checkpoint.");
            Assert.That(map.GetAtlasSnapshot().Edges.Single(edge => edge.EdgeId == edgeId).ToolSources.Single().Taken, Is.True);
            Assert.That(lifecycle.ExitToMenu().IsSuccess, Is.True);
            Assert.That(lifecycle.ContinueRun().IsSuccess, Is.True);
            InvokeManager(manager, "InitGame");
            runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
            Assert.That(runtime.BoardState.TryGetGroundTool(axeId, out GroundToolState restoredDrop), Is.True);
            Assert.That(restoredDrop.InstanceId, Is.EqualTo(oldTool.InstanceId));
            Assert.That(restoredDrop.Charges, Is.EqualTo(oldTool.Charges));
            Assert.That(restoredDrop.SourceId, Is.Null);
            Assert.That(runtime.Views[axeId].GetComponentsInChildren<SpriteRenderer>(true).All(sprite => !sprite.enabled), Is.True);
            Assert.That(GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").GroundToolsDisplay.Root
                .GetComponentsInChildren<TextMesh>().Any(label => label.text.StartsWith("Shovel", StringComparison.Ordinal)), Is.True);
            Assert.That(runtime.BoardState.TryGetEntity(ration.Id, out _), Is.True);
            Assert.That(runtime.RunState.ToolSlots[0].Instance.InstanceId, Is.EqualTo(pickup.Tool.InstanceId));
            Assert.That(lifecycle.MarkDead().IsSuccess, Is.True);
            Assert.That(store.LoadProfile().Data.DiscoveredToolSourceIds, Is.EqualTo(new[] { sourceId }));

            WorldDefinition world = GetManagerField<WorldDefinition>(manager, "worldDefinition");
            Assert.That(lifecycle.StartNewRun("new-source-run", 64, new RunStateConfiguration(100, 100, 4, "forest.ridge")).IsSuccess, Is.True);
            RunState newRun = session.ActiveRun;
            Assert.That(world.TryGetEdge(edgeId, out WorldEdgeDefinition owner), Is.True);
            newRun.StartLeg(edgeId, owner.FromNodeId, owner.ToNodeId, owner.Segments.Select(segment =>
                new RouteSegmentState(segment.SegmentId, segment.GenerationConfigurationId, segment.GenerationVersion)));
            newRun.TryConsumeIntro(newRun.ActiveLeg.LegId);
            for (int index = 0; index < owner.SegmentCount - 1; index++)
                newRun.TryAdvanceSegment(newRun.ActiveLeg.LegId, newRun.ActiveLeg.CurrentSegment.SegmentId);
            InvokeManager(manager, "InitGame");
            runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
            Assert.That(runtime.BoardState.TryGetGroundTool(axeId, out GroundToolState fresh), Is.True);
            Assert.That(fresh.SourceId, Is.EqualTo(sourceId));
            Assert.That(newRun.TakenToolSourceIds, Is.Empty);
            Assert.That(map.GetAtlasSnapshot().Edges.Single(edge => edge.EdgeId == edgeId).ToolSources.Single().Taken, Is.False);
        }

        private static void ClickSourceSaveRetry()
        {
            GameObject retry = GameObject.Find("Retry source save");
            Assert.That(retry, Is.Not.Null);
            retry.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.That(GameObject.Find("Retry source save"), Is.Null);
        }

        private static LandmarkSolverResult SolveLandmark(BoardRuntime runtime, string outcomeId)
        {
            LandmarkTemplate template = RadioTowerLandmark.Load().ReadTemplate();
            LandmarkBoard landmark = template.CreateBoard(runtime.Request.Address, runtime.RunState.ActiveLandmark.VariantId);
            LandmarkSolverResult solution = new LandmarkSolver(landmark, runtime.BoardState, runtime.RunState,
                runtime.PlayerId, runtime.Enemies, RadioTowerLandmark.CreateCatalog(), runtime.ClearingRules).Solve(outcomeId);
            Assert.That(solution.Status, Is.EqualTo(LandmarkSolverStatus.Solved), solution.ToString());
            return solution;
        }

        private static IEnumerator ExecuteLandmarkSteps(Component manager, IEnumerable<LandmarkSolverStep> steps)
        {
            BoardRuntime runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
            GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").AnimationsEnabled = false;
            foreach (LandmarkSolverStep step in steps)
            {
                PlayerCommand command = step.CreateCommand(runtime.BoardState, runtime.RunState, runtime.PlayerId);
                Assert.That(TrySubmit(manager, command, out Task<CommandSubmission> pending), Is.True, step.ToString());
                while (!pending.IsCompleted) yield return null;
                Assert.That(pending.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                yield return null;
            }
        }

        private static IEnumerator ExecuteLandmark(Component manager, string sequence)
        {
            BoardRuntime runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
            GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").AnimationsEnabled = false;
            foreach (char step in sequence)
            {
                PlayerCommand command = step == 'P' || step == 'C' ? (PlayerCommand)runtime.Interactions
                    .GetOptions(runtime.BoardState, runtime.RunState, runtime.PlayerId)
                    .Single(option => option.TargetId.Equals(new EntityId(step == 'P' ? 10 : 11))).CreateCommand() :
                    new MoveCommand(step == 'N' ? Direction.North : Direction.East);
                Assert.That(TrySubmit(manager, command, out Task<CommandSubmission> pending), Is.True, "sequence=" + sequence + " step=" + step);
                while (!pending.IsCompleted) yield return null;
                Assert.That(pending.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                yield return null;
            }
        }
#endif

        private IEnumerator ExerciseProductionTravel(int count)
        {
            Component manager = CreateTravelManager(count, out GameSession session, out TravelFaultStore store,
                out UnityEngine.UI.Text dayText, out Component player);
            Assert.That((bool)InvokeManager(manager, "BeginRouteChoice"), Is.True);
            Assert.That((bool)InvokeManager(manager, "ChooseRoute", "road.start-east-creek"), Is.True);
            Assert.That(store.LoadRun().Data.ActiveLeg.IntroState, Is.EqualTo(DayIntroState.Pending));
            Assert.That(session.ActiveRun.ReachedCheckpointNodeId, Is.EqualTo("forest.start"));
            Assert.That(session.Profile.GetEdgeDiscoveryState("road.start-east-creek"), Is.EqualTo(EdgeDiscoveryState.Sighted));
            InvokeManager(manager, "InitGame");
            Assert.That(dayText.text, Is.EqualTo("Day: 1"));
            Assert.That(store.LoadRun().Data.ActiveLeg.IntroState, Is.EqualTo(DayIntroState.Consumed));
            Assert.That(GetManagerField<GameObject>(manager, "levelImage").activeSelf, Is.True);
            Assert.That(GetManagerField<UnityEngine.UI.Text>(player, "foodText").gameObject.activeSelf, Is.False);
            Assert.That(GetManagerField<UnityEngine.UI.Text>(player, "healthText").gameObject.activeSelf, Is.False);
            Assert.That(TrySubmit(manager, new WaitCommand(), out _), Is.False);
            InvokeManager(manager, "HideLevelImage");
            yield return null;

            for (int index = 0; index < count; index++)
            {
                BoardRuntime runtime = GetProperty<BoardRuntime>(manager, "ActiveBoardRuntime");
                BoardRequest request = runtime.Request;
                GetProperty<BoardEventPresenter>(manager, "ActiveBoardPresenter").AnimationsEnabled = false;
                Assert.That(request.Address.DayNumber, Is.EqualTo(1));
                Assert.That(session.ActiveRun.ActiveLeg.SegmentIndex, Is.EqualTo(index));
                Assert.That(runtime.BoardState.GetEntities().Single(entity => entity.Id.Equals(runtime.PlayerId)).Position,
                    Is.EqualTo(new GridPosition(0, 0)), "Every stable segment boundary starts at its own spawn.");
                int before = store.RunSaves;
                foreach (Direction direction in new[] { Direction.North, Direction.East })
                {
                    Assert.That(TrySubmit(manager, new MoveCommand(direction), out Task<CommandSubmission> submission), Is.True);
                    while (!submission.IsCompleted)
                        yield return null;
                    Assert.That(submission.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented),
                        "Segment " + index + ", direction " + direction);
                    yield return null;
                }
                Assert.That(runtime.Controller.IsTerminal, Is.True);
                Assert.That(runtime.RunState.Satiety, Is.EqualTo(100 - (index + 1) * 2));
                Assert.That(store.RunSaves, Is.EqualTo(before + 1));
                Assert.That((bool)InvokeManager(manager, "HandleBoardOutcome", BoardOutcome.ExitReached(request)), Is.False);
                Assert.That(store.RunSaves, Is.EqualTo(before + 1), "Duplicate outcome must not save again.");
                bool final = index == count - 1;
                Assert.That(GetProperty<bool>(manager, "IsRouteChoiceActive"), Is.EqualTo(final));
                Assert.That(session.ActiveRun.CompletedDayCount, Is.EqualTo(final ? 1 : 0));
                Assert.That(session.ActiveRun.ReachedCheckpointNodeId, Is.EqualTo(final ? "forest.east-creek" : "forest.start"));
                Assert.That(session.Profile.GetNodeDiscoveryState("forest.east-creek"),
                    Is.EqualTo(final ? NodeDiscoveryState.Visited : NodeDiscoveryState.Sighted));
                Assert.That(session.Profile.GetEdgeDiscoveryState("road.start-east-creek"),
                    Is.EqualTo(final ? EdgeDiscoveryState.Traversed : EdgeDiscoveryState.Sighted));
                if (!final)
                {
                    InvokeManager(manager, "BlockBoardStartup");
                    InvokeManager(manager, "InitGame");
                    Assert.That(GetManagerField<GameObject>(manager, "levelImage").activeSelf, Is.False);
                    Assert.That(GetManagerField<UnityEngine.UI.Text>(player, "foodText").gameObject.activeSelf, Is.True);
                    yield return null;
                }
            }
            Assert.That(session.ActiveRun.TravelHistory.Single().CompletedSegmentCount, Is.EqualTo(count));
            Assert.That(store.LoadRun().Data.CompletedDayCount, Is.EqualTo(1));
            Assert.That((bool)InvokeManager(manager, "ChooseRoute", "road.east-creek-old-road"), Is.True);
            Assert.That(session.ActiveRun.CurrentDay, Is.EqualTo(2));
            Assert.That(session.ActiveRun.CompletedDayCount, Is.EqualTo(1));
            Assert.That(session.ActiveRun.ActiveLeg.LegId, Is.EqualTo("leg.2"));
        }

        private Component CreateTravelManager(int count, out GameSession session, out TravelFaultStore store,
            out UnityEngine.UI.Text dayText, out Component player)
        {
            persistenceRoot = Path.Combine(Path.GetTempPath(), "HB-M312-production-" + Guid.NewGuid().ToString("N"));
            gameManagerType.GetField("PersistenceRootOverride", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, persistenceRoot);
            Component board = CreateBoardManager();
            Component manager = board.gameObject.AddComponent(gameManagerType);
            TextAsset world = new TextAsset(File.ReadAllText(Path.Combine(Application.dataPath, "GameData/World/prototype-world.json")));
            createdAssets.Add(world);
            SetField(manager, "worldDefinitionJson", world);
            SetField(manager, "levelStartDelay", 100f);
            SetField(manager, "sceneLoader", new Action<string>(_ => { }));
            Assert.That((bool)InvokeManager(manager, "TryEnsureWorldMap"), Is.True);
            session = GetProperty<GameSession>(manager, "Session");
            store = new TravelFaultStore(new FileSystemSaveStore(persistenceRoot));
            var lifecycle = new RunLifecycleService(session, store);
            SetField(manager, "saveStore", store);
            SetField(manager, "lifecycle", lifecycle);
            Assert.That(lifecycle.StartNewRun("production-travel", 54321,
                new RunStateConfiguration(100, 100, 0, "forest.start")).IsSuccess, Is.True);
            WorldDefinition original = WorldDefinitionJson.Deserialize(world.text);
            WorldDefinition fixture = new WorldDefinition(original.WorldDefinitionId, original.Version,
                original.StartNodeId, original.GoalNodeId, original.Nodes, original.Edges.Select(edge =>
                    new WorldEdgeDefinition(edge.EdgeId, edge.FromNodeId, edge.ToNodeId, edge.WorldDirection, edge.ClueKey,
                        (edge.EdgeId == "road.start-east-creek" ? edge.Segments.Take(count) : edge.Segments)
                            .Select(segment => new RouteSegmentDefinition(segment.SegmentId, "legacy.board.v1", 1)))));
            SetField(manager, "worldDefinition", fixture);
            SetField(manager, "worldMap", new WorldMapService(fixture, session, store));
            Assert.That((bool)InvokeManager(manager, "TryEnterCurrentWorldNode"), Is.True);
            GameObject playerObject = CreateObject("Travel Player", 0, 0);
            playerObject.tag = "Player";
            player = playerObject.AddComponent(boardManagerType.Assembly.GetType("PlayerScript", true));
            SetField(player, "animationsEnabled", false);
            SetField(player, "foodText", CreateObject("Travel food HUD", 0, 0).AddComponent<UnityEngine.UI.Text>());
            SetField(player, "healthText", CreateObject("Travel health HUD", 0, 0).AddComponent<UnityEngine.UI.Text>());
            GameObject transition = CreateObject("LevelImage", 0, 0);
            GameObject text = CreateObject("LevelText", 0, 0);
            text.transform.SetParent(transition.transform, false);
            dayText = text.AddComponent<UnityEngine.UI.Text>();
            return manager;
        }

        private sealed class TravelFaultStore : ISaveStore
        {
            private readonly ISaveStore inner;
            public TravelFaultStore(ISaveStore inner) { this.inner = inner; }
            public bool FailRun { get; set; }
            public bool FailProfile { get; set; }
            public bool FailTerminalProfile { get; set; }
            public int RunSaves { get; private set; }
            public SaveStoreResult SaveRun(RunState run)
            {
                RunSaves++;
                return FailRun ? SaveStoreResult.IoError("Injected travel checkpoint failure.") : inner.SaveRun(run);
            }
            public SaveStoreResult SaveProfile(ProfileState profile) => FailProfile || FailTerminalProfile && profile.WonRunCount > 0
                ? SaveStoreResult.IoError("Injected discovery checkpoint failure.") : inner.SaveProfile(profile);
            public SaveStoreResult<RunState> LoadRun() => inner.LoadRun();
            public SaveStoreResult<ProfileState> LoadProfile() => inner.LoadProfile();
            public SaveStoreResult ResetGame(ProfileState profile, RunState run) => inner.ResetGame(profile, run);
            public SaveStoreResult DeleteRun() => inner.DeleteRun();
        }

        private static bool TrySubmit(Component manager, PlayerCommand command, out Task<CommandSubmission> submission)
        {
            object[] arguments = { command, null };
            bool admitted = (bool)InvokeManager(manager, "TrySubmitCommand", arguments);
            submission = (Task<CommandSubmission>)arguments[1];
            return admitted;
        }

        private Component CreateBoardManager()
        {
            GameObject owner = CreateObject("Runtime Board Manager", 0, 0);
            Component manager = owner.AddComponent(boardManagerType);
            SetField(manager, "columns", 2);
            SetField(manager, "rows", 2);
            SetCount(manager, "wallCount", 0, 0);
            SetCount(manager, "foodCount", 0, 0);
            SetCount(manager, "aidCount", 0, 0);
            SetCount(manager, "buriedCount", 0, 0);

            GameObject floor = CreateObject("Floor Prefab", 0, 0);
            GameObject outer = CreateObject("Outer Prefab", 0, 0);
            GameObject unused = CreateObject("Unused Prefab", 0, 0);
            unused.AddComponent<SpriteRenderer>();
            GameObject exit = CreateObject("Exit Prefab", 0, 0);
            SetField(manager, "floorTiles", new[] { floor });
            SetField(manager, "outerWallTiles", new[] { outer });
            SetField(manager, "wallTiles", new[] { unused });
            SetField(manager, "groundFoodTiles", new[] { unused });
            SetField(manager, "bushFoodTiles", unused);
            SetField(manager, "buriedFoodTiles", new[] { unused });
            SetField(manager, "aidTiles", new[] { unused });
            SetField(manager, "enemyTiles", new[] { unused });
            SetField(manager, "exit", exit);
            return manager;
        }

        private string[] GeneratedLayout(Component manager)
        {
            Transform holder = (Transform)boardManagerType.GetField("boardHolder",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager);
            return holder.Cast<Transform>().Select(view => view.name + ":" + (int)view.position.x + ":" + (int)view.position.y)
                .OrderBy(value => value, StringComparer.Ordinal).ToArray();
        }

        private static string[] GameplayLayout(BoardRuntime runtime)
        {
            return runtime.BoardState.GetEntities().Select(entity => entity.Id + ":" + entity.Definition.Layer + ":" + entity.Position)
                .OrderBy(value => value, StringComparer.Ordinal).ToArray();
        }

        private BoardRuntime InvokeSetup(
            Component manager,
            BoardRequest request,
            RunState run,
            GameObject player)
        {
            MethodInfo method = boardManagerType.GetMethod(
                "SetupScene",
                BindingFlags.Instance | BindingFlags.Public,
                null,
                new[] { typeof(BoardRequest), typeof(RunState), typeof(GameObject) },
                null);
            Assert.That(method, Is.Not.Null);
            return (BoardRuntime)method.Invoke(manager, new object[] { request, run, player });
        }

        private void SetCount(Component manager, string fieldName, int minimum, int maximum)
        {
            Type countType = boardManagerType.GetNestedType("Count", BindingFlags.Public);
            object count = Activator.CreateInstance(countType, minimum, maximum);
            SetField(manager, fieldName, count);
        }

        private static void SetField(Component target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private static T GetProperty<T>(Component target, string propertyName)
        {
            PropertyInfo property = target.GetType().GetProperty(
                propertyName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.That(property, Is.Not.Null, propertyName);
            return (T)property.GetValue(target, null);
        }

        private GameObject CreateObject(string name, int x, int y)
        {
            var instance = new GameObject(name);
            instance.transform.position = new Vector3(x, y, 0f);
            createdObjects.Add(instance);
            return instance;
        }

        private static RunState CreateRun()
        {
            return new RunState(
                "runtime-playmode-run",
                54321,
                new RunStateConfiguration(100, 100, 0, "forest.start"));
        }

        private static BoardRequest CreateRequest(RunState run, int difficulty = 1)
        {
            return new BoardRequest(
                run.RunId,
                run.RunSeed,
                run.WorldNodeId,
                run.CurrentDay,
                run.GetBoardSeed(),
                "forest",
                "temperate",
                difficulty);
        }
    }
}
