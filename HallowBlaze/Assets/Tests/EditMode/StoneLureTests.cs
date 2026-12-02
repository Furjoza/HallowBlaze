using System;
using System.Collections;
using System.Linq;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.Persistence;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;
using HallowBlaze.Core.Turns.Resolution;
using HallowBlaze.Presentation.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using EntityId = HallowBlaze.Core.Board.Primitives.EntityId;

namespace HallowBlaze.Tests.EditMode
{
    /// <summary>Deterministic real-command stone scenarios; no production distribution or player profile is touched.</summary>
    public sealed class StoneLureTests
    {
        internal static readonly EntityId PlayerId = new EntityId(1);

        /// <summary>Preservation depends on Unity's scene copy, not on a scene path, root count or automatic save.</summary>
        [TestCase(false, EnterPlayModeOptions.None, true)]
        [TestCase(false, EnterPlayModeOptions.DisableSceneReload, true)]
        [TestCase(false, EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload, true)]
        [TestCase(true, EnterPlayModeOptions.None, true)]
        [TestCase(true, EnterPlayModeOptions.DisableDomainReload, true)]
        [TestCase(true, EnterPlayModeOptions.DisableSceneReload, false)]
        [TestCase(true, EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload, false)]
        public void PuzzleLauncherRequiresTheNativeSceneCopy(bool customOptions, EnterPlayModeOptions options, bool expected) =>
            Assert.That(StoneLurePrototypeLauncher.CanRestoreScenes(customOptions, options), Is.EqualTo(expected));

        /// <summary>Cancel and failed Play admission preserve scene objects, dirtiness, prior start scene and sandbox ownership.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void PuzzleLauncherCancellationAndAdmissionFailurePreserveEditor(bool failEntry)
        {
            Scene scene = SceneManager.GetActiveScene();
            GameObject[] roots = scene.GetRootGameObjects();
            bool dirty = scene.isDirty;
            SceneAsset start = EditorSceneManager.playModeStartScene;
            Assert.That(BoardAuthoringTestContext.IsRequested || StoneLurePrototypeLauncher.HasRecovery, Is.False);
            try
            {
                if (failEntry)
                    Assert.Throws<InvalidOperationException>(() => StoneLurePrototypeLauncher.TryLaunch(() => true,
                        () => throw new InvalidOperationException("Injected Play admission failure.")));
                else Assert.That(StoneLurePrototypeLauncher.TryLaunch(() => false, () => Assert.Fail("Cancel cannot enter Play Mode.")), Is.False);
                Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(scene));
                Assert.That(scene.GetRootGameObjects(), Is.EqualTo(roots));
                Assert.That(scene.isDirty, Is.EqualTo(dirty));
                Assert.That(EditorSceneManager.playModeStartScene, Is.EqualTo(start));
                Assert.That(BoardAuthoringTestContext.IsRequested || StoneLurePrototypeLauncher.HasRecovery, Is.False);
            }
            finally { StoneLurePrototypeLauncher.Stop(); }
        }

        /// <summary>Named content and a dirty unnamed additive scene survive real Play/Stop without running the original gameplay components.</summary>
        [UnityTest]
        public IEnumerator PuzzleLauncherPreservesNamedAndDirtyAdditiveScenes()
        {
            string start = AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene);
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
            Scene extra = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var marker = new GameObject("Unsaved additive marker");
            marker.transform.position = new Vector3(7, 5, 3);
            SceneManager.MoveGameObjectToScene(marker, extra);
            SceneManager.SetActiveScene(extra);
            EditorSceneManager.MarkSceneDirty(extra);
            SessionState.SetString("HallowBlaze.StonePrototype.SceneRegression", new Newtonsoft.Json.Linq.JObject { ["originalStart"] = start }.ToString());
            Assert.That(StoneLurePrototypeLauncher.TryLaunch(() => true, () => { }), Is.True, StoneLurePrototypeLauncher.LastMessage);
            yield return new EnterPlayMode();
            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Stone prototype"));
            Assert.That(UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                .Any(component => component.GetType().Name == "GameManager"), Is.False);
            yield return new ExitPlayMode();
            StoneLurePrototypeLauncher.Recover();
            Assert.That(StoneLurePrototypeLauncher.HasRecovery, Is.False, StoneLurePrototypeLauncher.LastMessage);
            Assert.That(SceneManager.sceneCount, Is.EqualTo(2));
            Assert.That(SceneManager.GetSceneAt(0).path, Is.EqualTo("Assets/Scenes/Main.unity"));
            Assert.That(SceneManager.GetSceneAt(0).isDirty, Is.False);
            extra = SceneManager.GetActiveScene();
            Assert.That(extra.path, Is.Empty);
            Assert.That(extra.isDirty, Is.True);
            marker = extra.GetRootGameObjects().Single();
            Assert.That(marker.name, Is.EqualTo("Unsaved additive marker"));
            Assert.That(marker.activeSelf, Is.True);
            Assert.That(marker.transform.position, Is.EqualTo(new Vector3(7, 5, 3)));
            SessionState.EraseString("HallowBlaze.StonePrototype.SceneRegression");
            EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity", OpenSceneMode.Single);
        }

        /// <summary>Failed round-trip assertions cannot leave a launcher lock or a test-authored scene in the next case.</summary>
        [UnityTearDown]
        public IEnumerator RecoverPuzzleSceneRegression()
        {
            const string key = "HallowBlaze.StonePrototype.SceneRegression";
            string saved = SessionState.GetString(key, "");
            if (saved == "") yield break;
            if (EditorApplication.isPlaying) yield return new ExitPlayMode();
            StoneLurePrototypeLauncher.Stop();
            var expected = Newtonsoft.Json.Linq.JObject.Parse(saved);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>((string)expected["originalStart"]);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.EraseString(key);
            StoneLurePrototypeLauncher.Recover();
        }

        /// <summary>Real Play/Stop preserves an empty or camera-bearing Untitled scene, including unsaved edits and the prior start scene.</summary>
        [UnityTest]
        public IEnumerator PuzzleLauncherPreservesUntitledThroughRealPlayStop([Values(false, true)] bool dirty, [Values(false, true)] bool camera)
        {
            string originalStart = AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene);
            Scene scene = EditorSceneManager.NewScene(camera ? NewSceneSetup.DefaultGameObjects : NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera marker = null;
            if (camera)
            {
                marker = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>()).Single();
                if (dirty) { marker.transform.position = new Vector3(8, 6, -7); marker.orthographicSize = 13; }
            }
            if (dirty) EditorSceneManager.MarkSceneDirty(scene);
            SessionState.SetString("HallowBlaze.StonePrototype.SceneRegression", new Newtonsoft.Json.Linq.JObject
            {
                ["originalStart"] = originalStart, ["dirty"] = dirty, ["camera"] = camera,
                ["roots"] = new Newtonsoft.Json.Linq.JArray(scene.GetRootGameObjects().Select(root => root.name)),
                ["position"] = marker == null ? null : Newtonsoft.Json.Linq.JToken.FromObject(new[] { marker.transform.position.x, marker.transform.position.y, marker.transform.position.z }),
                ["size"] = marker == null ? 0 : marker.orthographicSize
            }.ToString());
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Menu.unity");
            Assert.That(StoneLurePrototypeLauncher.TryLaunch(() => true, () => { }), Is.True, StoneLurePrototypeLauncher.LastMessage);
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(scene));
            Assert.That(scene.GetRootGameObjects().Select(root => root.name), Is.EqualTo(Newtonsoft.Json.Linq.JObject.Parse(
                SessionState.GetString("HallowBlaze.StonePrototype.SceneRegression", ""))["roots"].ToObject<string[]>()));
            Assert.That(scene.isDirty, Is.EqualTo(dirty));
            yield return new EnterPlayMode();
            yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Stone prototype"));
            Assert.That(BoardAuthoringTestContext.Active, Is.Not.Null);
            Camera[] activeCameras = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            Assert.That(activeCameras.Length, Is.EqualTo(1), string.Join(", ", activeCameras.Select(value => value.name + ":" + value.gameObject.scene.name)));
            yield return new ExitPlayMode();
            StoneLurePrototypeLauncher.Recover();
            Assert.That(StoneLurePrototypeLauncher.HasRecovery, Is.False, StoneLurePrototypeLauncher.LastMessage);
            var expected = Newtonsoft.Json.Linq.JObject.Parse(SessionState.GetString("HallowBlaze.StonePrototype.SceneRegression", ""));
            scene = SceneManager.GetActiveScene();
            Assert.That(scene.path, Is.Empty);
            Assert.That(SceneManager.sceneCount, Is.EqualTo(1));
            Assert.That(scene.isDirty, Is.EqualTo((bool)expected["dirty"]));
            Assert.That(scene.GetRootGameObjects().Select(root => root.name), Is.EqualTo(expected["roots"].ToObject<string[]>()));
            Assert.That(AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene), Is.EqualTo("Assets/Scenes/Menu.unity"));
            if ((bool)expected["camera"])
            {
                marker = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Camera>()).Single();
                Assert.That(marker.gameObject.activeSelf, Is.True);
                Assert.That(marker.transform.position, Is.EqualTo(new Vector3((float)expected["position"][0], (float)expected["position"][1], (float)expected["position"][2])));
                Assert.That(marker.orthographicSize, Is.EqualTo((float)expected["size"]));
            }
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>((string)expected["originalStart"]);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.EraseString("HallowBlaze.StonePrototype.SceneRegression");
        }

        /// <summary>The same puzzle distinguishes a legal inaudible landing from a newer audible footstep replacing the lure.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void PuzzleInaudibleAndOverwrittenLuresUseNormalHearing(bool overwrite)
        {
            BoardState board = NewPuzzleBoard();
            RunState run = NewPuzzleRun();
            var listener = new ListenerState(new EntityId(2), new ListenerDefinition());
            var phases = new MixedEnemyTurnPhases(Array.Empty<ShamblerState>(), new[] { listener });
            phases.PlanInitialIntents(board, PlayerId);
            var controller = new TurnController(board, run, PlayerId, new TurnResolver(ActionNoiseProfile.Prototype), phases.Handlers);
            GridPosition target = overwrite ? new GridPosition(3, 3) : new GridPosition(1, 4);
            QuickPocketOption stone = new QuickPocketQuery().GetOption(board, run, PlayerId, InventoryLayoutEntry.LeftPocket, target);
            Assert.That(stone, Is.Not.Null);
            TurnResult thrown = controller.Resolve(stone.CreateCommand(new WaitCommand()));
            Assert.That(thrown.Accepted, Is.True);
            BoardNoise impact = thrown.Events.OfType<StoneThrownEvent>().Single().Noise;
            Assert.That(impact.AudibleCells.Contains(new GridPosition(3, 2)), Is.EqualTo(overwrite));
            if (overwrite)
            {
                Assert.That(listener.LockedIntent.InvestigationTarget, Is.EqualTo(target));
                TurnResult moved = controller.Resolve(new MoveCommand(Direction.East));
                Assert.That(moved.Accepted, Is.True);
                BoardNoise footstep = moved.Events.OfType<NoiseEvent>().Single().Noise;
                Assert.That(board.TryGetListenerNoise(listener.ActorId, out BoardNoise retained), Is.True);
                Assert.That(retained.Id, Is.EqualTo(footstep.Id));
                Assert.That(listener.LockedIntent.InvestigationTarget, Is.EqualTo(new GridPosition(2, 2)));
            }
            else
            {
                Assert.That(board.TryGetListenerNoise(listener.ActorId, out _), Is.False);
                Assert.That(listener.LockedIntent.Kind, Is.EqualTo(EnemyIntentKind.Wait));
            }
            Assert.That(run.Inventory.Placements.Sum(placement => placement.Item.Quantity), Is.EqualTo(2));
            Assert.That(run.Satiety, Is.EqualTo(overwrite ? 98 : 99));
        }

        /// <summary>Invalid landing and empty supply never open a diversion, consume a turn or alter the announced Wait.</summary>
        [Test]
        public void PuzzleRejectedAndZeroStockAttemptsRemainFree()
        {
            BoardState board = NewPuzzleBoard();
            RunState run = NewPuzzleRun();
            var listener = new ListenerState(new EntityId(2), new ListenerDefinition());
            var phases = new MixedEnemyTurnPhases(Array.Empty<ShamblerState>(), new[] { listener });
            phases.PlanInitialIntents(board, PlayerId);
            EnemyIntent locked = listener.LockedIntent;
            var controller = new TurnController(board, run, PlayerId, new TurnResolver(ActionNoiseProfile.Prototype), phases.Handlers);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                if (attempt == 1) run.RestoreInventoryState(run.InventoryContent, 0, Array.Empty<InventoryPlacement>());
                string before = PersistenceJsonSerializer.SerializeRun(run);
                var invalid = new QuickItemUse(InventoryLayoutEntry.LeftPocket, "puzzle.left", StoneItemContent.DefinitionId,
                    attempt == 0 ? new GridPosition(1, 2) : new GridPosition(3, 3), 1);
                TurnResult result = controller.Resolve(new QuickPocketCommand(new WaitCommand(), new GridPosition(1, 2), 0, new[] { invalid }));
                Assert.That(result.Accepted || result.ConsumesTurn, Is.False);
                Assert.That(result.Events, Is.Empty);
                Assert.That(PersistenceJsonSerializer.SerializeRun(run), Is.EqualTo(before));
                Assert.That(listener.LockedIntent, Is.SameAs(locked));
                Assert.That(board.GetActiveNoises(), Is.Empty);
            }
            Assert.That(new QuickPocketQuery().GetOption(board, run, PlayerId, InventoryLayoutEntry.LeftPocket, new GridPosition(3, 3)), Is.Null);
        }

        /// <summary>The playable publication prepares only the existing external sandbox and never a player's profile.</summary>
        [Test]
        public void PuzzlePublicationCreatesOnlyAnIsolatedContext()
        {
            Assert.That(BoardAuthoringTestContext.IsRequested, Is.False);
            string root = BoardAuthoringTestContext.CreateSaveRootPath();
            try
            {
                var context = BoardAuthoringTestContext.PrepareLocal(StoneLurePrototypeLauncher.TemplateJson, "base", 511, 100, 100, false, root);
                Assert.That(context.SaveRoot, Is.EqualTo(root));
                Assert.That(context.Template.Id, Is.EqualTo("prototype.stone-passage"));
                Assert.That(context.CreateInitialRun().Inventory.Placements, Is.Empty);
            }
            finally { BoardAuthoringTestContext.Cancel(); }
        }

        /// <summary>A finite lure opens a one-cell passage only after the Listener executes its retained next-step intent.</summary>
        [Test]
        public void PuzzleLureOpensPassageThroughTheRealController()
        {
            BoardState board = NewPuzzleBoard();
            RunState run = NewPuzzleRun();
            var listener = new ListenerState(new EntityId(2), new ListenerDefinition());
            var phases = new MixedEnemyTurnPhases(Array.Empty<ShamblerState>(), new[] { listener });
            phases.PlanInitialIntents(board, PlayerId);
            var controller = new TurnController(board, run, PlayerId, new TurnResolver(ActionNoiseProfile.Prototype), phases.Handlers);
            QuickPocketOption stone = new QuickPocketQuery().GetOption(board, run, PlayerId,
                InventoryLayoutEntry.LeftPocket, new GridPosition(3, 3));
            Assert.That(stone, Is.Not.Null);
            Assert.That(controller.Resolve(stone.CreateCommand(new WaitCommand())).Accepted, Is.True);
            Assert.That(board.TryGetEntity(listener.ActorId, out BoardEntityState stayed), Is.True);
            Assert.That(stayed.Position, Is.EqualTo(new GridPosition(3, 2)));
            Assert.That(listener.LockedIntent.TargetPosition, Is.EqualTo(new GridPosition(3, 3)));
            Assert.That(controller.Resolve(new MoveCommand(Direction.East)).Accepted, Is.True);
            Assert.That(board.TryGetEntity(listener.ActorId, out BoardEntityState diverted), Is.True);
            Assert.That(diverted.Position, Is.EqualTo(new GridPosition(3, 3)));
            for (int step = 0; step < 4; step++)
                Assert.That(controller.Resolve(new MoveCommand(Direction.East)).Accepted, Is.True, "Passage step " + step);
            Assert.That(board.TryGetEntity(PlayerId, out BoardEntityState passed), Is.True);
            Assert.That(passed.Position, Is.EqualTo(new GridPosition(6, 2)));
            Assert.That(run.Inventory.Placements.Sum(placement => placement.Item.Quantity), Is.EqualTo(2));
            Assert.That(run.Satiety, Is.EqualTo(94));
            Assert.That(run.Health, Is.EqualTo(100));
        }

        internal static BoardState NewPuzzleBoard()
        {
            var board = new BoardState();
            foreach (GridPosition position in PuzzleFloorCells())
                Assert.That(board.TryAdd(new BoardEntityState(new EntityId(100 + position.X * 8 + position.Y),
                    new BoardEntityDefinition(BoardLayer.Terrain, new EntityKind("terrain"), "floor",
                        new BoardEntityTraits(true, false, false)), position)), Is.True);
            Assert.That(board.TryAdd(new BoardEntityState(PlayerId,
                new BoardEntityDefinition(BoardLayer.Actor, EntityKind.Player, "player"), new GridPosition(1, 2))), Is.True);
            Assert.That(board.TryAdd(new BoardEntityState(new EntityId(2),
                new BoardEntityDefinition(BoardLayer.Actor, EntityKind.Enemy, "enemy.listener"), new GridPosition(3, 2))), Is.True);
            board.RegisterListener(new EntityId(2));
            return board;
        }

        internal static GridPosition[] PuzzleFloorCells() => StoneLurePrototypeLauncher.WalkableCells;

        internal static RunState NewPuzzleRun()
        {
            InventoryContent content = GroundPickupContent.Load();
            var run = new RunState("stone-puzzle", 511, new RunStateConfiguration(100, 100, 0, "start", inventoryContent: content));
            run.RestoreInventoryState(content, 0, new[]
            {
                new InventoryPlacement(new ItemInstanceState("puzzle.left", StoneItemContent.DefinitionId), InventoryContainer.LeftPocket),
                new InventoryPlacement(new ItemInstanceState("puzzle.right", StoneItemContent.DefinitionId), InventoryContainer.RightPocket),
                new InventoryPlacement(new ItemInstanceState("puzzle.bag", StoneItemContent.DefinitionId), InventoryContainer.MainGrid)
            });
            return run;
        }

        /// <summary>Continue preserves the allocation mark even after the previously allocated identity is consumed.</summary>
        [Test]
        public void ContinueThenDiscardAndSplitNeverReusesTheConsumedIdentity()
        {
            RunState run = NewRun(5);
            var draft = new InventoryDraft(run);
            Assert.That(draft.TrySplit("pile", 2, InventoryContainer.MainGrid), Is.True);
            Assert.That(new TurnController(NewBoard(), run, PlayerId).Resolve(draft.CreateCommand()).Accepted, Is.True);
            run = PersistenceJsonSerializer.DeserializeRun(PersistenceJsonSerializer.SerializeRun(run), run.InventoryContent);
            var discard = new InventoryDraft(run);
            Assert.That(discard.TryStage(InventoryItemActionKind.Discard, RunState.GetSplitItemId(1)), Is.True);
            Assert.That(new TurnController(NewBoard(), run, PlayerId).Resolve(discard.CreateCommand()).Accepted, Is.True);
            Assert.That(run.Inventory.TryGetPlacement(RunState.GetSplitItemId(1), out _), Is.False);
            var split = new InventoryDraft(run);
            Assert.That(split.TrySplit("pile", 1, InventoryContainer.MainGrid), Is.True);
            Assert.That(split.Layout.GetMainGridItem(0, 0).InstanceId, Is.EqualTo(RunState.GetSplitItemId(2)));
            Assert.That(new TurnController(NewBoard(), run, PlayerId).Resolve(split.CreateCommand()).Accepted, Is.True);
            Assert.That(run.ItemSplitSequence, Is.EqualTo(2));
        }

        /// <summary>An unheard newer impact preserves old active memory, and its eventual expiry never revives an older signal.</summary>
        [Test]
        public void InaudibleImpactPreservesMemoryAndExpirationNeverResurrectsIt()
        {
            BoardState board = NewBoard();
            RunState run = NewRun();
            var listenerId = new EntityId(2);
            board.TryAdd(new BoardEntityState(listenerId, new BoardEntityDefinition(BoardLayer.Actor, EntityKind.Enemy,
                "enemy.listener"), new GridPosition(7, 7)));
            board.RegisterListener(listenerId);
            BoardNoise old = board.EmitNoise(PlayerId, new GridPosition(6, 7), 2, 8);
            var listener = new ListenerState(listenerId, new ListenerDefinition());
            var phases = new MixedEnemyTurnPhases(Array.Empty<ShamblerState>(), new[] { listener });
            phases.PlanInitialIntents(board, PlayerId);
            var controller = new TurnController(board, run, PlayerId, new TurnResolver(ActionNoiseProfile.Prototype), phases.Handlers);
            var option = new QuickPocketQuery().GetOption(board, run, PlayerId, InventoryLayoutEntry.LeftPocket, new GridPosition(2, 1));
            Assert.That(controller.Resolve(option.CreateCommand(new WaitCommand())).Accepted, Is.True);
            Assert.That(board.TryGetListenerNoise(listenerId, out BoardNoise retained), Is.True);
            Assert.That(retained.Id, Is.EqualTo(old.Id));
            BoardNoise latest = board.EmitNoise(PlayerId, new GridPosition(6, 6), 3, 1);
            Assert.That(board.TryGetListenerNoise(listenerId, out retained), Is.True);
            Assert.That(retained.Id, Is.EqualTo(latest.Id));
            Assert.That(controller.Resolve(new WaitCommand()).Accepted, Is.True);
            Assert.That(board.GetActiveNoises().Any(value => value.Id == old.Id), Is.True);
            Assert.That(board.TryGetListenerNoise(listenerId, out _), Is.False);
            Assert.That(listener.LockedIntent.Kind, Is.EqualTo(EnemyIntentKind.Wait));
        }

        /// <summary>A stone keeps Shambler pursuit/cadence, while terminal starvation suppresses all later opportunities.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void ShamblerRuleAndTerminalPriorityAreUnchanged(bool starve)
        {
            BoardState board = NewBoard();
            RunState run = NewRun(satiety: starve ? 1 : 101);
            var enemyId = new EntityId(2);
            board.TryAdd(new BoardEntityState(enemyId, new BoardEntityDefinition(BoardLayer.Actor, EntityKind.Enemy,
                "enemy.shambler"), new GridPosition(2, 1)));
            var enemy = new ShamblerState(enemyId, new ShamblerDefinition(10));
            var phases = new MixedEnemyTurnPhases(new[] { enemy }, Array.Empty<ListenerState>());
            phases.PlanInitialIntents(board, PlayerId);
            var controller = new TurnController(board, run, PlayerId, new TurnResolver(ActionNoiseProfile.Prototype), phases.Handlers);
            var option = new QuickPocketQuery().GetOption(board, run, PlayerId, InventoryLayoutEntry.LeftPocket, new GridPosition(1, 3));
            TurnResult result = controller.Resolve(option.CreateCommand(new WaitCommand()));
            Assert.That(result.Accepted, Is.True);
            Assert.That(result.Events.OfType<ActionCostAppliedEvent>().Single().CostAmount, Is.EqualTo(starve ? 1 : 2));
            Assert.That(run.Health, Is.EqualTo(starve ? 100 : 90));
            Assert.That(result.Events.OfType<EnemyAttackResolvedEvent>().Count(), Is.EqualTo(starve ? 0 : 1));
            Assert.That(controller.IsTerminal, Is.EqualTo(starve));
            Assert.That(run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(2));
        }

        /// <summary>Stale ground quantities, missing targets and full destinations reject before entry, noise or costs.</summary>
        [TestCase("stale")]
        [TestCase("missing-target")]
        [TestCase("full")]
        public void InvalidGroundPileProposalDoesNotMoveOrConsumeAnything(string mutation)
        {
            BoardState board = NewBoard();
            RunState run = NewRun(5);
            GroundItemState ground = AddGround(board, 3);
            GroundPickupOption option = new GroundPickupQuery().GetOption(board, run, PlayerId, new MoveCommand(Direction.East));
            GroundPickupCommand command = mutation == "full"
                ? option.CreateCommand(GroundPickupChoice.Store, new InventoryLayoutEntry("pile", InventoryLayoutEntry.LeftPocket))
                : option.CreateCommand(GroundPickupChoice.UseNow, landing: mutation == "missing-target" ? (GridPosition?)null : new GridPosition(3, 1));
            if (mutation == "stale") Assert.That(board.TryReplaceGroundItem(ground,
                new GroundItemState(ground.EntityId, ground.InstanceId, ground.DefinitionId, 2)), Is.True);
            string before = PersistenceJsonSerializer.SerializeRun(run);
            Assert.That(new TurnController(board, run, PlayerId, new TurnResolver(ActionNoiseProfile.Prototype)).Resolve(command).Accepted, Is.False);
            Assert.That(PersistenceJsonSerializer.SerializeRun(run), Is.EqualTo(before));
            Assert.That(board.GetActiveNoises(), Is.Empty);
            Assert.That(board.TryGetEntity(PlayerId, out BoardEntityState player), Is.True);
            Assert.That(player.Position, Is.EqualTo(new GridPosition(1, 1)));
            Assert.That(board.PickupRevision, Is.Zero);
        }

        /// <summary>A full bag still accepts a partial Store into a named nonfull pocket, without any automatic reorganization.</summary>
        [Test]
        public void FullBagCanStoreIntoAnExplicitNonfullPile()
        {
            BoardState board = NewBoard();
            RunState run = NewRun();
            var placements = run.Inventory.Placements.ToList();
            for (int column = 0; column < 3; column++)
                for (int row = 0; row < 3; row++)
                    placements.Add(new InventoryPlacement(new ItemInstanceState("berry." + column + "." + row, "test.berry"),
                        InventoryContainer.MainGrid, column, row));
            placements.Add(new InventoryPlacement(new ItemInstanceState("right", "test.berry"), InventoryContainer.RightPocket));
            run.RestoreInventoryState(run.InventoryContent, 0, placements);
            AddGround(board, 4);
            GroundPickupOption option = new GroundPickupQuery().GetOption(board, run, PlayerId, new MoveCommand(Direction.East));
            Assert.That(option.CanStore, Is.True);
            Assert.That(new TurnController(board, run, PlayerId).Resolve(option.CreateCommand(GroundPickupChoice.Store,
                new InventoryLayoutEntry("pile", InventoryLayoutEntry.LeftPocket))).Accepted, Is.True);
            Assert.That(run.Inventory.Placements, Has.Count.EqualTo(11));
            Assert.That(run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(5));
        }

        /// <summary>Store fills only the selected pile and retains excess units on the same immutable ground identity.</summary>
        [Test]
        public void GroundStorePartiallyFillsSelectedPileWithoutLosingTheRemainder()
        {
            BoardState board = NewBoard();
            RunState run = NewRun();
            GroundItemState ground = AddGround(board, 4);
            GroundPickupOption option = new GroundPickupQuery().GetOption(board, run, PlayerId, new MoveCommand(Direction.East));
            var command = option.CreateCommand(GroundPickupChoice.Store, new InventoryLayoutEntry("pile", InventoryLayoutEntry.LeftPocket));
            var controller = new TurnController(board, run, PlayerId, new TurnResolver(ActionNoiseProfile.Prototype));
            TurnResult result = controller.Resolve(command);
            Assert.That(result.Accepted, Is.True);
            Assert.That(run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(5));
            Assert.That(run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).InstanceId, Is.EqualTo("pile"));
            Assert.That(board.TryGetGroundItem(ground.EntityId, out GroundItemState remaining), Is.True);
            Assert.That(remaining.Quantity, Is.EqualTo(2));
            Assert.That(remaining.InstanceId, Is.EqualTo(ground.InstanceId));
            Assert.That(result.Events.OfType<ItemCollectedEvent>(), Is.Empty);
            GroundPickupResolvedEvent picked = result.Events.OfType<GroundPickupResolvedEvent>().Single();
            Assert.That(picked.TransferredQuantity, Is.EqualTo(2));
            Assert.That(picked.RemainingQuantity, Is.EqualTo(2));
            Assert.That(run.Satiety, Is.EqualTo(99));
            Assert.That(run.InventoryRevision, Is.EqualTo(1));
            Assert.That(controller.Resolve(command).Accepted, Is.False);
        }

        /// <summary>Use now throws one after entry noise, so the impact remains the latest signal instead of a fake origin sound.</summary>
        [Test]
        public void GroundUseNowEmitsEntryThenImpactAndLeavesTheSamePile()
        {
            BoardState board = NewBoard();
            RunState run = NewRun();
            GroundItemState ground = AddGround(board, 3);
            GroundPickupOption option = new GroundPickupQuery().GetOption(board, run, PlayerId, new MoveCommand(Direction.East));
            var landing = new GridPosition(3, 1);
            Assert.That(option.TryGetStoneLanding(board, PlayerId, landing, out StoneLandingOption preview), Is.True);
            var controller = new TurnController(board, run, PlayerId, new TurnResolver(ActionNoiseProfile.Prototype));
            TurnResult result = controller.Resolve(option.CreateCommand(GroundPickupChoice.UseNow, landing: landing));
            Assert.That(result.Accepted, Is.True);
            Assert.That(result.Events.OfType<NoiseEvent>().Select(value => value.Noise.Position),
                Is.EqualTo(new[] { new GridPosition(2, 1), landing }));
            Assert.That(result.Events.OfType<StoneThrownEvent>().Single().Noise.AudibleCells, Is.EqualTo(preview.AudibleCells));
            Assert.That(board.TryGetGroundItem(ground.EntityId, out GroundItemState remaining), Is.True);
            Assert.That(remaining.InstanceId, Is.EqualTo(ground.InstanceId));
            Assert.That(remaining.Quantity, Is.EqualTo(2));
            Assert.That(run.Satiety, Is.EqualTo(99));
            Assert.That(run.InventoryRevision, Is.Zero);
        }

        internal static GroundItemState AddGround(BoardState board, int quantity)
        {
            var identity = new EntityId(600);
            Assert.That(board.TryAdd(new BoardEntityState(identity,
                new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item, StoneItemContent.DefinitionId), new GridPosition(2, 1))), Is.True);
            var ground = new GroundItemState(identity, "ground.pile", StoneItemContent.DefinitionId, quantity);
            Assert.That(board.TryBindGroundItem(ground), Is.True);
            return ground;
        }

        /// <summary>Two targets may consume two units of one pile before one shared cost and hostile phase.</summary>
        [Test]
        public void BagCanThrowTwiceFromOnePileInOneAtomicTurn()
        {
            BoardState board = NewBoard();
            RunState run = NewRun();
            var draft = new InventoryDraft(run);
            Assert.That(draft.TryStage(InventoryItemActionKind.Use, "pile", new GridPosition(3, 1)), Is.True);
            Assert.That(draft.TryStage(InventoryItemActionKind.Use, "pile", new GridPosition(2, 2)), Is.True);
            Assert.That(draft.TryStage(InventoryItemActionKind.Use, "pile", new GridPosition(1, 3)), Is.False);
            Assert.That(run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(3));
            int phases = 0;
            var controller = new TurnController(board, run, PlayerId, phases: new TurnPhaseHandlers((state, current, actor, events) => phases++));
            TurnResult result = controller.Resolve(draft.CreateCommand());
            Assert.That(result.Accepted, Is.True);
            Assert.That(run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(1));
            Assert.That(run.InventoryRevision, Is.EqualTo(1));
            Assert.That(run.Satiety, Is.EqualTo(99));
            Assert.That(phases, Is.EqualTo(1));
            Assert.That(result.Events.OfType<StoneThrownEvent>().Select(value => value.RemainingQuantity), Is.EqualTo(new[] { 2, 1 }));
            Assert.That(result.Events.OfType<NoiseEvent>().Select(value => value.Noise.Position),
                Is.EqualTo(new[] { new GridPosition(3, 1), new GridPosition(2, 2) }));
            Assert.That(result.Events.OfType<ActionCostAppliedEvent>().Count(), Is.EqualTo(1));
        }

        /// <summary>Transfers around an action conserve units and only acceptance advances split allocation.</summary>
        [Test]
        public void BagSplitUseAndMergeAreConservedAndCommitFreshIdentityOnce()
        {
            BoardState board = NewBoard();
            RunState run = NewRun(5);
            var draft = new InventoryDraft(run);
            string before = PersistenceJsonSerializer.SerializeRun(run);
            Assert.That(draft.TrySplit("pile", 2, InventoryContainer.MainGrid), Is.True);
            string split = RunState.GetSplitItemId(1);
            Assert.That(draft.TryStage(InventoryItemActionKind.Use, split, new GridPosition(3, 1)), Is.True);
            Assert.That(draft.TryMerge("pile", split, 2), Is.True);
            Assert.That(draft.Actions, Has.Count.EqualTo(1));
            Assert.That(PersistenceJsonSerializer.SerializeRun(run), Is.EqualTo(before));
            var controller = new TurnController(board, run, PlayerId);
            ManageInventoryCommand command = draft.CreateCommand();
            Assert.That(controller.Resolve(command).Accepted, Is.True);
            Assert.That(run.Inventory.Placements.Sum(value => value.Item.Quantity), Is.EqualTo(4));
            Assert.That(run.Inventory.GetMainGridItem(0, 0).InstanceId, Is.EqualTo(split));
            Assert.That(run.Inventory.GetMainGridItem(0, 0).Quantity, Is.EqualTo(3));
            Assert.That(run.ItemSplitSequence, Is.EqualTo(1));
            Assert.That(controller.Resolve(command).Accepted, Is.False);
            RunState restored = PersistenceJsonSerializer.DeserializeRun(PersistenceJsonSerializer.SerializeRun(run), run.InventoryContent);
            Assert.That(restored.ItemSplitSequence, Is.EqualTo(1));
            var next = new InventoryDraft(restored);
            Assert.That(next.TrySplit(split, 1, InventoryContainer.MainGrid, 1, 0), Is.True);
            Assert.That(next.Layout.GetMainGridItem(1, 0).InstanceId, Is.EqualTo(RunState.GetSplitItemId(2)));
            Assert.That(restored.ItemSplitSequence, Is.EqualTo(1));
        }

        /// <summary>A bad final target or forged transfer cannot partially spend stock or reserve a split identity.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void InvalidBagTargetOrTransferLeavesEveryOwnerUntouched(bool transfer)
        {
            BoardState board = NewBoard();
            RunState run = NewRun(5);
            var draft = new InventoryDraft(run);
            Assert.That(draft.TrySplit("pile", 2, InventoryContainer.MainGrid), Is.True);
            Assert.That(draft.TryStage(InventoryItemActionKind.Use, "pile", new GridPosition(7, 7)), Is.True);
            ManageInventoryCommand command = draft.CreateCommand();
            if (transfer) command = new ManageInventoryCommand(0, command.Actions, command.FinalLayout,
                new[] { new InventoryPileTransfer("pile", "forged", 2, 0) });
            string before = PersistenceJsonSerializer.SerializeRun(run);
            Assert.That(new TurnController(board, run, PlayerId).Resolve(command).Accepted, Is.False);
            Assert.That(PersistenceJsonSerializer.SerializeRun(run), Is.EqualTo(before));
            Assert.That(board.GetActiveNoises(), Is.Empty);
            Assert.That(run.ItemSplitSequence, Is.Zero);
        }

        /// <summary>One unit and one central cost preserve the pile identity; the impact lasts four accepted commands, not rejected attempts.</summary>
        [TestCase(1)]
        [TestCase(3)]
        [TestCase(5)]
        public void PocketThrowConsumesOneUnitAndEmitsOneExactLanding(int quantity)
        {
            BoardState board = NewBoard();
            RunState run = NewRun(quantity);
            var landing = new GridPosition(3, 1);
            QuickPocketOption option = new QuickPocketQuery().GetOption(board, run, PlayerId, InventoryLayoutEntry.LeftPocket, landing);
            Assert.That(board.GetActiveNoises(), Is.Empty);
            Assert.That(run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(quantity));
            var controller = new TurnController(board, run, PlayerId, new TurnResolver(ActionNoiseProfile.Prototype));
            QuickPocketCommand command = option.CreateCommand(new WaitCommand());
            TurnResult result = controller.Resolve(command);
            Assert.That(result.Accepted, Is.True);
            Assert.That(run.Satiety, Is.EqualTo(99));
            Assert.That(run.InventoryRevision, Is.EqualTo(1));
            Assert.That(run.Inventory.GetPocketItem(InventoryContainer.LeftPocket)?.Quantity ?? 0, Is.EqualTo(quantity - 1));
            Assert.That(result.Events.Select(value => value.EventType), Is.EqualTo(new[]
                { "QuickItemUsed", "InventoryCommitted", "StoneThrown", "Noise", "EntityWaited", "ActionCostApplied" }));
            StoneThrownEvent thrown = result.Events.OfType<StoneThrownEvent>().Single();
            Assert.That(thrown.RemainingQuantity, Is.EqualTo(quantity - 1));
            Assert.That(thrown.Origin, Is.EqualTo(new GridPosition(1, 1)));
            Assert.That(thrown.Noise, Is.SameAs(result.Events.OfType<NoiseEvent>().Single().Noise));
            Assert.That(thrown.Noise.AudibleCells, Is.EqualTo(option.Landing.AudibleCells));
            Assert.That(thrown.Noise.Position, Is.EqualTo(landing));
            Assert.That(thrown.Noise.Strength, Is.EqualTo(4));
            Assert.That(thrown.Noise.RemainingTurns, Is.EqualTo(4));
            Assert.That(controller.Resolve(command).Accepted, Is.False);
            Assert.That(board.GetActiveNoises(), Has.Count.EqualTo(1));
            Assert.That(board.GetActiveNoises().Single().RemainingTurns, Is.EqualTo(4));
            for (int remaining = 3; remaining >= 0; remaining--)
            {
                Assert.That(controller.Resolve(new WaitCommand()).Accepted, Is.True);
                Assert.That(board.GetActiveNoises(), Has.Count.EqualTo(remaining > 0 ? 1 : 0));
                if (remaining > 0)
                    Assert.That(board.GetActiveNoises().Single().RemainingTurns, Is.EqualTo(remaining));
            }
        }

        /// <summary>A four-turn lure preserves the locked wait, supports consecutive investigation steps and expires without another emission.</summary>
        [Test]
        public void ListenerFollowsFourTurnStoneUntilExpirationWithoutNewNoise()
        {
            BoardState board = NewBoard();
            RunState run = NewRun();
            var listenerId = new EntityId(2);
            Assert.That(board.TryAdd(new BoardEntityState(listenerId, new BoardEntityDefinition(BoardLayer.Actor,
                EntityKind.Enemy, "enemy.listener"), new GridPosition(4, 4))), Is.True);
            board.RegisterListener(listenerId);
            var listener = new ListenerState(listenerId, new ListenerDefinition());
            var phases = new MixedEnemyTurnPhases(Array.Empty<ShamblerState>(), new[] { listener });
            phases.PlanInitialIntents(board, PlayerId);
            var controller = new TurnController(board, run, PlayerId, new TurnResolver(ActionNoiseProfile.Prototype), phases.Handlers);
            var landing = new GridPosition(1, 4);
            QuickPocketOption option = new QuickPocketQuery().GetOption(board, run, PlayerId, InventoryLayoutEntry.LeftPocket, landing);
            TurnResult thrown = controller.Resolve(option.CreateCommand(new WaitCommand()));
            Assert.That(thrown.Accepted, Is.True);
            Assert.That(thrown.Events.OfType<ListenerInvestigatedEvent>(), Is.Empty);
            long noiseId = thrown.Events.OfType<StoneThrownEvent>().Single().Noise.Id;
            for (int remaining = 3; remaining > 0; remaining--)
            {
                Assert.That(listener.LockedIntent.Kind, Is.EqualTo(EnemyIntentKind.Investigate));
                Assert.That(listener.LockedIntent.InvestigationTarget, Is.EqualTo(landing));
                TurnResult waited = controller.Resolve(new WaitCommand());
                Assert.That(waited.Accepted, Is.True);
                Assert.That(waited.Events.OfType<ListenerInvestigatedEvent>().Single().To, Is.EqualTo(new GridPosition(remaining, 4)));
                Assert.That(board.TryGetListenerNoise(listenerId, out BoardNoise retained), Is.True);
                Assert.That(retained.Id, Is.EqualTo(noiseId));
                Assert.That(retained.RemainingTurns, Is.EqualTo(remaining));
            }
            Assert.That(controller.Resolve(new WaitCommand()).Accepted, Is.True);
            Assert.That(board.GetActiveNoises(), Is.Empty);
            Assert.That(board.TryGetListenerNoise(listenerId, out _), Is.False);
            Assert.That(listener.LockedIntent.Kind, Is.EqualTo(EnemyIntentKind.Wait));
            Assert.That(run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(2));
        }

        /// <summary>Fresh impact memory changes only the next plan, and a later audible footstep replaces it.</summary>
        [Test]
        public void ListenerKeepsLockedActionThenUsesImpactAndLaterFootstep()
        {
            BoardState board = NewBoard();
            RunState run = NewRun();
            var listenerId = new EntityId(2);
            Assert.That(board.TryAdd(new BoardEntityState(listenerId, new BoardEntityDefinition(BoardLayer.Actor,
                EntityKind.Enemy, "enemy.listener"), new GridPosition(4, 1))), Is.True);
            board.RegisterListener(listenerId);
            var listener = new ListenerState(listenerId, new ListenerDefinition());
            var phases = new MixedEnemyTurnPhases(Array.Empty<ShamblerState>(), new[] { listener });
            phases.PlanInitialIntents(board, PlayerId);
            var controller = new TurnController(board, run, PlayerId, new TurnResolver(ActionNoiseProfile.Prototype), phases.Handlers);
            QuickPocketOption option = new QuickPocketQuery().GetOption(board, run, PlayerId,
                InventoryLayoutEntry.LeftPocket, new GridPosition(3, 2));
            TurnResult first = controller.Resolve(option.CreateCommand(new WaitCommand()));
            Assert.That(first.Accepted, Is.True);
            Assert.That(board.TryGetEntity(listenerId, out BoardEntityState unchanged), Is.True);
            Assert.That(unchanged.Position, Is.EqualTo(new GridPosition(4, 1)));
            Assert.That(listener.LockedIntent.Kind, Is.EqualTo(EnemyIntentKind.Investigate));
            Assert.That(listener.LockedIntent.InvestigationTarget, Is.EqualTo(new GridPosition(3, 2)));
            TurnResult second = controller.Resolve(new MoveCommand(Direction.East));
            Assert.That(second.Accepted, Is.True);
            Assert.That(board.TryGetEntity(listenerId, out BoardEntityState moved), Is.True);
            Assert.That(moved.Position, Is.EqualTo(new GridPosition(4, 2)));
            Assert.That(listener.LockedIntent.InvestigationTarget, Is.EqualTo(new GridPosition(2, 1)));
            Assert.That(run.Satiety, Is.EqualTo(98));
        }

        /// <summary>Bad targets, quantities and blocked primaries preserve pile, resources, emissions and all phases.</summary>
        [TestCase("blocked")]
        [TestCase("quantity")]
        [TestCase("target")]
        [TestCase("missing-target")]
        public void RejectedQuickThrowIsEntirelyFree(string mutation)
        {
            BoardState board = NewBoard();
            RunState run = NewRun();
            GridPosition? target = mutation == "missing-target" ? (GridPosition?)null :
                mutation == "target" ? new GridPosition(7, 7) : new GridPosition(3, 1);
            var item = new QuickItemUse(InventoryLayoutEntry.LeftPocket, "pile", StoneItemContent.DefinitionId,
                target, mutation == "quantity" ? 4 : 3);
            PlayerCommand primary = new WaitCommand();
            if (mutation == "blocked")
            {
                board.TryAdd(new BoardEntityState(new EntityId(500), new BoardEntityDefinition(BoardLayer.Obstacle,
                    new EntityKind("wall"), "wall"), new GridPosition(2, 1)));
                primary = new MoveCommand(Direction.East);
            }
            int phases = 0;
            var controller = new TurnController(board, run, PlayerId, new TurnResolver(ActionNoiseProfile.Prototype),
                new TurnPhaseHandlers((state, current, player, events) => phases++));
            string before = PersistenceJsonSerializer.SerializeRun(run);
            TurnResult result = controller.Resolve(new QuickPocketCommand(primary, new GridPosition(1, 1), 0, new[] { item }));
            Assert.That(result.Accepted || result.ConsumesTurn, Is.False);
            Assert.That(result.Events, Is.Empty);
            Assert.That(PersistenceJsonSerializer.SerializeRun(run), Is.EqualTo(before));
            Assert.That(board.GetActiveNoises(), Is.Empty);
            Assert.That(phases, Is.Zero);
        }

        /// <summary>Every target uses Manhattan range, empty walkable landing and the shared emission footprint without side effects.</summary>
        [Test]
        public void LandingQueryIsPureAndItsFootprintMatchesTheRealEmission()
        {
            BoardState board = NewBoard();
            var origin = new GridPosition(1, 1);
            var query = new StoneThrowQuery();
            for (int column = 0; column < 8; column++)
                for (int row = 0; row < 8; row++)
                {
                    var landing = new GridPosition(column, row);
                    bool expected = !landing.Equals(origin) && Math.Abs(column - 1) + Math.Abs(row - 1) <= 3;
                    Assert.That(query.TryGetLanding(board, origin, landing, out StoneLandingOption option), Is.EqualTo(expected));
                    if (expected)
                        Assert.That(option.AudibleCells, Is.EqualTo(board.Clone().EmitNoise(PlayerId, landing, 4, 2).AudibleCells));
                }
            Assert.That(board.GetActiveNoises(), Is.Empty);
            Assert.That(board.EmitNoise(PlayerId, origin, 1, 2).Id, Is.Zero);
            Assert.That(query.TryGetLanding(board, origin, new GridPosition(int.MaxValue, int.MinValue), out _), Is.False);
        }

        /// <summary>Flight ignores intermediate obstacles but neither occupied nor missing terrain becomes a legal landing.</summary>
        [Test]
        public void IntermediateWallDoesNotBlockFlightButOccupiedLandingDoes()
        {
            BoardState board = NewBoard();
            var origin = new GridPosition(1, 1);
            var landing = new GridPosition(3, 1);
            var wall = new BoardEntityState(new EntityId(500), new BoardEntityDefinition(BoardLayer.Obstacle,
                new EntityKind("wall"), "wall"), new GridPosition(2, 1));
            Assert.That(board.TryAdd(wall), Is.True);
            var query = new StoneThrowQuery();
            Assert.That(query.TryGetLanding(board, origin, landing, out _), Is.True);
            Assert.That(query.TryGetLanding(board, origin, wall.Position, out _), Is.False);
            Assert.That(board.TryAdd(new BoardEntityState(new EntityId(501), new BoardEntityDefinition(BoardLayer.Actor,
                EntityKind.Enemy, "enemy.listener"), landing)), Is.True);
            Assert.That(query.TryGetLanding(board, origin, landing, out _), Is.False);
            Assert.That(board.TryRemove(new EntityId(100 + 4 * 8 + 1)), Is.True);
            Assert.That(query.TryGetLanding(board, origin, new GridPosition(4, 1), out _), Is.False);
            Assert.That(board.GetActiveNoises(), Is.Empty);
        }

        internal static BoardState NewBoard()
        {
            var board = new BoardState();
            for (int column = 0; column < 8; column++)
                for (int row = 0; row < 8; row++)
                    Assert.That(board.TryAdd(new BoardEntityState(new EntityId(100 + column * 8 + row),
                        new BoardEntityDefinition(BoardLayer.Terrain, new EntityKind("terrain"), "floor",
                            new BoardEntityTraits(true, false, false)), new GridPosition(column, row))), Is.True);
            Assert.That(board.TryAdd(new BoardEntityState(PlayerId,
                new BoardEntityDefinition(BoardLayer.Actor, EntityKind.Player, "player"), new GridPosition(1, 1))), Is.True);
            return board;
        }

        internal static RunState NewRun(int quantity = 3, int satiety = 100)
        {
            InventoryContent content = PersistenceDtoTests.StoneTestContent();
            var run = new RunState("stone-scenarios", 58, new RunStateConfiguration(100, satiety, 0, "start", inventoryContent: content));
            run.RestoreInventoryState(content, 0, new[]
            { new InventoryPlacement(new ItemInstanceState("pile", StoneItemContent.DefinitionId, quantity), InventoryContainer.LeftPocket) });
            return run;
        }
    }
}