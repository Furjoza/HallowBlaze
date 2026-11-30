using System;
using System.Collections.Generic;
using HallowBlaze.Core.Board.Primitives;

namespace HallowBlaze.Core.Board.State
{
    /// <summary>
    /// Owns the authoritative entity positions and occupancy indexes for one board.
    /// Terrain, obstacles, items, and actors occupy independent layers.
    /// </summary>
    public sealed partial class BoardState
    {
        private static readonly BoardLayer[] Layers =
        {
            BoardLayer.Terrain,
            BoardLayer.Obstacle,
            BoardLayer.Item,
            BoardLayer.Actor
        };

        private readonly Dictionary<EntityId, BoardEntityState> entitiesById;
        private readonly Dictionary<BoardLayer, Dictionary<GridPosition, EntityId>> entityIdsByLayer;
        private readonly Dictionary<EntityId, int> obstacleWork = new Dictionary<EntityId, int>();
        private readonly Dictionary<EntityId, BoardPit> pits = new Dictionary<EntityId, BoardPit>();
        private readonly Dictionary<EntityId, int> cacheWork = new Dictionary<EntityId, int>();
        private readonly Dictionary<EntityId, CacheRewardItem> cacheRewards = new Dictionary<EntityId, CacheRewardItem>();
        private readonly Dictionary<EntityId, GroundToolState> groundTools = new Dictionary<EntityId, GroundToolState>();
        private long nextPitId;
        private readonly List<BoardNoise> activeNoises;
        private readonly Dictionary<EntityId, BoardNoise> listenerNoises = new Dictionary<EntityId, BoardNoise>();
        private long nextNoiseId;

        /// <summary>
        /// Creates an empty board using the default inclusive 8x8 bounds.
        /// </summary>
        public BoardState()
            : this(GridPosition.DefaultBoardBounds)
        {
        }

        /// <summary>
        /// Creates an empty board using explicit inclusive bounds.
        /// </summary>
        /// <param name="bounds">The legal positions for every board layer.</param>
        public BoardState(GridBounds bounds)
        {
            Bounds = bounds;
            entitiesById = new Dictionary<EntityId, BoardEntityState>();
            entityIdsByLayer = new Dictionary<BoardLayer, Dictionary<GridPosition, EntityId>>
            {
                { BoardLayer.Terrain, new Dictionary<GridPosition, EntityId>() },
                { BoardLayer.Obstacle, new Dictionary<GridPosition, EntityId>() },
                { BoardLayer.Item, new Dictionary<GridPosition, EntityId>() },
                { BoardLayer.Actor, new Dictionary<GridPosition, EntityId>() }
            };
            activeNoises = new List<BoardNoise>();
            nextNoiseId = 0;
        }

        /// <summary>Gets the inclusive legal bounds of the board.</summary>
        public GridBounds Bounds { get; }

        /// <summary>Gets the number of entities across all layers.</summary>
        public int Count => entitiesById.Count;

        /// <summary>
        /// Adds an entity when its ID is unique, its position is in bounds, and its layer cell is empty.
        /// A rejected add leaves every board index unchanged.
        /// </summary>
        /// <param name="entity">The immutable entity state to add.</param>
        /// <returns><see langword="true"/> when the entity was added; otherwise, <see langword="false"/>.</returns>
        public bool TryAdd(BoardEntityState entity)
        {
            if (entity == null ||
                !Bounds.Contains(entity.Position) ||
                entitiesById.ContainsKey(entity.Id) ||
                !entityIdsByLayer.TryGetValue(entity.Definition.Layer, out Dictionary<GridPosition, EntityId> layer) ||
                layer.ContainsKey(entity.Position))
            {
                return false;
            }

            entitiesById.Add(entity.Id, entity);
            layer.Add(entity.Position, entity.Id);
            RecomputePlateGates();
            return true;
        }

        /// <summary>
        /// Removes an entity, its layer occupancy entry and any Listener hearing registration as one operation.
        /// Fixed plate/gate terrain cannot be removed after layout publication; pressure updates before return.
        /// </summary>
        /// <param name="id">The board-local entity identifier.</param>
        /// <returns><see langword="true"/> when an entity was removed; otherwise, <see langword="false"/>.</returns>
        public bool TryRemove(EntityId id)
        {
            if (IsBoundPlateGate(id) || !entitiesById.TryGetValue(id, out BoardEntityState entity))
                return false;

            Dictionary<GridPosition, EntityId> layer = entityIdsByLayer[entity.Definition.Layer];
            layer.Remove(entity.Position);
            entitiesById.Remove(id);
            obstacleWork.Remove(id);
            cacheWork.Remove(id);
            groundTools.Remove(id);
            groundItems.Remove(id);
            pits.Remove(id);
            ReleasePitActor(id);
            listenerNoises.Remove(id);
            RecomputePlateGates();
            return true;
        }

        /// <summary>Adds one concrete tool together with its matching item entity; duplicate instance IDs are rejected without mutation.</summary>
        public bool TryAddGroundTool(BoardEntityState entity, GroundToolState tool)
        {
            if (entity == null || tool == null || !entity.Id.Equals(tool.EntityId) ||
                entity.Definition.Layer != BoardLayer.Item || !entity.Definition.Kind.Equals(EntityKind.Item) ||
                entity.Definition.AutomaticFoodReward != 0 || entity.Definition.Traits.IsExit ||
                entity.Definition.ContentId != tool.DefinitionId) return false;
            foreach (GroundToolState existing in groundTools.Values)
                if (existing.InstanceId == tool.InstanceId) return false;
            if (!TryAdd(entity)) return false;
            groundTools.Add(entity.Id, tool);
            return true;
        }

        /// <summary>Reads the exact immutable tool owned by this board without transferring it or changing its charges.</summary>
        public bool TryGetGroundTool(EntityId id, out GroundToolState tool) => groundTools.TryGetValue(id, out tool);

        /// <summary>Binds an already authored item entity to one concrete run-allocated tool without adding or moving an entity.</summary>
        public bool TryBindGroundTool(GroundToolState tool)
        {
            if (tool == null || !TryGetEntity(tool.EntityId, out BoardEntityState entity) ||
                entity.Definition.Layer != BoardLayer.Item || !entity.Definition.Kind.Equals(EntityKind.Item) ||
                entity.Definition.AutomaticFoodReward != 0 || entity.Definition.Traits.IsExit ||
                entity.Definition.ContentId != tool.DefinitionId || groundTools.ContainsKey(tool.EntityId) ||
                groundItems.ContainsKey(tool.EntityId)) return false;
            foreach (GroundToolState existing in groundTools.Values)
                if (existing.InstanceId == tool.InstanceId) return false;
            groundTools.Add(tool.EntityId, tool);
            return true;
        }

        /// <summary>Exchanges a validated ground tool for the displaced equipped instance at the same binding and position.</summary>
        /// <param name="expected">The exact currently owned immutable ground snapshot.</param>
        /// <param name="replacement">The displaced tool; source metadata must describe that tool, not the picked-up source.</param>
        /// <returns>False without mutation if the expected ground instance changed or replacement identity is duplicated.</returns>
        public bool TryExchangeGroundTool(GroundToolState expected, GroundToolState replacement)
        {
            if (expected == null || replacement == null || !expected.EntityId.Equals(replacement.EntityId) ||
                !groundTools.TryGetValue(expected.EntityId, out GroundToolState current) || !ReferenceEquals(current, expected) ||
                !TryGetEntity(expected.EntityId, out BoardEntityState entity)) return false;
            foreach (GroundToolState other in groundTools.Values)
                if (other.InstanceId == replacement.InstanceId) return false;
            entitiesById[entity.Id] = new BoardEntityState(entity.Id,
                new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item, replacement.DefinitionId, entity.Definition.Traits), entity.Position);
            groundTools[entity.Id] = replacement;
            return true;
        }

        /// <summary>Reads board-local clearing progress; untouched or removed obstacles have no accumulated work.</summary>
        public int GetObstacleWork(EntityId id) => obstacleWork.TryGetValue(id, out int work) ? work : 0;

        /// <summary>Applies validated clearing work and removes the obstacle when its configured requirement is reached.</summary>
        /// <param name="id">Exact obstacle instance; actors, items and terrain cannot be cleared through this operation.</param>
        /// <param name="work">Positive work applied by one accepted action.</param>
        /// <param name="requiredWork">Positive immutable content requirement shared by manual and tool actions.</param>
        /// <param name="remainingWork">Remaining work on success, zero when cleared or rejected.</param>
        /// <returns>False for a missing or non-obstacle entity, with no mutation; otherwise true.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Work or requirement is not positive.</exception>
        public bool TryWorkObstacle(EntityId id, int work, int requiredWork, out int remainingWork)
        {
            if (work <= 0) throw new ArgumentOutOfRangeException(nameof(work));
            if (requiredWork <= 0) throw new ArgumentOutOfRangeException(nameof(requiredWork));
            remainingWork = 0;
            if (!TryGetEntity(id, out BoardEntityState obstacle) || obstacle.Definition.Layer != BoardLayer.Obstacle)
                return false;
            int completed = Math.Min(GetObstacleWork(id), requiredWork);
            remainingWork = Math.Max(0, requiredWork - completed - Math.Min(work, requiredWork));
            if (remainingWork == 0) TryRemove(id);
            else obstacleWork[id] = requiredWork - remainingWork;
            return true;
        }

        /// <summary>Reads work already spent on a marked cache; revealing or removing it clears partial work.</summary>
        public int GetCacheWork(EntityId id) => cacheWork.TryGetValue(id, out int work) ? work : 0;

        /// <summary>Reads whether this exact source has ever created its one reward on this board, including after collection.</summary>
        public bool HasRevealedCache(EntityId id) => cacheRewards.ContainsKey(id);

        /// <summary>Reads the same concrete revealed reward only while that exact definition/identity is still on the ground.</summary>
        public bool TryGetCacheReward(EntityId id, out CacheRewardItem reward)
        {
            reward = null;
            if (!cacheRewards.TryGetValue(id, out CacheRewardItem candidate) || !TryGetEntity(id, out BoardEntityState entity) ||
                !entity.Definition.Equals(candidate.Entity.Definition)) return false;
            reward = candidate;
            return true;
        }

        /// <summary>Applies one validated excavation step and atomically replaces a completed marker with one concrete item.</summary>
        /// <param name="cacheId">The marked item source; revealed sources cannot create a second reward.</param>
        /// <param name="work">Positive work for this accepted step.</param>
        /// <param name="requiredWork">Positive authored total shared by manual and shovel alternatives.</param>
        /// <param name="rewardDefinition">Non-exit item content, separate from the cache marker definition.</param>
        /// <param name="reward">The exact newly revealed item on completion, otherwise null.</param>
        /// <param name="instanceId">Stable run/boundary identity predicted by the owning pickup query; null retains board-only compatibility identity.</param>
        /// <returns>False without mutation for a missing/invalid/already revealed source.</returns>
        public bool TryWorkCache(EntityId cacheId, int work, int requiredWork, BoardEntityDefinition rewardDefinition,
            out CacheRewardItem reward, string instanceId = null)
        {
            if (work <= 0) throw new ArgumentOutOfRangeException(nameof(work));
            if (requiredWork <= 0) throw new ArgumentOutOfRangeException(nameof(requiredWork));
            if (rewardDefinition == null) throw new ArgumentNullException(nameof(rewardDefinition));
            reward = null;
            if (!TryGetEntity(cacheId, out BoardEntityState cache) || cache.Definition.Layer != BoardLayer.Item ||
                cache.Definition.Traits.IsExit || HasRevealedCache(cacheId) || rewardDefinition.Layer != BoardLayer.Item ||
                rewardDefinition.Traits.IsExit || rewardDefinition.ContentId == cache.Definition.ContentId)
                return false;
            int remaining = requiredWork - Math.Min(requiredWork, GetCacheWork(cacheId));
            if (work < remaining) { cacheWork[cacheId] = requiredWork - remaining + work; return true; }
            reward = new CacheRewardItem(cache, rewardDefinition, instanceId);
            cacheWork.Remove(cacheId);
            cacheRewards.Add(cacheId, reward);
            entitiesById[cacheId] = reward.Entity;
            return true;
        }

        /// <summary>Creates one visible pit only on free walkable non-exit terrain; no entity, terrain or resource is removed.</summary>
        /// <param name="terrainId">Exact terrain selected by a validated digging action.</param>
        /// <param name="lifetimeTurns">Positive number of subsequent accepted commands before expiration.</param>
        /// <returns>False without mutation if the terrain or any occupancy precondition is invalid.</returns>
        public bool TryCreatePit(EntityId terrainId, int lifetimeTurns)
        {
            if (lifetimeTurns <= 0) throw new ArgumentOutOfRangeException(nameof(lifetimeTurns));
            if (!CanCreatePit(terrainId)) return false;
            BoardEntityState terrain = entitiesById[terrainId];
            pits.Add(terrainId, new BoardPit(nextPitId++, terrainId, terrain.Position, lifetimeTurns));
            return true;
        }

        /// <summary>Checks pit occupancy and allocator preconditions without changing terrain or creating a pit.</summary>
        public bool CanCreatePit(EntityId terrainId) => TryGetEntity(terrainId, out BoardEntityState terrain) &&
            terrain.Definition.Layer == BoardLayer.Terrain && terrain.Definition.Traits.IsWalkable && !terrain.Definition.Traits.IsExit &&
            !pits.ContainsKey(terrainId) && !TryGetEntity(BoardLayer.Actor, terrain.Position, out _) &&
            !TryGetEntity(BoardLayer.Item, terrain.Position, out _) && !TryGetEntity(BoardLayer.Obstacle, terrain.Position, out _) &&
            nextPitId < long.MaxValue;

        /// <summary>Reads detached immutable pit snapshots in creation order; a fresh board has none.</summary>
        public IReadOnlyList<BoardPit> GetPits()
        {
            var result = new List<BoardPit>(pits.Values);
            result.Sort((left, right) => left.Id.CompareTo(right.Id));
            return result.AsReadOnly();
        }

        /// <summary>Reads the visible pit attached to the exact terrain cell, without creating or refreshing it.</summary>
        public bool TryGetPit(GridPosition position, out BoardPit pit)
        {
            pit = null;
            return TryGetEntity(BoardLayer.Terrain, position, out BoardEntityState terrain) && pits.TryGetValue(terrain.Id, out pit);
        }

        /// <summary>Records a supported Shambler's actual entry; only its executor calls this, never Listener or player movement.</summary>
        /// <returns>True only for a live enemy on an unoccupied pit, without damage or changing cadence.</returns>
        public bool TryTrapShambler(EntityId actorId, out BoardPit trapped)
        {
            trapped = null;
            if (!TryGetEntity(actorId, out BoardEntityState actor) || actor.Definition.Layer != BoardLayer.Actor ||
                !actor.Definition.Kind.Equals(EntityKind.Enemy) || !TryGetPit(actor.Position, out BoardPit pit) ||
                pit.TrappedActorId.HasValue)
                return false;
            trapped = new BoardPit(pit.Id, pit.TerrainId, pit.Position, pit.RemainingTurns, actorId);
            pits[pit.TerrainId] = trapped;
            return true;
        }

        /// <summary>Reads whether the same supported actor still occupies a live pit; displacement/removal releases it.</summary>
        public bool IsTrappedShambler(EntityId actorId) => TryGetEntity(actorId, out BoardEntityState actor) &&
            TryGetPit(actor.Position, out BoardPit pit) && pit.TrappedActorId.HasValue && pit.TrappedActorId.Value.Equals(actorId);

        private void ReleasePitActor(EntityId actorId)
        {
            foreach (BoardPit pit in GetPits())
                if (pit.TrappedActorId.HasValue && pit.TrappedActorId.Value.Equals(actorId))
                    pits[pit.TerrainId] = new BoardPit(pit.Id, pit.TerrainId, pit.Position, pit.RemainingTurns);
        }

        /// <summary>Ages only pits that existed before an accepted command; fresh pits keep their full published lifetime.</summary>
        /// <param name="throughId">Last pit ID captured before command resolution; negative values age nothing.</param>
        public void AdvancePitLifetime(long throughId)
        {
            foreach (BoardPit pit in GetPits())
            {
                if (pit.Id > throughId) continue;
                if (pit.RemainingTurns == 1) pits.Remove(pit.TerrainId);
                else pits[pit.TerrainId] = new BoardPit(pit.Id, pit.TerrainId, pit.Position, pit.RemainingTurns - 1, pit.TrappedActorId);
            }
        }

        /// <summary>
        /// Moves an entity within its current layer when the destination is legal and unoccupied.
        /// A rejected move leaves both indexes and the entity state unchanged. Published plate/gate terrain is fixed;
        /// other successful moves recompute pressure and gate walkability before returning.
        /// </summary>
        /// <param name="id">The board-local entity identifier.</param>
        /// <param name="destination">The requested destination.</param>
        /// <returns><see langword="true"/> when the entity occupies the destination; otherwise, <see langword="false"/>.</returns>
        public bool TryMove(EntityId id, GridPosition destination)
        {
            if (!Bounds.Contains(destination) ||
                !entitiesById.TryGetValue(id, out BoardEntityState entity))
            {
                return false;
            }

            if (entity.Position.Equals(destination))
                return true;

            if (IsBoundPlateGate(id)) return false;
            Dictionary<GridPosition, EntityId> layer = entityIdsByLayer[entity.Definition.Layer];
            if (layer.ContainsKey(destination))
                return false;

            BoardEntityState movedEntity = entity.WithPosition(destination);
            pits.Remove(id);
            ReleasePitActor(id);
            layer.Remove(entity.Position);
            layer.Add(destination, id);
            entitiesById[id] = movedEntity;
            RecomputePlateGates();
            return true;
        }

        /// <summary>Checks a single cardinal obstacle push and player advance without changing either occupancy layer.</summary>
        /// <param name="playerId">An existing player actor.</param>
        /// <param name="obstacleId">An adjacent non-walkable interactive obstacle; content opt-in belongs to the command's action.</param>
        /// <returns>True only when both terrain cells are walkable non-exits, the target cell has no actor/item, and the destination has no obstacle/actor/item.</returns>
        public bool CanPush(EntityId playerId, EntityId obstacleId) =>
            TryGetPush(playerId, obstacleId, out _, out _, out _);

        /// <summary>Atomically moves one obstacle away and the player into its former cell; rejection changes no index or entity.</summary>
        /// <remarks>Does not push a chain, collect an item, consume resources or resolve a turn.
        /// Pressure/gates recompute once after both positions commit; transitions are retained for the turn layer.</remarks>
        /// <returns>True only when both positions have committed under the same preconditions as CanPush.</returns>
        public bool TryPush(EntityId playerId, EntityId obstacleId)
        {
            if (!TryGetPush(playerId, obstacleId, out BoardEntityState player, out BoardEntityState obstacle, out GridPosition destination))
                return false;
            BoardEntityState movedPlayer = player.WithPosition(obstacle.Position);
            BoardEntityState movedObstacle = obstacle.WithPosition(destination);
            Dictionary<GridPosition, EntityId> actors = entityIdsByLayer[BoardLayer.Actor];
            Dictionary<GridPosition, EntityId> obstacles = entityIdsByLayer[BoardLayer.Obstacle];
            actors.Remove(player.Position);
            obstacles.Remove(obstacle.Position);
            actors.Add(obstacle.Position, player.Id);
            obstacles.Add(destination, obstacle.Id);
            entitiesById[player.Id] = movedPlayer;
            entitiesById[obstacle.Id] = movedObstacle;
            ReleasePitActor(player.Id);
            RecomputePlateGates();
            return true;
        }

        private bool TryGetPush(EntityId playerId, EntityId obstacleId, out BoardEntityState player,
            out BoardEntityState obstacle, out GridPosition destination)
        {
            player = null;
            obstacle = null;
            destination = default;
            if (!TryGetEntity(playerId, out player) || player.Definition.Layer != BoardLayer.Actor ||
                !player.Definition.Kind.Equals(EntityKind.Player) || !TryGetEntity(obstacleId, out obstacle) ||
                obstacle.Definition.Layer != BoardLayer.Obstacle || obstacle.Definition.Traits.IsWalkable ||
                !obstacle.Definition.Traits.IsInteractable || player.Position.ManhattanDistance(obstacle.Position) != 1)
                return false;
            Direction direction = obstacle.Position.X > player.Position.X ? Direction.East :
                obstacle.Position.X < player.Position.X ? Direction.West :
                obstacle.Position.Y > player.Position.Y ? Direction.North : Direction.South;
            try { destination = obstacle.Position.Move(direction); }
            catch (OverflowException) { return false; }
            if (!Bounds.Contains(destination) ||
                !TryGetEntity(BoardLayer.Terrain, obstacle.Position, out BoardEntityState beneath) ||
                !beneath.Definition.Traits.IsWalkable || beneath.Definition.Traits.IsExit ||
                !TryGetEntity(BoardLayer.Terrain, destination, out BoardEntityState terrain) ||
                !terrain.Definition.Traits.IsWalkable || terrain.Definition.Traits.IsExit ||
                TryGetEntity(BoardLayer.Actor, obstacle.Position, out _) || TryGetEntity(BoardLayer.Item, obstacle.Position, out _) ||
                TryGetEntity(BoardLayer.Obstacle, destination, out _) || TryGetEntity(BoardLayer.Actor, destination, out _) ||
                TryGetEntity(BoardLayer.Item, destination, out _))
                return false;
            return true;
        }

        /// <summary>
        /// Finds an entity by its board-local identifier.
        /// </summary>
        /// <param name="id">The board-local entity identifier.</param>
        /// <param name="entity">The entity state when found; otherwise, <see langword="null"/>.</param>
        /// <returns><see langword="true"/> when the entity exists.</returns>
        public bool TryGetEntity(EntityId id, out BoardEntityState entity)
        {
            return entitiesById.TryGetValue(id, out entity);
        }

        /// <summary>
        /// Finds the entity occupying one layer at a position.
        /// </summary>
        /// <param name="layer">The layer to query.</param>
        /// <param name="position">The position to query.</param>
        /// <param name="entity">The entity state when found; otherwise, <see langword="null"/>.</param>
        /// <returns><see langword="true"/> when that layer cell is occupied.</returns>
        public bool TryGetEntity(BoardLayer layer, GridPosition position, out BoardEntityState entity)
        {
            entity = null;
            return Bounds.Contains(position) &&
                entityIdsByLayer.TryGetValue(layer, out Dictionary<GridPosition, EntityId> layerEntities) &&
                layerEntities.TryGetValue(position, out EntityId id) &&
                entitiesById.TryGetValue(id, out entity);
        }

        /// <summary>
        /// Gets a detached read-only snapshot of entities at a position in terrain, obstacle, item, actor order.
        /// </summary>
        /// <param name="position">The legal board position to query.</param>
        /// <returns>A fixed-order read-only snapshot containing at most one entity per layer.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="position"/> is outside the board.</exception>
        public IReadOnlyList<BoardEntityState> GetEntitiesAt(GridPosition position)
        {
            Bounds.RequireContains(position);
            var result = new List<BoardEntityState>(Layers.Length);
            foreach (BoardLayer layer in Layers)
            {
                if (TryGetEntity(layer, position, out BoardEntityState entity))
                    result.Add(entity);
            }

            return result.AsReadOnly();
        }

        /// <summary>
        /// Gets a detached read-only snapshot of all entities ordered by identifier.
        /// </summary>
        /// <returns>A read-only snapshot whose order is independent of insertion order.</returns>
        public IReadOnlyList<BoardEntityState> GetEntities()
        {
            var result = new List<BoardEntityState>(entitiesById.Values);
            result.Sort((left, right) => left.Id.CompareTo(right.Id));
            return result.AsReadOnly();
        }

        /// <summary>
        /// Creates an independent board with equivalent values and no shared mutable collections.
        /// </summary>
        /// <returns>An independent board snapshot.</returns>
        public BoardState Clone()
        {
            var clone = new BoardState(Bounds);
            foreach (BoardEntityState entity in GetEntities())
            {
                clone.TryAdd(new BoardEntityState(entity.Id, entity.Definition, entity.Position));
            }

            foreach (var noise in activeNoises)
            {
                clone.activeNoises.Add(noise);
            }
            foreach (var progress in obstacleWork)
                clone.obstacleWork.Add(progress.Key, progress.Value);
            foreach (var pit in pits)
                clone.pits.Add(pit.Key, pit.Value);
            foreach (var progress in cacheWork)
                clone.cacheWork.Add(progress.Key, progress.Value);
            foreach (var reward in cacheRewards)
                clone.cacheRewards.Add(reward.Key, reward.Value);
            foreach (var item in groundItems)
                clone.groundItems.Add(item.Key, item.Value);
            clone.PickupRevision = PickupRevision;
            foreach (var tool in groundTools)
                clone.groundTools.Add(tool.Key, tool.Value);
            clone.nextPitId = nextPitId;
            clone.nextNoiseId = nextNoiseId;
            foreach (var listener in listenerNoises)
                clone.listenerNoises.Add(listener.Key, listener.Value);
            clone.plateDefinitions.AddRange(plateDefinitions);
            clone.gateDefinitions.AddRange(gateDefinitions);
            foreach (var plate in pressurePlates) clone.pressurePlates.Add(plate.Key, plate.Value);
            foreach (var gate in plateGates) clone.plateGates.Add(gate.Key, gate.Value);
            clone.plateGateChanges.AddRange(plateGateChanges);
            clone.plateGatesConfigured = plateGatesConfigured;

            return clone;
        }

        /// <summary>
        /// Registers a live enemy to remember future audible emissions on this board only.
        /// Registration does not hear past signals, move the actor or replace any locked intent.
        /// </summary>
        /// <param name="actorId">The existing enemy actor, registered at most once.</param>
        /// <exception cref="ArgumentException">The identity is not a live enemy actor or is already registered.</exception>
        public void RegisterListener(EntityId actorId)
        {
            if (!TryGetEntity(actorId, out BoardEntityState actor) || actor.Definition.Layer != BoardLayer.Actor ||
                !actor.Definition.Kind.Equals(EntityKind.Enemy) || listenerNoises.ContainsKey(actorId))
                throw new ArgumentException("A Listener requires one unique live enemy actor.", nameof(actorId));
            listenerNoises.Add(actorId, null);
        }

        /// <summary>
        /// Reads the latest noise heard at emission, using the exact immutable UI/hearing footprint.
        /// Newer emission IDs win even when quieter. A remembered source need not still exist;
        /// its target survives movement outside the footprint but not the noise's expiration.
        /// </summary>
        /// <param name="actorId">A board-registered Listener.</param>
        /// <param name="noise">The current immutable signal, or null when no active heard signal remains.</param>
        /// <returns>True only when that Listener remembers a currently active signal.</returns>
        public bool TryGetListenerNoise(EntityId actorId, out BoardNoise noise)
        {
            return listenerNoises.TryGetValue(actorId, out noise) && noise != null;
        }

        /// <summary>
        /// Emits a noise event from the specified position with the given strength and lifetime.
        /// The source is always audible. Orthogonal paths cost one per cell and require walkable
        /// terrain with no impassable obstacle; actors and items do not block. The footprint is
        /// frozen at emission and remains stable after board changes or removal of the source.
        /// </summary>
        /// <param name="sourceId">The source event identifier.</param>
        /// <param name="position">The emission position.</param>
        /// <param name="strength">The maximum number of orthogonal steps from the source.</param>
        /// <param name="lifetimeTurns">The number of explicit lifetime advances before expiration; at least one.</param>
        /// <returns>The immutable noise snapshot.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="strength"/> is negative or <paramref name="lifetimeTurns"/> is less than 1.
        /// -or-
        /// <paramref name="position"/> is outside the board.
        /// </exception>
        public BoardNoise EmitNoise(EntityId sourceId, GridPosition position, int strength, int lifetimeTurns)
        {
            Bounds.RequireContains(position);
            if (strength < 0)
                throw new ArgumentOutOfRangeException(nameof(strength), "Strength must be non-negative.");
            if (lifetimeTurns <= 0)
                throw new ArgumentOutOfRangeException(nameof(lifetimeTurns), "Lifetime turns must be at least 1.");
            if (nextNoiseId == long.MaxValue)
                throw new InvalidOperationException("The board noise identifier sequence is exhausted.");

            var noise = new BoardNoise(nextNoiseId, sourceId, position, strength, lifetimeTurns, ComputeAudibleCells(position, strength));
            activeNoises.Add(noise);
            nextNoiseId++;
            foreach (EntityId listenerId in new List<EntityId>(listenerNoises.Keys))
                if (TryGetEntity(listenerId, out BoardEntityState listener) && noise.IsAudible(listener.Position))
                    listenerNoises[listenerId] = noise;
            return noise;
        }

        /// <summary>Computes the exact emission footprint without allocating an emission ID, aging noise or changing hearing.</summary>
        /// <param name="position">The in-bounds landing/source cell.</param>
        /// <param name="strength">Nonnegative orthogonal path budget, using the same terrain/obstacle rules as emission.</param>
        /// <returns>A detached coordinate-ordered footprint; later board changes cannot alter it.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The position is outside the board or strength is negative.</exception>
        public IReadOnlyList<GridPosition> PreviewNoise(GridPosition position, int strength)
        {
            Bounds.RequireContains(position);
            if (strength < 0) throw new ArgumentOutOfRangeException(nameof(strength));
            var cells = new List<GridPosition>(ComputeAudibleCells(position, strength));
            cells.Sort((left, right) => left.X != right.X ? left.X.CompareTo(right.X) : left.Y.CompareTo(right.Y));
            return cells.AsReadOnly();
        }

        /// <summary>Gets whether a synchronous accepted result can reserve this many monotonically identified emissions.</summary>
        /// <returns>False for a negative count or exhausted board sequence; this check reserves nothing.</returns>
        public bool CanEmitNoises(int count) => count >= 0 && count <= long.MaxValue - nextNoiseId;

        private HashSet<GridPosition> ComputeAudibleCells(GridPosition position, int strength)
        {
            var audibleCells = new HashSet<GridPosition> { position };
            var queue = new Queue<GridPosition>();
            queue.Enqueue(position);
            var visited = new HashSet<GridPosition> { position };
            var directions = new[] { Direction.North, Direction.East, Direction.West, Direction.South };
            int remainingDistance = strength;
            while (queue.Count > 0 && remainingDistance > 0)
            {
                int levelSize = queue.Count;
                for (int cellIndex = 0; cellIndex < levelSize; cellIndex++)
                {
                    GridPosition current = queue.Dequeue();
                    foreach (Direction direction in directions)
                    {
                        GridPosition neighbor;
                        try
                        {
                            neighbor = current.Move(direction);
                        }
                        catch (OverflowException)
                        {
                            continue;
                        }
                        if (!Bounds.Contains(neighbor) || !visited.Add(neighbor))
                            continue;
                        if (!TryGetEntity(BoardLayer.Terrain, neighbor, out BoardEntityState terrain) ||
                            !terrain.Definition.Traits.IsWalkable)
                        {
                            continue;
                        }
                        if (TryGetEntity(BoardLayer.Obstacle, neighbor, out BoardEntityState obstacle) &&
                            !obstacle.Definition.Traits.IsWalkable)
                        {
                            continue;
                        }
                        audibleCells.Add(neighbor);
                        queue.Enqueue(neighbor);
                    }
                }
                remainingDistance--;
            }

            return audibleCells;
        }

        /// <summary>
        /// Gets a detached read-only snapshot of active noise events ordered by emission.
        /// </summary>
        /// <returns>A read-only snapshot whose order is the emission order.</returns>
        public IReadOnlyList<BoardNoise> GetActiveNoises()
        {
            return new List<BoardNoise>(activeNoises).AsReadOnly();
        }

        /// <summary>
        /// Advances the lifetime of all active noise events by one turn.
        /// Noise events with RemainingTurns reaching zero are removed. Newer emissions can be
        /// excluded so a command never ages noise that it has just produced.
        /// </summary>
        /// <param name="newestIncludedId">Last pre-command emission ID, or the default for all active noise.</param>
        public void AdvanceNoiseLifetime(long newestIncludedId = long.MaxValue)
        {
            for (int noiseIndex = activeNoises.Count - 1; noiseIndex >= 0; noiseIndex--)
            {
                var noise = activeNoises[noiseIndex];
                if (noise.Id > newestIncludedId)
                    continue;
                if (noise.RemainingTurns > 1)
                {
                    activeNoises[noiseIndex] = new BoardNoise(noise.Id, noise.SourceId, noise.Position, noise.Strength, noise.RemainingTurns - 1, noise.AudibleCells);
                }
                else if (noise.RemainingTurns == 1)
                {
                    activeNoises.RemoveAt(noiseIndex);
                }
            }
            foreach (EntityId listenerId in new List<EntityId>(listenerNoises.Keys))
            {
                BoardNoise remembered = listenerNoises[listenerId];
                if (remembered == null)
                    continue;
                listenerNoises[listenerId] = activeNoises.Find(noise => noise.Id == remembered.Id);
            }
        }
    }
}