using System;
using System.Collections.Generic;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;
using HallowBlaze.Core.Turns.Resolution;

namespace HallowBlaze.Presentation.Runtime
{
    /// <summary>Projects a bag draft for input and resource feedback; it never commits inventory or consumes a turn.</summary>
    public sealed class InventoryUiModel
    {
        private readonly RunState run;
        private readonly ActionCostPolicy costs;

        /// <summary>Borrows the live run and shared cost rules; only the session's Finish may submit the draft.</summary>
        public InventoryUiModel(RunState run, ActionCostPolicy costs)
        {
            this.run = run ?? throw new ArgumentNullException(nameof(run));
            this.costs = costs ?? throw new ArgumentNullException(nameof(costs));
        }

        /// <summary>Attempts one fixed-orientation placement without moving any other item or changing the authoritative run.</summary>
        public bool TryMove(InventoryDraft draft, string instanceId, InventoryContainer container, int column = 0, int row = 0)
        {
            if (draft == null || !draft.Layout.TryGetPlacement(instanceId, out InventoryPlacement selected)) return false;
            var placements = new List<InventoryPlacement>();
            foreach (InventoryPlacement placement in draft.Layout.Placements)
                placements.Add(placement.Item.InstanceId == instanceId
                    ? new InventoryPlacement(selected.Item, container, column, row) : placement);
            return draft.TryRepack(placements);
        }

        /// <summary>Projects trusted ordered Use effects, cap waste and the cost sampled before those effects.</summary>
        public InventoryResourcePreview Preview(InventoryDraft draft)
        {
            int health = run.Health, satiety = run.Satiety;
            long healthWaste = 0, satietyWaste = 0;
            if (draft != null)
                foreach (InventoryItemAction action in draft.Actions)
                {
                    if (action.Kind != InventoryItemActionKind.Use || !run.Inventory.TryGetPlacement(action.InstanceId, out InventoryPlacement placement) ||
                        !run.InventoryContent.Items.TryGetDefinition(placement.Item.DefinitionId, out ItemDefinition definition) ||
                        !run.InventoryContent.Effects.TryGetDefinition(definition.EffectId, out ConsumableEffectDefinition effect) || effect.IsStoneThrow) continue;
                    bool heals = effect.Resource == ConsumableResource.Health;
                    var gain = new ResourceGain(heals ? health : satiety, effect.Amount,
                        heals ? run.ResourceRules.MaximumHealth : run.ResourceRules.MaximumSatiety);
                    if (heals) { health += gain.Applied; healthWaste += gain.Wasted; }
                    else { satiety += gain.Applied; satietyWaste += gain.Wasted; }
                }
            int cost = costs.GetCost(run);
            return new InventoryResourcePreview(health, Math.Max(0, satiety - cost), cost, healthWaste, satietyWaste, satiety);
        }

        /// <summary>Projects the exact frozen quick effect before an incoming pickup effect, retaining the original action cost.</summary>
        public InventoryResourcePreview PreviewQuick(QuickPocketOption quick) => PreviewQuick(quick, null);

        internal InventoryResourcePreview PreviewQuick(QuickPocketOption quick, int? selectedCost)
        {
            int health = run.Health, satiety = run.Satiety;
            long healthWaste = 0, satietyWaste = 0;
            if (quick != null && !quick.Effect.IsStoneThrow)
            {
                bool heals = quick.Effect.Resource == ConsumableResource.Health;
                var gain = new ResourceGain(heals ? health : satiety, quick.Effect.Amount,
                    heals ? run.ResourceRules.MaximumHealth : run.ResourceRules.MaximumSatiety);
                if (heals) { health += gain.Applied; healthWaste = gain.Wasted; }
                else { satiety += gain.Applied; satietyWaste = gain.Wasted; }
            }
            int cost = selectedCost ?? costs.GetCost(run);
            return new InventoryResourcePreview(health, Math.Max(0, satiety - cost), cost, healthWaste, satietyWaste, satiety);
        }
    }

    /// <summary>A non-authoritative projection of resources after a bag turn, excluding future hostile damage.</summary>
    public sealed class InventoryResourcePreview
    {
        internal InventoryResourcePreview(int health, int satiety, int cost, long healthWaste, long satietyWaste, int satietyBeforeCost)
        { Health = health; Satiety = satiety; Cost = cost; HealthWaste = healthWaste; SatietyWaste = satietyWaste; SatietyBeforeCost = satietyBeforeCost; }
        /// <summary>Gets projected capped health before hostile effects.</summary>
        public int Health { get; }
        /// <summary>Gets projected satiety after all staged effects and the one selected cost.</summary>
        public int Satiety { get; }
        /// <summary>Gets the action cost sampled from current rather than projected satiety.</summary>
        public int Cost { get; }
        /// <summary>Gets satiety after the ordered effects but before cost, for the next selected item preview.</summary>
        public int SatietyBeforeCost { get; }
        /// <summary>Gets health restoration lost at the cap.</summary>
        public long HealthWaste { get; }
        /// <summary>Gets satiety restoration lost at the cap.</summary>
        public long SatietyWaste { get; }
        /// <summary>Gets whether the projected accepted turn would starve before hostile/environment phases.</summary>
        public bool WouldStarve => Satiety == 0;
    }
}