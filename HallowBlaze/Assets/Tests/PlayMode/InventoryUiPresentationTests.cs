using HallowBlaze.Core.State;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.Session;
using HallowBlaze.Core.Turns.Contracts;
using HallowBlaze.Core.Turns.Resolution;
using HallowBlaze.Presentation.Runtime;
using NUnit.Framework;
using System.Collections.Generic;
using System;
using System.Linq;
using HallowBlaze.Core.Persistence;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.IO;
using System.Collections;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HallowBlaze.Tests.PlayMode
{
    /// <summary>Checks the PC inventory presentation against the real draft and authoritative ownership boundary.</summary>
    public sealed class InventoryUiPresentationTests
    {
        /// <summary>Stone drafts preview no fabricated health/satiety gain and retain the single pre-effect bag cost.</summary>
        [Test]
        public void StoneDraftPreviewDoesNotInventResourceGainsOrAllocateSplitIdentity()
        {
            InventoryContent content = GroundPickupContent.Load();
            var run = new RunState("stone-ui-preview", 510, new RunStateConfiguration(95, 101, 0, "start", inventoryContent: content));
            run.RestoreInventoryState(content, 0, new[]
            { new InventoryPlacement(new ItemInstanceState("pile", StoneItemContent.DefinitionId, 5), InventoryContainer.MainGrid) });
            string before = PersistenceJsonSerializer.SerializeRun(run);
            var draft = new InventoryDraft(run);
            Assert.That(draft.TrySplit("pile", 2, InventoryContainer.LeftPocket), Is.True);
            Assert.That(draft.TryStage(InventoryItemActionKind.Use, "pile", new GridPosition(2, 1)), Is.True);
            InventoryResourcePreview preview = new InventoryUiModel(run, new ActionCostPolicy()).Preview(draft);
            Assert.That(preview.Health, Is.EqualTo(95));
            Assert.That(preview.Satiety, Is.EqualTo(99));
            Assert.That(preview.Cost, Is.EqualTo(2));
            Assert.That(preview.HealthWaste + preview.SatietyWaste, Is.Zero);
            Assert.That(PersistenceJsonSerializer.SerializeRun(run), Is.EqualTo(before));
            Assert.That(run.ItemSplitSequence, Is.Zero);
        }

        /// <summary>View-driven repacking changes only the draft and shares the resolver's pre-effect cost rule.</summary>
        [Test]
        public void PlacementAndResourcePreviewCannotMutateRun()
        {
            InventoryContent content = GroundPickupContent.Load();
            var run = new RunState("inventory-ui", 107, new RunStateConfiguration(95, 1, 0, "start", inventoryContent: content));
            run.RestoreInventoryState(content, 0, new[]
            { new InventoryPlacement(new ItemInstanceState("berry", "legacy.food"), InventoryContainer.MainGrid) });
            InventoryState before = run.Inventory;
            var draft = new InventoryDraft(run);
            var model = new InventoryUiModel(run, new ActionCostPolicy());
            Assert.That(model.TryMove(draft, "berry", InventoryContainer.LeftPocket), Is.True);
            Assert.That(draft.Layout.GetPocketItem(InventoryContainer.LeftPocket).InstanceId, Is.EqualTo("berry"));
            Assert.That(run.Inventory, Is.SameAs(before));
            Assert.That(run.InventoryRevision, Is.Zero);
            Assert.That(model.Preview(draft).WouldStarve, Is.True);
            Assert.That(draft.TryStage(InventoryItemActionKind.Use, "berry"), Is.True);
            Assert.That(model.Preview(draft).Satiety, Is.EqualTo(5));
            Assert.That(model.Preview(draft).Cost, Is.EqualTo(1));
            Assert.That(run.Satiety, Is.EqualTo(1));
            Assert.That(run.Health, Is.EqualTo(95));
            Assert.That(run.Inventory, Is.SameAs(before));
        }

        /// <summary>The UI projects two maximum-sized restorations without overflow or changing the pre-effect cost tier.</summary>
        [Test]
        public void OrderedProjectionUsesWideWasteAccountingAndOriginalCostTier()
        {
            var content = new InventoryContent(new ItemCatalog(new[] { new ItemDefinition("huge", 1, 1, "food", "consumable", true, "huge") }),
                new ConsumableEffectCatalog(new[] { new ConsumableEffectDefinition("huge", ConsumableResource.Satiety, int.MaxValue) }));
            var run = new RunState("ui-waste", 107, new RunStateConfiguration(95, 199, 0, "start", inventoryContent: content));
            run.RestoreInventoryState(content, 0, new[]
            {
                new InventoryPlacement(new ItemInstanceState("first", "huge"), InventoryContainer.LeftPocket),
                new InventoryPlacement(new ItemInstanceState("second", "huge"), InventoryContainer.RightPocket)
            });
            var draft = new InventoryDraft(run);
            draft.TryStage(InventoryItemActionKind.Use, "first"); draft.TryStage(InventoryItemActionKind.Use, "second");
            InventoryResourcePreview preview = new InventoryUiModel(run, new ActionCostPolicy()).Preview(draft);
            Assert.That(preview.SatietyWaste, Is.EqualTo(2L * int.MaxValue - 1));
            Assert.That(preview.SatietyBeforeCost, Is.EqualTo(200));
            Assert.That(preview.Satiety, Is.EqualTo(198));
            Assert.That(preview.Cost, Is.EqualTo(2));
            Assert.That(run.Satiety, Is.EqualTo(199));
            Assert.That(run.InventoryRevision, Is.Zero);
        }

        /// <summary>Public session editing stays blocked outside its ownership and Finish still pays the complete turn.</summary>
        [Test]
        public void SessionEditingRequiresExclusiveOwnershipAndNoopFinishCostsOneTurn()
        {
            var objects = new List<GameObject>();
            BoardRuntime runtime = null;
            BoardEventPresenter presenter = null;
            try
            {
                var run = new RunState("bag-ui", 107, new RunStateConfiguration(95, 100, 0, "start", inventoryContent: GroundPickupContent.Load()));
                run.RestoreInventoryState(run.InventoryContent, 0, new[]
                { new InventoryPlacement(new ItemInstanceState("berry", "legacy.food"), InventoryContainer.MainGrid) });
                var layout = new List<LegacyBoardView>();
                foreach (var cell in new[] { (LegacyBoardContentKind.Floor, 0, 0), (LegacyBoardContentKind.Floor, 1, 0),
                    (LegacyBoardContentKind.Player, 0, 0), (LegacyBoardContentKind.Exit, 1, 0) })
                {
                    var view = new GameObject(cell.Item1.ToString()); objects.Add(view);
                    view.transform.position = new Vector3(cell.Item2, cell.Item3, 0);
                    layout.Add(new LegacyBoardView(view, cell.Item1, new GridPosition(cell.Item2, cell.Item3)));
                }
                runtime = LegacyBoardRuntimeComposer.Compose(new BoardRequest(run.RunId, run.RunSeed, run.WorldNodeId, run.CurrentDay, run.GetBoardSeed(), "forest", "temperate", 1),
                    run, new GridBounds(0, 0, 1, 0), layout);
                var sink = new TestSink();
                presenter = new BoardEventPresenter(runtime, sink, sink, sink, _ => { });
                presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Setup, false);
                var bag = presenter.InventoryDisplay;
                Assert.That(bag.TryMove("berry", InventoryContainer.LeftPocket), Is.False);
                Assert.That(bag.TryOpen(), Is.True);
                Assert.That(bag.TryMove("berry", InventoryContainer.LeftPocket), Is.True);
                Assert.That(run.Inventory.GetPocketItem(InventoryContainer.LeftPocket), Is.Null);
                presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Modal, true);
                Assert.That(bag.TryStage(InventoryItemActionKind.Use, "berry"), Is.False);
                Assert.That(bag.FinishAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.Blocked));
                presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Modal, false);
                Assert.That(bag.Preview.Cost, Is.EqualTo(1));
                Assert.That(bag.FinishAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(run.Satiety, Is.EqualTo(99));
                Assert.That(run.InventoryRevision, Is.EqualTo(1));
                Assert.That(run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).InstanceId, Is.EqualTo("berry"));
            }
            finally
            {
                presenter?.Dispose(); runtime?.Dispose();
                foreach (GameObject instance in objects) Object.DestroyImmediate(instance);
            }
        }

        /// <summary>B/1/2 share live presentation owners; bag suppresses quick selection and Escape cannot cancel the turn.</summary>
        [Test]
        public void KeyboardOpeningAndMouseActionsUseTheSameExclusiveSession()
        {
            using (var fixture = new Fixture())
            {
                InventoryScreenPresenter screen = fixture.Presenter.InventoryScreen;
                Assert.That(screen.HandleKey(PcInputBindings.LeftPocket), Is.True);
                Assert.That(fixture.Presenter.QuickDisplay.Selection.Item.InstanceId, Is.EqualTo("food"));
                Assert.That(screen.HandleKey(PcInputBindings.Backpack), Is.True);
                Assert.That(fixture.Presenter.QuickDisplay.Selection, Is.Null);
                Assert.That(screen.IsOpen, Is.True);
                Assert.That(screen.HandleKey(PcInputBindings.RightPocket), Is.False);
                Assert.That(screen.HandleKey(PcInputBindings.Cancel), Is.True);
                Assert.That(screen.IsOpen, Is.True);
                Assert.That(screen.FeedbackText, Does.Contain("Finish required"));
                string before = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                Assert.That(screen.ChooseCell(InventoryContainer.LeftPocket), Is.True);
                Assert.That(screen.PreviewPlacement(InventoryContainer.MainGrid, 1, 1), Is.True);
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid, 1, 1), Is.True);
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(before));
                Assert.That(screen.RequestDiscard(), Is.True);
                Assert.That(fixture.Presenter.InventoryDisplay.Draft.Actions, Is.Empty);
                Assert.That(screen.IsDiscardPending, Is.True);
                Assert.That(screen.FinishAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.Blocked));
                Assert.That(screen.ConfirmDiscard(false), Is.True);
                Assert.That(screen.StageUse(), Is.True);
                Assert.That(screen.ChooseCell(InventoryContainer.RightPocket), Is.True);
                Assert.That(screen.RequestDiscard(), Is.True);
                Assert.That(screen.ConfirmDiscard(true), Is.True);
                Assert.That(fixture.Presenter.InventoryDisplay.Draft.Actions.Select(action => action.Kind),
                    Is.EqualTo(new[] { InventoryItemActionKind.Use, InventoryItemActionKind.Discard }));
                Assert.That(screen.FinishAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Run.Inventory.Placements, Is.Empty);
                Assert.That(fixture.Run.Satiety, Is.EqualTo(104));
                Assert.That(fixture.Run.InventoryRevision, Is.EqualTo(1));
                Assert.That(screen.IsOpen, Is.False);
            }
        }

        /// <summary>Invalid placement and exhausted action budgets preserve the draft; stale Finish rebases coherently without free close.</summary>
        [Test]
        public void InvalidFootprintThirdActionAndStaleFinishRemainCoherent()
        {
            using (var fixture = new Fixture(full: true))
            {
                var screen = fixture.Presenter.InventoryScreen;
                Assert.That(screen.TryOpen(), Is.True);
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid), Is.True);
                var draft = fixture.Presenter.InventoryDisplay.Draft;
                InventoryState before = draft.Layout;
                Assert.That(screen.PreviewPlacement(InventoryContainer.MainGrid, 1, 0), Is.False);
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid, 1, 0), Is.False);
                Assert.That(draft.Layout, Is.SameAs(before));
                Assert.That(screen.FeedbackText, Does.Contain("Invalid placement"));
                Assert.That(screen.StageUse(), Is.True);
                Assert.That(screen.ChooseCell(InventoryContainer.LeftPocket), Is.True);
                Assert.That(screen.StageUse(), Is.True);
                Assert.That(screen.ChooseCell(InventoryContainer.RightPocket), Is.True);
                Assert.That(screen.StageUse(), Is.False);
                Assert.That(screen.RequestDiscard(), Is.False);
                Assert.That(draft.Actions, Has.Count.EqualTo(2));
                Assert.That(fixture.Run.TryCommitInventory(0, fixture.Run.Inventory.Placements, out _), Is.True);
                string stale = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                Assert.That(screen.FinishAsync().Result.Status, Is.EqualTo(CommandSubmissionStatus.Rejected));
                Assert.That(screen.IsOpen, Is.True);
                Assert.That(screen.SelectedInstanceId, Is.Null);
                Assert.That(fixture.Presenter.InventoryDisplay.Draft.Actions, Is.Empty);
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(stale));
                Assert.That(screen.FeedbackText, Does.Contain("Inventory changed"));
            }
        }

        /// <summary>Real button events and keyboard focus share the same action handlers, including a visible starvation warning.</summary>
        [Test]
        public void FocusAndActualButtonSubmitCannotBypassTheSession()
        {
            using (var fixture = new Fixture(satiety: 1))
            {
                var screen = fixture.Presenter.InventoryScreen;
                screen.TryOpen();
                Assert.That(screen.FeedbackText, Does.Contain("Finish empties Food"));
                KeyboardMenuFocus focus = screen.Root.GetComponentInChildren<KeyboardMenuFocus>();
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.Not.Null);
                focus.HandleKey(KeyCode.Tab);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.Not.Null);
                screen.ChooseCell(InventoryContainer.LeftPocket);
                Button use = screen.Root.GetComponentsInChildren<Button>().Single(button => button.name == "Use");
                ExecuteEvents.Execute(use.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                Assert.That(fixture.Presenter.InventoryDisplay.Draft.Actions, Has.Count.EqualTo(1));
                Assert.That(screen.FeedbackText, Does.Not.Contain("Finish empties Food"));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(1));
                ExecuteEvents.Execute(screen.FinishButton.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                Assert.That(screen.IsOpen, Is.False);
                Assert.That(fixture.Run.Satiety, Is.EqualTo(5));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
            }
        }

        /// <summary>The shared pickup view opens with keyboard focus, previews a freed pocket and retains cancel-frame ownership.</summary>
        [UnityTest]
        public IEnumerator PickupViewFreezesQuickSelectionAndSupportsKeyboardPlacement()
        {
            using (var fixture = new Fixture(full: true, ground: true))
            {
                var screen = fixture.Presenter.InventoryScreen;
                Assert.That(screen.HandleKey(PcInputBindings.LeftPocket), Is.True);
                Assert.That(fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East)).Result.Status, Is.EqualTo(CommandSubmissionStatus.NoCommand));
                yield return null;
                Assert.That(screen.IsOpen, Is.True);
                Assert.That(screen.ChooseCell(InventoryContainer.LeftPocket), Is.True);
                string ground = fixture.Presenter.PickupDisplay.Option.Item.InstanceId;
                Button store = screen.Root.GetComponentsInChildren<Button>().Single(button => button.name == "Store");
                ExecuteEvents.Execute(store.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                Assert.That(fixture.Run.Inventory.GetPocketItem(InventoryContainer.LeftPocket).InstanceId, Is.EqualTo(ground));
                Assert.That(fixture.Run.InventoryRevision, Is.EqualTo(1));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(104));
                Assert.That(screen.IsOpen, Is.False);
            }
        }

        /// <summary>A synchronous keyboard Finish/pickup retains input ownership until the closing frame ends.</summary>
        [UnityTest]
        public IEnumerator KeyboardConfirmCannotLeakSpaceIntoGameplay([Values("Finish", "Leave", "Use now")] string action)
        {
            using (var fixture = new Fixture(satiety: 2, ground: action != "Finish"))
            {
                InventoryScreenPresenter screen = fixture.Presenter.InventoryScreen;
                if (action == "Finish") screen.TryOpen();
                else fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East)).GetAwaiter().GetResult();
                yield return null;
                Button button = action == "Finish" ? screen.FinishButton :
                    screen.Root.GetComponentsInChildren<Button>().Single(control => control.name == action);
                EventSystem.current.SetSelectedGameObject(button.gameObject);
                screen.Root.GetComponentInChildren<KeyboardMenuFocus>().HandleKey(KeyCode.Space);
                Assert.That(screen.IsOpen, Is.False);
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
                var source = new PcCommandSource(key => key == KeyCode.Space);
                Assert.That(source.TryTakeCommand(out PlayerCommand command), Is.True);
                Assert.That(fixture.Presenter.SubmitAsync(command).Result.Status, Is.EqualTo(CommandSubmissionStatus.Blocked));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(action == "Use now" ? 6 : 1));
                Assert.That(fixture.Run.Status, Is.EqualTo(RunStatus.Active));
                yield return null;
                Assert.That(fixture.Presenter.Coordinator.CanSubmit, Is.True);
            }
        }

        /// <summary>Ground UseNow gain/waste starts after the frozen quick effect and agrees with accepted resolver events.</summary>
        [TestCase(false, 2)]
        [TestCase(true, 4)]
        public void PickupCapPreviewIncludesTheFrozenQuickItem(bool desert, int cost)
        {
            using (var fixture = new Fixture(satiety: 198, ground: true))
            {
                if (desert)
                {
                    var destination = new GridPosition(1, 0);
                    BoardState board = fixture.Runtime.BoardState;
                    Assert.That(board.TryGetEntity(BoardLayer.Terrain, destination, out BoardEntityState floor), Is.True);
                    Assert.That(board.TryRemove(floor.Id), Is.True);
                    Assert.That(board.TryAdd(new BoardEntityState(floor.Id, new BoardEntityDefinition(BoardLayer.Terrain,
                        floor.Definition.Kind, "ordinary.floor.sand", floor.Definition.Traits), destination)), Is.True);
                }
                var screen = fixture.Presenter.InventoryScreen;
                Assert.That(screen.HandleKey(PcInputBindings.LeftPocket), Is.True);
                fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East)).GetAwaiter().GetResult();
                screen.Refresh();
                Assert.That(fixture.Presenter.PickupDisplay.ResourcesBeforeChoice.SatietyBeforeCost, Is.EqualTo(200));
                Assert.That(fixture.Presenter.PickupDisplay.ResourcesBeforeChoice.Cost, Is.EqualTo(cost));
                Assert.That(screen.Root.GetComponentsInChildren<Text>().Any(label => label.text == "1 turn / -" + cost + " Food"), Is.True);
                string resourcePreview = screen.Root.GetComponentsInChildren<Text>()
                    .Single(label => label.text.Contains("wasted 5")).text;
                Assert.That(resourcePreview, Does.Contain("Food +0 / wasted 5").And.Not.Contain("Satiety"));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(198));
                CommandSubmission submission = fixture.Presenter.PickupDisplay.ConfirmAsync(GroundPickupChoice.UseNow).Result;
                Assert.That(submission.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                QuickItemUsedEvent quick = submission.Result.Events.OfType<QuickItemUsedEvent>().Single();
                GroundPickupResolvedEvent ground = submission.Result.Events.OfType<GroundPickupResolvedEvent>().Single();
                Assert.That(quick.Applied, Is.EqualTo(2));
                Assert.That(quick.Wasted, Is.EqualTo(3));
                Assert.That(ground.Applied, Is.Zero);
                Assert.That(ground.Wasted, Is.EqualTo(5));
                Assert.That(submission.Result.Events.OfType<ActionCostAppliedEvent>().Single().CostAmount, Is.EqualTo(cost));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(200 - cost));
            }
        }

        /// <summary>A fixed 1x2 item can move onto its old lower cell; only its exact current anchor toggles selection.</summary>
        [Test]
        public void ElongatedItemCanMoveWithinItsPreviousFootprint()
        {
            var content = new InventoryContent(new ItemCatalog(new[]
            {
                new ItemDefinition("legacy.food", 1, 1, "food", "consumable", true, "eat"),
                new ItemDefinition("legacy.aid", 1, 1, "medicine", "consumable", true, "heal"),
                new ItemDefinition("long", 1, 2, "food", "consumable", true, "eat")
            }), new ConsumableEffectCatalog(new[]
            {
                new ConsumableEffectDefinition("eat", ConsumableResource.Satiety, 5),
                new ConsumableEffectDefinition("heal", ConsumableResource.Health, 5)
            }));
            using (var fixture = new Fixture(content: content))
            {
                fixture.Run.RestoreInventoryState(content, 0, new[]
                { new InventoryPlacement(new ItemInstanceState("elongated", "long"), InventoryContainer.MainGrid) });
                var screen = fixture.Presenter.InventoryScreen;
                screen.TryOpen();
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid), Is.True);
                Assert.That(screen.PreviewPlacement(InventoryContainer.MainGrid, 0, 1), Is.True);
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid, 0, 1), Is.True);
                InventoryState layout = fixture.Presenter.InventoryDisplay.Draft.Layout;
                Assert.That(layout.GetMainGridItem(0, 0), Is.Null);
                Assert.That(layout.GetMainGridItem(0, 1).InstanceId, Is.EqualTo("elongated"));
                Assert.That(layout.GetMainGridItem(0, 2).InstanceId, Is.EqualTo("elongated"));
                Assert.That(screen.SelectedInstanceId, Is.EqualTo("elongated"));
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid, 0, 1), Is.True);
                Assert.That(screen.SelectedInstanceId, Is.Null);
                Assert.That(fixture.Run.Inventory.GetMainGridItem(0, 0).InstanceId, Is.EqualTo("elongated"));
                Assert.That(fixture.Run.InventoryRevision, Is.Zero);
            }
        }

        /// <summary>A rejected edit cannot hide the independent starvation warning while Finish remains legal.</summary>
        [Test]
        public void InvalidEditKeepsFinishStarvationWarningVisible()
        {
            using (var fixture = new Fixture(full: true, satiety: 1))
            {
                var screen = fixture.Presenter.InventoryScreen;
                screen.TryOpen();
                screen.ChooseCell(InventoryContainer.MainGrid);
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid, 1, 0), Is.False);
                Text error = screen.Root.GetComponentsInChildren<Text>().Single(label => label.name == "Feedback");
                Text warning = screen.Root.GetComponentsInChildren<Text>().Single(label => label.name == "Starvation warning");
                Assert.That(error.text, Does.Contain("Invalid placement"));
                Assert.That(warning.text, Does.Contain("Finish empties Food"));
                Assert.That(error.isActiveAndEnabled && warning.isActiveAndEnabled, Is.True);
                Assert.That(screen.FinishButton.interactable, Is.True);
                Assert.That(screen.FeedbackText, Does.Contain("Invalid placement").And.Contain("Finish empties Food"));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(1));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.Zero);
            }
        }

        /// <summary>Hover or an invalid anchor cannot obscure the exact placement that the Store button will execute.</summary>
        [Test]
        public void PickupStoreTargetRemainsExplicitAfterInvalidClickAndHover()
        {
            using (var fixture = new Fixture(ground: true))
            {
                fixture.Run.RestoreInventoryState(fixture.Run.InventoryContent, 0, fixture.Run.Inventory.Placements.Concat(new[]
                { new InventoryPlacement(new ItemInstanceState("blocker", "legacy.food"), InventoryContainer.MainGrid, 1, 0) }));
                fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East)).GetAwaiter().GetResult();
                var screen = fixture.Presenter.InventoryScreen;
                screen.Refresh();
                string incoming = fixture.Presenter.PickupDisplay.Option.Item.InstanceId;
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid), Is.True);
                Assert.That(screen.PreviewPlacement(InventoryContainer.MainGrid, 2, 0), Is.True);
                Assert.That(screen.ChooseCell(InventoryContainer.MainGrid, 1, 0), Is.False);
                Text target = screen.Root.GetComponentsInChildren<Text>().Single(label => label.name == "Committed Store target");
                Button store = screen.Root.GetComponentsInChildren<Button>().Single(button => button.name == "Store");
                Assert.That(target.isActiveAndEnabled, Is.True);
                Assert.That(target.text, Is.EqualTo("STORE TARGET: A1"));
                Assert.That(store.GetComponentInChildren<Text>().text, Is.EqualTo("Store > A1"));
                Assert.That(store.interactable, Is.True);
                Assert.That(screen.FeedbackText, Does.Contain("Invalid placement"));
                ExecuteEvents.Execute(store.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                Assert.That(fixture.Run.Inventory.GetMainGridItem(0, 0).InstanceId, Is.EqualTo(incoming));
                Assert.That(fixture.Run.Inventory.GetMainGridItem(1, 0).InstanceId, Is.EqualTo("blocker"));
                Assert.That(fixture.Run.Inventory.GetMainGridItem(2, 0), Is.Null);
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
            }
        }

        /// <summary>The hotbar predicts the selected quick effect before the unchanged pre-effect cost.</summary>
        [Test]
        public void HotbarWarningAccountsForFoodMedicineAndNoSelection()
        {
            using (var fixture = new Fixture(satiety: 1))
            using (var hud = new ToolHudPresenter(fixture.Run, null, new Vector2(1280, 720)))
            {
                hud.BindInventory(fixture.Presenter.QuickDisplay, () => fixture.Presenter.InventoryScreen.TryOpen(), () => true);
                Text cost = hud.Root.GetComponentsInChildren<Text>().Single(label => label.name == "Next action cost");
                Assert.That(cost.text, Does.Contain("WARNING"));
                fixture.Presenter.QuickDisplay.TrySelect(InventoryLayoutEntry.LeftPocket);
                hud.Refresh();
                Assert.That(cost.text, Is.EqualTo("Next action: -1 Food"));
                fixture.Presenter.QuickDisplay.TrySelect(InventoryLayoutEntry.RightPocket);
                hud.Refresh();
                Assert.That(cost.text, Does.Contain("WARNING"));
                fixture.Presenter.QuickDisplay.ClearSelection();
                hud.Refresh();
                Assert.That(cost.text, Does.Contain("WARNING"));
                fixture.Presenter.QuickDisplay.TrySelect(InventoryLayoutEntry.LeftPocket);
                Assert.That(fixture.Presenter.SubmitAsync(new WaitCommand()).Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(5));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
            }
        }

        /// <summary>Pointer-selected hotbar controls never reinterpret walking Space as another pocket toggle or bag opening.</summary>
        [UnityTest]
        public IEnumerator HotbarPointerFocusCannotStealWalkingSpace([Values(false, true)] bool submitBeforeGameplay)
        {
            using (var fixture = new Fixture(satiety: 1))
            using (var hud = new ToolHudPresenter(fixture.Run, null, new Vector2(1280, 720)))
            {
                hud.BindInventory(fixture.Presenter.QuickDisplay, () => fixture.Presenter.InventoryScreen.TryOpen(),
                    () => fixture.Presenter.Coordinator.CanSubmit);
                Button left = hud.Root.GetComponentsInChildren<Button>().Single(button => button.name == "Left pocket");
                ClickHotbar(left);
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.Not.SameAs(left.gameObject));
                Assert.That(fixture.Presenter.QuickDisplay.Selection.Item.InstanceId, Is.EqualTo("food"));
                EventSystem.current.SetSelectedGameObject(left.gameObject);
                if (submitBeforeGameplay) ExecuteEvents.Execute(left.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                Assert.That(new PcCommandSource(key => key == KeyCode.Space).TryTakeCommand(out PlayerCommand command), Is.True);
                Assert.That(fixture.Presenter.SubmitAsync(command).Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                if (!submitBeforeGameplay) ExecuteEvents.Execute(left.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                Assert.That(fixture.Run.Satiety, Is.EqualTo(5));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
                Assert.That(fixture.Presenter.QuickDisplay.Selection, Is.Null);
                Assert.That(fixture.Presenter.InventoryScreen.IsOpen, Is.False);
            }
            using (var fixture = new Fixture())
            using (var hud = new ToolHudPresenter(fixture.Run, null, new Vector2(1280, 720)))
            {
                var screen = fixture.Presenter.InventoryScreen;
                hud.BindInventory(fixture.Presenter.QuickDisplay, () => screen.TryOpen(), () => fixture.Presenter.Coordinator.CanSubmit);
                Button bag = hud.Root.GetComponentsInChildren<Button>().Single(button => button.name == "Backpack B");
                ClickHotbar(bag);
                Assert.That(screen.IsOpen, Is.True);
                EventSystem.current.SetSelectedGameObject(screen.FinishButton.gameObject);
                screen.Root.GetComponentInChildren<KeyboardMenuFocus>().HandleKey(KeyCode.Space);
                Assert.That(screen.IsOpen, Is.False);
                yield return null;
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.Not.SameAs(bag.gameObject));
                EventSystem.current.SetSelectedGameObject(bag.gameObject);
                if (submitBeforeGameplay) ExecuteEvents.Execute(bag.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                Assert.That(new PcCommandSource(key => key == KeyCode.Space).TryTakeCommand(out PlayerCommand command), Is.True);
                Assert.That(fixture.Presenter.SubmitAsync(command).Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                if (!submitBeforeGameplay) ExecuteEvents.Execute(bag.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                Assert.That(screen.IsOpen, Is.False);
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(2));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(98));
            }
        }

        private static void ClickHotbar(Button button)
        {
            EventSystem.current.SetSelectedGameObject(null);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        /// <summary>Every pickup starts on Use now, independent of previous focus or the lifetime of the preceding board screen.</summary>
        [UnityTest]
        public IEnumerator PickupAlwaysStartsOnUseNow([Values("Store", "Leave", "A1")] string previousControl)
        {
            using (var fixture = new Fixture(ground: true))
            {
                var screen = fixture.Presenter.InventoryScreen;
                fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East)).GetAwaiter().GetResult();
                screen.Refresh();
                Button useNow = screen.Root.GetComponentsInChildren<Button>().Single(button => button.name == "Use now");
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(useNow.gameObject));
                screen.ChooseCell(InventoryContainer.MainGrid);
                Button previous = screen.Root.GetComponentsInChildren<Button>().Single(button => button.name == previousControl);
                EventSystem.current.SetSelectedGameObject(previous.gameObject);
                screen.Root.GetComponentInChildren<KeyboardMenuFocus>().RecoverFocus();
                screen.Refresh();
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(previous.gameObject), "An open pickup must not steal deliberate focus.");
                string before = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                Button cancel = screen.Root.GetComponentsInChildren<Button>().Single(button => button.name == "X  Cancel");
                ExecuteEvents.Execute(cancel.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                yield return null;
                fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East)).GetAwaiter().GetResult();
                screen.Refresh();
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(useNow.gameObject));
                Assert.That(fixture.Presenter.PickupDisplay.Placement, Is.Null, "No Store anchor is retained.");
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(before));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.Zero);
                screen.Root.GetComponentInChildren<KeyboardMenuFocus>().HandleKey(KeyCode.Space);
                Assert.That(fixture.Run.Satiety, Is.EqualTo(104));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
                Assert.That(screen.IsOpen, Is.False);
            }
            using (var nextBoard = new Fixture(ground: true))
            {
                nextBoard.Presenter.SubmitAsync(new MoveCommand(Direction.East)).GetAwaiter().GetResult();
                nextBoard.Presenter.InventoryScreen.Refresh();
                Button useNow = nextBoard.Presenter.InventoryScreen.Root.GetComponentsInChildren<Button>().Single(button => button.name == "Use now");
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(useNow.gameObject));
                Assert.That(nextBoard.Presenter.Coordinator.ResolutionCount, Is.Zero);
            }
        }

        /// <summary>Animated Store may disable navigation during replay; re-enabling it cannot reenter default-focus initialization.</summary>
        [UnityTest]
        public IEnumerator AnimatedStoreCannotReenterTheNextPickupFocus()
        {
            using (var fixture = new Fixture(ground: true, secondGround: true))
            {
                fixture.Presenter.AnimationsEnabled = true;
                var screen = fixture.Presenter.InventoryScreen;
                fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East)).GetAwaiter().GetResult();
                screen.Refresh();
                screen.ChooseCell(InventoryContainer.MainGrid);
                Button store = screen.Root.GetComponentsInChildren<Button>().Single(button => button.name == "Store");
                KeyboardMenuFocus focus = screen.Root.GetComponentInChildren<KeyboardMenuFocus>();
                EventSystem.current.SetSelectedGameObject(store.gameObject);
                focus.HandleKey(KeyCode.Space);
                Assert.That(fixture.Presenter.PickupDisplay.IsOpen, Is.True, "Animated replay must still be pending.");
                screen.Refresh();
                Assert.That(focus.enabled, Is.False);
                float deadline = Time.realtimeSinceStartup + 10;
                while (fixture.Presenter.PickupDisplay.IsOpen)
                {
                    Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Store replay did not complete.");
                    yield return null;
                }
                yield return null;
                string before = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                Assert.That(fixture.Presenter.SubmitAsync(new MoveCommand(Direction.West)).Result.Status, Is.EqualTo(CommandSubmissionStatus.NoCommand));
                screen.Refresh();
                Button useNow = screen.Root.GetComponentsInChildren<Button>().Single(button => button.name == "Use now");
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(useNow.gameObject));
                Assert.That(fixture.Presenter.PickupDisplay.Placement, Is.Null);
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(before));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
                focus.HandleKey(KeyCode.Space);
                while (fixture.Presenter.PickupDisplay.IsOpen)
                {
                    Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), "Use replay did not complete.");
                    yield return null;
                }
                Assert.That(fixture.Run.Satiety, Is.EqualTo(103));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(2));
            }
        }

        /// <summary>An unavailable Use action falls back to a neutral cell instead of silently choosing another command.</summary>
        [Test]
        public void UnavailableUseKeepsNeutralPickupFocus()
        {
            using (var fixture = new Fixture(ground: true))
            {
                var primary = new MoveCommand(Direction.East);
                GroundPickupOption option = fixture.Runtime.GroundPickups.GetOption(fixture.Runtime.BoardState,
                    fixture.Run, fixture.Runtime.PlayerId, primary);
                fixture.Run.RestoreInventoryState(fixture.Run.InventoryContent, 0, fixture.Run.Inventory.Placements.Concat(new[]
                { new InventoryPlacement(new ItemInstanceState(option.Item.InstanceId, option.Item.DefinitionId), InventoryContainer.MainGrid) }));
                fixture.Presenter.SubmitAsync(primary).GetAwaiter().GetResult();
                var screen = fixture.Presenter.InventoryScreen;
                screen.Refresh();
                Assert.That(fixture.Presenter.PickupDisplay.Option.UseAvailable, Is.False);
                Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("A1"));
                string before = PersistenceJsonSerializer.SerializeRun(fixture.Run);
                screen.Root.GetComponentInChildren<KeyboardMenuFocus>().HandleKey(KeyCode.Space);
                Assert.That(screen.IsOpen, Is.True);
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.Zero);
                Assert.That(PersistenceJsonSerializer.SerializeRun(fixture.Run), Is.EqualTo(before));
                Assert.That(fixture.Presenter.PickupDisplay.Placement, Is.Null);
            }
        }

        /// <summary>A blocked pickup waits to initialize its default focus until it regains exclusive input ownership.</summary>
        [Test]
        public void BlockedPickupDoesNotStealExternalModalFocus()
        {
            using (var fixture = new Fixture(ground: true))
            {
                fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East)).GetAwaiter().GetResult();
                var external = new GameObject("External modal action", typeof(RectTransform), typeof(Button));
                fixture.Objects.Add(external);
                EventSystem.current.SetSelectedGameObject(external);
                fixture.Presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Modal, true);
                fixture.Presenter.InventoryScreen.Refresh();
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(external));
                Assert.That(fixture.Presenter.PickupDisplay.CanConfirm, Is.False);
                fixture.Presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Modal, false);
                fixture.Presenter.InventoryScreen.Refresh();
                Assert.That(EventSystem.current.currentSelectedGameObject.name, Is.EqualTo("Use now"));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.Zero);
                Assert.That(fixture.Run.Satiety, Is.EqualTo(100));
            }
        }

        /// <summary>Confirming Leave never makes Leave the default for a later pickup of the same ground identity.</summary>
        [UnityTest]
        public IEnumerator ConfirmedLeaveDoesNotBecomeTheNextPickupDefault()
        {
            using (var fixture = new Fixture(ground: true))
            {
                var screen = fixture.Presenter.InventoryScreen;
                fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East)).GetAwaiter().GetResult();
                screen.Refresh();
                string ground = fixture.Presenter.PickupDisplay.Option.Item.InstanceId;
                Button leave = screen.Root.GetComponentsInChildren<Button>().Single(button => button.name == "Leave");
                EventSystem.current.SetSelectedGameObject(leave.gameObject);
                screen.Root.GetComponentInChildren<KeyboardMenuFocus>().HandleKey(KeyCode.Space);
                Assert.That(fixture.Run.Satiety, Is.EqualTo(99));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(1));
                yield return null;
                Assert.That(fixture.Presenter.SubmitAsync(new MoveCommand(Direction.West)).Result.Status, Is.EqualTo(CommandSubmissionStatus.Presented));
                yield return null;
                fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East)).GetAwaiter().GetResult();
                screen.Refresh();
                Button useNow = screen.Root.GetComponentsInChildren<Button>().Single(button => button.name == "Use now");
                Assert.That(EventSystem.current.currentSelectedGameObject, Is.SameAs(useNow.gameObject));
                Assert.That(fixture.Presenter.PickupDisplay.Option.Item.InstanceId, Is.EqualTo(ground));
                Assert.That(fixture.Run.Satiety, Is.EqualTo(98));
                screen.Root.GetComponentInChildren<KeyboardMenuFocus>().HandleKey(KeyCode.Space);
                Assert.That(fixture.Run.Satiety, Is.EqualTo(102));
                Assert.That(fixture.Presenter.Coordinator.ResolutionCount, Is.EqualTo(3));
            }
        }

        /// <summary>Real sprites, footprint, errors, two actions and pickup controls fit PC/narrow canvases and render nonblank pixels.</summary>
        [TestCase(1280, 720, "empty")]
        [TestCase(1280, 720, "full")]
        [TestCase(1280, 720, "invalid")]
        [TestCase(1280, 720, "two-actions")]
        [TestCase(1280, 720, "pickup")]
        [TestCase(640, 480, "full")]
        [TestCase(320, 640, "full")]
        [TestCase(320, 640, "pickup-target")]
        [TestCase(320, 640, "starvation-error")]
        [Category("InventoryUiGraphics")]
        public void InventoryStatesRenderRealGeometryAndReadableText(int width, int height, string state)
        {
            Assert.That(SystemInfo.graphicsDeviceType, Is.Not.EqualTo(UnityEngine.Rendering.GraphicsDeviceType.Null));
            bool pickup = state == "pickup" || state == "pickup-target";
            using (var fixture = new Fixture(full: state == "full" || state == "invalid" || state == "starvation-error",
                ground: pickup, satiety: state == "starvation-error" ? 1 : 100))
            {
                var screen = fixture.Presenter.InventoryScreen;
                if (state == "empty") fixture.Run.RestoreInventoryState(fixture.Run.InventoryContent, 0, Array.Empty<InventoryPlacement>());
                if (state == "pickup-target") screen.HandleKey(PcInputBindings.LeftPocket);
                if (pickup) fixture.Presenter.SubmitAsync(new MoveCommand(Direction.East)).GetAwaiter().GetResult();
                else screen.TryOpen();
                screen.Refresh();
                if (state == "pickup-target") screen.ChooseCell(InventoryContainer.LeftPocket);
                if (state == "invalid" || state == "starvation-error")
                {
                    screen.ChooseCell(InventoryContainer.MainGrid);
                    screen.PreviewPlacement(InventoryContainer.MainGrid, 1, 0);
                    screen.ChooseCell(InventoryContainer.MainGrid, 1, 0);
                }
                if (state == "two-actions")
                {
                    screen.ChooseCell(InventoryContainer.LeftPocket); screen.StageUse();
                    screen.ChooseCell(InventoryContainer.RightPocket); screen.RequestDiscard(); screen.ConfirmDiscard(true);
                }
                var cameraOwner = new GameObject("Inventory evidence camera"); fixture.Objects.Add(cameraOwner);
                Camera camera = cameraOwner.AddComponent<Camera>(); camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
                var target = new RenderTexture(width, height, 24);
                var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
                RenderTexture previous = RenderTexture.active;
                try
                {
                    camera.targetTexture = target;
                    Canvas canvas = screen.Root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera; canvas.planeDistance = 1;
                    screen.Resize(new Vector2(width, height)); screen.Refresh(); Canvas.ForceUpdateCanvases();
                    camera.Render();
                    foreach (Text text in screen.Root.GetComponentsInChildren<Text>())
                    {
                        Assert.That(text.rectTransform.rect.width, Is.GreaterThan(0), text.name);
                        if (!string.IsNullOrEmpty(text.text) && !text.canvasRenderer.cull)
                            Assert.That(text.cachedTextGenerator.characterCountVisible, Is.GreaterThan(0), text.name + ": " + text.text);
                        TextGenerationSettings settings = text.GetGenerationSettings(text.rectTransform.rect.size);
                        foreach (string word in text.text.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                            Assert.That(text.cachedTextGeneratorForLayout.GetPreferredWidth(word, settings) / text.pixelsPerUnit,
                                Is.LessThanOrEqualTo(text.rectTransform.rect.width + 1), text.name + ": " + word);
                    }
                    RectTransform panel = (RectTransform)screen.Root.transform.Find("Inventory modal");
                    var corners = new Vector3[4]; panel.GetWorldCorners(corners);
                    foreach (Vector3 corner in corners)
                    {
                        Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);
                        Assert.That(point.x, Is.InRange(-1, width + 1)); Assert.That(point.y, Is.InRange(-1, height + 1));
                    }
                    if (state == "full" || state == "invalid" || state == "pickup")
                        Assert.That(screen.Root.GetComponentsInChildren<Image>().Any(image => image.sprite != null), Is.True, "Existing item art must render.");
                    camera.Render(); RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0); pixels.Apply();
                    int bright = pixels.GetPixels32().Count(color => color.r > 180 && color.g > 180 && color.b > 180);
                    Assert.That(bright, Is.GreaterThan(300), "Nonblank actual UI glyph pixels");
                    string imagePath = Path.Combine(Path.GetTempPath(), "HB-M107a-" + state + "-" + width + "x" + height + ".png");
                    File.WriteAllBytes(imagePath, pixels.EncodeToPNG()); TestContext.WriteLine(imagePath);
                }
                finally
                {
                    camera.targetTexture = null; RenderTexture.active = previous; Object.DestroyImmediate(pixels); Object.DestroyImmediate(target);
                }
            }
        }

        /// <summary>The bottom row exposes exact pocket selection without color and keeps its four-slot order and resources intact.</summary>
        [Test]
        [Category("InventoryUiGraphics")]
        public void QuickHotbarRendersSelectionAndOnePreselectedCost()
        {
            using (var fixture = new Fixture())
            using (var hud = new ToolHudPresenter(fixture.Run, null, new Vector2(1280, 720)))
            {
                hud.BindInventory(fixture.Presenter.QuickDisplay, () => fixture.Presenter.InventoryScreen.TryOpen(),
                    () => fixture.Presenter.Coordinator.CanSubmit);
                Button left = hud.Root.GetComponentsInChildren<Button>().Single(button => button.name == "Left pocket");
                ClickHotbar(left);
                hud.Refresh();
                Assert.That(hud.GetPocketText(0), Is.EqualTo("> Raspberries"));
                Assert.That(hud.GetPocketText(1), Is.EqualTo("Medicine"));
                Assert.That(fixture.Run.InventoryRevision, Is.Zero);
                var ordered = new[] { "Left pocket", "Generic tool slot 1", "Generic tool slot 2", "Right pocket" }
                    .Select(name => ((RectTransform)hud.Root.transform.Find(name)).anchoredPosition.x).ToArray();
                Assert.That(ordered, Is.Ordered.Ascending);
                var cameraOwner = new GameObject("Quick hotbar evidence camera"); fixture.Objects.Add(cameraOwner);
                Camera camera = cameraOwner.AddComponent<Camera>(); camera.enabled = false;
                var target = new RenderTexture(1280, 720, 24); var pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                RenderTexture previous = RenderTexture.active;
                try
                {
                    camera.targetTexture = target;
                    Canvas canvas = hud.Root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera; canvas.planeDistance = 1; Canvas.ForceUpdateCanvases(); camera.Render();
                    RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); pixels.Apply();
                    Assert.That(pixels.GetPixels32().Count(color => color.r > 180 && color.g > 180 && color.b > 180), Is.GreaterThan(100));
                    File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "HB-M107a-quick-hotbar-1280x720.png"), pixels.EncodeToPNG());
                }
                finally { camera.targetTexture = null; RenderTexture.active = previous; Object.DestroyImmediate(pixels); Object.DestroyImmediate(target); }
            }
        }

        private sealed class Fixture : IDisposable
        {
            internal RunState Run;
            internal BoardRuntime Runtime;
            internal BoardEventPresenter Presenter;
            internal readonly List<GameObject> Objects = new List<GameObject>();
            internal Fixture(bool full = false, int satiety = 100, bool ground = false, InventoryContent content = null, bool secondGround = false)
            {
                if (EventSystem.current == null)
                    Objects.Add(new GameObject("Inventory input test events", typeof(EventSystem), typeof(StandaloneInputModule)));
                Run = new RunState("bag-screen", 107, new RunStateConfiguration(95, satiety, 0, "start", inventoryContent: content ?? GroundPickupContent.Load()));
                var placements = new List<InventoryPlacement>
                {
                    new InventoryPlacement(new ItemInstanceState("food", "legacy.food"), InventoryContainer.LeftPocket),
                    new InventoryPlacement(new ItemInstanceState("medicine", "legacy.aid"), InventoryContainer.RightPocket)
                };
                if (full)
                    for (int column = 0; column < 3; column++)
                        for (int row = 0; row < 3; row++) placements.Add(new InventoryPlacement(new ItemInstanceState("food." + column + "." + row,
                            "legacy.food"), InventoryContainer.MainGrid, column, row));
                Run.RestoreInventoryState(Run.InventoryContent, 0, placements);
                var layout = new List<LegacyBoardView>();
                foreach (var cell in new[] { (LegacyBoardContentKind.Floor, 0, 0), (LegacyBoardContentKind.Floor, 1, 0),
                    (LegacyBoardContentKind.Floor, 2, 0), (LegacyBoardContentKind.Player, 0, 0), (LegacyBoardContentKind.Exit, 2, 0) })
                    Add(layout, cell.Item1, cell.Item2, cell.Item3);
                if (ground) Add(layout, LegacyBoardContentKind.Food, 1, 0);
                if (secondGround) Add(layout, LegacyBoardContentKind.Food, 0, 0);
                Runtime = LegacyBoardRuntimeComposer.Compose(new BoardRequest(Run.RunId, Run.RunSeed, Run.WorldNodeId, Run.CurrentDay,
                    Run.GetBoardSeed(), "forest", "temperate", 1), Run, new GridBounds(0, 0, 2, 0), layout);
                var sink = new TestSink();
                Presenter = new BoardEventPresenter(Runtime, sink, sink, sink, diagnostic => Assert.Fail(diagnostic.Error.ToString()),
                    itemSprite: ExistingSprite) { AnimationsEnabled = false };
                Presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Setup, false);
            }
            private static Sprite ExistingSprite(string definitionId)
            {
#if UNITY_EDITOR
                if (definitionId == "legacy.food") return AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Tiles/Raspberries.prefab")
                    .GetComponentInChildren<SpriteRenderer>().sprite;
#endif
                return null;
            }
            private void Add(List<LegacyBoardView> layout, LegacyBoardContentKind kind, int column, int row)
            {
                var view = new GameObject(kind.ToString()); view.transform.position = new Vector3(column, row, 0); Objects.Add(view);
                layout.Add(new LegacyBoardView(view, kind, new GridPosition(column, row)));
            }
            public void Dispose()
            {
                Presenter.Dispose(); Runtime.Dispose();
                foreach (GameObject view in Objects) if (view != null) Object.DestroyImmediate(view);
            }
        }

        private sealed class TestSink : IRunHud, ITurnFeedback, IBoardOutcomeSink
        {
            public void Refresh(int health, int satiety) { }
            public void ShowRejection(CommandRejectionCode reason) { }
            public void ShowEvent(GameEvent gameEvent) { }
            public bool TryNotify(BoardRequest request, GameEvent outcome) => true;
        }
    }
}