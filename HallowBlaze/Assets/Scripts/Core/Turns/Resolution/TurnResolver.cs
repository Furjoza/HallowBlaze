using System;
using System.Collections.Generic;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;

namespace HallowBlaze.Core.Turns.Resolution
{
    /// <summary>
    /// Resolves one player command against authoritative board and run state.
    /// Rejected commands leave both states unchanged.
    /// </summary>
    public sealed partial class TurnResolver : IPlayerPhaseResolver
    {
        private readonly bool snowFloor;
        private readonly ActionNoiseProfile noiseProfile;
        private readonly InteractionQuery interactions;
        private readonly ToolUseQuery tools;
        private readonly ToolPickupQuery pickups;

        /// <summary>Creates a resolver with an optional immutable noise profile; null preserves silent action behavior.</summary>
        /// <param name="noiseProfile">Action emission budgets, or null for no emission. Rejections never emit noise.</param>
        /// <param name="interactions">Shared read-only action catalog; null uses the default interaction hooks.</param>
        /// <param name="tools">Shared tool dispatch, previews and central action-cost policy; null leaves tool effects unregistered.</param>
        /// <param name="pickups">Shared conscious equipment transfer query; null creates the same default rules.</param>
        /// <param name="snowFloor">Whether ordinary floor on this board is covered by snow. Explicit floor types retain their own behavior.</param>
        public TurnResolver(ActionNoiseProfile noiseProfile = null, InteractionQuery interactions = null, ToolUseQuery tools = null,
            ToolPickupQuery pickups = null, bool snowFloor = false)
        {
            this.snowFloor = snowFloor;
            this.noiseProfile = noiseProfile;
            this.interactions = interactions ?? new InteractionQuery();
            this.tools = tools ?? new ToolUseQuery();
            this.pickups = pickups ?? new ToolPickupQuery();
            groundPickups = new GroundPickupQuery(this.interactions, this.tools);
        }

        /// <summary>Validates and resolves one player command.</summary>
        /// <param name="boardState">The authoritative mutable board state.</param>
        /// <param name="runState">The authoritative mutable run state.</param>
        /// <param name="playerId">The board-local player identifier.</param>
        /// <param name="command">The command to resolve.</param>
        /// <returns>An accepted result with ordered events, or a cost-free rejected result.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="boardState" /> or <paramref name="runState" /> is null.</exception>
        public TurnResult Resolve(
            BoardState boardState,
            RunState runState,
            EntityId playerId,
            PlayerCommand command)
        {
            if (boardState == null)
                throw new ArgumentNullException(nameof(boardState));
            if (runState == null)
                throw new ArgumentNullException(nameof(runState));
            if (command == null)
                return new RejectedTurnResult(CommandRejectionCode.InvalidCommand);
            if (runState.Status != RunStatus.Active || runState.Health <= 0 || runState.Satiety <= 0)
                return new RejectedTurnResult(CommandRejectionCode.InvalidState);
            if (!boardState.TryGetEntity(playerId, out BoardEntityState player) ||
                player.Definition.Layer != BoardLayer.Actor ||
                !player.Definition.Kind.Equals(EntityKind.Player))
            {
                return new RejectedTurnResult(CommandRejectionCode.InvalidState);
            }

            int selectedCost = tools.ActionCosts.GetCost(runState);
            int satietyAtStart = runState.Satiety;
            QuickUsePlan quick = null;
            if (command is QuickPocketCommand quickCommand)
            {
                CommandRejectionCode rejection = ValidateQuick(boardState, runState, player, quickCommand, out quick);
                if (rejection != CommandRejectionCode.None) return new RejectedTurnResult(rejection);
                command = quickCommand.Primary;
            }
            TurnResult result;
            switch (command)
            {
                case MoveCommand moveCommand:
                    if (groundPickups.GetOption(boardState, runState, playerId, command) != null)
                        return new RejectedTurnResult(CommandRejectionCode.PickupRequired);
                    result = ResolveMove(boardState, runState, player, moveCommand, selectedCost, satietyAtStart, quick: quick);
                    break;
                case WaitCommand _:
                    result = ResolveWait(boardState, runState, playerId, selectedCost, satietyAtStart, quick);
                    break;
                case InteractCommand interactCommand:
                    if (groundPickups.GetOption(boardState, runState, playerId, command) != null)
                        return new RejectedTurnResult(CommandRejectionCode.PickupRequired);
                    result = ResolveInteract(boardState, runState, player, interactCommand, selectedCost, satietyAtStart, quick);
                    break;
                case UseToolCommand toolCommand:
                    if (groundPickups.GetOption(boardState, runState, playerId, command) != null)
                        return new RejectedTurnResult(CommandRejectionCode.PickupRequired);
                    result = ResolveUseTool(boardState, runState, player, toolCommand, selectedCost, satietyAtStart, quick);
                    break;
                case PickupToolCommand pickupCommand:
                    result = ResolvePickupTool(boardState, runState, player, pickupCommand, selectedCost, satietyAtStart, quick);
                    break;
                case ManageInventoryCommand inventoryCommand:
                    result = ResolveManageInventory(boardState, runState, player, inventoryCommand, selectedCost, satietyAtStart);
                    break;
                case GroundPickupCommand groundCommand:
                    result = ResolveGroundPickup(boardState, runState, player, groundCommand, selectedCost, satietyAtStart, quick);
                    break;
                default:
                    return new RejectedTurnResult(CommandRejectionCode.InvalidCommand);
            }
            bool emitsStep = command is MoveCommand || command is GroundPickupCommand composite &&
                composite.Primary is MoveCommand && !composite.Landing.HasValue;
            if (!result.Accepted || !emitsStep || (noiseProfile?.MovementStrength ?? 0) == 0)
                return result;
            boardState.TryGetEntity(playerId, out BoardEntityState currentPlayer);
            boardState.TryGetEntity(BoardLayer.Terrain, currentPlayer.Position, out BoardEntityState enteredTerrain);
            BoardNoise noise = EmitFootstep(boardState, playerId, enteredTerrain);
            var events = new List<GameEvent>(result.Events);
            int terminalIndex = events.FindIndex(gameEvent => gameEvent is ExitReachedEvent ||
                gameEvent is PlayerStarvedEvent || gameEvent is PlayerDiedEvent);
            events.Insert(terminalIndex < 0 ? events.Count : terminalIndex, new NoiseEvent(noise));
            return new AcceptedTurnResult(events);
        }

        private BoardNoise EmitFootstep(BoardState board, EntityId playerId, BoardEntityState terrain)
        {
            int strength = noiseProfile.MovementStrength;
            string contentId = terrain.Definition.ContentId;
            if (strength < int.MaxValue && (contentId == "ordinary.floor.snow" || snowFloor && contentId == "legacy.floor"))
                strength++;
            return board.EmitNoise(playerId, terrain.Position, strength, noiseProfile.MovementLifetimeTurns);
        }

        private TurnResult ResolveMove(
            BoardState boardState,
            RunState runState,
            BoardEntityState player,
            MoveCommand command, int selectedCost, int satietyAtStart, GroundPickupCommand pickup = null,
            GroundTransferPlan pickupPlan = null, QuickUsePlan quick = null)
        {
            GridPosition destination;
            try
            {
                destination = player.Position.Move(command.Direction);
            }
            catch (OverflowException)
            {
                return new RejectedTurnResult(CommandRejectionCode.OutOfBounds);
            }

            if (!boardState.Bounds.Contains(destination))
                return new RejectedTurnResult(CommandRejectionCode.OutOfBounds);
            if (!boardState.TryGetEntity(BoardLayer.Terrain, destination, out BoardEntityState terrain) ||
                !terrain.Definition.Traits.IsWalkable)
            {
                return new RejectedTurnResult(CommandRejectionCode.Blocked);
            }
            if (boardState.TryGetEntity(BoardLayer.Obstacle, destination, out BoardEntityState obstacle) &&
                !obstacle.Definition.Traits.IsWalkable)
            {
                return new RejectedTurnResult(CommandRejectionCode.Blocked);
            }
            if (boardState.TryGetEntity(BoardLayer.Actor, destination, out _))
                return new RejectedTurnResult(CommandRejectionCode.Blocked);

            int movementCost = ActionCostPolicy.GetMovementCost(selectedCost, terrain);
            var events = new List<GameEvent>();
            ApplyQuick(boardState, runState, player.Id, quick, events);
            if (!boardState.TryMove(player.Id, destination))
                throw new InvalidOperationException("Prevalidated synchronous movement changed during commit.");
            events.Add(new EntityMovedEvent(player.Id, player.Position, destination));
            PlateGateEventRecorder.Append(boardState, events);
            if (pickupPlan?.Landing != null && (noiseProfile?.MovementStrength ?? 0) > 0)
                events.Add(new NoiseEvent(EmitFootstep(boardState, player.Id, terrain)));
            if (pickup != null) ApplyPickup(boardState, runState, player.Id, pickup, pickupPlan, events, quick != null);
            ApplyCost(runState, player.Id, events, movementCost, satietyAtStart);
            if (runState.Satiety == 0)
            {
                events.Add(new PlayerStarvedEvent(player.Id));
                return new AcceptedTurnResult(events);
            }
            if (terrain.Definition.Traits.IsExit)
                events.Add(new ExitReachedEvent(player.Id, terrain.Id));
            return new AcceptedTurnResult(events);
        }

        private TurnResult ResolveWait(BoardState boardState, RunState runState, EntityId playerId, int selectedCost, int satietyAtStart, QuickUsePlan quick = null)
        {
            var events = new List<GameEvent>();
            ApplyQuick(boardState, runState, playerId, quick, events);
            events.Add(new EntityWaitedEvent(playerId));
            ApplyCost(runState, playerId, events, selectedCost, satietyAtStart);
            if (runState.Satiety == 0)
                events.Add(new PlayerStarvedEvent(playerId));
            return new AcceptedTurnResult(events);
        }

        private TurnResult ResolveInteract(
            BoardState boardState,
            RunState runState,
            BoardEntityState player,
            InteractCommand command, int selectedCost, int satietyAtStart, QuickUsePlan quick = null)
        {
            InteractionAvailability availability = interactions.Validate(boardState, runState, player.Id, command,
                out BoardEntityState target, out IInteractionAction action);
            if (availability != InteractionAvailability.Available)
            {
                CommandRejectionCode reason = availability == InteractionAvailability.InvalidTarget ||
                    availability == InteractionAvailability.OutOfRange ? CommandRejectionCode.InvalidTarget :
                    availability == InteractionAvailability.InvalidState ? CommandRejectionCode.InvalidState :
                    availability == InteractionAvailability.Blocked ? CommandRejectionCode.Blocked :
                    CommandRejectionCode.NoInteractionAvailable;
                return new RejectedTurnResult(reason);
            }

            int interactionCost = ActionCostPolicy.GetInteractionCost(selectedCost, boardState, action.Id, target.Position);
            var events = new List<GameEvent>();
            ApplyQuick(boardState, runState, player.Id, quick, events);
            events.Add(new InteractionPerformedEvent(player.Id, target.Id));
            action.Apply(boardState, runState, player, target, events);
            PlateGateEventRecorder.Append(boardState, events);
            ApplyCost(runState, player.Id, events, interactionCost, satietyAtStart);
            var consequences = action as IInteractionConsequences;
            int strength = consequences?.NoiseStrength ?? noiseProfile?.InteractionStrength ?? 0;
            if (strength > 0)
            {
                boardState.TryGetEntity(player.Id, out BoardEntityState currentPlayer);
                events.Add(new NoiseEvent(boardState.EmitNoise(player.Id, currentPlayer.Position, strength,
                    consequences?.NoiseLifetimeTurns ?? noiseProfile.LifetimeTurns)));
            }
            if (runState.Satiety == 0)
                events.Add(new PlayerStarvedEvent(player.Id));
            return new AcceptedTurnResult(events);
        }

        private TurnResult ResolveUseTool(BoardState boardState, RunState runState, BoardEntityState player, UseToolCommand command,
            int selectedCost, int satietyAtStart, QuickUsePlan quick = null)
        {
            CommandRejectionCode rejection = tools.Validate(boardState, runState, player.Id, command,
                out BoardEntityState target, out ToolAction action);
            if (rejection != CommandRejectionCode.None) return new RejectedTurnResult(rejection);
            var events = new List<GameEvent>();
            ApplyQuick(boardState, runState, player.Id, quick, events);
            events.Add(new ToolUsedEvent(player.Id, command, action.DefinitionId));
            action.Behavior.Apply(boardState, runState, player, target, events);
            PlateGateEventRecorder.Append(boardState, events);
            if (action.ChargeCost > 0)
            {
                if (!runState.TrySpendToolCharge(command.SlotIndex, command.InstanceId))
                    throw new InvalidOperationException("Validated tool charges changed during a synchronous effect.");
                events.Add(new ToolChargeSpentEvent(player.Id, command));
            }
            ApplyCost(runState, player.Id, events, selectedCost, satietyAtStart);
            if (action.NoiseStrength > 0)
                events.Add(new NoiseEvent(boardState.EmitNoise(player.Id, player.Position,
                    action.NoiseStrength, action.NoiseLifetimeTurns), action.ObservedNoiseFactId));
            if (runState.Satiety == 0) events.Add(new PlayerStarvedEvent(player.Id));
            return new AcceptedTurnResult(events);
        }

        private TurnResult ResolvePickupTool(BoardState board, RunState run, BoardEntityState player, PickupToolCommand command,
            int selectedCost, int satietyAtStart, QuickUsePlan quick = null)
        {
            CommandRejectionCode rejection = pickups.Validate(board, run, player.Id, command, out GroundToolState ground);
            if (rejection != CommandRejectionCode.None) return new RejectedTurnResult(rejection);
            var events = new List<GameEvent>();
            ApplyQuick(board, run, player.Id, quick, events);
            ToolInstanceState old = run.ToolSlots[command.SlotIndex].Instance;
            GroundToolState displaced = old == null ? null : new GroundToolState(ground.EntityId, old.InstanceId, old.DefinitionId, old.Charges);
            bool transferred = old == null ? board.TryRemove(ground.EntityId) : board.TryExchangeGroundTool(ground, displaced);
            if (!transferred) throw new InvalidOperationException("Validated ground tool changed during synchronous transfer.");
            var incoming = new ToolInstanceState(ground.InstanceId, ground.DefinitionId, ground.Charges);
            if (old == null) run.EquipTool(command.SlotIndex, incoming);
            else run.ReplaceTool(command.SlotIndex, incoming);
            if (ground.SourceId != null) run.MarkToolSourceTaken(ground.SourceId);
            events.Add(new ToolPickedUpEvent(player.Id, command, displaced));
            if (old == null) events.Add(new ItemCollectedEvent(player.Id, ground.EntityId));
            ApplyCost(run, player.Id, events, selectedCost, satietyAtStart);
            if (noiseProfile != null && noiseProfile.InteractionStrength > 0)
                events.Add(new NoiseEvent(board.EmitNoise(player.Id, player.Position, noiseProfile.InteractionStrength, noiseProfile.LifetimeTurns)));
            if (run.Satiety == 0) events.Add(new PlayerStarvedEvent(player.Id));
            return new AcceptedTurnResult(events);
        }

        private static void ApplyCost(
            RunState runState,
            EntityId playerId,
            ICollection<GameEvent> events, int selectedCost, int satietyAtStart)
        {
            runState.ConsumeSatiety(selectedCost);
            events.Add(new ActionCostAppliedEvent(playerId, selectedCost, satietyAtStart));
        }
    }
}
