using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.Generation;
using HallowBlaze.Core.Generation.Pipeline;
using HallowBlaze.Core.Generation.Validation;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Resolution;
using HallowBlaze.Core.World;
using UnityEngine;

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
        /// <summary>Identifies the existing noise-driven Listener on authored shared boards.</summary>
        public const string ListenerId = ListenerDefinition.ContentId;
        /// <summary>Identifies a hidden food cache that must be excavated before pickup.</summary>
        public const string BuriedCacheId = "legacy.buried-food";
        /// <summary>Identifies walkable terrain on which a shovel can create a temporary pit.</summary>
        public const string DiggableTerrainId = "shovel.diggable";
        /// <summary>Identifies blueberries worth ten Food; version 6 protects them with a clearable blocking bush.</summary>
        public const string BerryFoodId = "ordinary.berries";
        /// <summary>Grants ten Food for blueberries under both current and retained legacy content IDs, independent of map placement.</summary>
        public const int BlueberryFoodReward = 10;
        /// <summary>Grants five Food for raspberries, including the retained Radio Tower ration ID.</summary>
        public const int RaspberryFoodReward = 5;
        /// <summary>Identifies a visible carrot worth exactly fifteen Food, separate from legacy buried caches.</summary>
        public const string CarrotFoodId = "ordinary.carrot";

        /// <summary>Gets authorable floor appearances that share ordinary walkability and do not change generation.</summary>
        public static IReadOnlyDictionary<string, (string Name, Color Tint)> PaintedFloors { get; } =
            new ReadOnlyDictionary<string, (string Name, Color Tint)>(new Dictionary<string, (string Name, Color Tint)>(StringComparer.Ordinal)
            {
                { "ordinary.floor.snow", ("Snow", new Color32(215, 234, 255, 255)) },
                { "ordinary.floor.sand", ("Desert", new Color32(255, 173, 100, 255)) },
                { "ordinary.floor.bog", ("Swamp", new Color32(133, 188, 94, 255)) },
                { "ordinary.floor.asphalt", ("Asphalt", new Color32(136, 141, 150, 255)) }
            });

        private static readonly Dictionary<(Sprite Source, string ContentId), Sprite> FloorPreviews =
            new Dictionary<(Sprite Source, string ContentId), Sprite>();

        /// <summary>Resolves the optional snow appearance of ordinary floor without replacing painted terrain or its content ID.</summary>
        public static string FloorAppearanceId(string contentId, bool snowFloor) =>
            snowFloor && contentId == "legacy.floor" ? "ordinary.floor.snow" : contentId;

        static OrdinaryBoardContent()
        {
    #if UNITY_EDITOR
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += ReleaseFloorPreviews;
            UnityEditor.EditorApplication.quitting += ReleaseFloorPreviews;
    #else
            Application.quitting += ReleaseFloorPreviews;
    #endif
        }

        /// <summary>Recolors a floor sprite in memory, retaining its alpha, scale, and pixel detail; headless rendering keeps the source.</summary>
        public static Sprite ApplyPaintedFloor(string contentId, Sprite source)
        {
            if (source == null || !PaintedFloors.TryGetValue(contentId, out var floor) ||
                SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return source;
            var key = (source, contentId);
            if (FloorPreviews.TryGetValue(key, out Sprite preview) && preview != null) return preview;

            Rect region = source.textureRect;
            var target = RenderTexture.GetTemporary((int)region.width, (int)region.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            Texture2D texture = null;
            try
            {
                texture = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false)
                { filterMode = source.texture.filterMode, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                Graphics.Blit(source.texture, target, region.size / new Vector2(source.texture.width, source.texture.height),
                    region.position / new Vector2(source.texture.width, source.texture.height));
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                Color[] pixels = texture.GetPixels();
                for (int index = 0; index < pixels.Length; index++)
                {
                    Color original = pixels[index];
                    Color colored = floor.Tint * Mathf.Lerp(0.65f, 1.35f, original.grayscale);
                    colored.a = original.a;
                    pixels[index] = colored;
                }
                texture.SetPixels(pixels);
                texture.Apply(false, true);
                preview = Sprite.Create(texture, new Rect(0, 0, target.width, target.height), source.pivot / source.rect.size,
                    source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                preview.hideFlags = HideFlags.HideAndDontSave;
                FloorPreviews[key] = preview;
                return preview;
            }
            catch
            {
                DestroyFloorPreview(preview);
                DestroyFloorPreview(texture);
                throw;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static void ReleaseFloorPreviews()
        {
            foreach (Sprite preview in FloorPreviews.Values)
            {
                if (preview == null) continue;
                Texture2D texture = preview.texture;
                DestroyFloorPreview(preview);
                DestroyFloorPreview(texture);
            }
            FloorPreviews.Clear();
        }

        private static void DestroyFloorPreview(UnityEngine.Object asset)
        {
            if (asset == null) return;
#if UNITY_EDITOR
            UnityEngine.Object.DestroyImmediate(asset);
#else
            UnityEngine.Object.Destroy(asset);
#endif
        }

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
                foreach (var kind in new[] { LegacyBoardContentKind.Listener, LegacyBoardContentKind.BuriedFood, LegacyBoardContentKind.DiggableGround })
                {
                    LegacyBoardContentCatalog.TryGetDefinition(kind, out var content);
                    definitions.Add(content.CreateBoardDefinition());
                }
                var floor = definitions.Find(definition => definition.ContentId == "legacy.floor");
                foreach (string contentId in PaintedFloors.Keys)
                    definitions.Add(new BoardEntityDefinition(floor.Layer, floor.Kind, contentId, floor.Traits));
                definitions.Add(BoulderPushAction.Definition);
                definitions.Add(PlateGateValidator.PlateContent);
                definitions.Add(PlateGateValidator.GateContent);
                definitions.Add(new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item, "axe.basic"));
                definitions.Add(new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item, ShovelRules.DefinitionId));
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
                families.Add(ShovelRules.DefinitionId, "tools");
                families.Add(BuriedCacheId, "food");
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

        /// <summary>Classifies initial visible item supply only for wholly ordinary, supported generated roads.</summary>
        /// <param name="edge">The directed road and its published configuration versions.</param>
        /// <returns>Family-to-band labels; a null band reveals the family only, and a null result has no supported hint.</returns>
        public static IReadOnlyDictionary<string, string> GetRouteResourceHints(WorldEdgeDefinition edge)
            => GetRouteResourceHints(edge, segment => GetGeneratedSegmentSupply(edge.EdgeId, segment));

        /// <summary>Combines one complete observable supply range per segment; any unknown segment suppresses the forecast.</summary>
        /// <param name="getBounds">The verified bounds for one segment, or null if its supply is unknown.</param>
        public static IReadOnlyDictionary<string, string> GetRouteResourceHints(WorldEdgeDefinition edge,
            Func<RouteSegmentDefinition, IReadOnlyDictionary<string, (long Minimum, long Maximum)>> getBounds)
        {
            var totals = new Dictionary<string, (long Minimum, long Maximum)>(StringComparer.Ordinal);
            foreach (RouteSegmentDefinition segment in edge.Segments)
            {
                var bounds = getBounds(segment);
                if (bounds == null) return null;
                foreach (var family in bounds)
                {
                    totals.TryGetValue(family.Key, out var total);
                    totals[family.Key] = (total.Minimum + family.Value.Minimum, total.Maximum + family.Value.Maximum);
                }
            }
            return ClassifyRouteSupply(edge.SegmentCount, totals);
        }

        /// <summary>Gets visible item-count bounds for one choice across all eligible snapshots; an empty set has unknown supply.</summary>
        public static IReadOnlyDictionary<string, (long Minimum, long Maximum)> VisibleChoiceBounds(IEnumerable<BoardBlueprint> choices)
        {
            var counts = choices.Select(blueprint => blueprint.InitialResources.ToDictionary(entry => entry.ResourceFamilyId,
                entry => (long)entry.ObservableItemCount, StringComparer.Ordinal)).ToArray();
            if (counts.Length == 0) return null;
            var bounds = new Dictionary<string, (long Minimum, long Maximum)>(StringComparer.Ordinal);
            foreach (string family in counts.SelectMany(count => count.Keys).Distinct(StringComparer.Ordinal))
            {
                var amounts = counts.Select(count => count.TryGetValue(family, out long amount) ? amount : 0L).ToArray();
                bounds.Add(family, (amounts.Min(), amounts.Max()));
            }
            return new ReadOnlyDictionary<string, (long Minimum, long Maximum)>(bounds);
        }

        /// <summary>Returns inclusive visible-item bounds across opening and later days, or null for unsupported generation.</summary>
        public static IReadOnlyDictionary<string, (long Minimum, long Maximum)> GetGeneratedSegmentSupply(string edgeId, RouteSegmentDefinition segment)
        {
            if (segment.GenerationConfigurationId != OrdinaryBoardGenerator.ConfigurationId || segment.GenerationVersion < 2 ||
                segment.GenerationVersion > BoardGenerationPipeline.OrdinaryConfigurationVersion)
                return null;

            BoardGenerationConfig ConfigurationAt(int day) => CreateConfiguration(new BoardAddress("hint", "hint", edgeId,
                segment.SegmentId, day, segment.GenerationConfigurationId, segment.GenerationVersion, 0));
            BoardGenerationConfig opening = ConfigurationAt(1);
            BoardGenerationConfig normal = ConfigurationAt(2);
            var bounds = new Dictionary<string, (long Minimum, long Maximum)>(StringComparer.Ordinal);
            for (int index = 0; index < normal.ResourceBudgets.Count; index++)
            {
                var budget = normal.ResourceBudgets[index];
                GenerationRange openingRange = opening.ResourceBudgets[index].ItemCount;
                bounds.Add(budget.ResourceFamilyId, (Math.Min(openingRange.Minimum, budget.ItemCount.Minimum),
                    Math.Max(openingRange.Maximum, budget.ItemCount.Maximum)));
            }
            return new ReadOnlyDictionary<string, (long Minimum, long Maximum)>(bounds);
        }

        /// <summary>Classifies complete route bounds; a null band means supply is possible but spans multiple bands.</summary>
        public static IReadOnlyDictionary<string, string> ClassifyRouteSupply(int boardCount,
            IReadOnlyDictionary<string, (long Minimum, long Maximum)> totals)
        {
            if (boardCount <= 0) throw new ArgumentOutOfRangeException(nameof(boardCount));
            var hints = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var family in totals)
            {
                (int Low, int Medium) thresholds = family.Key switch
                {
                    "food" => (1, 5), "medical" => (1, 2), "stones" => (2, 4), _ => (0, 0)
                };
                if (thresholds.Low == 0 || family.Value.Maximum == 0) continue;
                string Band(long count) => count <= (long)thresholds.Low * boardCount ? "Low" :
                    count <= (long)thresholds.Medium * boardCount ? "Medium" : "High";
                string minimumBand = Band(family.Value.Minimum);
                hints.Add(family.Key, minimumBand == Band(family.Value.Maximum) ? minimumBand : null);
            }
            return new ReadOnlyDictionary<string, string>(hints);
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