using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.Generation;
using HallowBlaze.Core.Generation.Pipeline;
using HallowBlaze.Core.World;
using HallowBlaze.Core.Persistence;
using HallowBlaze.Core.Persistence.Storage;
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
        /// <summary>The actual ordinary-board stone renders visible pixels inside desktop and portrait board bounds.</summary>
        [UnityTest]
        public IEnumerator OrdinaryStoneRendersOnDesktopAndPortrait()
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
            using (var fixture = StonePresentationFixture.OrdinaryWithStones())
            {
                BoardEntityState stone = fixture.Runtime.BoardState.GetEntities().First(entity => entity.Definition.ContentId == StoneItemContent.DefinitionId);
                SpriteRenderer renderer = fixture.Runtime.Views[stone.Id].GetComponent<SpriteRenderer>();
                foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(360, 640) })
                {
                    var target = new RenderTexture(size.x, size.y, 24);
                    var pixels = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                    RenderTexture previous = RenderTexture.active;
                    fixture.Camera.targetTexture = target;
                    fixture.Camera.aspect = (float)size.x / size.y;
                    fixture.Camera.orthographicSize = Mathf.Max(5.3f, 4.5f / fixture.Camera.aspect);
                    try
                    {
                        Vector3 low = fixture.Camera.WorldToViewportPoint(renderer.bounds.min), high = fixture.Camera.WorldToViewportPoint(renderer.bounds.max);
                        Assert.That(low.x, Is.GreaterThanOrEqualTo(0)); Assert.That(high.x, Is.LessThanOrEqualTo(1));
                        Assert.That(low.y, Is.GreaterThanOrEqualTo(0)); Assert.That(high.y, Is.LessThanOrEqualTo(1));
                        yield return null;
                        fixture.Camera.Render(); RenderTexture.active = target;
                        pixels.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0); pixels.Apply();
                        Color32[] visible = pixels.GetPixels32();
                        File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "HB-M512-ordinary-" + size.x + "x" + size.y + ".png"), pixels.EncodeToPNG());
                        renderer.enabled = false;
                        fixture.Camera.Render();
                        pixels.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0); pixels.Apply();
                        Color32[] hidden = pixels.GetPixels32();
                        int changed = 0;
                        for (int index = 0; index < visible.Length; index++)
                            if (!visible[index].Equals(hidden[index])) changed++;
                        Assert.That(changed, Is.GreaterThan(6), "Invisible ordinary stone at " + size);
                    }
                    finally
                    {
                        renderer.enabled = true;
                        fixture.Camera.targetTexture = null; RenderTexture.active = previous;
                        Object.Destroy(pixels); target.Release(); Object.Destroy(target);
                    }
                }
            }
        }

        /// <summary>A larger valid ground pile on a production board partially fills the named stack and retains the exact excess.</summary>
        [UnityTest]
        public IEnumerator OrdinaryStonePartialStoreKeepsTheGroundIdentity()
        {
            using (var fixture = StonePresentationFixture.OrdinaryWithStones())
            {
                BoardEntityState stone = fixture.Runtime.BoardState.GetEntities().First(entity => entity.Definition.ContentId == StoneItemContent.DefinitionId);
                BoardState board = fixture.Runtime.BoardState;
                Assert.That(board.TryGetGroundItem(stone.Id, out GroundItemState initial), Is.True);
                Assert.That(initial.Quantity, Is.EqualTo(1));
                Assert.That(board.TryRemove(stone.Id), Is.True);
                Assert.That(board.TryAdd(stone), Is.True);
                Assert.That(board.TryBindGroundItem(new GroundItemState(stone.Id, initial.InstanceId, initial.DefinitionId, 3)), Is.True);
                fixture.Run.RestoreInventoryState(GroundPickupContent.Load(), 0, new[]
                {
                    new InventoryPlacement(new ItemInstanceState("nearly.full", StoneItemContent.DefinitionId, 4), InventoryContainer.LeftPocket)
                });
                yield return fixture.TravelTo(stone.Position, true);
                Assert.That(fixture.Presenter.PickupDisplay.SelectPlacement(InventoryLayoutEntry.LeftPocket), Is.True);
                var stored = fixture.Presenter.PickupDisplay.ConfirmAsync(GroundPickupChoice.Store);
                while (!stored.IsCompleted) yield return null;
                Assert.That(stored.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(5));
                Assert.That(fixture.Run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).InstanceId, Is.EqualTo("nearly.full"));
                Assert.That(board.TryGetGroundItem(stone.Id, out GroundItemState remainder), Is.True);
                Assert.That(remainder.InstanceId, Is.EqualTo(initial.InstanceId));
                Assert.That(remainder.Quantity, Is.EqualTo(2));
                Assert.That(fixture.Runtime.Views[stone.Id].activeInHierarchy, Is.True);
                Assert.That(fixture.Run.Inventory.Placements.Sum(placement => placement.Item.Quantity) + remainder.Quantity, Is.EqualTo(7));
            }
        }

        /// <summary>A collected stone committed at the next board boundary survives real storage and runtime reconstruction without grants.</summary>
        [UnityTest]
        public IEnumerator OrdinaryStoneContinuePreservesCommittedStockWithoutRefill()
        {
            string root = Path.Combine(Path.GetTempPath(), "HB-M512-continue-" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new FileSystemSaveStore(root, inventoryContent: GroundPickupContent.Load());
                BoardAddress address;
                string inventoryId;
                string checkpoint;
                using (var fixture = StonePresentationFixture.OrdinaryWithStones())
                {
                    BoardEntityState stone = fixture.Runtime.BoardState.GetEntities().First(entity => entity.Definition.ContentId == StoneItemContent.DefinitionId);
                    yield return fixture.TravelTo(stone.Position, true);
                    Assert.That(fixture.Presenter.PickupDisplay.SelectPlacement(InventoryLayoutEntry.RightPocket), Is.True);
                    var stored = fixture.Presenter.PickupDisplay.ConfirmAsync(GroundPickupChoice.Store);
                    while (!stored.IsCompleted) yield return null;
                    Assert.That(stored.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                    inventoryId = fixture.Run.Inventory.GetPocketItem(InventoryContainer.RightPocket).InstanceId;
                    yield return fixture.TravelTo(fixture.Runtime.BoardState.GetEntities().Single(entity => entity.Definition.Traits.IsExit).Position);
                    Assert.That(fixture.Events.OfType<ExitReachedEvent>().Count(), Is.EqualTo(1));
                    ActiveRouteLegState leg = fixture.Run.ActiveLeg;
                    Assert.That(fixture.Run.TryConsumeIntro(leg.LegId), Is.True);
                    Assert.That(fixture.Run.TryAdvanceSegment(leg.LegId, leg.CurrentSegment.SegmentId), Is.True);
                    address = BoardAddressFactory.CreateFromState(fixture.Run);
                    checkpoint = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                    Assert.That(store.SaveRun(fixture.Run).IsSuccess, Is.True);
                }
                Assert.That(Path.GetFullPath(root), Does.StartWith(Path.GetFullPath(Path.GetTempPath())));
                RunState saved = store.LoadRun().Data;
                using (var continued = new StonePresentationFixture(ordinary: true, continued: saved))
                {
                    Assert.That(continued.Runtime.Request.Address, Is.EqualTo(address));
                    Assert.That(continued.Run.ActiveLeg.SegmentIndex, Is.EqualTo(1));
                    Assert.That(continued.Run.Inventory.Placements.Sum(placement => placement.Item.Quantity), Is.EqualTo(1));
                    Assert.That(continued.Run.Inventory.GetPocketItem(InventoryContainer.RightPocket).InstanceId, Is.EqualTo(inventoryId));
                    Assert.That(PersistenceJsonSerializer.SerializeRun(continued.Run), Is.EqualTo(checkpoint));
                    Assert.That(continued.Run.ToolSlots.All(slot => slot.Instance == null), Is.True);
                }
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        /// <summary>Ordinary ground stones use the real free cancel, paid Leave, explicit Store and finite pocket throw workflow.</summary>
        [UnityTest]
        public IEnumerator OrdinaryStoneCancelLeaveStoreAndThrow([Values(false, true)] bool animations)
        {
            using (var fixture = StonePresentationFixture.OrdinaryWithStones(animations))
            {
                BoardEntityState stone = fixture.Runtime.BoardState.GetEntities().First(entity => entity.Definition.ContentId == StoneItemContent.DefinitionId);
                yield return fixture.TravelTo(stone.Position, true);
                var pickup = fixture.Presenter.PickupDisplay;
                string identity = pickup.Option.Item.InstanceId;
                string before = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                Assert.That(fixture.Runtime.BoardState.TryGetEntity(fixture.Runtime.PlayerId, out BoardEntityState player), Is.True);
                GridPosition previous = player.Position;
                Assert.That(pickup.Cancel(), Is.True);
                yield return null;
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(before));
                yield return fixture.TravelTo(stone.Position, true);
                int satiety = fixture.Run.Satiety;
                var leave = pickup.ConfirmAsync(GroundPickupChoice.Leave);
                while (!leave.IsCompleted) yield return null;
                Assert.That(leave.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(satiety - 1));
                Assert.That(fixture.Runtime.BoardState.TryGetGroundItem(stone.Id, out GroundItemState left), Is.True);
                Assert.That(left.InstanceId, Is.EqualTo(identity));
                Assert.That(left.Quantity, Is.EqualTo(1));
                Assert.That(fixture.Run.Inventory.Placements, Is.Empty);
                yield return fixture.TravelTo(previous);
                yield return fixture.TravelTo(stone.Position, true);
                Assert.That(pickup.Option.Item.InstanceId, Is.EqualTo(identity));
                Assert.That(pickup.SelectPlacement(InventoryLayoutEntry.LeftPocket), Is.True);
                var store = pickup.ConfirmAsync(GroundPickupChoice.Store);
                while (!store.IsCompleted) yield return null;
                Assert.That(store.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).InstanceId, Is.EqualTo(identity));
                Assert.That(fixture.Run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(1));
                Assert.That(fixture.Runtime.BoardState.TryGetGroundItem(stone.Id, out _), Is.False);
                Assert.That(fixture.Runtime.Views[stone.Id].activeSelf, Is.False);
                Assert.That(fixture.Presenter.StoneAim.TryOpenPocket(InventoryLayoutEntry.LeftPocket), Is.True);
                fixture.ChooseLegalStoneTarget();
                satiety = fixture.Run.Satiety;
                int resolved = fixture.Presenter.Coordinator.ResolutionCount;
                var thrown = fixture.Presenter.StoneAim.ConfirmAsync();
                while (!thrown.IsCompleted) yield return null;
                Assert.That(thrown.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Run.Inventory.Placements, Is.Empty);
                Assert.That(fixture.Run.Satiety, Is.EqualTo(satiety - 1));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(resolved + 1));
                Assert.That(fixture.Events.OfType<StoneThrownEvent>().Count(), Is.EqualTo(1));
                Assert.That(fixture.Diagnostics, Is.Empty);
            }
        }

        /// <summary>Store fills only the selected existing pile; full and stale decisions leave the next ordinary pickup untouched.</summary>
        [UnityTest]
        public IEnumerator OrdinaryStoneMergesOnlyIntoNamedPileAndRejectsStalePreview()
        {
            using (var fixture = StonePresentationFixture.OrdinaryWithStones(minimum: 2))
            {
                fixture.Run.RestoreInventoryState(GroundPickupContent.Load(), 0, new[]
                {
                    new InventoryPlacement(new ItemInstanceState("existing.pile", StoneItemContent.DefinitionId, 4), InventoryContainer.LeftPocket)
                });
                BoardEntityState[] stones = fixture.Runtime.BoardState.GetEntities().Where(entity => entity.Definition.ContentId == StoneItemContent.DefinitionId).ToArray();
                yield return fixture.TravelTo(stones[0].Position, true);
                Assert.That(fixture.Presenter.PickupDisplay.SelectPlacement(InventoryLayoutEntry.LeftPocket), Is.True);
                var stored = fixture.Presenter.PickupDisplay.ConfirmAsync(GroundPickupChoice.Store);
                while (!stored.IsCompleted) yield return null;
                Assert.That(stored.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).InstanceId, Is.EqualTo("existing.pile"));
                Assert.That(fixture.Run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).Quantity, Is.EqualTo(5));
                yield return fixture.TravelTo(stones[1].Position, true);
                var pickup = fixture.Presenter.PickupDisplay;
                string identity = pickup.Option.Item.InstanceId;
                Assert.That(pickup.SelectPlacement(InventoryLayoutEntry.LeftPocket), Is.False);
                Assert.That(pickup.SelectPlacement(InventoryLayoutEntry.RightPocket), Is.True);
                Assert.That(fixture.Run.TryCommitInventory(fixture.Run.InventoryRevision, fixture.Run.Inventory.Placements, out _), Is.True);
                string before = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                var stale = pickup.ConfirmAsync(GroundPickupChoice.Store);
                while (!stale.IsCompleted) yield return null;
                Assert.That(stale.Result.Status, Is.EqualTo(CommandSubmissionStatus.Rejected));
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(before));
                Assert.That(fixture.Runtime.BoardState.TryGetGroundItem(stones[1].Id, out GroundItemState retained), Is.True);
                Assert.That(retained.InstanceId, Is.EqualTo(identity));
                Assert.That(retained.Quantity, Is.EqualTo(1));
                Assert.That(fixture.Runtime.Views[stones[1].Id].activeSelf, Is.True);
            }
        }

        /// <summary>Ground Use now resolves one entry and one throw without passing through carried inventory.</summary>
        [UnityTest]
        public IEnumerator OrdinaryStoneGroundUseConsumesOneInTheEntryTurn()
        {
            using (var fixture = StonePresentationFixture.OrdinaryWithStones())
            {
                BoardEntityState stone = fixture.Runtime.BoardState.GetEntities().First(entity => entity.Definition.ContentId == StoneItemContent.DefinitionId);
                yield return fixture.TravelTo(stone.Position, true);
                Assert.That(fixture.Presenter.StoneAim.TryOpenGround(), Is.True);
                fixture.ChooseLegalStoneTarget();
                int satiety = fixture.Run.Satiety, resolutions = fixture.Presenter.Coordinator.ResolutionCount;
                var used = fixture.Presenter.StoneAim.ConfirmAsync();
                while (!used.IsCompleted) yield return null;
                Assert.That(used.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(satiety - 1));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(resolutions + 1));
                Assert.That(fixture.Runtime.BoardState.TryGetGroundItem(stone.Id, out _), Is.False);
                Assert.That(fixture.Run.Inventory.Placements, Is.Empty);
                Assert.That(fixture.Events.OfType<StoneThrownEvent>().Single().Origin, Is.EqualTo(stone.Position));
            }
        }

        /// <summary>An ordinary exit remains usable with no tools or carried stones, leaving every pickup on the ground.</summary>
        [UnityTest]
        public IEnumerator OrdinaryStoneSupplyIsNeverRequiredForTheExit()
        {
            using (var fixture = StonePresentationFixture.OrdinaryWithStones())
            {
                GridPosition exit = fixture.Runtime.BoardState.GetEntities().Single(entity => entity.Definition.Traits.IsExit).Position;
                yield return fixture.TravelTo(exit);
                Assert.That(fixture.Events.OfType<ExitReachedEvent>().Count(), Is.EqualTo(1));
                Assert.That(fixture.Run.Inventory.Placements, Is.Empty);
                Assert.That(fixture.Events.OfType<StoneThrownEvent>(), Is.Empty);
                Assert.That(fixture.Diagnostics, Is.Empty);
            }
        }

        /// <summary>Real generated boards bind one stone per small nonblocking view and never grant carried stock on entry.</summary>
        [UnityTest]
        public IEnumerator OrdinaryGeneratedStonesUseCollectibleViewsWithoutInventoryGrants()
        {
            int seen = 0;
            for (int seed = 0; seed < 8; seed++)
            {
                using (var fixture = new StonePresentationFixture(ordinary: true, seed: seed))
                {
                    Assert.That(fixture.Run.Inventory.Placements, Is.Empty, "seed=" + seed);
                    foreach (BoardEntityState entity in fixture.Runtime.BoardState.GetEntities().Where(entity => entity.Definition.ContentId == StoneItemContent.DefinitionId))
                    {
                        seen++;
                        Assert.That(fixture.Runtime.BoardState.TryGetGroundItem(entity.Id, out GroundItemState pickup), Is.True);
                        Assert.That(pickup.Quantity, Is.EqualTo(1));
                        Assert.That(pickup.InstanceId, Is.EqualTo(GroundItemIdentity.Create(fixture.Run, entity.Id)));
                        GameObject view = fixture.Runtime.Views[entity.Id];
                        Assert.That(view.GetComponentsInChildren<Collider2D>(), Is.Empty);
                        SpriteRenderer renderer = view.GetComponent<SpriteRenderer>();
                        Assert.That(renderer.sprite, Is.Not.Null);
                        Assert.That(renderer.bounds.size.x, Is.InRange(0.1f, 0.31f));
                        Assert.That(renderer.bounds.size.y, Is.InRange(0.1f, 0.31f));
                        Assert.That(fixture.Runtime.BoardState.TryGetEntity(BoardLayer.Obstacle, entity.Position, out _), Is.False);
                    }
                }
            }
            Assert.That(seen, Is.GreaterThan(0));
            yield return null;
        }

        /// <summary>The owner-only path claims the existing external sandbox and records real events without touching a player profile.</summary>
        [UnityTest]
        public IEnumerator PlayableOwnerSandboxLogsOnlyItsExternalRun()
        {
            Assert.That(BoardAuthoringTestContext.IsRequested, Is.False);
            Type launcher = Type.GetType("HallowBlaze.Tests.EditMode.StoneLurePrototypeLauncher, HallowBlaze.Tests.EditMode", true);
            string template = (string)launcher.GetProperty("TemplateJson").GetValue(null);
            string root = BoardAuthoringTestContext.CreateSaveRootPath();
            var owner = new GameObject("Owner sandbox regression");
            var fixture = owner.AddComponent<StoneLurePuzzleFixture>();
            try
            {
                BoardAuthoringTestContext.PrepareLocal(template, "base", 511, 100, 100, false, root);
                fixture.Initialize(true); fixture.Presenter.AnimationsEnabled = false;
                Assert.That(fixture.EventLogPath, Is.EqualTo(Path.Combine(root, "stone-passage-events.jsonl")));
                Assert.That(fixture.Run.Inventory.Placements.Sum(placement => placement.Item.Quantity), Is.EqualTo(3));
                fixture.Presenter.StoneAim.TryOpenPocket(InventoryLayoutEntry.LeftPocket);
                fixture.Presenter.StoneAim.ChooseCell(new GridPosition(3, 3));
                var thrown = fixture.Presenter.StoneAim.ConfirmAsync();
                while (!thrown.IsCompleted) yield return null;
                Assert.That(thrown.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                var rows = File.ReadAllLines(fixture.EventLogPath).Select(Newtonsoft.Json.Linq.JObject.Parse).ToArray();
                Assert.That((string)rows[0]["event"], Is.EqualTo("Start"));
                Assert.That(((Newtonsoft.Json.Linq.JArray)rows[0]["inventory"]).Count, Is.EqualTo(3));
                Assert.That(rows.Count(row => (string)row["event"] == "StoneThrown"), Is.EqualTo(1));
                Assert.That(rows.All(row => row["lockedIntent"] != null), Is.True);
                Assert.That(fixture.Run.Satiety, Is.EqualTo(99));
            }
            finally { fixture.Dispose(); BoardAuthoringTestContext.Cancel(); Object.Destroy(owner); }
            Assert.That(BoardAuthoringTestContext.IsRequested, Is.False);
            yield return null;
        }

        /// <summary>The playable collectible pile enters only its explicitly selected pocket and never refills automatically.</summary>
        [UnityTest]
        public IEnumerator PlayablePuzzleGroundPileRequiresExplicitStore()
        {
            var owner = new GameObject("Puzzle collection regression");
            var fixture = owner.AddComponent<StoneLurePuzzleFixture>();
            try
            {
                fixture.Initialize(); fixture.Presenter.AnimationsEnabled = false;
                var entry = fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East));
                while (!entry.IsCompleted) yield return null;
                Assert.That(entry.Result.Status, Is.EqualTo(CommandSubmissionStatus.NoCommand));
                Assert.That(fixture.Run.Inventory.Placements.Sum(placement => placement.Item.Quantity), Is.EqualTo(3));
                GroundPickupOption option = fixture.Presenter.PickupDisplay.Option;
                Assert.That(option.Item.Quantity, Is.EqualTo(3));
                Assert.That(fixture.Presenter.PickupDisplay.SelectPlacement(InventoryLayoutEntry.RightPocket), Is.True);
                var stored = fixture.Presenter.PickupDisplay.ConfirmAsync(GroundPickupChoice.Store);
                while (!stored.IsCompleted) yield return null;
                Assert.That(stored.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Run.Inventory.GetPocketItem(InventoryContainer.RightPocket).Quantity, Is.EqualTo(4));
                Assert.That(fixture.Run.Inventory.Placements.Sum(placement => placement.Item.Quantity), Is.EqualTo(6));
                Assert.That(fixture.Runtime.BoardState.TryGetGroundItem(option.Item.EntityId, out _), Is.False);
                Assert.That(fixture.Runtime.Views[option.Item.EntityId].activeSelf, Is.False);
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
            }
            finally { fixture.Dispose(); Object.Destroy(owner); }
            yield return null;
        }

        /// <summary>Collectible piles use several small pebbles and a live count, never a full-cell pushable-boulder silhouette.</summary>
        [UnityTest]
        public IEnumerator PlayablePuzzleGroundPilesLookCollectibleAndTrackRemainders()
        {
            var owner = new GameObject("Puzzle collectible art regression");
            var fixture = owner.AddComponent<StoneLurePuzzleFixture>();
            try
            {
                fixture.Initialize(); fixture.Presenter.AnimationsEnabled = false;
                foreach (var expected in new[] { (Cell: new GridPosition(2, 2), Quantity: 3), (Cell: new GridPosition(5, 2), Quantity: 2) })
                {
                    Assert.That(fixture.Runtime.BoardState.TryGetEntity(BoardLayer.Item, expected.Cell, out BoardEntityState entity), Is.True);
                    Assert.That(fixture.Runtime.BoardState.TryGetEntity(BoardLayer.Obstacle, expected.Cell, out _), Is.False);
                    GameObject view = fixture.Runtime.Views[entity.Id];
                    Assert.That(view.GetComponent<SpriteRenderer>().enabled, Is.False);
                    SpriteRenderer[] pebbles = view.GetComponentsInChildren<SpriteRenderer>().Where(renderer => renderer.enabled).ToArray();
                    Assert.That(pebbles.Length, Is.EqualTo(expected.Quantity));
                    Bounds bounds = pebbles[0].bounds;
                    foreach (SpriteRenderer pebble in pebbles)
                    {
                        Assert.That(pebble.sprite, Is.Not.Null);
                        Assert.That(pebble.bounds.size.x, Is.InRange(0.1f, 0.35f));
                        bounds.Encapsulate(pebble.bounds);
                    }
                    Assert.That(bounds.size.x, Is.LessThan(0.7f));
                    Assert.That(bounds.size.y, Is.LessThan(0.7f));
                    Assert.That(view.GetComponentInChildren<Text>().text, Is.EqualTo(expected.Quantity.ToString()));
                }
                var entry = fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East));
                while (!entry.IsCompleted) yield return null;
                Assert.That(entry.Result.Status, Is.EqualTo(CommandSubmissionStatus.NoCommand));
                var pileId = fixture.Presenter.PickupDisplay.Option.Item.EntityId;
                Assert.That(fixture.Presenter.StoneAim.TryOpenGround(), Is.True);
                Assert.That(fixture.Presenter.StoneAim.ChooseCell(new GridPosition(3, 3)), Is.True);
                var thrown = fixture.Presenter.StoneAim.ConfirmAsync();
                while (!thrown.IsCompleted) yield return null;
                yield return null;
                Assert.That(thrown.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Runtime.BoardState.TryGetGroundItem(pileId, out GroundItemState remainder), Is.True);
                Assert.That(remainder.Quantity, Is.EqualTo(2));
                GameObject remainingView = fixture.Runtime.Views[pileId];
                Assert.That(remainingView.activeInHierarchy, Is.True);
                Assert.That(remainingView.GetComponentInChildren<Text>().text, Is.EqualTo("2"));
                Assert.That(remainingView.GetComponentsInChildren<SpriteRenderer>().Count(renderer => renderer.enabled), Is.EqualTo(2));
            }
            finally { fixture.Dispose(); Object.Destroy(owner); }
            yield return null;
        }

        /// <summary>The playable board, real actor art, retained intent and exact aim render within desktop and portrait bounds.</summary>
        [UnityTest]
        public IEnumerator PlayablePuzzleRendersActualBoardAndAimAtBothSizes()
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
            var owner = new GameObject("Puzzle raster");
            var fixture = owner.AddComponent<StoneLurePuzzleFixture>();
            try
            {
                fixture.Initialize();
                fixture.Presenter.StoneAim.TryOpenPocket(InventoryLayoutEntry.LeftPocket);
                fixture.Presenter.StoneAim.ChooseCell(new GridPosition(3, 3));
                foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(360, 640) })
                {
                    var target = new RenderTexture(size.x, size.y, 24);
                    var pixels = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
                    RenderTexture previous = RenderTexture.active;
                    fixture.Camera.targetTexture = target;
                    fixture.Resize(new Vector2(size.x, size.y));
                    Canvas[] canvases = fixture.GetComponentsInChildren<Canvas>(true)
                        .Concat(new[] { fixture.Presenter.StoneAim.Root.GetComponent<Canvas>() }).ToArray();
                    try
                    {
                        foreach (Canvas canvas in canvases)
                        { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = fixture.Camera; canvas.planeDistance = 1; }
                        Canvas.ForceUpdateCanvases();
                        yield return null;
                        fixture.Resize(new Vector2(size.x, size.y));
                        Canvas.ForceUpdateCanvases();
                        fixture.Camera.Render(); RenderTexture.active = target;
                        pixels.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0); pixels.Apply();
                        Color32[] colors = pixels.GetPixels32();
                        Assert.That(colors.Count(color => color.r > 150 && color.g > 110 && color.b < 100), Is.GreaterThan(30));
                        Assert.That(colors.Count(color => color.r < 100 && color.g > 110 && color.b > 110), Is.GreaterThan(30));
                        Assert.That(colors.Count(color => color.r > 190 && color.g > 190 && color.b > 190), Is.GreaterThan(30));
                        foreach (var actor in new[] { fixture.Runtime.PlayerId, fixture.Runtime.Listeners.Single().ActorId })
                        {
                            SpriteRenderer renderer = fixture.Runtime.Views[actor].GetComponentInChildren<SpriteRenderer>();
                            Assert.That(renderer.sprite, Is.Not.Null, "Actor " + actor);
                            Bounds bounds = renderer.bounds;
                            Assert.That(bounds.size.sqrMagnitude, Is.GreaterThan(0.1f), "Actor " + actor);
                            Vector3 low = fixture.Camera.WorldToViewportPoint(bounds.min), high = fixture.Camera.WorldToViewportPoint(bounds.max);
                            Assert.That(low.x, Is.GreaterThanOrEqualTo(0)); Assert.That(high.x, Is.LessThanOrEqualTo(1));
                            Assert.That(low.y, Is.GreaterThanOrEqualTo(0)); Assert.That(high.y, Is.LessThanOrEqualTo(1));
                        }
                        File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "HB-M511-puzzle-" + size.x + "x" + size.y + ".png"), pixels.EncodeToPNG());
                    }
                    finally
                    {
                        fixture.Camera.targetTexture = null; RenderTexture.active = previous;
                        Object.Destroy(pixels); target.Release(); Object.Destroy(target);
                    }
                }
            }
            finally { fixture.Dispose(); Object.Destroy(owner); }
            yield return null;
        }

        /// <summary>The playable three-stone fixture passes through actual targeting, ground decisions and the retained Listener intent.</summary>
        [UnityTest]
        public IEnumerator PlayablePuzzleUsesOneFiniteStoneAndTheRealPassage([Values(false, true)] bool animations)
        {
            var owner = new GameObject("Puzzle regression");
            var fixture = owner.AddComponent<StoneLurePuzzleFixture>();
            try
            {
                fixture.Initialize(); fixture.Presenter.AnimationsEnabled = animations;
                Assert.That(fixture.Run.Inventory.Placements.Sum(placement => placement.Item.Quantity), Is.EqualTo(3));
                Assert.That(fixture.Runtime.Listeners.Count, Is.EqualTo(1));
                Assert.That(fixture.Presenter.StoneAim.TryOpenPocket(InventoryLayoutEntry.LeftPocket), Is.True);
                Assert.That(fixture.Presenter.StoneAim.ChooseCell(new GridPosition(3, 3)), Is.True);
                var thrown = fixture.Presenter.StoneAim.ConfirmAsync();
                while (!thrown.IsCompleted) yield return null;
                Assert.That(thrown.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                yield return null;
                for (int step = 0; step < 5; step++)
                {
                    var move = fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East));
                    while (!move.IsCompleted) yield return null;
                    if (move.Result.Status == CommandSubmissionStatus.NoCommand)
                    {
                        Assert.That(fixture.Presenter.PickupDisplay.IsOpen, Is.True);
                        move = fixture.Presenter.PickupDisplay.ConfirmAsync(GroundPickupChoice.Leave);
                        while (!move.IsCompleted) yield return null;
                    }
                    Assert.That(move.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented), "Puzzle step " + step);
                }
                Assert.That(fixture.Completed, Is.True);
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(6));
                Assert.That(fixture.Run.Inventory.Placements.Sum(placement => placement.Item.Quantity), Is.EqualTo(2));
                Assert.That(fixture.Run.Health, Is.EqualTo(100));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(94));
                Assert.That(fixture.Events.OfType<StoneThrownEvent>().Count(), Is.EqualTo(1));
            }
            finally { fixture.Dispose(); Object.Destroy(owner); }
            yield return null;
        }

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

        /// <summary>Orange range, menu-blue hearing and the white or gray board-bounded cursor stay distinct at both sizes.</summary>
        [UnityTest]
        public IEnumerator TargetFootprintAndControlsRenderOnDesktopAndPortrait()
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
            using (var fixture = new StonePresentationFixture(ground: true))
            {
                var aim = fixture.Presenter.StoneAim;
                aim.TryOpenPocket(InventoryLayoutEntry.LeftPocket); aim.ChooseCell(new GridPosition(3, 1));
                foreach (Vector2Int size in new[] { new Vector2Int(1280, 720), new Vector2Int(320, 480) })
                {
                    Assert.That(aim.ChooseCell(new GridPosition(3, 1)), Is.True);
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
                        Assert.That(raster.Count(value => value.r < 100 && value.g > 110 && value.b > 110), Is.GreaterThan(30), size.ToString());
                        Assert.That(raster.Count(value => value.r > 200 && value.g > 200 && value.b > 200), Is.GreaterThan(30), size.ToString());
                        Assert.That(aim.Root.transform.Find("Stone action bar").GetComponentsInChildren<Text>()
                            .Any(text => text.text.Contains("Noise 4/4t")), Is.True);
                        File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "HB-M510-aim-" + size.x + "x" + size.y + ".png"), pixels.EncodeToPNG());
                        string before = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                        foreach (GridPosition cell in new[] { new GridPosition(3, 1), new GridPosition(1, 1), new GridPosition(2, 1), new GridPosition(7, 1) })
                        {
                            bool allowed = cell.Equals(new GridPosition(3, 1));
                            Assert.That(aim.ChooseCell(cell), Is.EqualTo(allowed));
                            Assert.That(aim.SelectedCell, Is.EqualTo(cell));
                            Assert.That(aim.Preview != null, Is.EqualTo(allowed));
                            yield return null;
                            LineRenderer[] lines = aim.GetComponentsInChildren<LineRenderer>();
                            Assert.That(lines.All(line => line.loop), Is.True, "Open range outlines resemble stray U-shaped glyphs.");
                            LineRenderer[] range = lines.Where(line => line.name.StartsWith("Range ", StringComparison.Ordinal)).ToArray();
                            Assert.That(range.Length, Is.EqualTo(aim.LegalCells.Count));
                            Assert.That(range.All(line => line.startColor == new Color(1, 0.8f, 0.2f)), Is.True);
                            LineRenderer[] hearing = lines.Where(line => line.name.StartsWith("Hearing ", StringComparison.Ordinal)).ToArray();
                            Assert.That(hearing.Length, Is.EqualTo(aim.Preview?.AudibleCells.Count ?? 0));
                            Assert.That(hearing.All(line => line.startColor == (Color)new Color32(50, 164, 164, 255)), Is.True);
                            LineRenderer cursor = lines.Single(line => line.name == "Stone cursor");
                            Color expected = allowed ? Color.white : new Color32(150, 150, 150, 255);
                            Assert.That(cursor.startColor, Is.EqualTo(expected));
                            Assert.That(cursor.positionCount, Is.EqualTo(4));
                            Assert.That(cursor.GetPosition(0).x, Is.EqualTo(cell.X - 0.4f).Within(0.001f));
                            Assert.That(cursor.GetPosition(0).y, Is.EqualTo(cell.Y - 0.4f).Within(0.001f));
                            foreach (Button button in aim.Root.transform.Find("Stone action bar").GetComponentsInChildren<Button>()
                                .Where(button => button.name != "X"))
                                Assert.That(button.interactable, Is.EqualTo(allowed));
                            if (!allowed)
                            {
                                Assert.That(aim.ConfirmAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.Blocked));
                                Assert.That(aim.ConfirmAsync(true).Result.Status, Is.EqualTo(CommandSubmissionStatus.Blocked));
                            }
                            fixture.Camera.Render(); RenderTexture.active = target;
                            pixels.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0); pixels.Apply();
                            Vector3 lower = fixture.Camera.WorldToScreenPoint(cursor.GetPosition(0));
                            Vector3 upper = fixture.Camera.WorldToScreenPoint(cursor.GetPosition(2));
                            int cursorPixels = 0;
                            for (int column = Mathf.Max(0, Mathf.FloorToInt(lower.x) - 2); column <= Mathf.Min(size.x - 1, Mathf.CeilToInt(upper.x) + 2); column++)
                                for (int row = Mathf.Max(0, Mathf.FloorToInt(lower.y) - 2); row <= Mathf.Min(size.y - 1, Mathf.CeilToInt(upper.y) + 2); row++)
                                {
                                    Color color = pixels.GetPixel(column, row);
                                    if (Mathf.Abs(color.r - expected.r) < 0.04f && Mathf.Abs(color.g - expected.g) < 0.04f &&
                                        Mathf.Abs(color.b - expected.b) < 0.04f) cursorPixels++;
                                }
                            Assert.That(cursorPixels, Is.GreaterThan(12), size + " cursor " + cell);
                            Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(before));
                            Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.Zero);
                            File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "HB-M511-cursor-" + size.x + "x" + size.y + "-" + cell.X + "." + cell.Y + ".png"), pixels.EncodeToPNG());
                        }
                        foreach (GridPosition outside in new[] { new GridPosition(-1, 1), new GridPosition(8, 1) })
                        {
                            Assert.That(aim.ChooseCell(outside), Is.False);
                            Assert.That(aim.SelectedCell, Is.EqualTo(new GridPosition(7, 1)));
                            Assert.That(aim.Preview, Is.Null);
                            Assert.That(aim.GetComponentsInChildren<LineRenderer>().Single(line => line.name == "Stone cursor").startColor,
                                Is.EqualTo((Color)new Color32(150, 150, 150, 255)));
                        }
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

        internal StonePresentationFixture(bool animations = false, bool ground = false, bool listener = false, bool ordinary = false, int seed = 0,
            RunState continued = null)
        {
            if (EventSystem.current == null) Objects.Add(new GameObject("Stone fixture events", typeof(EventSystem), typeof(StandaloneInputModule)));
            InventoryContent content = GroundPickupContent.Load();
            Run = continued ?? new RunState(ordinary ? "ordinary-stones" : "stone-ui", ordinary ? seed : 510,
                new RunStateConfiguration(100, 100, 0, "start", inventoryContent: content));
            if (!ordinary) Run.RestoreInventoryState(content, 0, new[]
            {
                new InventoryPlacement(new ItemInstanceState("pocket", StoneItemContent.DefinitionId, 3), InventoryContainer.LeftPocket),
                new InventoryPlacement(new ItemInstanceState("bag", StoneItemContent.DefinitionId, 3), InventoryContainer.MainGrid)
            });
            var cameraOwner = new GameObject("Stone fixture camera"); Objects.Add(cameraOwner); cameraOwner.tag = "MainCamera";
            Camera = cameraOwner.AddComponent<Camera>(); Camera.orthographic = true; Camera.orthographicSize = 5.3f;
            Camera.transform.position = new Vector3(3.5f, 3.5f, -10); Camera.backgroundColor = new Color32(18, 24, 21, 255);
            var layout = new List<LegacyBoardView>();
            if (ordinary)
            {
                WorldDefinition world = WorldDefinitionJson.Deserialize(File.ReadAllText(Path.Combine(Application.dataPath, "GameData/World/prototype-world.json")));
                WorldEdgeDefinition edge = world.Edges.Single(candidate => candidate.EdgeId == "road.shelter-warm-up");
                if (Run.ActiveLeg == null)
                {
                    Run.RestoreTravelState(0, edge.FromNodeId, 0, Array.Empty<TravelHistoryEntry>(), null);
                    Run.StartLeg(edge.EdgeId, edge.FromNodeId, edge.ToNodeId,
                        edge.Segments.Select(segment => new RouteSegmentState(segment.SegmentId, segment.GenerationConfigurationId, segment.GenerationVersion)));
                }
                Type managerType = AppDomain.CurrentDomain.GetAssemblies().Single(assembly => assembly.GetName().Name == "Assembly-CSharp").GetType("BoardManager", true);
                var managerOwner = new GameObject("Production ordinary manager"); Objects.Add(managerOwner);
                Component manager = managerOwner.AddComponent(managerType);
#if UNITY_EDITOR
                Component authored = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GameManager.prefab").GetComponent(managerType);
                foreach (string field in new[] { "floorTiles", "outerWallTiles", "wallTiles", "groundFoodTiles", "bushFoodTiles", "buriedFoodTiles", "aidTiles", "enemyTiles", "exit" })
                    managerType.GetField(field).SetValue(manager, managerType.GetField(field).GetValue(authored));
#endif
                var player = new GameObject("Ordinary player", typeof(SpriteRenderer)); Objects.Add(player);
                player.GetComponent<SpriteRenderer>().sprite = Sprite("Boulder");
                var request = new BoardRequest(BoardAddressFactory.Create(Run, world), Run.RunSeed, Run.WorldNodeId, "forest", "temperate", 1);
                Runtime = (BoardRuntime)managerType.GetMethod("SetupScene").Invoke(manager, new object[] { request, Run, player });
            }
            else
            {
                for (int column = 0; column < 8; column++)
                    for (int row = 0; row < 8; row++) Add(layout, LegacyBoardContentKind.Floor, column, row, "Floor1");
                Add(layout, LegacyBoardContentKind.Player, 1, 1, "Boulder");
                Add(layout, LegacyBoardContentKind.Exit, 7, 7, "Exit");
                if (listener) Add(layout, LegacyBoardContentKind.Listener, 4, 1, "Boulder");
                if (ground) Add(layout, LegacyBoardContentKind.Food, 2, 1, "Boulder");
                Runtime = LegacyBoardRuntimeComposer.Compose(new BoardRequest(Run.RunId, Run.RunSeed, Run.WorldNodeId, Run.CurrentDay,
                    Run.GetBoardSeed(), "forest", "temperate", 1), Run, new GridBounds(0, 0, 7, 7), layout);
            }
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

        internal static StonePresentationFixture OrdinaryWithStones(bool animations = false, int minimum = 1)
        {
            for (int seed = 0; seed < 24; seed++)
            {
                var fixture = new StonePresentationFixture(animations: animations, ordinary: true, seed: seed);
                if (fixture.Runtime.BoardState.GetEntities().Count(entity => entity.Definition.ContentId == StoneItemContent.DefinitionId) >= minimum)
                {
                    TestContext.WriteLine("ordinary ground stones: " + fixture.Runtime.Request.Address);
                    return fixture;
                }
                fixture.Dispose();
            }
            throw new InvalidOperationException("No ordinary opening with the requested stone count in seeds 0..23.");
        }

        internal IEnumerator TravelTo(GridPosition target, bool stopAtPickup = false)
        {
            Assert.That(Runtime.BoardState.TryGetEntity(Runtime.PlayerId, out BoardEntityState player), Is.True);
            var parents = new Dictionary<GridPosition, (GridPosition Cell, Direction Direction)>();
            var pending = new Queue<GridPosition>();
            pending.Enqueue(player.Position);
            parents.Add(player.Position, (player.Position, Direction.North));
            while (pending.Count > 0 && !parents.ContainsKey(target))
            {
                GridPosition cell = pending.Dequeue();
                foreach (var step in new[] { (X: 0, Y: 1, Direction: Direction.North), (X: 1, Y: 0, Direction: Direction.East),
                    (X: 0, Y: -1, Direction: Direction.South), (X: -1, Y: 0, Direction: Direction.West) })
                {
                    var next = new GridPosition(cell.X + step.X, cell.Y + step.Y);
                    if (parents.ContainsKey(next) || !Runtime.BoardState.TryGetEntity(BoardLayer.Terrain, next, out BoardEntityState terrain) ||
                        !terrain.Definition.Traits.IsWalkable || terrain.Definition.Traits.IsExit && !next.Equals(target) ||
                        Runtime.BoardState.TryGetEntity(BoardLayer.Obstacle, next, out _) ||
                        Runtime.BoardState.TryGetEntity(BoardLayer.Actor, next, out BoardEntityState actor) && !actor.Id.Equals(Runtime.PlayerId)) continue;
                    parents.Add(next, (cell, step.Direction)); pending.Enqueue(next);
                }
            }
            Assert.That(parents.ContainsKey(target), Is.True, "Unreachable ordinary target: " + target);
            var moves = new List<Direction>();
            for (GridPosition cursor = target; !cursor.Equals(player.Position); cursor = parents[cursor].Cell)
                moves.Add(parents[cursor].Direction);
            moves.Reverse();
            foreach (Direction direction in moves)
            {
                var moved = Presenter.SubmitAsync(new MoveCommand(direction));
                while (!moved.IsCompleted) yield return null;
                if (moved.Result.Status == CommandSubmissionStatus.NoCommand)
                {
                    Assert.That(Presenter.PickupDisplay.IsOpen, Is.True);
                    if (stopAtPickup && Runtime.BoardState.TryGetEntity(Presenter.PickupDisplay.Option.Item.EntityId, out BoardEntityState item) && item.Position.Equals(target))
                        yield break;
                    moved = Presenter.PickupDisplay.ConfirmAsync(GroundPickupChoice.Leave);
                    while (!moved.IsCompleted) yield return null;
                }
                Assert.That(moved.Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                yield return null;
            }
            Assert.That(stopAtPickup, Is.False, "Target did not open an ordinary ground pickup.");
        }

        internal void ChooseLegalStoneTarget()
        {
            foreach (BoardEntityState terrain in Runtime.BoardState.GetEntities().Where(entity => entity.Definition.Layer == BoardLayer.Terrain))
                if (Presenter.StoneAim.ChooseCell(terrain.Position)) return;
            Assert.Fail("No legal landing from the ordinary stone origin.");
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
            public bool TryNotify(BoardRequest request, GameEvent outcome) { events.Add(outcome); return true; }
        }
    }
}