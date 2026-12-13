using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.Session;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Resolution;
using UnityEngine;
using EntityId = HallowBlaze.Core.Board.Primitives.EntityId;

namespace HallowBlaze.Presentation.Runtime
{
    /// <summary>
    /// Owns one live board's authoritative domain state, resolver, and Unity view bindings.
    /// The runtime is reconstructed for every board and is never persisted. Its resolver opts
    /// into the prototype action noise profile; a new board starts without active noise.
    /// </summary>
    public sealed class BoardRuntime : IDisposable
    {
        private readonly Dictionary<EntityId, GameObject> mutableViews;
        private readonly ReadOnlyDictionary<EntityId, GameObject> readOnlyViews;
        private readonly List<ShamblerState> mutableEnemies;
        private readonly ReadOnlyCollection<ShamblerState> readOnlyEnemies;
        private readonly List<ListenerState> mutableListeners;
        private readonly ReadOnlyCollection<ListenerState> readOnlyListeners;
        private BoardRequest request;
        private RunState runState;
        private BoardState boardState;
        private TurnController controller;
        private bool isDisposed;

        internal BoardRuntime(
            BoardRequest request,
            RunState runState,
            BoardState boardState,
            EntityId playerId,
            Dictionary<EntityId, GameObject> views,
            IEnumerable<ShamblerState> enemies,
            IEnumerable<ListenerState> listeners = null,
            ToolUseQuery tools = null,
            bool snowFloor = false)
        {
            this.request = request ?? throw new ArgumentNullException(nameof(request));
            this.runState = runState ?? throw new ArgumentNullException(nameof(runState));
            this.boardState = boardState ?? throw new ArgumentNullException(nameof(boardState));
            mutableViews = views ?? throw new ArgumentNullException(nameof(views));
            readOnlyViews = new ReadOnlyDictionary<EntityId, GameObject>(mutableViews);
            mutableEnemies = new List<ShamblerState>(EnemyInitiativeOrder.Create(enemies));
            readOnlyEnemies = mutableEnemies.AsReadOnly();
            mutableListeners = new List<ListenerState>(listeners ?? Array.Empty<ListenerState>());
            mutableListeners.Sort((left, right) => left.ActorId.CompareTo(right.ActorId));
            readOnlyListeners = mutableListeners.AsReadOnly();
            PlayerId = playerId;
            var enemyPhases = new MixedEnemyTurnPhases(readOnlyEnemies, readOnlyListeners);
            foreach (ListenerState listener in readOnlyListeners)
                boardState.RegisterListener(listener.ActorId);
            enemyPhases.PlanInitialIntents(boardState, playerId);
            ClearingRules = AxeContent.LoadRules();
            DiggingRules = ShovelContent.LoadRules();
            Interactions = ShovelContent.CreateInteractions(ClearingRules, DiggingRules);
            Tools = tools ?? ShovelContent.CreateTools(ClearingRules, DiggingRules);
            Pickups = new ToolPickupQuery();
            GroundPickupContent.Bind(boardState, runState);
            GroundPickups = new GroundPickupQuery(Interactions, Tools);
            QuickPockets = new QuickPocketQuery();
            controller = new TurnController(boardState, runState, playerId,
                new TurnResolver(ActionNoiseProfile.Prototype, Interactions, Tools, Pickups, snowFloor), enemyPhases.Handlers);
        }

        /// <summary>Gets whether this runtime has released its controller and view bindings.</summary>
        public bool IsDisposed => isDisposed;

        /// <summary>Gets the immutable request that identifies this board instance.</summary>
        /// <exception cref="ObjectDisposedException">The board runtime has been disposed.</exception>
        public BoardRequest Request
        {
            get
            {
                EnsureActive();
                return request;
            }
        }

        /// <summary>Gets the active run referenced by this board without taking ownership of its persistence.</summary>
        /// <exception cref="ObjectDisposedException">The board runtime has been disposed.</exception>
        public RunState RunState
        {
            get
            {
                EnsureActive();
                return runState;
            }
        }

        /// <summary>Gets the sole authoritative gameplay board for this runtime.</summary>
        /// <exception cref="ObjectDisposedException">The board runtime has been disposed.</exception>
        public BoardState BoardState
        {
            get
            {
                EnsureActive();
                return boardState;
            }
        }

        /// <summary>Gets the stable board-local identifier assigned to the player.</summary>
        public EntityId PlayerId { get; }

        /// <summary>Gets the immutable action catalog shared by target preview and the sole resolver.</summary>
        public InteractionQuery Interactions { get; }

        /// <summary>Gets immutable opt-in soft obstacle rules shared by manual/axe actions and progress presentation.</summary>
        public ObstacleClearingRules ClearingRules { get; }

        /// <summary>Gets immutable explicit cache/pit rules shared by preview, resolver and visible remaining-work/lifetime labels.</summary>
        public ShovelRules DiggingRules { get; }

        /// <summary>Gets the exact tool behavior catalog and cost policy shared by preview and the sole resolver.</summary>
        public ToolUseQuery Tools { get; }

        /// <summary>Gets the same conscious equipment-transfer rules used by the picker and central resolver.</summary>
        public ToolPickupQuery Pickups { get; }
        /// <summary>Gets shared read-only consumable decisions for entry and item-producing interactions.</summary>
        public GroundPickupQuery GroundPickups { get; }
        /// <summary>Gets read-only pocket snapshots for the central resolver's supported composite contracts.</summary>
        public QuickPocketQuery QuickPockets { get; }

        /// <summary>Gets the single command resolver owned for this board lifetime.</summary>
        /// <exception cref="ObjectDisposedException">The board runtime has been disposed.</exception>
        public TurnController Controller
        {
            get
            {
                EnsureActive();
                return controller;
            }
        }

        /// <summary>Gets a read-only mapping from authoritative entity IDs to their Unity views.</summary>
        /// <exception cref="ObjectDisposedException">The board runtime has been disposed.</exception>
        public IReadOnlyDictionary<EntityId, GameObject> Views
        {
            get
            {
                EnsureActive();
                return readOnlyViews;
            }
        }

        /// <summary>
        /// Gets the structurally read-only roster in ascending initiative order. States remain owned
        /// by the controller; presentation may read retained plans but must not consume, lock, or reset them.
        /// Initial plans already exist before this runtime is published. Disposal empties captured rosters.
        /// </summary>
        /// <exception cref="ObjectDisposedException">The board runtime has been disposed.</exception>
        public IReadOnlyList<ShamblerState> Enemies
        {
            get
            {
                EnsureActive();
                return readOnlyEnemies;
            }
        }

        /// <summary>Gets the separate read-only Listener roster; hearing memory remains owned by BoardState.</summary>
        /// <exception cref="ObjectDisposedException">This runtime has been disposed.</exception>
        public IReadOnlyList<ListenerState> Listeners
        {
            get
            {
                EnsureActive();
                return readOnlyListeners;
            }
        }

        /// <summary>Releases resolver and enemy roster ownership and clears borrowed view references without destroying views.</summary>
        public void Dispose()
        {
            if (isDisposed)
                return;

            isDisposed = true;
            mutableViews.Clear();
            mutableEnemies.Clear();
            mutableListeners.Clear();
            controller = null;
            boardState = null;
            runState = null;
            request = null;
        }

        private void EnsureActive()
        {
            if (isDisposed)
                throw new ObjectDisposedException(nameof(BoardRuntime));
        }
    }
}
