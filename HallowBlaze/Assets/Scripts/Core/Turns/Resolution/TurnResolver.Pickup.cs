using System.Collections.Generic;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;

namespace HallowBlaze.Core.Turns.Resolution
{
    public sealed partial class TurnResolver
    {
        private readonly GroundPickupQuery groundPickups;

        private sealed class GroundTransferPlan
        {
            internal GroundItemState Source;
            internal ConsumableEffectDefinition Effect;
            internal StoneLandingOption Landing;
            internal List<InventoryPlacement> Placements;
            internal int Transferred;
            internal int Remaining;
        }

        private TurnResult ResolveGroundPickup(BoardState board, RunState run, BoardEntityState player,
            GroundPickupCommand command, int cost, int satietyAtStart, QuickUsePlan quick = null)
        {
            GroundPickupOption option = groundPickups.GetOption(board, run, player.Id, command.Primary);
            if (option == null || command.ExpectedRevision != run.InventoryRevision || command.ExpectedPickupRevision != board.PickupRevision ||
                board.PickupRevision == int.MaxValue || !command.PlayerPosition.Equals(player.Position) ||
                !command.EntityId.Equals(option.Item.EntityId) || command.InstanceId != option.Item.InstanceId ||
                command.DefinitionId != option.Item.DefinitionId || !command.ItemPosition.Equals(option.Position) ||
                command.ExpectedQuantity != option.Item.Quantity)
                return new RejectedTurnResult(CommandRejectionCode.StalePickup);
            var plan = new GroundTransferPlan { Source = option.Item, Remaining = option.Item.Quantity };
            if (command.Choice != GroundPickupChoice.Leave && run.Inventory.TryGetPlacement(command.InstanceId, out _))
                return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
            if (command.Choice != GroundPickupChoice.Leave)
            {
                if (!run.InventoryContent.Items.TryGetDefinition(command.DefinitionId, out ItemDefinition definition) ||
                    command.ExpectedQuantity > definition.MaximumQuantity ||
                    !run.InventoryContent.Effects.TryGetDefinition(definition.EffectId, out plan.Effect) ||
                    plan.Effect.IsStoneThrow != (definition.Id == StoneItemContent.DefinitionId))
                    return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
            }
            if (command.Choice == GroundPickupChoice.Store)
            {
                InventoryLayoutEntry entry = command.Placement;
                if (entry == null || run.InventoryRevision == int.MaxValue || command.Landing.HasValue)
                    return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
                InventoryContainer container;
                switch (entry.ContainerId)
                {
                    case InventoryLayoutEntry.MainGrid: container = InventoryContainer.MainGrid; break;
                    case InventoryLayoutEntry.LeftPocket: container = InventoryContainer.LeftPocket; break;
                    case InventoryLayoutEntry.RightPocket: container = InventoryContainer.RightPocket; break;
                    default: return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
                }
                var proposed = new List<InventoryPlacement>(quick?.Placements ?? run.Inventory.Placements);
                if (entry.InstanceId == command.InstanceId)
                {
                    proposed.Add(new InventoryPlacement(new ItemInstanceState(command.InstanceId, command.DefinitionId,
                        option.Item.Quantity), container, entry.Column, entry.Row));
                    plan.Transferred = option.Item.Quantity;
                }
                else
                {
                    InventoryPlacement destination = proposed.Find(value => value.Item.InstanceId == entry.InstanceId);
                    if (command.DefinitionId != StoneItemContent.DefinitionId || destination == null ||
                        destination.Item.DefinitionId != command.DefinitionId || destination.Container != container ||
                        destination.Column != entry.Column || destination.Row != entry.Row || destination.Item.Quantity >= StoneItemContent.MaximumQuantity)
                        return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
                    plan.Transferred = System.Math.Min(option.Item.Quantity, StoneItemContent.MaximumQuantity - destination.Item.Quantity);
                    proposed.Remove(destination);
                    proposed.Add(new InventoryPlacement(new ItemInstanceState(destination.Item.InstanceId, destination.Item.DefinitionId,
                        destination.Item.Quantity + plan.Transferred), destination.Container, destination.Column, destination.Row));
                }
                plan.Remaining -= plan.Transferred;
                if (!run.InventoryContent.TryCreateInventory(proposed, out _, out _))
                    return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
                plan.Placements = proposed;
                if (quick != null) quick.Placements = proposed;
            }
            else if (command.Choice != GroundPickupChoice.UseNow && command.Choice != GroundPickupChoice.Leave || command.Placement != null)
                return new RejectedTurnResult(CommandRejectionCode.InvalidCommand);
            if (command.Choice == GroundPickupChoice.UseNow)
            {
                if (plan.Effect.IsStoneThrow)
                {
                    if (!command.Landing.HasValue || !option.TryGetStoneLanding(board, player.Id, command.Landing.Value, out plan.Landing) ||
                        !board.CanEmitNoises(3)) return new RejectedTurnResult(CommandRejectionCode.InvalidTarget);
                }
                else if (command.Landing.HasValue) return new RejectedTurnResult(CommandRejectionCode.InvalidTarget);
                plan.Transferred = 1;
                plan.Remaining--;
            }
            else if (command.Landing.HasValue) return new RejectedTurnResult(CommandRejectionCode.InvalidTarget);
            if (command.Primary is MoveCommand move)
                return ResolveMove(board, run, player, move, cost, satietyAtStart, command, plan, quick);
            var events = new List<GameEvent>();
            if (command.Primary is InteractCommand interact)
            {
                if (interactions.Validate(board, run, player.Id, interact, out BoardEntityState target, out IInteractionAction action) != InteractionAvailability.Available)
                    return new RejectedTurnResult(CommandRejectionCode.StalePickup);
                ApplyQuick(board, run, player.Id, quick, events);
                events.Add(new InteractionPerformedEvent(player.Id, target.Id));
                if (action is CacheDigAction) action.Apply(board, run, player, target, events);
                var consequences = action as IInteractionConsequences;
                if (plan.Landing != null && (consequences?.NoiseStrength ?? noiseProfile?.InteractionStrength ?? 0) > 0)
                    events.Add(new NoiseEvent(board.EmitNoise(player.Id, player.Position,
                        consequences?.NoiseStrength ?? noiseProfile.InteractionStrength, consequences?.NoiseLifetimeTurns ?? noiseProfile.LifetimeTurns)));
                ApplyPickup(board, run, player.Id, command, plan, events, quick != null);
                ApplyCost(run, player.Id, events, cost, satietyAtStart);
                int strength = consequences?.NoiseStrength ?? noiseProfile?.InteractionStrength ?? 0;
                if (strength > 0 && plan.Landing == null) events.Add(new NoiseEvent(board.EmitNoise(player.Id, player.Position, strength,
                    consequences?.NoiseLifetimeTurns ?? noiseProfile.LifetimeTurns)));
            }
            else
            {
                var use = (UseToolCommand)command.Primary;
                if (tools.Validate(board, run, player.Id, use, out BoardEntityState target, out ToolAction tool) != CommandRejectionCode.None)
                    return new RejectedTurnResult(CommandRejectionCode.StalePickup);
                ApplyQuick(board, run, player.Id, quick, events);
                events.Add(new ToolUsedEvent(player.Id, use, tool.DefinitionId));
                if (tool.Behavior is CacheDigAction) tool.Behavior.Apply(board, run, player, target, events);
                if (plan.Landing != null && tool.NoiseStrength > 0)
                    events.Add(new NoiseEvent(board.EmitNoise(player.Id, player.Position, tool.NoiseStrength, tool.NoiseLifetimeTurns), tool.ObservedNoiseFactId));
                ApplyPickup(board, run, player.Id, command, plan, events, quick != null);
                if (tool.ChargeCost > 0)
                {
                    if (!run.TrySpendToolCharge(use.SlotIndex, use.InstanceId))
                        throw new System.InvalidOperationException("Prevalidated excavation charge changed during commit.");
                    events.Add(new ToolChargeSpentEvent(player.Id, use));
                }
                ApplyCost(run, player.Id, events, cost, satietyAtStart);
                if (tool.NoiseStrength > 0 && plan.Landing == null) events.Add(new NoiseEvent(board.EmitNoise(player.Id, player.Position,
                    tool.NoiseStrength, tool.NoiseLifetimeTurns), tool.ObservedNoiseFactId));
            }
            PlateGateEventRecorder.Append(board, events);
            if (run.Satiety == 0) events.Add(new PlayerStarvedEvent(player.Id));
            return new AcceptedTurnResult(events);
        }

        private static void ApplyPickup(BoardState board, RunState run, EntityId playerId, GroundPickupCommand command,
            GroundTransferPlan plan, ICollection<GameEvent> events, bool inventoryCommitted = false)
        {
            ResourceGain gain = default;
            if (!board.TryCommitPickupRevision(command.ExpectedPickupRevision))
                throw new System.InvalidOperationException("Prevalidated pickup sequence changed during synchronous commit.");
            if (command.Choice == GroundPickupChoice.Store && !inventoryCommitted)
            {
                if (!run.TryCommitInventory(command.ExpectedRevision, plan.Placements, out _))
                    throw new System.InvalidOperationException("Prevalidated pickup inventory changed during commit.");
            }
            if (command.Choice != GroundPickupChoice.Leave)
            {
                if (plan.Remaining == 0)
                {
                    if (!board.TryRemove(command.EntityId)) throw new System.InvalidOperationException("Prevalidated ground instance disappeared.");
                    events.Add(new ItemCollectedEvent(playerId, command.EntityId));
                }
                else if (!board.TryReplaceGroundItem(plan.Source, new GroundItemState(plan.Source.EntityId,
                    plan.Source.InstanceId, plan.Source.DefinitionId, plan.Remaining)))
                    throw new System.InvalidOperationException("Prevalidated ground quantity changed during commit.");
                if (command.Choice == GroundPickupChoice.UseNow)
                {
                    if (plan.Landing != null)
                    {
                        BoardNoise noise = board.EmitNoise(playerId, plan.Landing.Landing, StoneThrowQuery.NoiseStrength, StoneThrowQuery.NoiseLifetime);
                        events.Add(new StoneThrownEvent(playerId, command.InstanceId, plan.Landing.Origin, plan.Remaining, noise));
                        events.Add(new NoiseEvent(noise));
                    }
                    else if (plan.Effect.TryApply(run, out gain) != ConsumableEffectRejection.None)
                        throw new System.InvalidOperationException("Prevalidated pickup effect failed.");
                }
            }
            events.Add(new GroundPickupResolvedEvent(playerId, command, command.Choice == GroundPickupChoice.UseNow && plan.Landing == null
                ? plan.Effect.Resource == ConsumableResource.Health ? "health" : "satiety" : null, gain.Applied, gain.Wasted,
                plan.Transferred, plan.Remaining));
        }
    }
}