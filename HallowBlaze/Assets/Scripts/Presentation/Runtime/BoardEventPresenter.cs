using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.Session;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;
using HallowBlaze.Core.Turns.Resolution;
using HallowBlaze.Presentation.Runtime.Interaction;
using HallowBlaze.Presentation.Runtime.Noise;
using UnityEngine;
using EntityId = HallowBlaze.Core.Board.Primitives.EntityId;

namespace HallowBlaze.Presentation.Runtime
{
    /// <summary>Receives authoritative current resources, never event deltas or a mutable gameplay owner.</summary>
    public interface IRunHud
    {
        /// <summary>Replaces displayed resource values with the latest RunState values.</summary>
        /// <param name="health">Current run health.</param>
        /// <param name="satiety">Current run satiety after complete domain resolution.</param>
        void Refresh(int health, int satiety);
    }

    /// <summary>Retains positive applied resource gains separately from totals until the next accepted replay or disposal.</summary>
    public interface ITurnResourceGains
    {
        /// <summary>Accumulates actual positive restoration, never a configured reward or net final-minus-initial difference.</summary>
        /// <param name="health">Applied health restored; zero leaves health feedback unchanged.</param>
        /// <param name="satiety">Applied satiety restored, excluding waste; zero leaves feedback unchanged.</param>
        void AddResourceGains(int health, int satiety);
        /// <summary>Clears only transient gains without changing displayed totals, resources or another input owner.</summary>
        void ClearResourceGains();
    }

    /// <summary>Presents stable rejection and informational feedback without applying gameplay effects.</summary>
    public interface ITurnFeedback
    {
        /// <summary>Shows the domain's stable, cost-free rejection reason.</summary>
        void ShowRejection(CommandRejectionCode reason);
        /// <summary>Shows Wait or interaction feedback without moving views or changing resources.</summary>
        void ShowEvent(GameEvent gameEvent);
    }

    /// <summary>Owns full authored player-step playback independently of interpolation; instant steps are silent.</summary>
    public interface IPlayerStepAudio
    {
        /// <summary>Starts one full non-looping cue for animated movement, without cutting it at movement completion.</summary>
        /// <param name="duration">Movement presentation duration in seconds; zero requests silence, not a deferred cue.</param>
        void BeginStep(float duration);
        /// <summary>Stops only this player's current step cue on cancellation, recovery or disposal.</summary>
        void StopStep();
    }

    /// <summary>The injectable guarded lifecycle boundary for ordered terminal events.</summary>
    public interface IBoardOutcomeSink
    {
        /// <summary>
        /// Receives ExitReached, PlayerStarved or PlayerDied only at its ordered replay position.
        /// Implementations must guard the active board identity and reject stale/duplicate outcomes without effects.
        /// </summary>
        /// <param name="request">The exact runtime request whose already-resolved outcome is being presented.</param>
        /// <param name="outcome">The existing terminal domain event; never recompute rules from views.</param>
        /// <returns>Whether the lifecycle owner accepted this outcome.</returns>
        bool TryNotify(BoardRequest request, GameEvent outcome);
    }

    /// <summary>
    /// Owns the reusable main-thread handlers and coordinator for registered board views.
    /// Animation affects only time: both modes use the same handlers and never mutate domain resources or occupancy.
    /// </summary>
    public sealed class BoardEventPresenter : IDisposable
    {
        private readonly BoardRuntime runtime;
        private readonly IRunHud hud;
        private readonly ITurnFeedback feedback;
        private readonly IBoardOutcomeSink outcomes;
        private readonly EnemyAttackPresenter attacks;
        private readonly EnemyIntentPresenter intents;
        private readonly Action<string> observeFact;
        private readonly Action<FactObservation> observeObservation;
        private readonly Dictionary<EntityId, (EnemyIntent Plan, GridPosition Source)> published =
            new Dictionary<EntityId, (EnemyIntent, GridPosition)>();
        private bool disposed;

        /// <summary>Composes isolated presentation; the caller synchronizes and releases Setup when ready.</summary>
        /// <param name="runtime">The active runtime; this presenter borrows rather than disposes it.</param>
        /// <param name="hud">Authoritative-value HUD sink.</param>
        /// <param name="feedback">Rejection and informational feedback sink.</param>
        /// <param name="outcomes">Guarded lifecycle sink for the active board.</param>
        /// <param name="diagnostic">Mandatory failure sink for unknown events and controlled faults.</param>
        /// <param name="moveDuration">Finite nonnegative movement duration in unscaled seconds.</param>
        /// <param name="intents">Optional unbound board-owned display. This presenter binds and closes its
        /// display lifetime, publishing at setup, recovery and completion without planning. Its GameObject is borrowed.</param>
        /// <param name="interactionInputAllowed">Optional production lifecycle permission for free target selection.</param>
        /// <param name="observeFact">Optional durable knowledge sink invoked only after presenting the corresponding actual noise or Shambler trap.</param>
        /// <param name="observeObservation">Optional typed mechanical observation sink for idempotent Field Notes discovery after actual replay.</param>
        /// <param name="itemSprite">Optional read-only lookup of existing item sprites; no new asset or definition is created.</param>
        /// <param name="checkpointTurn">Optional checkpoint callback after resolution, before any presentation animation.</param>
        /// <param name="refreshToolArt">Optional source-aware update of the already bound ground tool view.</param>
        /// <param name="onTurnPresented">Optional notification after successful turn replay, excluding rejected or recovered turns.</param>
        public BoardEventPresenter(BoardRuntime runtime, IRunHud hud, ITurnFeedback feedback,
            IBoardOutcomeSink outcomes, Action<PresentationDiagnostic> diagnostic, float moveDuration = 0.1f,
            EnemyIntentPresenter intents = null, Func<bool> interactionInputAllowed = null, Action<string> observeFact = null,
            Action<FactObservation> observeObservation = null, Func<string, Sprite> itemSprite = null, Action<TurnResult> checkpointTurn = null,
            Action<GameObject, GroundToolState> refreshToolArt = null, Action<TurnResult> onTurnPresented = null)
        {
            this.runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            this.hud = hud ?? throw new ArgumentNullException(nameof(hud));
            this.feedback = feedback ?? throw new ArgumentNullException(nameof(feedback));
            this.outcomes = outcomes ?? throw new ArgumentNullException(nameof(outcomes));
            this.intents = intents;
            this.observeFact = observeFact;
            this.observeObservation = observeObservation;
            if (float.IsNaN(moveDuration) || float.IsInfinity(moveDuration) || moveDuration < 0f)
                throw new ArgumentOutOfRangeException(nameof(moveDuration));
            MoveDuration = moveDuration;
            attacks = new EnemyAttackPresenter(runtime, hud, feedback, moveDuration);
            ObstacleDisplay = new ObstacleWorkPresenter(runtime);
            DiggingDisplay = new ShovelWorkPresenter(runtime);
            GroundToolsDisplay = new GroundToolPresenter(runtime, refreshToolArt);
            var noiseOwner = new GameObject("Board noise debug") { hideFlags = HideFlags.DontSave };
            NoiseDisplay = noiseOwner.AddComponent<BoardNoisePresenter>();
            NoiseDisplay.Bind(runtime.BoardState, () => disposed || runtime.IsDisposed || runtime.Controller.IsTerminal
                ? null : runtime.BoardState);
            Dispatcher = new OrderedEventDispatcher(diagnostic, SynchronizeFromState,
                () => (hud as ITurnResourceGains)?.ClearResourceGains());
            Coordinator = new CommandPresentationCoordinator(runtime, new PresentationGate(), Dispatcher,
                feedback.ShowRejection, result =>
                {
                    RefreshIntents();
                    NoiseDisplay.Refresh();
                    ObstacleDisplay.Refresh();
                    DiggingDisplay.Refresh();
                    GroundToolsDisplay.Refresh();
                }, accepted: checkpointTurn, presented: onTurnPresented);
            InventoryDisplay = new InventorySessionPresenter(runtime, Coordinator, interactionInputAllowed);
            var quickOwner = new GameObject("Quick pockets") { hideFlags = HideFlags.DontSave };
            QuickDisplay = quickOwner.AddComponent<QuickPocketPresenter>();
            QuickDisplay.Bind(runtime, Coordinator, interactionInputAllowed, pocketId => StoneAim.TryOpenPocket(pocketId));
            var pickupOwner = new GameObject("Ground pickup") { hideFlags = HideFlags.DontSave };
            PickupDisplay = pickupOwner.AddComponent<GroundPickupPresenter>();
            PickupDisplay.Bind(runtime, Coordinator, interactionInputAllowed, QuickDisplay.Complete);
            var aimOwner = new GameObject("Stone target") { hideFlags = HideFlags.DontSave };
            StoneAim = aimOwner.AddComponent<StoneAimPresenter>();
            StoneAim.Bind(runtime, this, interactionInputAllowed);
            var inventoryOwner = new GameObject("Inventory screen") { hideFlags = HideFlags.DontSave };
            InventoryScreen = inventoryOwner.AddComponent<InventoryScreenPresenter>();
            InventoryScreen.Bind(runtime, this, interactionInputAllowed, itemSprite);
            var interactionOwner = new GameObject("Board interaction") { hideFlags = HideFlags.DontSave };
            InteractionDisplay = interactionOwner.AddComponent<InteractionPresenter>();
            InteractionDisplay.Bind(runtime, Coordinator, interactionInputAllowed, command => SubmitAsync(command));
            if (intents != null)
                intents.Bind(runtime.BoardState, () => disposed || runtime.IsDisposed || runtime.Controller.IsTerminal
                    ? null : runtime.BoardState);
            Dispatcher.Register<EntityMovedEvent>(MoveAsync);
            Dispatcher.Register<BoulderPushedEvent>(PushAsync);
            Dispatcher.Register<PressurePlateChangedEvent>((gameEvent, token) =>
            {
                RequirePlateGateView(gameEvent.Plate.Definition.TerrainId).Present(gameEvent.Plate);
                return ShowFeedback(gameEvent);
            });
            Dispatcher.Register<GateChangedEvent>((gameEvent, token) =>
            {
                RequirePlateGateView(gameEvent.Gate.Definition.TerrainId).Present(gameEvent.Gate);
                return ShowFeedback(gameEvent);
            });
            Dispatcher.Register<EntityWaitedEvent>((gameEvent, token) => ShowFeedback(gameEvent));
            Dispatcher.Register<StoneThrownEvent>((gameEvent, token) =>
            {
                StoneAim.PresentImpact(gameEvent);
                RefreshHud();
                return ShowFeedback(gameEvent);
            });
            Dispatcher.Register<InteractionPerformedEvent>((gameEvent, token) => ShowFeedback(gameEvent));
            Dispatcher.Register<ToolUsedEvent>((gameEvent, token) => ShowFeedback(gameEvent));
            Dispatcher.Register<ToolChargeSpentEvent>((gameEvent, token) => ShowFeedback(gameEvent));
            Dispatcher.Register<ToolPickedUpEvent>((gameEvent, token) =>
            {
                GroundToolsDisplay.Refresh();
                RefreshHud();
                return ShowFeedback(gameEvent);
            });
            Dispatcher.Register<ObstacleWorkedEvent>((gameEvent, token) =>
            {
                ObstacleDisplay.Present(gameEvent);
                return ShowFeedback(gameEvent);
            });
            Dispatcher.Register<ItemCollectedEvent>((gameEvent, token) => HideItem(gameEvent));
            Dispatcher.Register<CacheWorkedEvent>((gameEvent, token) =>
            {
                DiggingDisplay.Refresh();
                return ShowFeedback(gameEvent);
            });
            Dispatcher.Register<PitCreatedEvent>((gameEvent, token) =>
            {
                DiggingDisplay.Refresh();
                return ShowFeedback(gameEvent);
            });
            Dispatcher.Register<ShamblerTrappedEvent>((gameEvent, token) =>
            {
                DiggingDisplay.Refresh();
                ShowFeedback(gameEvent);
                observeFact?.Invoke(ShamblerTrappedEvent.FactId);
                observeObservation?.Invoke(FactObservation.ShamblerTrappedPresented);
                return Task.CompletedTask;
            });
            Dispatcher.Register<ListenerInvestigatedEvent>((gameEvent, token) =>
            {
                ShowFeedback(gameEvent);
                observeObservation?.Invoke(FactObservation.ListenerInvestigationPresented);
                return Task.CompletedTask;
            });
            Dispatcher.Register<FoodRestoredEvent>((gameEvent, token) => RefreshFood(gameEvent));
            Dispatcher.Register<GroundPickupResolvedEvent>((gameEvent, token) =>
            {
                RefreshHud();
                if (gameEvent.Applied > 0)
                    (hud as ITurnResourceGains)?.AddResourceGains(gameEvent.ResourceId == "health" ? gameEvent.Applied : 0,
                        gameEvent.ResourceId == "satiety" ? gameEvent.Applied : 0);
                return ShowFeedback(gameEvent);
            });
            Dispatcher.Register<InventoryItemActionEvent>((gameEvent, token) =>
            {
                RefreshHud();
                (hud as ITurnResourceGains)?.AddResourceGains(
                    gameEvent.ResourceId == InventoryItemActionEvent.Health ? gameEvent.Applied : 0,
                    gameEvent.ResourceId == InventoryItemActionEvent.Satiety ? gameEvent.Applied : 0);
                return ShowFeedback(gameEvent);
            });
            Dispatcher.Register<InventoryCommittedEvent>((gameEvent, token) => ShowFeedback(gameEvent));
            Dispatcher.Register<QuickItemUsedEvent>((gameEvent, token) =>
            {
                RefreshHud();
                (hud as ITurnResourceGains)?.AddResourceGains(
                    gameEvent.ResourceId == InventoryItemActionEvent.Health ? gameEvent.Applied : 0,
                    gameEvent.ResourceId == InventoryItemActionEvent.Satiety ? gameEvent.Applied : 0);
                return ShowFeedback(gameEvent);
            });
            Dispatcher.Register<HealthRestoredEvent>((gameEvent, token) =>
            {
                RefreshHud();
                (hud as ITurnResourceGains)?.AddResourceGains(gameEvent.Amount, 0);
                return ShowFeedback(gameEvent);
            });
            Dispatcher.Register<ActionCostAppliedEvent>((gameEvent, token) => RefreshHud());
            Dispatcher.Register<NoiseEvent>((gameEvent, token) =>
            {
                NoiseDisplay.Refresh();
                ShowFeedback(gameEvent);
                if (gameEvent.ObservedFactId != null) observeFact?.Invoke(gameEvent.ObservedFactId);
                if (gameEvent.ObservedFactId == ObstacleClearingRules.AxeNoiseFactId)
                    observeObservation?.Invoke(FactObservation.AxeNoisePresented);
                return Task.CompletedTask;
            });
            Dispatcher.Register<EnemyAttackResolvedEvent>((gameEvent, token) =>
            {
                attacks.AnimationsEnabled = AnimationsEnabled;
                return attacks.ReplayAsync(gameEvent, token);
            });
            Dispatcher.Register<ExitReachedEvent>((gameEvent, token) => NotifyOutcome(gameEvent));
            Dispatcher.Register<PlayerStarvedEvent>((gameEvent, token) => NotifyOutcome(gameEvent));
            Dispatcher.Register<PlayerDiedEvent>((gameEvent, token) => NotifyOutcome(gameEvent));
        }

        /// <summary>Gets the one command path borrowing the runtime's existing controller.</summary>
        public CommandPresentationCoordinator Coordinator { get; }
        /// <summary>Gets the minimal modal bag draft adapter; final B/grid/hotbar presentation belongs to M10.7.</summary>
        public InventorySessionPresenter InventoryDisplay { get; }
        /// <summary>Gets the board-owned PC bag/pickup UI; it edits only the existing draft and command proposal owners.</summary>
        public InventoryScreenPresenter InventoryScreen { get; }
        /// <summary>Gets the shared free stone-cell target owner for pockets, backpack and ground pickup.</summary>
        public StoneAimPresenter StoneAim { get; }
        /// <summary>Gets the extensible registry; future concrete events can register handlers before replay.</summary>
        public OrderedEventDispatcher Dispatcher { get; }
        /// <summary>Gets this presenter's owned debug hearing display; snapshots are never recomputed by presentation.</summary>
        public BoardNoisePresenter NoiseDisplay { get; }
        /// <summary>Gets the owned free target picker, sharing this runtime's query and command gate.</summary>
        public InteractionPresenter InteractionDisplay { get; }
        /// <summary>Gets the owned domain-progress display and view-only clearing feedback adapter.</summary>
        public ObstacleWorkPresenter ObstacleDisplay { get; }
        /// <summary>Gets the owned marked-cache, diggable-ground and temporary-pit overlay with non-color lifetime/hold labels.</summary>
        public ShovelWorkPresenter DiggingDisplay { get; }
        /// <summary>Gets the owned exact-definition/charge display for ground tools and displaced replacements.</summary>
        public GroundToolPresenter GroundToolsDisplay { get; }
        /// <summary>Gets or sets whether movement and attacks animate; false uses the same handlers with zero visual delay.</summary>
        public bool AnimationsEnabled { get; set; } = true;
        /// <summary>Gets movement duration in unscaled seconds; zero completes synchronously in either mode.</summary>
        public float MoveDuration { get; }

        /// <summary>
        /// Resynchronizes all surviving registered views and HUD from authoritative state without replaying outcomes.
        /// Removed entities are hidden, existing entities are snapped and activated, and Z is presentation-owned.
        /// Publishes retained plans without planning; recovery and completion deduplicate the same batch.
        /// Terminal/disposed lifetimes clear intents, and a disposed runtime is not read.
        /// Missing views are reported after other views, HUD and intents are recovered.
        /// </summary>
        public void SynchronizeFromState()
        {
            StoneAim?.Synchronize();
            (feedback as IPlayerStepAudio)?.StopStep();
            (hud as ITurnResourceGains)?.ClearResourceGains();
            if (disposed || runtime.IsDisposed)
            {
                attacks.Dispose();
                CloseIntents();
                NoiseDisplay.Dispose();
                ObstacleDisplay.Dispose();
                DiggingDisplay.Dispose();
                GroundToolsDisplay.Dispose();
                return;
            }
            foreach (GameObject view in runtime.Views.Values)
                if (view != null)
                    view.GetComponent<IEnemyAttackView>()?.StopAttack();
            var errors = new List<Exception>();
            foreach (var binding in runtime.Views)
            {
                try
                {
                    GameObject view = RequireView(binding.Key);
                    bool exists = runtime.BoardState.TryGetEntity(binding.Key, out BoardEntityState entity);
                    if (exists)
                        view.transform.position = Position(entity.Position, view.transform.position.z);
                    view.SetActive(exists);
                }
                catch (Exception error) { errors.Add(error); }
            }
            try { RefreshHud(); }
            catch (Exception error) { errors.Add(error); }
            try { RefreshIntents(); }
            catch (Exception error) { errors.Add(error); }
            try { NoiseDisplay.Refresh(); }
            catch (Exception error) { errors.Add(error); }
            try { ObstacleDisplay.Refresh(); }
            catch (Exception error) { errors.Add(error); }
            try { DiggingDisplay.Refresh(); }
            catch (Exception error) { errors.Add(error); }
            try { GroundToolsDisplay.Refresh(); }
            catch (Exception error) { errors.Add(error); }
            try
            {
                foreach (PressurePlateState plate in runtime.BoardState.GetPressurePlates()) RequirePlateGateView(plate.Definition.TerrainId).Present(plate);
                foreach (GateState gate in runtime.BoardState.GetGates()) RequirePlateGateView(gate.Definition.TerrainId).Present(gate);
            }
            catch (Exception error) { errors.Add(error); }
            if (errors.Count != 0)
                throw new AggregateException("Registered views or HUD could not be fully synchronized.", errors);
        }

        private void RefreshIntents()
        {
            if (ReferenceEquals(intents, null))
                return;
            if (disposed || runtime.IsDisposed || runtime.Controller.IsTerminal)
            {
                CloseIntents();
                return;
            }
            if (intents == null || intents.IsDisposed)
                throw new InvalidOperationException("The active board's required intent display is unavailable.");
            var live = new List<ShamblerState>();
            var liveListeners = new List<ListenerState>();
            var next = new Dictionary<EntityId, (EnemyIntent Plan, GridPosition Source)>();
            bool unchanged = true;
            foreach (ShamblerState enemy in runtime.Enemies)
            {
                if (!runtime.BoardState.TryGetEntity(enemy.ActorId, out BoardEntityState entity))
                    continue;
                live.Add(enemy);
                next.Add(enemy.ActorId, (enemy.LockedIntent, entity.Position));
                unchanged &= published.TryGetValue(enemy.ActorId, out var previous) &&
                    ReferenceEquals(previous.Plan, enemy.LockedIntent) && previous.Source.Equals(entity.Position) &&
                    intents.Views.TryGetValue(enemy.ActorId, out EnemyIntentView view) &&
                    view != null && view.gameObject.activeInHierarchy;
            }
            foreach (ListenerState listener in runtime.Listeners)
            {
                if (!runtime.BoardState.TryGetEntity(listener.ActorId, out BoardEntityState entity))
                    continue;
                liveListeners.Add(listener);
                next.Add(listener.ActorId, (listener.LockedIntent, entity.Position));
                unchanged &= published.TryGetValue(listener.ActorId, out var previous) &&
                    ReferenceEquals(previous.Plan, listener.LockedIntent) && previous.Source.Equals(entity.Position) &&
                    intents.Views.TryGetValue(listener.ActorId, out EnemyIntentView view) &&
                    view != null && view.gameObject.activeInHierarchy;
            }
            if (unchanged && published.Count == next.Count && intents.Views.Count == next.Count)
                return;
            intents.Publish(runtime.BoardState, live, liveListeners);
            published.Clear();
            foreach (var entry in next)
                published.Add(entry.Key, entry.Value);
        }

        private void CloseIntents()
        {
            if (intents != null)
                intents.Dispose();
            published.Clear();
        }

        private async Task MoveAsync(EntityMovedEvent gameEvent, CancellationToken token)
        {
            GameObject view = RequireView(gameEvent.EntityId);
            if (!runtime.BoardState.TryGetEntity(gameEvent.EntityId, out BoardEntityState entity) ||
                !entity.Position.Equals(gameEvent.To))
                throw new InvalidOperationException("Move event disagrees with authoritative position: " + gameEvent.EntityId);
            Vector3 origin = view.transform.position;
            Vector3 target = Position(entity.Position, origin.z);
            IPlayerStepAudio stepAudio = gameEvent.EntityId.Equals(runtime.PlayerId) ? feedback as IPlayerStepAudio : null;
            stepAudio?.BeginStep(AnimationsEnabled ? MoveDuration : 0f);
            try
            {
                if (AnimationsEnabled && MoveDuration > 0f)
                {
                    float elapsed = 0f;
                    while (elapsed < MoveDuration)
                    {
                        await Task.Yield();
                        token.ThrowIfCancellationRequested();
                        if (runtime.IsDisposed || view == null)
                            throw new InvalidOperationException("The board or moving view was disposed during presentation.");
                        elapsed += Time.unscaledDeltaTime;
                        view.transform.position = Vector3.Lerp(origin, target, Mathf.Clamp01(elapsed / MoveDuration));
                    }
                }
                token.ThrowIfCancellationRequested();
                view.transform.position = target;
                if (!runtime.BoardState.TryGetEntity(gameEvent.EntityId, out entity) || !entity.Position.Equals(gameEvent.To))
                    throw new InvalidOperationException("Authoritative position changed during presentation: " + gameEvent.EntityId);
                feedback.ShowEvent(gameEvent);
            }
            catch { stepAudio?.StopStep(); throw; }
        }

        private async Task PushAsync(BoulderPushedEvent gameEvent, CancellationToken token)
        {
            GameObject playerView = RequireView(gameEvent.PlayerId);
            GameObject boulderView = RequireView(gameEvent.BoulderId);
            ValidatePushPositions(gameEvent);
            Vector3 playerOrigin = playerView.transform.position;
            Vector3 boulderOrigin = boulderView.transform.position;
            Vector3 playerTarget = Position(gameEvent.PlayerTo, playerOrigin.z);
            Vector3 boulderTarget = Position(gameEvent.BoulderTo, boulderOrigin.z);
            IPlayerStepAudio stepAudio = feedback as IPlayerStepAudio;
            stepAudio?.BeginStep(AnimationsEnabled ? MoveDuration : 0f);
            try
            {
                if (AnimationsEnabled && MoveDuration > 0f)
                {
                    float elapsed = 0f;
                    while (elapsed < MoveDuration)
                    {
                        await Task.Yield();
                        token.ThrowIfCancellationRequested();
                        if (runtime.IsDisposed || playerView == null || boulderView == null)
                            throw new InvalidOperationException("A push participant was disposed during presentation.");
                        elapsed += Time.unscaledDeltaTime;
                        float progress = Mathf.Clamp01(elapsed / MoveDuration);
                        playerView.transform.position = Vector3.Lerp(playerOrigin, playerTarget, progress);
                        boulderView.transform.position = Vector3.Lerp(boulderOrigin, boulderTarget, progress);
                    }
                }
                token.ThrowIfCancellationRequested();
                playerView.transform.position = playerTarget;
                boulderView.transform.position = boulderTarget;
                ValidatePushPositions(gameEvent);
                feedback.ShowEvent(gameEvent);
            }
            catch { stepAudio?.StopStep(); throw; }
        }

        private void ValidatePushPositions(BoulderPushedEvent gameEvent)
        {
            if (!runtime.BoardState.TryGetEntity(gameEvent.PlayerId, out BoardEntityState player) ||
                !player.Position.Equals(gameEvent.PlayerTo) ||
                !runtime.BoardState.TryGetEntity(gameEvent.BoulderId, out BoardEntityState boulder) ||
                !boulder.Position.Equals(gameEvent.BoulderTo))
                throw new InvalidOperationException("Push event disagrees with authoritative participant positions.");
        }

        private Task RefreshFood(FoodRestoredEvent gameEvent)
        {
            RefreshHud();
            (hud as ITurnResourceGains)?.AddResourceGains(0, gameEvent.Amount);
            feedback.ShowEvent(gameEvent);
            return Task.CompletedTask;
        }

        private Task HideItem(ItemCollectedEvent gameEvent)
        {
            if (runtime.BoardState.TryGetEntity(gameEvent.ItemId, out _))
                throw new InvalidOperationException("Collected item still exists in authoritative state: " + gameEvent.ItemId);
            RequireView(gameEvent.ItemId).SetActive(false);
            return Task.CompletedTask;
        }

        private Task ShowFeedback(GameEvent gameEvent)
        {
            feedback.ShowEvent(gameEvent);
            return Task.CompletedTask;
        }

        /// <summary>Gets the board-owned pre-command consumable modal.</summary>
        public GroundPickupPresenter PickupDisplay { get; }
        /// <summary>Gets the board-owned transient one-pocket selector; it never modifies a bag draft or resolves a free use.</summary>
        public QuickPocketPresenter QuickDisplay { get; }

        /// <summary>Freezes the selected pocket through any required pickup decision, otherwise submits one composite through the sole coordinator.</summary>
        public Task<CommandSubmission> SubmitAsync(PlayerCommand command, CancellationToken token = default)
        {
            if (disposed || !Coordinator.CanSubmit) return Task.FromResult(new CommandSubmission(CommandSubmissionStatus.Blocked));
            if (token.IsCancellationRequested) return Task.FromResult(new CommandSubmission(CommandSubmissionStatus.Canceled));
            if (PickupDisplay.TryOpen(command, QuickDisplay.Selection)) return Task.FromResult(new CommandSubmission(CommandSubmissionStatus.NoCommand));
            return QuickDisplay.SubmitAsync(command, token);
        }

        /// <summary>Samples at most one intent only while idle, then routes it through the same pre-command decision path.</summary>
        public Task<CommandSubmission> SubmitFromAsync(ICommandSource source)
        {
            if (disposed || !Coordinator.CanSubmit) return Task.FromResult(new CommandSubmission(CommandSubmissionStatus.Blocked));
            if (source == null || !source.TryTakeCommand(out PlayerCommand command))
                return Task.FromResult(new CommandSubmission(CommandSubmissionStatus.NoCommand));
            return SubmitAsync(command);
        }

        private Task RefreshHud()
        {
            hud.Refresh(runtime.RunState.Health, runtime.RunState.Satiety);
            return Task.CompletedTask;
        }

        private Task NotifyOutcome(GameEvent gameEvent)
        {
            StoneAim.Dispose();
            InventoryScreen.Dispose();
            InventoryDisplay.Dispose();
            QuickDisplay.Dispose();
            PickupDisplay.Dispose();
            (hud as ITurnResourceGains)?.ClearResourceGains();
            CloseIntents();
            NoiseDisplay.Dispose();
            InteractionDisplay.Dispose();
            ObstacleDisplay.Dispose();
            DiggingDisplay.Dispose();
            GroundToolsDisplay.Dispose();
            outcomes.TryNotify(runtime.Request, gameEvent);
            return Task.CompletedTask;
        }

        private PlateGateView RequirePlateGateView(EntityId id)
        {
            PlateGateView view = RequireView(id).GetComponent<PlateGateView>();
            return view != null ? view : throw new InvalidOperationException("Missing plate/gate presentation adapter: " + id);
        }

        private GameObject RequireView(EntityId id)
        {
            if (!runtime.Views.TryGetValue(id, out GameObject view) || view == null)
                throw new InvalidOperationException("Missing registered view: " + id);
            return view;
        }

        private static Vector3 Position(GridPosition position, float depth) => new Vector3(position.X, position.Y, depth);

        /// <summary>Cancels replay and closes owned attack/intent display lifetimes without destroying the borrowed runtime or views.</summary>
        public void Dispose()
        {
            (feedback as IPlayerStepAudio)?.StopStep();
            (hud as ITurnResourceGains)?.ClearResourceGains();
            if (disposed)
                return;
            disposed = true;
            if (StoneAim != null)
            {
                StoneAim.Dispose();
                if (Application.isPlaying) UnityEngine.Object.Destroy(StoneAim.gameObject);
                else UnityEngine.Object.DestroyImmediate(StoneAim.gameObject);
            }
            if (InventoryScreen != null)
            {
                InventoryScreen.Dispose();
                if (Application.isPlaying) UnityEngine.Object.Destroy(InventoryScreen.gameObject);
                else UnityEngine.Object.DestroyImmediate(InventoryScreen.gameObject);
            }
            InventoryDisplay.Dispose();
            if (QuickDisplay != null)
            {
                QuickDisplay.Dispose();
                if (Application.isPlaying) UnityEngine.Object.Destroy(QuickDisplay.gameObject);
                else UnityEngine.Object.DestroyImmediate(QuickDisplay.gameObject);
            }
            if (PickupDisplay != null)
            {
                PickupDisplay.Dispose();
                if (Application.isPlaying) UnityEngine.Object.Destroy(PickupDisplay.gameObject);
                else UnityEngine.Object.DestroyImmediate(PickupDisplay.gameObject);
            }
            Coordinator.Dispose();
            attacks.Dispose();
            CloseIntents();
            NoiseDisplay.Dispose();
            InteractionDisplay.Dispose();
            ObstacleDisplay.Dispose();
            DiggingDisplay.Dispose();
            GroundToolsDisplay.Dispose();
            if (InteractionDisplay != null)
            {
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(InteractionDisplay.gameObject);
                else
                    UnityEngine.Object.DestroyImmediate(InteractionDisplay.gameObject);
            }
            if (NoiseDisplay != null)
            {
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(NoiseDisplay.gameObject);
                else
                    UnityEngine.Object.DestroyImmediate(NoiseDisplay.gameObject);
            }
        }
    }
}