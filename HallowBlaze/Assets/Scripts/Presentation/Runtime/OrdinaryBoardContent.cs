using System;
using System.Collections.Generic;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.Generation;
using HallowBlaze.Core.Generation.Pipeline;
using HallowBlaze.Core.Generation.Validation;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Resolution;

namespace HallowBlaze.Presentation.Runtime
{
    /// <summary>Adapts existing ordinary content to stable generation definitions without inventory or profile ownership.</summary>
    public static class OrdinaryBoardContent
    {
        /// <summary>Identifies walkable exit terrain; its visual marker never counts as resource supply.</summary>
        public const string ExitTerrainId = "ordinary.exit-terrain";
        /// <summary>Identifies the current 10 HP Shambler variant independently of prefab identity.</summary>
        public const string Enemy10Id = "ordinary.shambler.10";
        /// <summary>Identifies the current 20 HP Shambler variant independently of prefab identity.</summary>
        public const string Enemy20Id = "ordinary.shambler.20";
        /// <summary>Identifies blueberries worth ten Food; version 6 protects them with a clearable blocking bush.</summary>
        public const string BerryFoodId = "ordinary.berries";
        /// <summary>Grants ten Food for blueberries under both current and retained legacy content IDs, independent of map placement.</summary>
        public const int BlueberryFoodReward = 10;
        /// <summary>Grants five Food for raspberries, including the retained Radio Tower ration ID.</summary>
        public const int RaspberryFoodReward = 5;
        /// <summary>Identifies a visible carrot worth exactly fifteen Food, separate from legacy buried caches.</summary>
        public const string CarrotFoodId = "ordinary.carrot";

        /// <summary>Creates detached authoritative definitions; automatic food rewards remain compatibility effects only.</summary>
        public static BoardValidationCatalog CreateCatalog()
            => CreateCatalog(false);

        /// <summary>Combines existing generated-board and puzzle content for shared authoring; production generation retains its original catalog.</summary>
        public static BoardValidationCatalog CreateAuthoringCatalog() => CreateCatalog(true);

        private static BoardValidationCatalog CreateCatalog(bool authoring)
        {
            var definitions = new List<BoardEntityDefinition>();
            foreach (LegacyBoardContentKind kind in new[] { LegacyBoardContentKind.Player, LegacyBoardContentKind.Floor,
                LegacyBoardContentKind.Wall, LegacyBoardContentKind.Food, LegacyBoardContentKind.Soda,
                LegacyBoardContentKind.BushFood, LegacyBoardContentKind.Aid })
            {
                LegacyBoardContentCatalog.TryGetDefinition(kind, out LegacyBoardContentDefinition content);
                definitions.Add(content.CreateBoardDefinition());
            }
            definitions.Add(new BoardEntityDefinition(BoardLayer.Terrain, new EntityKind("terrain"), ExitTerrainId,
                new BoardEntityTraits(true, true, false)));
            definitions.Add(new BoardEntityDefinition(BoardLayer.Actor, EntityKind.Enemy, Enemy10Id));
            definitions.Add(new BoardEntityDefinition(BoardLayer.Actor, EntityKind.Enemy, Enemy20Id));
            definitions.Add(new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item, BerryFoodId,
                BoardEntityTraits.Default, automaticFoodReward: BlueberryFoodReward));
            definitions.Add(new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item, CarrotFoodId,
                BoardEntityTraits.Default, automaticFoodReward: 15));
            definitions.Add(new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item, StoneItemContent.DefinitionId));
            if (authoring)
            {
                definitions.Add(BoulderPushAction.Definition);
                definitions.Add(PlateGateValidator.PlateContent);
                definitions.Add(PlateGateValidator.GateContent);
                definitions.Add(new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item, "axe.basic"));
                definitions.Add(new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item, RadioTowerLandmark.RationsId,
                    BoardEntityTraits.Default, RaspberryFoodReward));
            }
            var families = new Dictionary<string, string> { { "legacy.food", "food" }, { "legacy.soda", "food" },
                { "legacy.bush-food", "food" }, { BerryFoodId, "food" }, { CarrotFoodId, "food" },
                { FirstAidInteractionAction.ContentId, "medical" }, { StoneItemContent.DefinitionId, "stones" } };
            var sources = new Dictionary<string, string>();
            if (authoring)
            {
                families.Add("axe.basic", "tools");
                families.Add(RadioTowerLandmark.RationsId, "food");
                sources.Add(RadioTowerLandmark.AxeSourceId, "axe.basic");
                sources.Add("source.radio-tower.rations", RadioTowerLandmark.RationsId);
            }
            return new BoardValidationCatalog(definitions,
                families, sources, new Dictionary<string, ShamblerDefinition>
                {
                    { Enemy10Id, new ShamblerDefinition(10) }, { Enemy20Id, new ShamblerDefinition(20) }
                });
        }

        /// <summary>Preserves versions 1-6; version 7 adds zero to two single-stone pickups without reducing food or medicine.</summary>
        /// <param name="address">The actual segment identity; day affects pressure, with pinned v2 opening stages on Day 1.</param>
        /// <returns>A detached inclusive budget; this is a first-family preset, not final balance.</returns>
        /// <exception cref="ArgumentException">The generation family or version is unsupported.</exception>
        /// <exception cref="ArgumentNullException">The address is null.</exception>
        public static BoardGenerationConfig CreateConfiguration(BoardAddress address)
        {
            if (address == null) throw new ArgumentNullException(nameof(address));
            if (address.GenerationConfigurationId != OrdinaryBoardGenerator.ConfigurationId ||
                (address.GenerationVersion < OrdinaryBoardGenerator.ConfigurationVersion ||
                address.GenerationVersion > BoardGenerationPipeline.OrdinaryConfigurationVersion))
                throw new ArgumentException("Unsupported ordinary generation identity: " + address.GenerationConfigurationId +
                    "/" + address.GenerationVersion, nameof(address));
            int obstacleMinimum = 5 + Math.Min(2, (address.DayNumber - 1) / 3);
            int enemyCount = Math.Min(3, (int)Math.Log(address.DayNumber, 2));
            int openingStage = 0;
            if (address.GenerationVersion >= 3 && address.DayNumber == 1 && address.EdgeId == "road.shelter-warm-up")
            {
                switch (address.SegmentId)
                {
                    case "segment.shelter-warm-up.v2.entry": openingStage = 1; break;
                    case "segment.shelter-warm-up.v2.stretch": openingStage = 2; break;
                    case "segment.shelter-warm-up.v2.arrival": openingStage = 3; break;
                }
            }
            if (openingStage > 0)
            {
                obstacleMinimum = 4 + openingStage;
                enemyCount = openingStage == 3 ? 1 : 0;
            }
            var allowed = new List<string> { "legacy.player", "legacy.floor", "legacy.wall", "legacy.food", "legacy.soda",
                ExitTerrainId, Enemy10Id, Enemy20Id };
            if (address.GenerationVersion >= 4)
            {
                allowed.Add(BerryFoodId);
                allowed.Add(CarrotFoodId);
            }
            var resources = new List<ResourceGenerationBudget>
            {
                new ResourceGenerationBudget("food", openingStage == 0 ? new GenerationRange(2, 5) :
                    new GenerationRange(4 - openingStage, 5 - openingStage))
            };
            if (address.GenerationVersion >= 5)
            {
                allowed.Add(FirstAidInteractionAction.ContentId);
                resources.Add(new ResourceGenerationBudget("medical", new GenerationRange(0, 1)));
            }
            if (address.GenerationVersion >= 7)
            {
                allowed.Add(StoneItemContent.DefinitionId);
                resources.Add(new ResourceGenerationBudget("stones", new GenerationRange(0, 2)));
            }
            return new BoardGenerationConfig(address.GenerationConfigurationId, address.GenerationVersion,
                new GenerationRange(8, 14), new GenerationRange(20, 58),
                new GenerationRange(obstacleMinimum, obstacleMinimum + 2), new GenerationRange(enemyCount, enemyCount),
                Math.Min(1, enemyCount), 2,
                allowed, resources);
        }
    }
}