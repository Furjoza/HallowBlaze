using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.Persistence;
using HallowBlaze.Core.Session;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;
using HallowBlaze.Core.Turns.Resolution;
using HallowBlaze.Presentation.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HallowBlaze.Tests.PlayMode
{
    /// <summary>Exercises the shared stone target UI through the sole production coordinator, including lifecycle and real raster evidence.</summary>
    public sealed class StoneLurePresentationTests
    {
        /// <summary>Visible retained intents survive free aiming and the actual impact changes only the next Listener plan.</summary>
        [UnityTest]
        public IEnumerator LockedIntentRemainsVisibleUntilItsScheduledExecution([Values(false, true)] bool animations)
        {
            using (var fixture = new StonePresentationFixture(animations: animations, listener: true))
            {
                ListenerState listener = fixture.Runtime.Listeners.Single();
                EnemyIntent initial = listener.LockedIntent;
                EnemyIntentProjection visible = fixture.Intents.Projections.Single();
                Assert.That(visible.Symbol, Is.EqualTo(EnemyIntentSymbol.Wait));
                fixture.Presenter.StoneAim.TryOpenPocket(InventoryLayoutEntry.LeftPocket);
                fixture.Presenter.StoneAim.ChooseCell(new GridPosition(3, 2));
                Assert.That(listener.LockedIntent, Is.SameAs(initial));
                Assert.That(fixture.Intents.Projections.Single(), Is.SameAs(visible));
                Assert.That(fixture.Intents.Views[listener.ActorId].gameObject.activeInHierarchy, Is.True);
                var thrown = fixture.Presenter.StoneAim.ConfirmAsync();
                while (!thrown.IsCompleted) yield return null;
                Assert.That(thrown.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Runtime.BoardState.TryGetEntity(listener.ActorId, out BoardEntityState stayed), Is.True);
                Assert.That(stayed.Position, Is.EqualTo(new GridPosition(4, 1)));
                EnemyIntent locked = listener.LockedIntent;
                Assert.That(locked.Kind, Is.EqualTo(EnemyIntentKind.Investigate));
                Assert.That(fixture.Intents.Projections.Single().InvestigationTarget, Is.EqualTo(new GridPosition(3, 2)));
                yield return null;
                Assert.That(fixture.Presenter.StoneAim.TryOpenPocket(InventoryLayoutEntry.LeftPocket), Is.True);
                fixture.Presenter.StoneAim.ChooseCell(new GridPosition(1, 3));
                Assert.That(listener.LockedIntent, Is.SameAs(locked));
                fixture.Presenter.StoneAim.Cancel();
                yield return null;
                var wait = fixture.Presenter.SubmitAsync(new WaitCommand());
                while (!wait.IsCompleted) yield return null;
                Assert.That(wait.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(wait.Result.Result.Events.OfType<ListenerInvestigatedEvent>().Single().To, Is.EqualTo(locked.TargetPosition));
                Assert.That(fixture.Events.OfType<StoneThrownEvent>().Count(), Is.EqualTo(1));
                Assert.That(fixture.Diagnostics, Is.Empty);
            }
        }

        /// <summary>Ground Store previews exact partial transfer and leaves the same visible ground identity available after reentry.</summary>
        [Test]
        public void GroundPileStorePreviewUsesTheNamedPileAndRetainsExcess()
        {
            using (var fixture = new StonePresentationFixture(ground: true))
            {
                Assert.That(fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East)).Result.Status, Is.EqualTo(CommandSubmissionStatus.NoCommand));
                var pickup = fixture.Presenter.PickupDisplay;
                string identity = pickup.Option.Item.InstanceId;
                Assert.That(pickup.SelectPlacement(InventoryLayoutEntry.LeftPocket), Is.True);
                Assert.That(fixture.Presenter.InventoryScreen.PreviewPlacement(InventoryContainer.LeftPocket), Is.True);
                fixture.Presenter.InventoryScreen.Refresh();
                Assert.That(fixture.Presenter.InventoryScreen.Root.GetComponentsInChildren<Text>()
                    .Any(value => value.text.Contains("+2 / left 2")), Is.True);
                Assert.That(pickup.ConfirmAsync(GroundPickupChoice.Store).Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(5));
                GroundItemState remaining = fixture.Runtime.BoardState.GetEntities().Where(value => value.Definition.Layer == BoardLayer.Item)
                    .Select(value => { fixture.Runtime.BoardState.TryGetGroundItem(value.Id, out GroundItemState item); return item; })
                    .Where(value => value != null).Single();
                Assert.That(remaining.InstanceId, Is.EqualTo(identity));
                Assert.That(remaining.Quantity, Is.EqualTo(2));
            }
        }

        /// <summary>The ground Use now action shares exact post-entry targeting and preserves its remaining pile.</summary>
        [UnityTest]
        public IEnumerator GroundUseNowSharesAimAndOneAtomicEntryTurn()
        {
            using (var fixture = new StonePresentationFixture(ground: true))
            {
                Assert.That(fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East)).Result.Status, Is.EqualTo(CommandSubmissionStatus.NoCommand));
                Assert.That(fixture.Presenter.StoneAim.TryOpenGround(), Is.True);
                Assert.That(fixture.Presenter.StoneAim.ChooseCell(new GridPosition(4, 1)), Is.True);
                var operation = fixture.Presenter.StoneAim.ConfirmAsync();
                while (!operation.IsCompleted) yield return null;
                Assert.That(operation.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(operation.Result.Result.Events.OfType<StoneThrownEvent>().Single().Origin, Is.EqualTo(new GridPosition(2, 1)));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(99));
                Assert.That(fixture.Diagnostics, Is.Empty);
            }
        }

        /// <summary>Recovery removes only target/impact presentation and never replays an accepted use.</summary>
        [Test]
        public void RecoveryAndDisposalCannotRepeatACommittedThrow()
        {
            using (var fixture = new StonePresentationFixture())
            {
                fixture.Presenter.StoneAim.TryOpenPocket(InventoryLayoutEntry.LeftPocket);
                fixture.Presenter.StoneAim.ChooseCell(new GridPosition(3, 1));
                Assert.That(fixture.Presenter.StoneAim.ConfirmAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                string accepted = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                fixture.Presenter.SynchronizeFromState();
                fixture.Presenter.SynchronizeFromState();
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(accepted));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
                Assert.That(fixture.Presenter.StoneAim.IsOpen, Is.False);
                Assert.That(fixture.Presenter.StoneAim.ConfirmAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.Blocked));
                fixture.Presenter.Dispose();
                Assert.That(fixture.Presenter.StoneAim.TryOpenPocket(InventoryLayoutEntry.LeftPocket), Is.False);
                Assert.That(fixture.Presenter.StoneAim.ConfirmAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.Blocked));
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(accepted));
            }
        }

        /// <summary>Disabling the board-owned target component releases its own flag without unblocking another modal or resolving a turn.</summary>
        [Test]
        public void DisabledAimReleasesOnlyItsOwnBlock()
        {
            using (var fixture = new StonePresentationFixture())
            {
                string before = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                Assert.That(fixture.Presenter.StoneAim.TryOpenPocket(InventoryLayoutEntry.LeftPocket), Is.True);
                fixture.Presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Modal, true);
                fixture.Presenter.StoneAim.gameObject.SetActive(false);
                Assert.That(fixture.Presenter.StoneAim.IsOpen, Is.False);
                Assert.That(fixture.Presenter.Coordinator.Gate.Blocks, Is.EqualTo(PresentationInputBlock.Modal));
                Assert.That(fixture.Presenter.StoneAim.TryOpenPocket(InventoryLayoutEntry.LeftPocket), Is.False);
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.Zero);
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(before));
            }
        }

        /// <summary>Canceling animated replay preserves the one committed throw, quantity and cost without replaying its consumption during recovery.</summary>
        [UnityTest]
        public IEnumerator InterruptedMovementDoesNotRepeatCommittedThrow()
        {
            using (var fixture = new StonePresentationFixture(animations: true))
            using (var cancellation = new CancellationTokenSource())
            {
                fixture.Presenter.StoneAim.TryOpenPocket(InventoryLayoutEntry.LeftPocket);
                fixture.Presenter.StoneAim.ChooseCell(new GridPosition(3, 1));
                Assert.That(fixture.Presenter.StoneAim.ConfirmAsync(true).Result.Status, Is.EqualTo(CommandSubmissionStatus.NoCommand));
                yield return null;
                var pending = fixture.Presenter.SubmitAsync(new MoveCommand(Direction.North), cancellation.Token);
                Assert.That(pending.IsCompleted, Is.False);
                cancellation.Cancel();
                while (!pending.IsCompleted) yield return null;
                Assert.That(pending.Result.Status, Is.EqualTo(CommandSubmissionStatus.PresentationFailed));
                Assert.That(pending.Result.Result.Accepted, Is.True);
                string committed = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                fixture.Presenter.SynchronizeFromState();
                fixture.Presenter.SynchronizeFromState();
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(committed));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
                Assert.That(fixture.Run.Inventory.Placements.Single(placement => placement.Item.InstanceId == "pocket").Item.Quantity, Is.EqualTo(2));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(99));
                Assert.That(fixture.Presenter.StoneAim.IsOpen, Is.False);
                Assert.That(fixture.Diagnostics.Single().Code, Is.EqualTo(PresentationDiagnosticCode.Canceled));
            }
        }

        /// <summary>Full merge clears the removed selection and discard confirmation exclusively owns the selected pile.</summary>
        [Test]
        public void MergeRemovesItsSourceAndDiscardOwnsAllPileControls()
        {
            using (var fixture = new StonePresentationFixture())
            {
                var screen = fixture.Presenter.InventoryScreen;
                Assert.That(screen.TryOpen(), Is.True);
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid, 0, 0), Is.True);
                Button split = screen.Root.GetComponentsInChildren<Button>(true).Single(button => button.name == "Split");
                Button merge = screen.Root.GetComponentsInChildren<Button>(true).Single(button => button.name == "Merge");
                Slider quantity = screen.Root.GetComponentInChildren<Slider>(true);
                split.onClick.Invoke();
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid, 1, 0), Is.True);
                screen.ChooseCell(InventoryContainer.MainGrid, 0, 0);
                screen.ChooseCell(InventoryContainer.MainGrid, 1, 0);
                merge.onClick.Invoke();
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid, 0, 0), Is.True);
                Assert.That(screen.SelectedInstanceId, Is.Null);
                Assert.That(fixture.Presenter.InventoryDisplay.Draft.Layout.Placements.Sum(placement => placement.Item.Quantity), Is.EqualTo(6));
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid, 0, 0), Is.True);
                Assert.That(screen.RequestDiscard(), Is.True);
                Assert.That(split.interactable, Is.False);
                Assert.That(merge.interactable, Is.False);
                Assert.That(quantity.interactable, Is.False);
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid, 1, 0), Is.False);
                Assert.That(screen.ConfirmDiscard(false), Is.True);
                Assert.That(split.interactable, Is.True);
                Assert.That(merge.interactable, Is.True);
                Assert.That(quantity.interactable, Is.True);
                Assert.That(fixture.Presenter.InventoryDisplay.Draft.Actions, Is.Empty);
                Assert.That(fixture.Run.ItemSplitSequence, Is.Zero);
                Assert.That(fixture.Run.Inventory.Placements.Sum(placement => placement.Item.Quantity), Is.EqualTo(6));
            }
        }

        /// <summary>Native Submit on a previously clicked cell cannot retarget a later keyboard cursor, regardless of event order.</summary>
        [Test]
        public void NativeSubmitCannotRetargetKeyboardCursor([Values(false, true)] bool nativeFirst)
        {
            using (var fixture = new StonePresentationFixture())
            {
                var aim = fixture.Presenter.StoneAim;
                Assert.That(aim.TryOpenPocket(InventoryLayoutEntry.LeftPocket), Is.True);
                Button clicked = aim.Root.GetComponentsInChildren<Button>(true).Single(button => button.name == "Target 2.1");
                EventSystem.current.SetSelectedGameObject(clicked.gameObject);
                clicked.onClick.Invoke();
                Assert.That(aim.ChooseCell(new GridPosition(3, 1)), Is.True);
                if (nativeFirst) ExecuteEvents.Execute(clicked.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                Assert.That(aim.SelectedCell, Is.EqualTo(new GridPosition(3, 1)));
                CommandSubmission thrown = aim.ConfirmAsync().Result;
                if (!nativeFirst) ExecuteEvents.Execute(clicked.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                Assert.That(thrown.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(thrown.Result.Events.OfType<StoneThrownEvent>().Single().Noise.Position, Is.EqualTo(new GridPosition(3, 1)));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(99));
            }
        }

        /// <summary>Real existing assets and non-color line cues render without clipping controls at desktop and narrow portrait sizes.</summary>
        [UnityTest]
        public IEnumerator TargetFootprintAndControlsRenderOnDesktopAndPortrait()
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
            using (var fixture = new StonePresentationFixture())
            {
                var aim = fixture.Presenter.StoneAim;
                aim.TryOpenPocket(InventoryLayoutEntry.LeftPocket); aim.ChooseCell(new GridPosition(3, 1));
                foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(320, 480) })
                {
                    var target = new RenderTexture(size.x, size.y, 24);
                    var pixels = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                    RenderTexture previous = RenderTexture.active;
                    Canvas canvas = aim.Root.GetComponent<Canvas>();
                    try
                    {
                        fixture.Camera.targetTexture = target;
                        fixture.Camera.aspect = (float)size.x / size.y;
                        fixture.Camera.orthographicSize = Mathf.Max(5.3f, 4.6f / fixture.Camera.aspect);
                        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = fixture.Camera; canvas.planeDistance = 1;
                        Canvas.ForceUpdateCanvases();
                        yield return null;
                        Canvas.ForceUpdateCanvases();
                        RectTransform root = (RectTransform)aim.Root.transform;
                        foreach (Button button in aim.Root.transform.Find("Stone action bar").GetComponentsInChildren<Button>())
                        {
                            var corners = new Vector3[4]; ((RectTransform)button.transform).GetWorldCorners(corners);
                            foreach (Vector3 corner in corners)
                            {
                                Vector3 local = root.InverseTransformPoint(corner);
                                Assert.That(local.x, Is.InRange(root.rect.xMin - 1, root.rect.xMax + 1));
                                Assert.That(local.y, Is.InRange(root.rect.yMin - 1, root.rect.yMax + 1));
                            }
                        }
                        fixture.Camera.Render(); RenderTexture.active = target;
                        pixels.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0); pixels.Apply();
                        Color32[] raster = pixels.GetPixels32();
                        Assert.That(raster.Count(value => value.r > 150 && value.g > 110 && value.b < 100), Is.GreaterThan(30), size.ToString());
                        Assert.That(raster.Count(value => value.r > 200 && value.g > 200 && value.b > 200), Is.GreaterThan(30), size.ToString());
                        File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "HB-M510-aim-" + size.x + "x" + size.y + ".png"), pixels.EncodeToPNG());
                    }
                    finally
                    {
                        fixture.Camera.targetTexture = null; canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                        RenderTexture.active = previous; Object.DestroyImmediate(pixels); Object.DestroyImmediate(target);
                    }
                }
            }
        }

        /// <summary>Target preview is free; confirmation emits the exact preview once in either presentation mode.</summary>
        [UnityTest]
        public IEnumerator PocketAimingConfirmsOneExactThrow([Values(false, true)] bool animations)
        {
            using (var fixture = new StonePresentationFixture(animations: animations))
            {
                StoneAimPresenter aim = fixture.Presenter.StoneAim;
                string before = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                Assert.That(fixture.Presenter.InventoryScreen.HandleKey(PcInputBindings.LeftPocket), Is.True);
                Assert.That(aim.IsOpen, Is.True);
                Assert.That(aim.ChooseCell(new GridPosition(3, 1)), Is.True);
                var footprint = aim.Preview.AudibleCells.ToArray();
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(before));
                Assert.That(fixture.Runtime.BoardState.GetActiveNoises(), Is.Empty);
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.Zero);
                var operation = aim.ConfirmAsync();
                while (!operation.IsCompleted) yield return null;
                Assert.That(operation.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
                StoneThrownEvent impact = operation.Result.Result.Events.OfType<StoneThrownEvent>().Single();
                Assert.That(impact.Noise.AudibleCells, Is.EqualTo(footprint));
                Assert.That(fixture.Run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(2));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(99));
                Assert.That(aim.ConfirmAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.Blocked));
                Assert.That(fixture.Diagnostics, Is.Empty);
            }
        }

        /// <summary>Cancel releases only the target block, and a stock change while aiming cannot retarget another pile.</summary>
        [UnityTest]
        public IEnumerator CancelStaleStockAndExternalModalNeverSpendAStone()
        {
            using (var fixture = new StonePresentationFixture())
            {
                var aim = fixture.Presenter.StoneAim;
                Assert.That(aim.TryOpenPocket(InventoryLayoutEntry.LeftPocket), Is.True);
                string before = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                fixture.Presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Modal, true);
                Assert.That(aim.ConfirmAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.Blocked));
                Assert.That(aim.Cancel(), Is.True);
                yield return null;
                Assert.That(fixture.Presenter.Coordinator.Gate.Blocks, Is.EqualTo(PresentationInputBlock.Modal));
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(before));
                fixture.Presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Modal, false);
                Assert.That(aim.TryOpenPocket(InventoryLayoutEntry.LeftPocket), Is.True);
                Assert.That(aim.ChooseCell(new GridPosition(3, 1)), Is.True);
                Assert.That(fixture.Run.TryCommitInventory(fixture.Run.InventoryRevision, fixture.Run.Inventory.Placements, out _), Is.True);
                string stale = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                Assert.That(aim.ConfirmAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.Blocked));
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(stale));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.Zero);
            }
        }

        /// <summary>Bag aiming stages two ordered targets without spending a unit until its one paid Finish.</summary>
        [UnityTest]
        public IEnumerator BagUsesSharedAimAndFinishesTwoThrowsOnce()
        {
            using (var fixture = new StonePresentationFixture())
            {
                var screen = fixture.Presenter.InventoryScreen;
                Assert.That(screen.TryOpen(), Is.True);
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid), Is.True);
                Assert.That(screen.StageUse(), Is.True);
                Assert.That(fixture.Presenter.StoneAim.IsOpen, Is.True);
                Assert.That(fixture.Presenter.StoneAim.ChooseCell(new GridPosition(3, 1)), Is.True);
                Assert.That(fixture.Presenter.StoneAim.ConfirmAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.NoCommand));
                Assert.That(fixture.Run.Inventory.GetMainGridItem(0, 0).Quantity, Is.EqualTo(3));
                yield return null;
                Assert.That(screen.StageUse(), Is.True);
                fixture.Presenter.StoneAim.ChooseCell(new GridPosition(2, 2));
                Assert.That(fixture.Presenter.StoneAim.ConfirmAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.NoCommand));
                yield return null;
                Assert.That(fixture.Presenter.InventoryDisplay.Draft.Actions, Has.Count.EqualTo(2));
                CommandSubmission result = screen.FinishAsync().Result;
                Assert.That(result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(result.Result.Events.OfType<StoneThrownEvent>().Count(), Is.EqualTo(2));
                Assert.That(fixture.Run.Inventory.GetMainGridItem(0, 0).Quantity, Is.EqualTo(1));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(99));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
            }
        }

        /// <summary>Ready queues an exact free target and the ordinary movement remains the one accepted primary.</summary>
        [UnityTest]
        public IEnumerator ReadyTargetCombinesWithOneMoveWithoutAnExtraTurn()
        {
            using (var fixture = new StonePresentationFixture())
            {
                var aim = fixture.Presenter.StoneAim;
                aim.TryOpenPocket(InventoryLayoutEntry.LeftPocket); aim.ChooseCell(new GridPosition(3, 1));
                Assert.That(aim.ConfirmAsync(true).Result.Status, Is.EqualTo(CommandSubmissionStatus.NoCommand));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.Zero);
                yield return null;
                CommandSubmission result = fixture.Presenter.SubmitAsync(new MoveCommand(Direction.North)).Result;
                Assert.That(result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(result.Result.Events.OfType<NoiseEvent>().Select(value => value.Noise.Position),
                    Is.EqualTo(new[] { new GridPosition(3, 1), new GridPosition(1, 2) }));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(99));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
            }
        }

        /// <summary>The selected pile controls only a detached draft and preserves all units through a split/merge session.</summary>
        [Test]
        public void PileControlsExposeQuantitiesAndReorganizeOnlyTheDraft()
        {
            using (var fixture = new StonePresentationFixture())
            {
                var screen = fixture.Presenter.InventoryScreen;
                screen.TryOpen(); screen.ChooseCell(InventoryContainer.MainGrid);
                string before = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                Button split = screen.Root.GetComponentsInChildren<Button>().Single(value => value.name == "Split");
                split.onClick.Invoke();
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid, 1, 0), Is.True);
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(before));
                Assert.That(fixture.Presenter.InventoryDisplay.Draft.Layout.Placements.Sum(value => value.Item.Quantity), Is.EqualTo(6));
                Assert.That(screen.Root.GetComponentsInChildren<Text>().Any(value => value.text.Contains("/5")), Is.True);
                Assert.That(screen.FinishAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Run.Inventory.Placements.Sum(value => value.Item.Quantity), Is.EqualTo(6));
                Assert.That(fixture.Run.ItemSplitSequence, Is.EqualTo(1));
            }
        }
    }

    internal sealed class StonePresentationFixture : IDisposable
    {
        internal readonly List<GameObject> Objects = new List<GameObject>();
        internal readonly List<PresentationDiagnostic> Diagnostics = new List<PresentationDiagnostic>();
        internal readonly RunState Run;
        internal readonly BoardRuntime Runtime;
        internal readonly BoardEventPresenter Presenter;
        internal readonly Camera Camera;
        internal readonly List<GameEvent> Events = new List<GameEvent>();
        internal readonly EnemyIntentPresenter Intents;

        internal StonePresentationFixture(bool animations = false, bool ground = false, bool listener = false)
        {
            if (EventSystem.current == null) Objects.Add(new GameObject("Stone fixture events", typeof(EventSystem), typeof(StandaloneInputModule)));
            InventoryContent content = GroundPickupContent.Load();
            Run = new RunState("stone-ui", 510, new RunStateConfiguration(100, 100, 0, "start", inventoryContent: content));
            Run.RestoreInventoryState(content, 0, new[]
            {
                new InventoryPlacement(new ItemInstanceState("pocket", StoneItemContent.DefinitionId, 3), InventoryContainer.LeftPocket),
                new InventoryPlacement(new ItemInstanceState("bag", StoneItemContent.DefinitionId, 3), InventoryContainer.MainGrid)
            });
            var cameraOwner = new GameObject("Stone fixture camera"); Objects.Add(cameraOwner); cameraOwner.tag = "MainCamera";
            Camera = cameraOwner.AddComponent<Camera>(); Camera.orthographic = true; Camera.orthographicSize = 5.3f;
            Camera.transform.position = new Vector3(3.5f, 3.5f, -10); Camera.backgroundColor = new Color32(18, 24, 21, 255);
            var layout = new List<LegacyBoardView>();
            for (int column = 0; column < 8; column++)
                for (int row = 0; row < 8; row++) Add(layout, LegacyBoardContentKind.Floor, column, row, "Floor1");
            Add(layout, LegacyBoardContentKind.Player, 1, 1, "Boulder");
            Add(layout, LegacyBoardContentKind.Exit, 7, 7, "Exit");
            if (listener) Add(layout, LegacyBoardContentKind.Listener, 4, 1, "Boulder");
            if (ground) Add(layout, LegacyBoardContentKind.Food, 2, 1, "Boulder");
            Runtime = LegacyBoardRuntimeComposer.Compose(new BoardRequest(Run.RunId, Run.RunSeed, Run.WorldNodeId, Run.CurrentDay,
                Run.GetBoardSeed(), "forest", "temperate", 1), Run, new GridBounds(0, 0, 7, 7), layout);
            if (ground)
            {
                BoardEntityState existing = Runtime.BoardState.GetEntities().Single(value => value.Definition.Layer == BoardLayer.Item &&
                    value.Position.Equals(new GridPosition(2, 1)));
                Runtime.BoardState.TryRemove(existing.Id);
                Assert.That(Runtime.BoardState.TryAdd(new BoardEntityState(existing.Id,
                    new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item, StoneItemContent.DefinitionId), existing.Position)), Is.True);
                Assert.That(Runtime.BoardState.TryBindGroundItem(new GroundItemState(existing.Id, "fixture.ground", StoneItemContent.DefinitionId, 4)), Is.True);
            }
            var sink = new StoneSink(Events);
            var intentOwner = new GameObject("Stone fixture retained intents"); Objects.Add(intentOwner);
            Intents = intentOwner.AddComponent<EnemyIntentPresenter>();
            Presenter = new BoardEventPresenter(Runtime, sink, sink, sink, value => Diagnostics.Add(value), moveDuration: 0.02f,
                intents: Intents, itemSprite: _ => Sprite("Boulder")) { AnimationsEnabled = animations };
            Presenter.SynchronizeFromState();
            Presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Setup, false);
        }

        private void Add(List<LegacyBoardView> layout, LegacyBoardContentKind kind, int column, int row, string art)
        {
            var view = new GameObject(kind.ToString()); view.transform.position = new Vector3(column, row, 0); Objects.Add(view);
            SpriteRenderer renderer = view.AddComponent<SpriteRenderer>(); renderer.sprite = Sprite(art);
            renderer.sortingOrder = kind == LegacyBoardContentKind.Floor ? 0 : 2;
            layout.Add(new LegacyBoardView(view, kind, new GridPosition(column, row)));
        }

        internal static Sprite Sprite(string name)
        {
#if UNITY_EDITOR
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tiles/" + name + ".prefab");
            return prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>(true)?.sprite : null;
#else
            return null;
#endif
        }

        public void Dispose()
        {
            Presenter.Dispose(); Runtime.Dispose();
            foreach (GameObject owner in Objects) if (owner != null) Object.DestroyImmediate(owner);
        }

        private sealed class StoneSink : IRunHud, ITurnFeedback, IBoardOutcomeSink
        {
            private readonly List<GameEvent> events;
            internal StoneSink(List<GameEvent> events) { this.events = events; }
            public void Refresh(int health, int satiety) { }
            public void ShowRejection(CommandRejectionCode reason) { }
            public void ShowEvent(GameEvent gameEvent) => events.Add(gameEvent);
            public bool TryNotify(BoardRequest request, GameEvent outcome) => true;
        }
    }
}