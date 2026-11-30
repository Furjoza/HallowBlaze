using System;
using System.Collections.Generic;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;

namespace HallowBlaze.Core.Turns.Resolution
{
    public sealed partial class TurnResolver
    {
        private sealed class BagEffectPlan
        {
            internal InventoryItemAction Action;
            internal ItemInstanceState Item;
            internal ConsumableEffectDefinition Effect;
            internal StoneLandingOption Landing;
        }

        private static TurnResult ResolveManageInventory(BoardState board, RunState run, BoardEntityState player,
            ManageInventoryCommand command, int selectedCost, int satietyAtStart)
        {
            if (command.ExpectedRevision != run.InventoryRevision)
                return new RejectedTurnResult(CommandRejectionCode.StaleInventory);
            if (command.Actions == null || command.Actions.Count > 2 || command.FinalLayout == null ||
                run.InventoryRevision == int.MaxValue)
                return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
            var items = new Dictionary<string, ItemInstanceState>(StringComparer.Ordinal);
            foreach (InventoryPlacement owned in run.Inventory.Placements) items.Add(owned.Item.InstanceId, owned.Item);
            var plans = new List<BagEffectPlan>();
            int splitSequence = run.ItemSplitSequence, transferIndex = 0, emissionCount = 0;
            for (int actionIndex = 0; actionIndex <= command.Actions.Count; actionIndex++)
            {
                while (transferIndex < command.PileTransfers.Count && command.PileTransfers[transferIndex]?.AfterActionCount == actionIndex)
                {
                    if (!TryTransferPile(items, command.PileTransfers[transferIndex++], ref splitSequence))
                        return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
                }
                if (actionIndex == command.Actions.Count) break;
                InventoryItemAction action = command.Actions[actionIndex];
                if (action == null || action.InstanceId == null || action.Kind != InventoryItemActionKind.Use && action.Kind != InventoryItemActionKind.Discard ||
                    !items.TryGetValue(action.InstanceId, out ItemInstanceState item) || item.Quantity != action.ExpectedQuantity)
                    return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
                var plan = new BagEffectPlan { Action = action, Item = item };
                if (action.Kind == InventoryItemActionKind.Use)
                {
                    if (!run.InventoryContent.Items.TryGetDefinition(item.DefinitionId, out ItemDefinition definition) ||
                        !run.InventoryContent.Effects.TryGetDefinition(definition.EffectId, out plan.Effect))
                        return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
                    if (plan.Effect.IsStoneThrow)
                    {
                        if (!action.Landing.HasValue || !new StoneThrowQuery().TryGetLanding(board, player.Position,
                            action.Landing.Value, out plan.Landing)) return new RejectedTurnResult(CommandRejectionCode.InvalidTarget);
                        emissionCount++;
                    }
                    else if (action.Landing.HasValue) return new RejectedTurnResult(CommandRejectionCode.InvalidTarget);
                }
                else if (action.Landing.HasValue) return new RejectedTurnResult(CommandRejectionCode.InvalidTarget);
                items.Remove(item.InstanceId);
                if (action.Kind == InventoryItemActionKind.Use && item.Quantity > 1)
                    items.Add(item.InstanceId, new ItemInstanceState(item.InstanceId, item.DefinitionId, item.Quantity - 1));
                plans.Add(plan);
            }
            if (transferIndex != command.PileTransfers.Count || !board.CanEmitNoises(emissionCount) || command.FinalLayout.Count != items.Count)
                return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
            var placements = new List<InventoryPlacement>();
            foreach (InventoryLayoutEntry entry in command.FinalLayout)
            {
                if (entry == null || entry.InstanceId == null || !items.TryGetValue(entry.InstanceId, out ItemInstanceState item))
                    return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
                InventoryContainer container;
                switch (entry.ContainerId)
                {
                    case InventoryLayoutEntry.MainGrid: container = InventoryContainer.MainGrid; break;
                    case InventoryLayoutEntry.LeftPocket: container = InventoryContainer.LeftPocket; break;
                    case InventoryLayoutEntry.RightPocket: container = InventoryContainer.RightPocket; break;
                    default: return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
                }
                placements.Add(new InventoryPlacement(item, container, entry.Column, entry.Row));
            }
            if (!run.InventoryContent.TryCreateInventory(placements, out _, out _) ||
                !run.TryCommitInventory(command.ExpectedRevision, placements, out _, splitSequence))
                return new RejectedTurnResult(CommandRejectionCode.InvalidInventory);
            var events = new List<GameEvent>();
            foreach (BagEffectPlan plan in plans)
            {
                if (plan.Action.Kind == InventoryItemActionKind.Discard)
                    events.Add(new InventoryItemActionEvent(player.Id, plan.Item.InstanceId, plan.Item.DefinitionId, plan.Action.Kind));
                else if (plan.Effect.IsStoneThrow)
                {
                    events.Add(new InventoryItemActionEvent(player.Id, plan.Item.InstanceId, plan.Item.DefinitionId,
                        plan.Action.Kind, plan.Effect.Id, InventoryItemActionEvent.StoneImpact));
                    BoardNoise noise = board.EmitNoise(player.Id, plan.Landing.Landing, StoneThrowQuery.NoiseStrength, StoneThrowQuery.NoiseLifetime);
                    events.Add(new StoneThrownEvent(player.Id, plan.Item.InstanceId, player.Position, plan.Item.Quantity - 1, noise));
                    events.Add(new NoiseEvent(noise));
                }
                else
                {
                    if (plan.Effect.TryApply(run, out ResourceGain gain) != ConsumableEffectRejection.None)
                        throw new InvalidOperationException("Prevalidated synchronous bag effect could not apply.");
                    events.Add(new InventoryItemActionEvent(player.Id, plan.Item.InstanceId, plan.Item.DefinitionId, plan.Action.Kind,
                        plan.Effect.Id, plan.Effect.Resource == ConsumableResource.Health ? InventoryItemActionEvent.Health : InventoryItemActionEvent.Satiety,
                        gain.Applied, gain.Wasted));
                }
            }
            events.Add(new InventoryCommittedEvent(player.Id, run.InventoryRevision, command.FinalLayout));
            ApplyCost(run, player.Id, events, selectedCost, satietyAtStart);
            if (run.Satiety == 0) events.Add(new PlayerStarvedEvent(player.Id));
            return new AcceptedTurnResult(events);
        }

        private static bool TryTransferPile(Dictionary<string, ItemInstanceState> items, InventoryPileTransfer transfer, ref int splitSequence)
        {
            if (transfer == null || transfer.SourceInstanceId == null || transfer.DestinationInstanceId == null || transfer.Quantity <= 0 ||
                transfer.SourceInstanceId == transfer.DestinationInstanceId || !items.TryGetValue(transfer.SourceInstanceId, out ItemInstanceState source) ||
                source.DefinitionId != StoneItemContent.DefinitionId || transfer.Quantity > source.Quantity) return false;
            int destinationQuantity;
            if (items.TryGetValue(transfer.DestinationInstanceId, out ItemInstanceState destination))
            {
                if (destination.DefinitionId != source.DefinitionId || transfer.Quantity > StoneItemContent.MaximumQuantity - destination.Quantity) return false;
                destinationQuantity = destination.Quantity + transfer.Quantity;
            }
            else
            {
                if (splitSequence == int.MaxValue || transfer.Quantity == source.Quantity ||
                    transfer.DestinationInstanceId != RunState.GetSplitItemId(splitSequence + 1)) return false;
                splitSequence++;
                destinationQuantity = transfer.Quantity;
            }
            items.Remove(source.InstanceId);
            if (source.Quantity > transfer.Quantity)
                items.Add(source.InstanceId, new ItemInstanceState(source.InstanceId, source.DefinitionId, source.Quantity - transfer.Quantity));
            items[transfer.DestinationInstanceId] = new ItemInstanceState(transfer.DestinationInstanceId, source.DefinitionId, destinationQuantity);
            return true;
        }
    }
}