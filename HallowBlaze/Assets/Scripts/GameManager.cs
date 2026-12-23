using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HallowBlaze.Core.Persistence;
using HallowBlaze.Core.Persistence.Storage;
using HallowBlaze.Core.Session;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;
using HallowBlaze.Core.World;
using HallowBlaze.Presentation.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Composes the active board's single command/presentation path and guarded session lifecycle.
/// Borrows camera framing for intent UI when needed and restores it when the UI lifetime ends.
/// Prepares intents during setup but reveals their markers and legend only after the day transition ends.
/// </summary>
public class GameManager : MonoBehaviour, IBoardOutcomeSink
{
    private const int InitialHealth = 100;
    private const int InitialSatiety = 100;
    private const string OpeningWarmUpOriginNodeId = "shelter.warm-up";
    private const string OpeningWarmUpEdgeId = "road.shelter-warm-up";
    private const string MenuSceneName = "Menu";
    private const string MovementCardId = "tutorial.movement-cost";
    private const string FoodCardId = "tutorial.eating";
    private static readonly IReadOnlyList<WorldMapExitOption> NoRouteChoices =
        Array.AsReadOnly(new WorldMapExitOption[0]);

    /// <summary>Identifies how entering the gameplay scene obtains its profile and run.</summary>
    public enum RunLaunchMode
    {
        /// <summary>Starts another run while preserving the current profile.</summary>
        NewRun,

        /// <summary>Replaces the current profile before starting its first run.</summary>
        NewGame,

        /// <summary>Restores the persisted profile and active run.</summary>
        Continue
    }

    private static RunLaunchMode requestedLaunchMode = RunLaunchMode.NewRun;
    internal static string PersistenceRootOverride;

    public float levelStartDelay = 2f;
    public static GameManager instance = null;
    public BoardManager boardScript;
    [SerializeField] private TextAsset worldDefinitionJson;

    private Text levelText;
    private Text scoreText;
    private GameObject levelImage;
    private GameObject restartButton;
    private GameObject menuButton;
    private KeyboardMenuFocus terminalFocus;
    private GameObject victoryActions;
    private bool doingSetup;
    private bool gameplayInputBlocked;
    private bool boardStartupInProgress;
    private int gameplayInputResumeFrame = -1;
    private int nextRunSequence;
    private GameSession session;
    private RunLifecycleService lifecycle;
    private ISaveStore saveStore;
    private WorldDefinition worldDefinition;
    private WorldMapService worldMap;
    private BoardRequest activeBoardRequest;
    private SegmentLessons unseenLessons;
    private SegmentLessons pendingLessons;
    private GameObject tutorialCard;
    private BoardOutcome tutorialExit;
    private BoardRuntime activeBoardRuntime;
    private BoardEventPresenter activeBoardPresenter;
    private GameObject activeIntentOwner;
    private EnemyIntentPresenter activeIntents;
    private ToolHudPresenter activeToolHud;
    private EnemyIntentLegend activeIntentLegend;
    private FieldNotesPresenter fieldNotes;
    private GameObject fieldNotesOwner;
    private ProfileState fieldNotesProfile;
    private FactKnowledge factKnowledge;
    private FactDiscoveryRecorder factRecorder;
    private bool fieldNotesInputBlocked;
    private bool fieldNotesAfterDeath;
    private bool restoreTerminalFocusAfterReading;
    private bool fieldNotesGameplayScene;
    private Vector2 intentViewport;
    private Camera intentLayoutCamera;
    private Rect originalIntentCameraRect;
    private float originalIntentCameraSize;
    private Rect resourceHudBounds;
    private Camera boardVisibilityCamera;
    private Camera viewportClearCamera;
    private int gameplayCullingMask;
    private PlayerScript activePlayerView;
    private bool handlingBoardOutcome;
    private bool boardOutcomeHandled;
    private BoardOutcome pendingBoardOutcome;
    private bool arrivalCheckpointCommitted;
    private bool arrivalDiscoveryCommitted;
    private string pendingChosenEdgeId;
    private IReadOnlyList<WorldMapExitOption> routeChoices = NoRouteChoices;
    private bool terminalActionRequested;
    private Action<string> sceneLoader = SceneManager.LoadScene;
#if UNITY_EDITOR
    private BoardAuthoringTestContext authoringContext;
    [SerializeField, HideInInspector] private bool authoringLaunchRequired;
    private bool authoringSceneEntered;
    internal bool IsAuthoringSession => authoringLaunchRequired;
    internal WorldDefinition AuthoringWorld => authoringContext != null && !authoringContext.IsDisposed
        ? authoringContext.World : null;
    internal IReadOnlyDictionary<string, string> GetAuthoringResourceHints(WorldEdgeDefinition edge, RouteBoardPlan plan) =>
        authoringContext?.GetRouteResourceHints(edge, plan);
#endif

    public GameSession Session
    {
        get { return session; }
    }

    /// <summary>Gets the immutable request that identifies the active local board.</summary>
    public BoardRequest ActiveBoardRequest
    {
        get { return activeBoardRequest; }
    }

    /// <summary>Gets the complete authoritative runtime for the active local board.</summary>
    public BoardRuntime ActiveBoardRuntime
    {
        get { return activeBoardRuntime; }
    }

    /// <summary>Gets the sole presenter for the active board, including its transient gate and diagnostics.</summary>
    public BoardEventPresenter ActiveBoardPresenter => activeBoardPresenter;

    /// <summary>Gets the read-only equipment display for the current board lifetime, or null before setup.</summary>
    public ToolHudPresenter ActiveToolHud => activeToolHud;

    /// <summary>Gets the profile-owned reader and committed discovery feedback, retained across death and new runs.</summary>
    public FieldNotesPresenter FieldNotes => fieldNotes;

    /// <summary>Gets the legal options at the reached checkpoint, never an intermediate segment.</summary>
    public IReadOnlyList<WorldMapExitOption> RouteChoices
    {
        get { return routeChoices; }
    }

    /// <summary>Gets whether gameplay is waiting for an explicit route selection.</summary>
    public bool IsRouteChoiceActive
    {
        get
        {
            return session?.ActiveRun?.Status == RunStatus.Active && worldMap != null
                && (worldMap.ChoiceState == RouteChoiceState.AwaitingChoice ||
                    worldMap.ChoiceState == RouteChoiceState.RunSavePending);
        }
    }

    /// <summary>Raised when the placeholder route-choice presentation should refresh.</summary>
    public event Action<IReadOnlyList<WorldMapExitOption>> OnRouteChoicesChanged;

    /// <summary>Gets whether lifecycle and presentation ownership admit a complete board command.</summary>
    public bool IsGameplayInputEnabled
    {
        get
        {
            return !IsGameplayInputBlocked
                && Time.frameCount > gameplayInputResumeFrame
                && session != null
                && session.ActiveRun != null
                && session.ActiveRun.Status == RunStatus.Active
                && activeBoardPresenter != null
                && activeBoardPresenter.Coordinator.CanSubmit;
        }
    }

    /// <summary>Gets lifecycle blocking independently of transient presentation ownership.</summary>
    public bool IsGameplayInputBlocked
    {
        get { return !enabled || doingSetup || boardStartupInProgress || gameplayInputBlocked || pendingToolSourceCheckpoint
            || fieldNotesInputBlocked || tutorialCard != null || IsRouteChoiceActive || boardOutcomeHandled || terminalActionRequested; }
    }

    /// <summary>Requests another run in the current profile.</summary>
    public static void RequestNewRun()
    {
        requestedLaunchMode = RunLaunchMode.NewRun;
    }

    /// <summary>Requests a new game that replaces the saved profile before its first run starts.</summary>
    public static void RequestNewGame()
    {
        requestedLaunchMode = RunLaunchMode.NewGame;
    }

    /// <summary>Requests restoration of the persisted profile and active run.</summary>
    public static void RequestContinue()
    {
        requestedLaunchMode = RunLaunchMode.Continue;
    }

    /// <summary>Gets whether a nonterminal board may open pause without stealing a target draft or its cancel key frame.</summary>
    public bool CanPauseGameplay
    {
        get
        {
            return enabled
                && !doingSetup
                && !gameplayInputBlocked
                && tutorialCard == null && pendingLessons == SegmentLessons.None && Time.frameCount > gameplayInputResumeFrame
                && !pendingToolSourceCheckpoint
                && session != null
                && session.ActiveRun != null
                && session.ActiveRun.Status == RunStatus.Active
                && !IsRouteChoiceActive
                && !boardOutcomeHandled
                && activeBoardRuntime != null
                && !activeBoardRuntime.IsDisposed
                && activeBoardPresenter != null
                && (activeBoardPresenter.Coordinator.Gate.Blocks & (PresentationInputBlock.Interaction | PresentationInputBlock.FieldNotes |
                    PresentationInputBlock.Pickup | PresentationInputBlock.Inventory)) == PresentationInputBlock.None
                && !activeBoardRuntime.Controller.IsTerminal;
        }
    }

    /// <summary>Sets the pause owner's block without releasing setup, route, terminal, or presentation ownership.</summary>
    public void SetGameplayInputBlocked(bool blocked)
    {
        gameplayInputBlocked = blocked;

        if (!blocked)
            gameplayInputResumeFrame = Time.frameCount;
        UpdatePresentationBlocks();
    }

    /// <summary>Admits one complete command through the current board's coordinator; blocked calls never resolve.</summary>
    /// <param name="command">A complete intent; null is a free no-command sample.</param>
    /// <param name="submission">The admitted operation, or null when lifecycle ownership blocks admission.</param>
    /// <returns>Whether the current coordinator was called, independently of domain acceptance.</returns>
    public bool TrySubmitCommand(PlayerCommand command, out Task<CommandSubmission> submission)
    {
        UpdatePresentationBlocks();
        submission = null;
        if (!IsGameplayInputEnabled)
            return false;
        submission = activeBoardPresenter.SubmitAsync(command);
        return true;
    }

    /// <summary>Samples at most one complete intent only when every production input owner admits it.</summary>
    /// <param name="source">The PC binding or another complete-command source; never sampled while blocked.</param>
    /// <param name="submission">The admitted operation, or null when blocked.</param>
    /// <returns>Whether source submission was admitted, not whether an intent was available or accepted.</returns>
    public bool TrySubmitInput(ICommandSource source, out Task<CommandSubmission> submission)
    {
        UpdatePresentationBlocks();
        submission = null;
        if (!IsGameplayInputEnabled)
            return false;
        submission = activeBoardPresenter.SubmitFromAsync(source);
        return true;
    }

    /// <summary>
    /// Opens route choice at an arrived checkpoint or finalizes the explicit world goal, never during the opening leg.
    /// </summary>
    /// <returns>Whether route choice is ready, including a terminal node with no outgoing road.</returns>
    public bool BeginRouteChoice()
    {
        RunState currentRun = session?.ActiveRun;
        if (currentRun?.Status == RunStatus.Won)
        {
            WinGame();
            return session.ActiveRun == null;
        }
        if (session == null ||
            currentRun == null ||
            currentRun.Status != RunStatus.Active ||
            (UsesPrototypeOpening && currentRun.ActiveLeg == null &&
                string.Equals(currentRun.WorldNodeId, OpeningWarmUpOriginNodeId, StringComparison.Ordinal)) ||
            !TryEnsureWorldMap())
        {
            return false;
        }

        WorldMapCommandResult beginResult = worldMap.BeginRouteChoice();
        if (!beginResult.IsSuccess)
        {
            Debug.LogError("Route choice could not begin: " + beginResult.ErrorMessage);
            return false;
        }

        WorldMapExitQueryResult choicesResult = worldMap.GetRouteChoices();
        if (!choicesResult.IsSuccess)
        {
            Debug.LogError("Route choices could not be queried: " + choicesResult.ErrorMessage);
            return false;
        }

        SetRouteChoices(choicesResult.Exits);
        if (currentRun.WorldNodeId == worldDefinition.GoalNodeId)
        {
            WinGame();
            return session.ActiveRun == null;
        }
        return true;
    }

    /// <summary>
    /// Starts one displayed route leg and loads its first segment only after the Pending checkpoint succeeds.
    /// </summary>
    /// <param name="edgeId">A stable edge ID from <see cref="RouteChoices"/>.</param>
    /// <returns><c>true</c> only when this call commits a new route and requests the next board.</returns>
    public bool ChooseRoute(string edgeId)
    {
        if (!IsRouteChoiceActive || !TryEnsureWorldMap())
            return false;

#if UNITY_EDITOR
        if (authoringContext?.IsSketchPath == true && authoringContext.NextSketchRoad(session.ActiveRun) != edgeId)
            return false;
#endif
        if (worldMap.ChoiceState != RouteChoiceState.RunSavePending)
            pendingChosenEdgeId = edgeId;
        RouteChoiceCommandResult result = worldMap.ChooseRoute(edgeId);
        if (result.Status == RouteChoiceCommandStatus.PersistenceFailed)
        {
            Debug.LogError(
                "Route choice save failed for " + result.PersistenceTarget +
                ": " + result.PersistenceResultType);
            return false;
        }

        if (result.Status == RouteChoiceCommandStatus.Rejected)
        {
            Debug.LogWarning("Route choice rejected: " + result.ErrorMessage);
            return false;
        }

        if (result.Status != RouteChoiceCommandStatus.Applied)
            return false;

        pendingChosenEdgeId = null;
        SetGameplayInputBlocked(true);
        SetRouteChoices(NoRouteChoices);
    #if UNITY_EDITOR
        authoringContext?.ExpectSceneReload(SceneManager.GetActiveScene().name);
    #endif
        sceneLoader(SceneManager.GetActiveScene().name);
        return true;
    }

    /// <summary>Retries a blocked travel checkpoint without replaying a turn or committed arrival.</summary>
    /// <returns>Whether the pending boundary is ready to continue.</returns>
    public bool RetryTravelCheckpoint()
    {
        if (pendingToolSourceCheckpoint) return TrySaveTakenToolSources();
        if (retrySourceSight)
        {
            retrySourceSight = false;
            InitGame();
            return activeBoardRuntime != null;
        }
        if (pendingBoardOutcome != null)
            return HandleBoardOutcome(pendingBoardOutcome);
        if (worldMap?.ChoiceState == RouteChoiceState.RunSavePending)
            return ChooseRoute(pendingChosenEdgeId);
        if (UsesPrototypeOpening && session?.ActiveRun != null && activeBoardRuntime == null &&
            session.ActiveRun.ActiveLeg == null &&
            string.Equals(session.ActiveRun.WorldNodeId, OpeningWarmUpOriginNodeId, StringComparison.Ordinal))
        {
            if (!TryEnterCurrentWorldNode() || !TryStartOpeningWarmUp())
                return false;
            InitGame();
            return activeBoardRuntime != null;
        }
        if (session?.ActiveRun?.ActiveLeg != null && activeBoardRuntime == null)
        {
            InitGame();
            return activeBoardRuntime != null;
        }
        if (session?.ActiveRun != null && activeBoardRuntime == null && TryEnterCurrentWorldNode())
            return BeginRouteChoice();
        return false;
    }

        private bool UsesPrototypeOpening =>
    #if UNITY_EDITOR
        authoringContext?.IsExpedition != true;
    #else
        true;
    #endif

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        boardScript = GetComponent<BoardManager>();
#if UNITY_EDITOR
        authoringLaunchRequired = BoardAuthoringTestContext.IsRequested;
        if (authoringLaunchRequired)
        {
            try
            {
                authoringContext = BoardAuthoringTestContext.Claim(this, PersistenceJsonSerializer.DeserializeTravelRun);
                session = new GameSession(authoringContext.CreateInitialProfile());
            }
            catch (Exception exception)
            {
                enabled = false;
                gameplayInputBlocked = true;
                Debug.LogError("Authoring launch refused: " + exception.Message);
            }
            return;
        }
#endif
    SoundManager.instance?.ReleaseAuthoringPreferences();
        session = new GameSession(new ProfileState("default-profile", "world-1", 1));
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;

        if (session != null)
        {
            session.OnRunStarted += OnRunStarted;
            session.OnRunAbandoned += OnRunAbandoned;
            session.OnHealthRestored += OnHealthRestored;
        }
        if (activeIntentOwner != null)
        {
            try { activeBoardPresenter.SynchronizeFromState(); }
            catch (Exception exception)
            {
                gameplayInputBlocked = true;
                DisposeIntentUi();
                Debug.LogError("Intent UI resume failed: " + exception.Message);
            }
        }
        UpdatePresentationBlocks();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        HideTutorialCard();

        if (session != null)
        {
            session.OnRunStarted -= OnRunStarted;
            session.OnRunAbandoned -= OnRunAbandoned;
            session.OnHealthRestored -= OnHealthRestored;
        }
        if (activeIntents != null && !activeIntents.IsDisposed)
            activeIntents.Clear();
        if (activeIntentLegend != null)
            activeIntentLegend.Hide();
        if (activeIntentOwner != null)
            activeIntentOwner.SetActive(false);
        UpdatePresentationBlocks();
    }

    private void OnDestroy()
    {
#if UNITY_EDITOR
        authoringContext?.End(this);
#endif
        DisposeFieldNotes();
        DisposeActiveBoardRuntime();
        ReleaseBoardCamera();
        if (instance == this)
            instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.buildIndex != 1)
        {
#if UNITY_EDITOR
            if (authoringLaunchRequired) EndAuthoringTest();
#endif
            ClearVictoryActions();
            fieldNotesGameplayScene = false;
            fieldNotes?.SetAvailable(false);
            DisposeActiveBoardRuntime();
            ReleaseBoardCamera();
            return;
        }

        fieldNotesGameplayScene = true;
        BlockBoardStartup();
#if UNITY_EDITOR
        if (authoringLaunchRequired)
        {
            try
            {
                if (authoringContext == null || authoringContext.IsDisposed)
                    throw new InvalidOperationException("The authoring context is no longer available.");
                authoringContext.EnterScene(scene.name, !authoringSceneEntered);
                bool initial = !authoringSceneEntered;
                authoringSceneEntered = true;
                EnsurePersistence();
                if (initial)
                {
                    SaveStoreResult<RunState> saved = saveStore.LoadRun();
                    if (saved.Type == SaveStoreResultType.Missing)
                    {
                        SaveStoreResult created = saveStore.ResetGame(session.Profile, authoringContext.CreateInitialRun());
                        if (created.IsFailure) throw new InvalidOperationException("Authoring initial checkpoint failed: " + created.Type);
                    }
                    SaveStoreResult<RunState> continued = lifecycle.ContinueRun();
                    if (continued.IsFailure) throw new InvalidOperationException("Authoring Continue failed: " + continued.Type);
                }
                if (!TryEnterCurrentWorldNode()) throw new InvalidOperationException("Authoring world entry failed.");
                if (session.ActiveRun.ActiveLeg != null) InitGame();
                else if (!ShowCurrentNodeRoutes()) throw new InvalidOperationException("Authoring route choice failed.");
            }
            catch (Exception exception)
            {
                EndAuthoringTest();
                Debug.LogError("Authoring bootstrap failed: " + exception.Message);
            }
            return;
        }
#endif
        EnsurePersistence();
        if (requestedLaunchMode == RunLaunchMode.NewGame)
        {
            if (!TryStartNewGame())
                return;
        }
        else if (!session.IsRunActive() || session.ActiveRun.Status != RunStatus.Active)
        {
            if (requestedLaunchMode == RunLaunchMode.Continue)
            {
                SaveStoreResult<RunState> continueResult = lifecycle.ContinueRun();
                if (continueResult.IsFailure)
                {
                    Debug.LogError("Continue failed: " + continueResult.Type);
                    return;
                }

            }
            else
            {
                if (!TryStartNewRun())
                    return;
            }
        }

        requestedLaunchMode = RunLaunchMode.NewRun;
        if (worldMap?.ChoiceState == RouteChoiceState.RunSavePending)
        {
            ChooseRoute(pendingChosenEdgeId);
            return;
        }
        if (!TryEnterCurrentWorldNode())
            return;

        if (session.ActiveRun.ActiveLeg == null &&
            string.Equals(session.ActiveRun.WorldNodeId, OpeningWarmUpOriginNodeId, StringComparison.Ordinal) &&
            !TryStartOpeningWarmUp())
        {
            return;
        }

        if (session.ActiveRun.ActiveLeg != null)
            InitGame();
        else
            ShowCurrentNodeRoutes();
    }

    private bool ShowCurrentNodeRoutes()
    {
        PrepareSceneUi();
        boardStartupInProgress = false;
        doingSetup = false;
        return BeginRouteChoice();
    }

    private void BlockBoardStartup()
    {
        CancelInvoke(nameof(HideLevelImage));
        boardStartupInProgress = true;
        doingSetup = true;
        DisposeActiveBoardRuntime();
        boardOutcomeHandled = false;
        pendingBoardOutcome = null;
        arrivalCheckpointCommitted = false;
        arrivalDiscoveryCommitted = false;
        SetRouteChoices(NoRouteChoices);
        SetGameplayInputBlocked(true);
    }

    private void InitGame()
    {
        doingSetup = true;
        terminalActionRequested = false;
        SetRouteChoices(NoRouteChoices);
        SetGameplayInputBlocked(true);
        CancelInvoke(nameof(HideLevelImage));
        PrepareSceneUi();

        activeBoardRequest = null;
        activeBoardRuntime = null;
        boardOutcomeHandled = false;
        if (boardScript == null || worldDefinition == null)
        {
            SetGameplayInputBlocked(true);
            Debug.LogError("Board startup failed because its adapter dependencies are unavailable.");
            return;
        }

        try
        {
            RunState run = session.GetCurrentRun();
            bool showIntro = run.ActiveLeg == null;
            if (run.ActiveLeg != null)
            {
                if (!TryEnsureWorldMap())
                    return;
                SaveStoreResult introResult = worldMap.Travel.ConsumeIntro(out showIntro);
                if (introResult.IsFailure)
                {
#if UNITY_EDITOR
                    if (authoringLaunchRequired) EndAuthoringTest();
#endif
                    Debug.LogError("Day intro checkpoint failed: " + introResult.Type);
                    return;
                }
            }
            BoardRequest request = BoardRequest.CreateFromRun(run, worldDefinition);
#if UNITY_EDITOR
            LandmarkRecord authoringSelection = authoringContext?.GetSelection(request);
            if (authoringSelection != null)
            {
                SaveStoreResult selected = worldMap.Travel.SelectLandmark(request, authoringSelection);
                if (selected.IsFailure) throw new InvalidOperationException("Authoring selection checkpoint failed: " + selected.Type);
            }
            else
#endif
            if (request.Address?.GenerationConfigurationId == RadioTowerLandmark.ConfigurationId
#if UNITY_EDITOR
                && authoringContext?.IsSharedBoard(request) != true
#endif
                )
            {
                var placement = RadioTowerLandmark.Load().CreatePlacement(worldDefinition);
                var selected = run.ActiveLandmark ?? placement.SelectVariant(request.Address, run.RunSeed);
                SaveStoreResult chosen = worldMap.Travel.SelectLandmark(request, selected);
                if (chosen.IsFailure)
                {
                    Debug.LogError("Landmark selection checkpoint failed: " + chosen.Type);
                    return;
                }
            }
            GameObject playerView = GameObject.FindGameObjectWithTag("Player");
            if (request.Address != null && playerView != null)
                playerView.transform.position = new Vector3(0, 0, playerView.transform.position.z);
            int checkpointToolSequence = run.ToolInstanceSequence;
            bool snowFloor = request.Address != null && worldDefinition.TryGetEdge(request.Address.EdgeId, out var boardRoad) &&
                boardRoad.Biome?.CoversOrdinaryFloorWithSnow == true;
            BoardRuntime runtime = boardScript.SetupSceneForBiome(request, run, playerView, snowFloor);

            if (request.Address != null && boardScript.InitialResourceCounts != null)
            {
                ActiveRouteLegState previousLeg = run.ActiveLeg;
                if (run.TryObserveRouteResources(request.Address.LegId, request.Address.SegmentId, boardScript.InitialResourceCounts))
                {
                    int boardToolSequence = run.ToolInstanceSequence;
                    ToolInstanceState[] equipped = { run.ToolSlots[0].Instance, run.ToolSlots[1].Instance };
                    if (boardToolSequence != checkpointToolSequence)
                        run.RestoreToolState(checkpointToolSequence, equipped);
                    SaveStoreResult observed = lifecycle.SaveBoardBoundary();
                    if (observed.IsFailure)
                    {
                        run.RestoreTravelState(run.CompletedDayCount, run.ReachedCheckpointNodeId, run.TraversalSequence,
                            run.TravelHistory, previousLeg);
                        throw new InvalidOperationException("Resource observation checkpoint failed: " + observed.Type);
                    }
                    if (boardToolSequence != checkpointToolSequence)
                        run.RestoreToolState(boardToolSequence, equipped);
                }
            }
            if (request.Address != null && boardScript.ActiveBlueprint != null)
            {
                foreach (var spawn in boardScript.ActiveBlueprint.Items)
                {
                    if (spawn.ResourceFamilyId != "tools" || !spawn.InitiallyObservable || spawn.SourceId == null ||
                        !runtime.BoardState.TryGetGroundTool(spawn.EntityId, out _)) continue;
                    WorldMapCommandResult sighted = worldMap.ObserveToolSource(request, spawn.SourceId, spawn.ItemDefinitionId);
                    if (sighted.Status == WorldMapCommandStatus.PersistenceFailed)
                    {
                        run.RestoreToolState(checkpointToolSequence, run.ToolSlots.Select(slot => slot.Instance));
                        retrySourceSight = true;
                        ShowSourceSaveRetry();
                        throw new InvalidOperationException("Tool source profile checkpoint failed: " + sighted.PersistenceResultType);
                    }
                }
            }
            PublishBoardRuntime(runtime);
            ClearSourceSaveRetry();
            boardStartupInProgress = false;
            SetGameplayInputBlocked(false);
            if (showIntro)
            {
                if (levelText != null)
                    levelText.text = "Day: " + Math.Max(1, run.CurrentDay) +
                        (run.ActiveLandmark == null ? string.Empty : "\nRadio tower");
                if (levelImage != null)
                    levelImage.SetActive(true);
                activePlayerView.SetHudVisible(false);
                Invoke(nameof(HideLevelImage), levelStartDelay);
            }
            else
                HideLevelImage();
        }
        catch (Exception exception)
        {
            DisposeActiveBoardRuntime();
#if UNITY_EDITOR
            if (authoringLaunchRequired) EndAuthoringTest();
#endif
            CancelInvoke(nameof(HideLevelImage));
            SetGameplayInputBlocked(true);
            Debug.LogError("Board startup failed: " + exception.Message);
        }
    }

    private bool pendingToolSourceCheckpoint;
    private bool retrySourceSight;
    private ToolPickedUpEvent pendingSourceTransfer;
    private GameObject sourceSaveRetry;

    private void CheckpointToolPickup(TurnResult result)
    {
        if (session.ActiveRun?.Status != RunStatus.Active) return;
        pendingSourceTransfer = result.Events.OfType<ToolPickedUpEvent>().FirstOrDefault(pickup =>
            RadioTowerLandmark.MatchesAxeSource(activeBoardRequest?.Address, pickup.Command.Tool.SourceId, pickup.Command.Tool.DefinitionId));
        if (pendingSourceTransfer == null) return;
        session.ActiveRun.SetPendingToolSource(pendingSourceTransfer.Command.Tool.SourceId);
        pendingToolSourceCheckpoint = true;
        TrySaveTakenToolSources();
    }

    private bool TrySaveTakenToolSources()
    {
        var pickup = pendingSourceTransfer;
        var command = pickup.Command;
        var tool = command.Tool;
        var drop = pickup.DisplacedTool;
        SaveStoreResult result = lifecycle.SaveToolSourceTransfer(activeBoardRequest, tool.SourceId, command.SlotIndex,
            new ToolInstanceState(tool.InstanceId, tool.DefinitionId, tool.Charges),
            drop == null ? null : new ToolInstanceState(drop.InstanceId, drop.DefinitionId, drop.Charges));
        pendingToolSourceCheckpoint = result.IsFailure;
        UpdatePresentationBlocks();
        if (result.IsFailure)
        {
            ShowSourceSaveRetry();
            Debug.LogError("Tool source pickup checkpoint failed: " + result.Type);
        }
        else
        {
            session.ActiveRun.SetPendingToolSource(null);
            if (drop != null)
                session.ActiveRun.RecordToolSourceExchange(new ToolSourceExchange(tool.SourceId, activeBoardRequest.Address.LegId,
                    new ToolInstanceState(drop.InstanceId, drop.DefinitionId, drop.Charges)));
            pendingSourceTransfer = null;
            ClearSourceSaveRetry();
        }
        return result.IsSuccess;
    }

    private void ShowSourceSaveRetry()
    {
        if (sourceSaveRetry != null) return;
        sourceSaveRetry = new GameObject("Tool source save recovery", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        sourceSaveRetry.transform.SetParent(transform, false);
        Canvas canvas = sourceSaveRetry.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 160;
        var button = new GameObject("Retry source save", typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)button.transform;
        rect.SetParent(sourceSaveRetry.transform, false);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = rect.anchorMin;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(240f, 52f);
        button.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.08f, 0.98f);
        var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;
        label.font = levelText != null && levelText.font != null ? levelText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 17;
        label.alignment = TextAnchor.MiddleCenter;
        label.text = "Save failed - Retry";
        label.raycastTarget = false;
        button.GetComponent<Button>().onClick.AddListener(() => RetryTravelCheckpoint());
    }

    private void ClearSourceSaveRetry()
    {
        if (sourceSaveRetry == null) return;
        sourceSaveRetry.SetActive(false);
        Destroy(sourceSaveRetry);
        sourceSaveRetry = null;
    }

    private void PrepareSceneUi()
    {
        levelImage = FindSceneObject("LevelImage");
        levelText = FindSceneObject("LevelText")?.GetComponent<Text>();
        restartButton = FindSceneObject("RestartBttn");
        menuButton = FindSceneObject("MenuBttn");
        scoreText = FindSceneObject("ScoreText")?.GetComponent<Text>();
        if (levelImage != null)
        {
            levelImage.transform.SetAsFirstSibling();
            levelImage.SetActive(false);
        }
        if (restartButton != null)
            restartButton.SetActive(false);
        if (menuButton != null)
            menuButton.SetActive(false);
        if (scoreText != null)
            scoreText.text = string.Empty;
        GameObject.FindGameObjectWithTag("Player")?.GetComponent<PlayerScript>()?.SetHudVisible(false);
    }

    private static GameObject FindSceneObject(string objectName)
    {
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
                if (candidate.name == objectName)
                    return candidate.gameObject;
        return null;
    }

    private void PublishBoardRuntime(BoardRuntime runtime)
    {
        HideTutorialCard();
        unseenLessons = UnseenLessons(runtime);
        fieldNotesGameplayScene = true;
        EnsureFieldNotes();
        if (activeBoardPresenter != null)
            activeBoardPresenter.Dispose();
        DisposeIntentUi();
        if (activeBoardRuntime != null && !ReferenceEquals(activeBoardRuntime, runtime))
            activeBoardRuntime.Dispose();
        activeBoardRuntime = runtime;
        activeBoardRequest = runtime.Request;
        activePlayerView = runtime.Views[runtime.PlayerId].GetComponent<PlayerScript>();
        if (activePlayerView == null)
            throw new InvalidOperationException("The registered player has no production input/view adapter.");
        activeIntentOwner = new GameObject("Board intent UI") { hideFlags = HideFlags.DontSave };
        activeIntentOwner.SetActive(false);
        activeIntentOwner.transform.SetParent(transform, false);
        activeIntents = activeIntentOwner.AddComponent<EnemyIntentPresenter>();
        activeBoardPresenter = new BoardEventPresenter(runtime, activePlayerView, activePlayerView,
            this, ReportPresentationDiagnostic, activePlayerView.moveTime, activeIntents,
            () => !IsGameplayInputBlocked && Time.frameCount > gameplayInputResumeFrame &&
                activePlayerView != null && activePlayerView.isActiveAndEnabled,
            observeObservation: ObservePresentedObservation, itemSprite: InventorySprite, checkpointTurn: CheckpointToolPickup,
            refreshToolArt: boardScript.RefreshSourceToolArt, onTurnPresented: unseenLessons == SegmentLessons.None ? null : ObserveTutorialTurn);
        activeBoardPresenter.AnimationsEnabled = activePlayerView.animationsEnabled;
        activeBoardPresenter.SynchronizeFromState();
        intentViewport = new Vector2(Screen.width, Screen.height);
        activeToolHud = new ToolHudPresenter(runtime.RunState, activeIntentOwner.transform, intentViewport);
        activeToolHud.BindInventory(activeBoardPresenter.QuickDisplay, () => activeBoardPresenter.InventoryScreen.TryOpen(),
            () => IsGameplayInputEnabled && activeBoardPresenter.Coordinator.CanSubmit);
        if (Camera.main != null && Camera.main.orthographic)
        {
            BorrowIntentLayoutCamera();
            ReserveIntentCameraMargin(intentViewport);
        }
        activeIntentLegend = CreateIntentLegend();
        LayoutFieldNotesFeedback();
        UpdatePresentationBlocks();
    }

    private EnemyIntentLegend CreateIntentLegend()
    {
        try
        {
            return new EnemyIntentLegend(activeIntentOwner.transform, intentViewport, LegendInspectedArea());
        }
        catch (ArgumentException exception) when (exception.ParamName == "inspectedArea" &&
            Camera.main != null && Camera.main.orthographic && intentLayoutCamera == null)
        {
            BorrowIntentLayoutCamera();
            ReserveIntentCameraMargin(intentViewport);
            return new EnemyIntentLegend(activeIntentOwner.transform, intentViewport, LegendInspectedArea());
        }
    }

    private void BorrowIntentLayoutCamera()
    {
        intentLayoutCamera = Camera.main;
        originalIntentCameraRect = intentLayoutCamera.rect;
        originalIntentCameraSize = intentLayoutCamera.orthographicSize;
    }

    private void ReserveIntentCameraMargin(Vector2 size)
    {
        if (intentLayoutCamera == null)
            return;
        float side = size.x >= 800 ? 224 : 56;
        float legendHeight = size.x >= 800 ? 0 : 160;
        float bottom = legendHeight + 80 + ToolHudPresenter.HotbarHeight;
        float top = ToolHudPresenter.ReservedHeight;
        intentLayoutCamera.rect = new Rect(side / size.x, bottom / size.y,
            (size.x - 2 * side) / size.x, (size.y - bottom - top) / size.y);
        var bounds = activeBoardRuntime.BoardState.Bounds;
        float width = (float)bounds.MaxX - bounds.MinX + 1;
        float height = (float)bounds.MaxY - bounds.MinY + 1;
        float aspect = (size.x - 2 * side) / (size.y - bottom - top);
        intentLayoutCamera.orthographicSize = Mathf.Max(height / 2, width / (2 * aspect));
        float resourceWidth = Mathf.Min(720, size.x - (size.x >= 800 ? 2 * side : 0) - 16);
        resourceHudBounds = new Rect((size.x - resourceWidth) / 2, legendHeight + ToolHudPresenter.HotbarHeight + 8, resourceWidth, 64);
        activePlayerView?.ResizeHud(size, resourceHudBounds);
    }

    private Rect LegendInspectedArea()
    {
        Rect board = InspectedBoardArea();
        return Rect.MinMaxRect(Mathf.Min(board.xMin, resourceHudBounds.xMin),
            Mathf.Min(board.yMin, resourceHudBounds.yMin), Mathf.Max(board.xMax, resourceHudBounds.xMax),
            Mathf.Max(board.yMax, resourceHudBounds.yMax));
    }

    private Rect InspectedBoardArea()
    {
        Camera camera = Camera.main;
        if (camera == null)
            return default;
        Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        foreach (var entity in activeBoardRuntime.BoardState.GetEntities())
        {
            foreach (Vector2 offset in new[] { new Vector2(-0.5f, -0.5f), new Vector2(-0.5f, 0.5f),
                new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f) })
            {
                Vector3 point = camera.WorldToScreenPoint(new Vector3(entity.Position.X + offset.x,
                    entity.Position.Y + offset.y, 0));
                minimum = Vector2.Min(minimum, point);
                maximum = Vector2.Max(maximum, point);
            }
        }
        return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
    }

    private void Update()
    {
        bool retryAvailable = pendingToolSourceCheckpoint || retrySourceSight;
    #if UNITY_EDITOR
        retryAvailable |= authoringContext?.IsSketchPath == true && arrivalCheckpointCommitted && pendingBoardOutcome != null;
    #endif
        if (retryAvailable && Input.GetKeyDown(KeyCode.Return))
            RetryTravelCheckpoint();
        activeIntentLegend?.SampleInput(Input.GetKeyDown, Time.frameCount, IsGameplayInputEnabled);
        if (activeToolHud != null) activeToolHud.Root.SetActive(!fieldNotesInputBlocked && activeIntentLegend?.IsVisible != true);
    }

    private Sprite InventorySprite(string definitionId)
    {
        if (boardScript == null) return null;
        string name = InventoryScreenPresenter.ItemName(definitionId).ToLowerInvariant();
        if (name == "medicine") return boardScript.aidTiles != null && boardScript.aidTiles.Length > 0
            ? boardScript.aidTiles[0]?.GetComponentInChildren<SpriteRenderer>()?.sprite : null;
        foreach (GameObject prefab in boardScript.groundFoodTiles ?? Array.Empty<GameObject>())
            if (prefab != null && prefab.name.ToLowerInvariant().Contains(name)) return prefab.GetComponentInChildren<SpriteRenderer>()?.sprite;
        return null;
    }

    private void LateUpdate()
    {
        TryShowTutorialCard();
        if (tutorialExit != null && pendingLessons == SegmentLessons.None && tutorialCard == null &&
            activeBoardPresenter?.Coordinator.Gate.State == PresentationGateState.Idle)
        {
            var exit = tutorialExit;
            tutorialExit = null;
            HandleBoardOutcome(exit);
        }
        UpdateBoardVisibility();
        activeToolHud?.Refresh();
        if (activeIntentLegend == null || activeBoardRuntime == null || activeBoardRuntime.IsDisposed)
            return;
        Vector2 size = new Vector2(Screen.width, Screen.height);
        if (size == intentViewport)
        {
            LayoutFieldNotesFeedback();
            return;
        }
        try
        {
            activeToolHud?.Resize(size);
            ReserveIntentCameraMargin(size);
            try
            {
                activeIntentLegend.Resize(size, LegendInspectedArea());
            }
            catch (ArgumentException exception) when (exception.ParamName == "inspectedArea" &&
                Camera.main != null && Camera.main.orthographic && intentLayoutCamera == null)
            {
                BorrowIntentLayoutCamera();
                ReserveIntentCameraMargin(size);
                activeIntentLegend.Resize(size, LegendInspectedArea());
            }
            intentViewport = size;
            LayoutFieldNotesFeedback();
        }
        catch (Exception exception)
        {
            SetGameplayInputBlocked(true);
            DisposeIntentUi();
            Debug.LogError("Intent UI layout failed: " + exception.Message);
        }
    }

    private SegmentLessons UnseenLessons(BoardRuntime runtime)
    {
        if (worldDefinition == null || runtime.Request.Address == null ||
            !worldDefinition.TryGetSegment(runtime.Request.Address.SegmentId, out var segment, out _)) return SegmentLessons.None;
        SegmentLessons lessons = segment.Lessons;
        if ((lessons & SegmentLessons.Movement) != 0 && session.Profile.HasPersistentNote(MovementCardId)) lessons &= ~SegmentLessons.Movement;
        if ((lessons & SegmentLessons.Food) != 0 && session.Profile.HasPersistentNote(FoodCardId)) lessons &= ~SegmentLessons.Food;
        return lessons;
    }

    private void ObserveTutorialTurn(TurnResult result)
    {
        if (unseenLessons == SegmentLessons.None || pendingBoardOutcome != null ||
            activeBoardRuntime.Controller.IsTerminal && tutorialExit == null) return;
        var player = activeBoardRuntime.PlayerId;
        if ((unseenLessons & SegmentLessons.Movement) != 0 &&
            result.Events.Any(change => change is EntityMovedEvent step && step.EntityId.Equals(player)) &&
            result.Events.Any(change => change is ActionCostAppliedEvent cost && cost.EntityId.Equals(player)))
            pendingLessons |= SegmentLessons.Movement;
        if ((unseenLessons & SegmentLessons.Food) != 0 && result.Events.Any(change => change switch
        {
            GroundPickupResolvedEvent pickup => pickup.PlayerId.Equals(player) && pickup.ResourceId == InventoryItemActionEvent.Satiety && pickup.Applied > 0,
            InventoryItemActionEvent item => item.PlayerId.Equals(player) && item.ResourceId == InventoryItemActionEvent.Satiety && item.Applied > 0,
            QuickItemUsedEvent quick => quick.PlayerId.Equals(player) && quick.ResourceId == InventoryItemActionEvent.Satiety && quick.Applied > 0,
            FoodRestoredEvent food => food.PlayerId.Equals(player) && food.Amount > 0,
            _ => false
        })) pendingLessons |= SegmentLessons.Food;
        unseenLessons &= ~pendingLessons;
        if (pendingLessons != SegmentLessons.None) UpdatePresentationBlocks();
    }

    private void TryShowTutorialCard()
    {
        if (pendingLessons == SegmentLessons.None || IsGameplayInputBlocked || Time.frameCount <= gameplayInputResumeFrame ||
            activeBoardPresenter == null || activeBoardRuntime.Controller.IsTerminal && tutorialExit == null ||
            session.ActiveRun?.Status != RunStatus.Active) return;
        var gate = activeBoardPresenter.Coordinator.Gate;
        if (gate.State != PresentationGateState.Idle || (gate.Blocks & ~PresentationInputBlock.Modal) != PresentationInputBlock.None) return;
        bool movement = (pendingLessons & SegmentLessons.Movement) != 0;
        pendingLessons &= ~(movement ? SegmentLessons.Movement : SegmentLessons.Food);
        var fallback = movement ? activePlayerView.GetComponentInChildren<SpriteRenderer>()?.sprite :
            (boardScript.groundFoodTiles ?? Array.Empty<GameObject>()).Select(prefab => prefab?.GetComponentInChildren<SpriteRenderer>()?.sprite)
                .FirstOrDefault(sprite => sprite != null);
        string id = movement ? MovementCardId : FoodCardId;
        tutorialCard = TutorialCardView.Open(transform, movement ? "Moving costs satiety" : "Food restores satiety",
            movement ? "Each step uses some satiety. At zero satiety, you starve." :
                "Eat food to regain satiety. You can eat it now or carry it for later.",
            movement ? "Tutorial/Movement" : "Tutorial/Food", fallback, levelText != null ? levelText.font : null,
            () => DismissTutorialCard(id));
        UpdatePresentationBlocks();
    }

    private void DismissTutorialCard(string id)
    {
        if (tutorialCard == null) return;
        var profile = session.Profile;
        if (!profile.HasPersistentNote(id))
        {
            var snapshot = PersistenceJsonSerializer.DeserializeProfile(PersistenceJsonSerializer.SerializeProfile(profile));
            snapshot.AddPersistentNote(id);
            if (saveStore.SaveProfile(snapshot).IsFailure)
            {
                TutorialCardView.ShowSaveFailure(tutorialCard);
                return;
            }
            profile.AddPersistentNote(id);
        }
        var shown = tutorialCard;
        tutorialCard = null;
        shown.SetActive(false);
        Destroy(shown);
        gameplayInputResumeFrame = Time.frameCount;
        UpdatePresentationBlocks();
    }

    private void HideTutorialCard()
    {
        pendingLessons = SegmentLessons.None;
        tutorialExit = null;
        if (tutorialCard == null) return;
        tutorialCard.SetActive(false);
        Destroy(tutorialCard);
        tutorialCard = null;
    }

    private void LayoutFieldNotesFeedback()
    {
        if (activeIntentLegend != null)
            fieldNotes?.SetDiscoveryArea(activeIntentLegend.PanelBounds, activeIntentLegend.IsVisible);
    }

    private void DisposeIntentUi()
    {
        if (activeIntents != null)
            activeIntents.Dispose();
        activeIntents = null;
        if (activeIntentLegend != null)
            fieldNotes?.SetDiscoveryArea(activeIntentLegend.PanelBounds, false);
        activeIntentLegend?.Dispose();
        activeIntentLegend = null;
        activeToolHud?.Dispose();
        activeToolHud = null;
        if (intentLayoutCamera != null)
        {
            intentLayoutCamera.rect = originalIntentCameraRect;
            intentLayoutCamera.orthographicSize = originalIntentCameraSize;
        }
        intentLayoutCamera = null;
        if (activeIntentOwner != null)
        {
            activeIntentOwner.SetActive(false);
            Destroy(activeIntentOwner);
        }
        activeIntentOwner = null;
    }

    private void EnsureFieldNotes()
    {
        if (fieldNotes != null && ReferenceEquals(fieldNotesProfile, session.Profile)) return;
        DisposeFieldNotes();
        if (factKnowledge == null) factKnowledge = FactContentCatalog.Load();
        fieldNotesProfile = session.Profile;
        factRecorder = new FactDiscoveryRecorder(fieldNotesProfile, factKnowledge, current =>
        {
            if (saveStore == null) throw new InvalidOperationException("Fact discovery requires the profile save store.");
            return saveStore.SaveProfile(current);
        });
        fieldNotesOwner = new GameObject("Profile Field Notes") { hideFlags = HideFlags.DontSave };
        fieldNotesOwner.transform.SetParent(transform, false);
        fieldNotes = fieldNotesOwner.AddComponent<FieldNotesPresenter>();
        fieldNotes.Bind(fieldNotesProfile, factKnowledge, MayOpenFieldNotes, SetFieldNotesInputBlocked,
            new Vector2(Screen.width, Screen.height));
        fieldNotes.Opened += OpenKnowledgeAtlas;
        fieldNotes.Closed += CloseKnowledgeAtlas;
        fieldNotes.SelectionChanged += ShowAtlasFact;
    }

    private HallowBlaze.Presentation.Atlas.AtlasScreenController FindAtlas(bool create)
    {
        var atlas = FindAnyObjectByType<HallowBlaze.Presentation.Atlas.AtlasScreenController>();
        if (atlas != null || !create) return atlas;
        GameObject prefab = Resources.Load<GameObject>("Atlas/AtlasScreen");
        if (prefab == null) throw new InvalidOperationException("Atlas screen prefab is required to read recorded knowledge.");
        GameObject owner = Instantiate(prefab, transform);
        return owner.GetComponent<HallowBlaze.Presentation.Atlas.AtlasScreenController>();
    }

    private void OpenKnowledgeAtlas() => FindAtlas(true).OpenReader();
    private void CloseKnowledgeAtlas() => FindAtlas(false)?.CloseReader();
    private void ShowAtlasFact(string factId)
    {
        if (fieldNotes.IsOpen) FindAtlas(false)?.ShowFact(factId);
    }

    private bool MayOpenFieldNotes()
    {
        if ((!enabled && !fieldNotesAfterDeath) || !fieldNotesGameplayScene || doingSetup ||
            boardStartupInProgress || terminalActionRequested || tutorialCard != null || pendingLessons != SegmentLessons.None ||
            gameplayInputBlocked && !fieldNotesAfterDeath)
            return false;
        if (activeBoardPresenter == null) return true;
        PresentationGate gate = activeBoardPresenter.Coordinator.Gate;
        return gate.State == PresentationGateState.Idle &&
            (gate.Blocks & PresentationInputBlock.Interaction) == PresentationInputBlock.None;
    }

    private void SetFieldNotesInputBlocked(bool blocked)
    {
        fieldNotesInputBlocked = blocked;
        if (blocked)
        {
            restoreTerminalFocusAfterReading = terminalFocus != null && terminalFocus.isActiveAndEnabled;
            if (restoreTerminalFocusAfterReading) terminalFocus.enabled = false;
            activeIntentLegend?.Hide();
        }
        else if (restoreTerminalFocusAfterReading)
        {
            restoreTerminalFocusAfterReading = false;
            if (terminalFocus != null) terminalFocus.enabled = true;
        }
        if (victoryActions != null) victoryActions.SetActive(!blocked);
        if (!blocked) gameplayInputResumeFrame = Time.frameCount;
        UpdatePresentationBlocks();
    }

    private void DisposeFieldNotes()
    {
        fieldNotes?.Dispose();
        fieldNotes = null;
        fieldNotesProfile = null;
        factRecorder = null;
        if (fieldNotesOwner != null) Destroy(fieldNotesOwner);
        fieldNotesOwner = null;
    }

    private void ObservePresentedObservation(FactObservation observation)
    {
        EnsureFieldNotes();
        foreach (FactDiscovery discovery in factRecorder.Observe(observation)) fieldNotes.ShowDiscovery(discovery);
    }

    private void ReportPresentationDiagnostic(PresentationDiagnostic diagnostic)
    {
#if UNITY_EDITOR
        if (authoringLaunchRequired && diagnostic.Code != PresentationDiagnosticCode.Canceled)
            EndAuthoringTest();
#endif
        if (diagnostic.Code != PresentationDiagnosticCode.Canceled)
            Debug.LogError("Board presentation failed: " + diagnostic.Code + " at event " +
                diagnostic.EventIndex + " (" + diagnostic.EventType + "): " + diagnostic.Error);
    }

    private void UpdatePresentationBlocks()
    {
        UpdateBoardVisibility();
        fieldNotes?.SetAvailable((enabled || fieldNotesAfterDeath) && fieldNotesGameplayScene &&
            !doingSetup && !boardStartupInProgress && !terminalActionRequested &&
            (fieldNotesAfterDeath || !IsRouteChoiceActive && !boardOutcomeHandled));
        if (activeIntentOwner != null)
            activeIntentOwner.SetActive(enabled && !doingSetup && !boardStartupInProgress &&
                !IsRouteChoiceActive && !boardOutcomeHandled && !terminalActionRequested &&
                activeBoardRuntime != null && !activeBoardRuntime.IsDisposed);
        if (activeIntentLegend != null)
            activeIntentLegend.Root.SetActive(!fieldNotesInputBlocked);
        if (activeToolHud != null)
            activeToolHud.Root.SetActive(!fieldNotesInputBlocked && activeIntentLegend?.IsVisible != true);
        if (IsRouteChoiceActive || boardOutcomeHandled)
            activePlayerView?.SetHudVisible(false);
        if (activeBoardPresenter == null)
            return;
        PresentationGate gate = activeBoardPresenter.Coordinator.Gate;
        gate.SetBlocked(PresentationInputBlock.Setup, doingSetup || boardStartupInProgress);
        gate.SetBlocked(PresentationInputBlock.Modal, gameplayInputBlocked || pendingToolSourceCheckpoint || IsRouteChoiceActive ||
            tutorialCard != null || pendingLessons != SegmentLessons.None);
        gate.SetBlocked(PresentationInputBlock.FieldNotes, fieldNotesInputBlocked);
        gate.SetBlocked(PresentationInputBlock.Disabled, !enabled || boardOutcomeHandled ||
            terminalActionRequested || Time.frameCount <= gameplayInputResumeFrame);
    }

    private void UpdateBoardVisibility()
    {
        if (!fieldNotesGameplayScene)
        {
            ReleaseBoardCamera();
            return;
        }
        Camera camera = Camera.main;
        if (camera == null)
            return;
        if (boardVisibilityCamera != camera)
        {
            ReleaseBoardCamera();
            boardVisibilityCamera = camera;
            gameplayCullingMask = camera.cullingMask;
            var clearOwner = new GameObject("Board viewport clear") { hideFlags = HideFlags.DontSave };
            clearOwner.transform.SetParent(camera.transform, false);
            viewportClearCamera = clearOwner.AddComponent<Camera>();
            viewportClearCamera.cullingMask = 0;
            viewportClearCamera.clearFlags = CameraClearFlags.SolidColor;
            viewportClearCamera.useOcclusionCulling = false;
        }
        viewportClearCamera.rect = new Rect(0, 0, 1, 1);
        viewportClearCamera.depth = camera.depth - 1;
        viewportClearCamera.backgroundColor = camera.backgroundColor;
        viewportClearCamera.targetDisplay = camera.targetDisplay;
        viewportClearCamera.targetTexture = camera.targetTexture;
        viewportClearCamera.enabled = camera.isActiveAndEnabled;
        bool visible = enabled && !doingSetup && !boardStartupInProgress && !IsRouteChoiceActive &&
            !boardOutcomeHandled && !terminalActionRequested &&
            activeBoardRuntime != null && !activeBoardRuntime.IsDisposed;
        camera.cullingMask = visible ? gameplayCullingMask : 0;
    }

    private void ReleaseBoardCamera()
    {
        if (boardVisibilityCamera != null)
            boardVisibilityCamera.cullingMask = gameplayCullingMask;
        boardVisibilityCamera = null;
        if (viewportClearCamera != null)
        {
            viewportClearCamera.enabled = false;
            Destroy(viewportClearCamera.gameObject);
        }
        viewportClearCamera = null;
    }

    /// <summary>Maps an ordered terminal event from the exact active runtime to its guarded lifecycle outcome.</summary>
    /// <param name="request">The originating runtime's request instance; replaced-board instances are stale.</param>
    /// <param name="outcome">An already-resolved exit, starvation, or death event.</param>
    /// <returns>Whether this active board accepted the outcome once.</returns>
    public bool TryNotify(BoardRequest request, GameEvent outcome)
    {
        if (!ReferenceEquals(request, activeBoardRequest) || boardOutcomeHandled ||
            activeBoardRuntime == null || activeBoardRuntime.IsDisposed || tutorialExit != null)
            return false;
        BoardOutcome boardOutcome;
        if (outcome is ExitReachedEvent reached)
        {
            LandmarkRecord landmark = ResolveLandmarkExit(reached);
            if (session.ActiveRun.ActiveLandmark != null && landmark == null) return false;
            boardOutcome = BoardOutcome.ExitReached(request, landmark);
            if (unseenLessons != SegmentLessons.None && activeBoardRuntime.Controller.IsTerminal &&
                activeBoardPresenter?.Coordinator.Gate.State == PresentationGateState.Presenting)
            {
                tutorialExit = boardOutcome;
                activePlayerView?.ShowEvent(outcome);
                return true;
            }
        }
        else if (outcome is PlayerStarvedEvent)
            boardOutcome = BoardOutcome.PlayerDied(request, DeathReason.Starvation);
        else if (outcome is PlayerDiedEvent)
            boardOutcome = BoardOutcome.PlayerDied(request, DeathReason.HealthDepleted);
        else
            return false;
        if (!HandleBoardOutcome(boardOutcome))
            return false;
        if (activePlayerView != null)
            activePlayerView.ShowEvent(outcome);
        return true;
    }

    private LandmarkRecord ResolveLandmarkExit(ExitReachedEvent reached)
    {
        var authored = boardScript?.ActiveLandmark;
        if (authored?.IsShared == true) return null;
        if (authored == null || activeBoardRuntime == null || !activeBoardRuntime.Controller.IsTerminal ||
            !reached.PlayerId.Equals(activeBoardRuntime.PlayerId) ||
            !activeBoardRuntime.BoardState.TryGetEntity(reached.ExitId, out var exitEntity) ||
            !activeBoardRuntime.BoardState.TryGetEntity(reached.PlayerId, out var playerEntity) ||
            !exitEntity.Definition.Traits.IsExit || !exitEntity.Position.Equals(playerEntity.Position)) return null;
        foreach (var goal in authored.Outcomes)
            if (goal.ExitEntityId.Equals(reached.ExitId)) return new LandmarkRecord(activeBoardRequest.Address,
                authored.TemplateId, authored.TemplateVersion, authored.VariantId, goal.Id);
        return null;
    }

    /// <summary>
    /// Applies one result emitted by the currently active local board.
    /// Intermediate exits checkpoint the next segment; final arrival reconciles discovery before the atlas.
    /// Failed boundaries stay blocked and may retry without another turn or a second arrival save.
    /// </summary>
    /// <param name="outcome">The board outcome to handle.</param>
    /// <returns><c>true</c> when the matching outcome was accepted; otherwise <c>false</c>.</returns>
    public bool HandleBoardOutcome(BoardOutcome outcome)
    {
        if (outcome == null
            || activeBoardRequest == null
            || boardOutcomeHandled
            || handlingBoardOutcome
            || (arrivalCheckpointCommitted
                ? !ReferenceEquals(outcome, pendingBoardOutcome)
                : !BoardOutcomeIdentityGuard.ValidateOutcome(outcome, activeBoardRequest, session?.ActiveRun, out _)))
        {
            return false;
        }

        if (outcome.Type == BoardOutcomeType.ExitReached && session.ActiveRun.ActiveLandmark != null &&
            (outcome.Landmark == null || activeBoardRuntime == null || !activeBoardRuntime.Controller.IsTerminal ||
            !activeBoardRuntime.BoardState.TryGetEntity(activeBoardRuntime.PlayerId, out var currentPlayer) ||
            !activeBoardRuntime.BoardState.TryGetEntity(HallowBlaze.Core.Board.State.BoardLayer.Terrain,
                currentPlayer.Position, out var currentExit) ||
            ResolveLandmarkExit(new ExitReachedEvent(activeBoardRuntime.PlayerId, currentExit.Id))?.OutcomeId != outcome.Landmark.OutcomeId)) return false;

        if (outcome.Type == BoardOutcomeType.ExitReached || outcome.Type == BoardOutcomeType.PlayerDied)
            DisposeIntentUi();
        switch (outcome.Type)
        {
            case BoardOutcomeType.ExitReached:
                if (!TryEnsureWorldMap())
                    return false;
                pendingBoardOutcome = outcome;
                SetGameplayInputBlocked(true);
                if (outcome.Request.Address != null && !arrivalCheckpointCommitted)
                {
                    if (!worldMap.Travel.TryCompleteSegment(outcome.Request, out SaveStoreResult checkpoint, out bool arrived, outcome.Landmark))
                        return false;
                    if (checkpoint.IsFailure)
                    {
                        Debug.LogError("Segment checkpoint failed: " + checkpoint.Type);
                        return false;
                    }
                    if (!arrived)
                    {
                        boardOutcomeHandled = true;
                        pendingBoardOutcome = null;
                        UpdatePresentationBlocks();
#if UNITY_EDITOR
                        authoringContext?.ExpectSceneReload(SceneManager.GetActiveScene().name);
#endif
                        sceneLoader(SceneManager.GetActiveScene().name);
                        return true;
                    }
                    arrivalCheckpointCommitted = true;
                }
                if (!arrivalDiscoveryCommitted)
                {
                    WorldMapCommandResult discovery = worldMap.ReconcileCompletedTravel();
                    if (!discovery.IsSuccess)
                    {
                        Debug.LogError("Arrival discovery checkpoint failed: " + discovery.ErrorMessage);
                        return false;
                    }
                    arrivalDiscoveryCommitted = true;
                }
#if UNITY_EDITOR
                if (authoringContext?.IsSketchPath == true)
                {
                    string nextRoad = authoringContext.NextSketchRoad(session.ActiveRun);
                    if (nextRoad == null)
                    {
                        EndAuthoringTest();
                        break;
                    }
                    if (worldMap.ChoiceState != RouteChoiceState.RunSavePending && !worldMap.BeginRouteChoice().IsSuccess)
                    {
                        ShowSourceSaveRetry();
                        return false;
                    }
                    if (!ChooseRoute(nextRoad))
                    {
                        ShowSourceSaveRetry();
                        return false;
                    }
                    ClearSourceSaveRetry();
                    break;
                }
#endif
                if (!BeginRouteChoice())
                    return false;
#if UNITY_EDITOR
                if (authoringLaunchRequired && authoringContext?.IsExpedition != true) EndAuthoringTest();
#endif
                break;

            case BoardOutcomeType.PlayerDied:
                if (!outcome.DeathReason.HasValue)
                    return false;
                handlingBoardOutcome = true;
                try { GameOver(outcome.DeathReason.Value == DeathReason.Starvation); }
                finally { handlingBoardOutcome = false; }
                break;

            default:
                return false;
        }

        pendingBoardOutcome = null;
        boardOutcomeHandled = true;
        UpdatePresentationBlocks();
        return true;
    }

    private void HideLevelImage()
    {
        if (boardStartupInProgress || activeBoardRequest == null)
            return;
        if (session?.ActiveRun?.ActiveLeg?.IntroState == DayIntroState.Pending)
            return;
        if (levelImage != null)
            levelImage.SetActive(false);

        doingSetup = false;
        activePlayerView?.SetHudVisible(true);
        UpdatePresentationBlocks();
    }

    /// <summary>Closes the run and shows completed days separately from death during the active day.</summary>
    /// <param name="isStarved">Whether the accepted terminal outcome was starvation.</param>
    public void GameOver(bool isStarved)
    {
        if (session == null || session.ActiveRun == null)
            return;

        fieldNotes?.ClearDiscoveryFeedback();
        CancelInvoke(nameof(HideLevelImage));
        RunState run = session.ActiveRun;
        if (run.Status == RunStatus.Active)
        {
            EnsurePersistence();
            SaveStoreResult result = lifecycle.MarkDead();
            if (result.IsFailure)
                Debug.LogError("Run completion save failed: " + result.Type);
        }

        if (levelText != null)
        {
            if (isStarved)
                levelText.text = "You've starved on Day " + Math.Max(1, run.CurrentDay) + ".\nCompleted days: " + run.CompletedDayCount;
            else
                levelText.text = "Your brain has been eaten on Day " + Math.Max(1, run.CurrentDay) + ".\nCompleted days: " + run.CompletedDayCount;
        }

        int score = ManageScore(run.CompletedDayCount);
        activePlayerView?.SetHudVisible(false);

        if (levelImage != null)
            levelImage.SetActive(true);

        GameObject scoreTextObject = GameObject.Find("ScoreText");
        if (scoreTextObject != null)
            scoreText = scoreTextObject.GetComponent<Text>();
        if (scoreText != null)
            scoreText.text = "Your current local record is " + score + " days.";

        fieldNotesAfterDeath = true;
        enabled = false;
        if (restartButton != null)
            restartButton.SetActive(true);
        if (menuButton != null)
            menuButton.SetActive(true);
        if (restartButton != null)
            terminalFocus = KeyboardMenuFocus.Attach(restartButton.transform.parent.gameObject, restartButton);
    #if UNITY_EDITOR
        if (authoringLaunchRequired) EndAuthoringTest();
    #endif
    }

    private int ManageScore(int score)
    {
#if UNITY_EDITOR
        if (authoringLaunchRequired)
        {
            if (authoringContext != null) authoringContext.HighScore = Math.Max(score, authoringContext.HighScore);
            return authoringContext?.HighScore ?? 0;
        }
#endif
        if (score > PlayerPrefs.GetInt("HighScore", 0))
            PlayerPrefs.SetInt("HighScore", score);

        return PlayerPrefs.GetInt("HighScore", 0);
    }

    private void OnRunStarted(RunState runState)
    {
        restoreTerminalFocusAfterReading = false;
        if (terminalFocus != null) terminalFocus.enabled = false;
        ClearVictoryActions();
        fieldNotesAfterDeath = false;
        fieldNotes?.Close();
        DisposeActiveBoardRuntime();
        worldMap = null;
        boardOutcomeHandled = false;
        pendingToolSourceCheckpoint = false;
        retrySourceSight = false;
        pendingSourceTransfer = null;
        ClearSourceSaveRetry();
        pendingBoardOutcome = null;
        arrivalCheckpointCommitted = false;
        arrivalDiscoveryCommitted = false;
        pendingChosenEdgeId = null;
        if (!boardStartupInProgress)
        {
            doingSetup = false;
            gameplayInputBlocked = false;
            gameplayInputResumeFrame = Time.frameCount;
        }
        SetRouteChoices(NoRouteChoices);
    }

    private void OnHealthRestored(RunState run, int amount)
    {
        if (activePlayerView == null || activeBoardRuntime == null || activeBoardRuntime.IsDisposed ||
            !ReferenceEquals(run, session.ActiveRun) || !ReferenceEquals(run, activeBoardRuntime.RunState))
            return;
        activePlayerView.Refresh(run.Health, run.Satiety);
        activePlayerView.AddResourceGains(amount, 0);
    }

    private void OnRunAbandoned(RunState runState)
    {
        if (!handlingBoardOutcome)
            DisposeActiveBoardRuntime();
        if (!boardStartupInProgress)
            doingSetup = false;
        gameplayInputBlocked = true;
        if (!handlingBoardOutcome || runState.Status != RunStatus.Won)
            SetRouteChoices(NoRouteChoices);
    }

    /// <summary>Starts normal run state; authoring sessions must retest through their isolated launcher instead.</summary>
    public void StartNewRun()
    {
        TryStartNewRun();
    }

    private bool TryStartNewRun()
    {
#if UNITY_EDITOR
        if (authoringLaunchRequired) return false;
#endif
        if (!enabled)
            enabled = true;

        nextRunSequence = checked(nextRunSequence + 1);
        RunStateConfiguration configuration = new RunStateConfiguration(
            InitialHealth,
            InitialSatiety,
            0,
            OpeningWarmUpOriginNodeId,
            inventoryContent: GroundPickupContent.Load());
        string runId = session.Profile.ProfileId + "-run-" +
            System.Guid.NewGuid().ToString("N");

        if (lifecycle == null)
        {
            session.StartNewRun(runId, 12345 + nextRunSequence, configuration);
            return true;
        }

        SaveStoreResult result = lifecycle.StartNewRun(
            runId,
            12345 + nextRunSequence,
            configuration);
        if (result.IsFailure)
        {
            Debug.LogError("New run save failed: " + result.Type);
            return false;
        }

        return true;
    }

    public void AbandonRun()
    {
        EnsurePersistence();
        SaveStoreResult result = lifecycle.DeleteRunAndAbandon();
        if (result.IsFailure)
            Debug.LogError("Run abandon failed: " + result.Type);
    }

    /// <summary>Detaches the persisted run; an authoring session also revokes its sandbox without opening normal storage.</summary>
    /// <returns>Whether the lifecycle accepted the exit; persistence failures remain retryable.</returns>
    public bool ExitToMenu()
    {
        EnsurePersistence();
        if (pendingToolSourceCheckpoint && !TrySaveTakenToolSources()) return false;
        SaveStoreResult result = lifecycle.ExitToMenu();
        if (result.IsFailure)
            Debug.LogError("Exit save failed: " + result.Type);

    #if UNITY_EDITOR
        if (result.IsSuccess && authoringLaunchRequired) EndAuthoringTest();
    #endif
        return result.IsSuccess;
    }

    /// <summary>Finalizes victory through the existing lifecycle and exposes keyboard-accessible new-run/menu actions.</summary>
    /// <remarks>Profile knowledge is preserved. Failed persistence leaves finalization retryable instead of starting a run.</remarks>
    public void WinGame()
    {
        RunState run = session?.ActiveRun;
        if (run == null || run.Status == RunStatus.Dead) return;
        EnsurePersistence();
        bool previousHandling = handlingBoardOutcome;
        handlingBoardOutcome = true;
        SaveStoreResult result;
        try { result = lifecycle.MarkWon(); }
        finally { handlingBoardOutcome = previousHandling; }
        if (result.IsFailure)
        {
            Debug.LogError("Run completion save failed: " + result.Type);
            return;
        }
        fieldNotes?.ClearDiscoveryFeedback();
        CancelInvoke(nameof(HideLevelImage));
        routeChoices = NoRouteChoices;
        SetGameplayInputBlocked(true);
        activePlayerView?.SetHudVisible(false);
        if (levelText != null)
            levelText.text = "You reached the destination!\nCompleted days: " + run.CompletedDayCount;
        int score = ManageScore(run.CompletedDayCount);
        if (scoreText != null) scoreText.text = "Your current local record is " + score + " days.";
        if (levelImage != null) levelImage.SetActive(false);
        fieldNotesAfterDeath = true;
        enabled = false;
        victoryActions = new GameObject("Victory actions", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        victoryActions.transform.SetParent(transform, false);
        Canvas canvas = victoryActions.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;
        RectTransform bar = new GameObject("Victory bar", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        bar.SetParent(victoryActions.transform, false);
        bar.anchorMin = Vector2.zero;
        bar.anchorMax = new Vector2(1, 0);
        bar.pivot = new Vector2(0.5f, 0);
        bar.anchoredPosition = Vector2.zero;
        bar.sizeDelta = new Vector2(0, 112);
        bar.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.08f, 0.95f);
        if (levelText != null)
        {
            RectTransform label = levelText.rectTransform;
            label.SetParent(bar, false);
            label.anchorMin = Vector2.zero;
            label.anchorMax = new Vector2(1, 0);
            label.pivot = new Vector2(0.5f, 0.5f);
            label.anchoredPosition = new Vector2(0, 80);
            label.sizeDelta = new Vector2(-16, 48);
            levelText.fontSize = 18;
            levelText.alignment = TextAnchor.MiddleCenter;
        }
        GameObject[] actions = { restartButton, menuButton };
        for (int index = 0; index < actions.Length; index++)
        {
            if (actions[index] == null) continue;
            RectTransform button = (RectTransform)actions[index].transform;
            button.SetParent(bar, false);
            button.anchorMin = new Vector2(index * 0.5f, 0);
            button.anchorMax = new Vector2((index + 1) * 0.5f, 0);
            button.pivot = new Vector2(0.5f, 0.5f);
            button.anchoredPosition = new Vector2(0, 28);
            button.sizeDelta = new Vector2(-16, 44);
            Text text = button.GetComponentInChildren<Text>(true);
            if (text != null) text.fontSize = 20;
            actions[index].SetActive(true);
        }
        if (restartButton != null) terminalFocus = KeyboardMenuFocus.Attach(bar.gameObject, restartButton);
    #if UNITY_EDITOR
        if (authoringLaunchRequired) EndAuthoringTest();
    #endif
    }

    /// <summary>Restarts normal gameplay after a terminal result; it never turns an authoring session into a normal run.</summary>
    public void RestartGame()
    {
#if UNITY_EDITOR
        if (authoringLaunchRequired) return;
#endif
        if (!TryBeginTerminalAction())
            return;

        RestoreRuntimeState();
        RequestNewRun();
        StartNewRun();
        sceneLoader(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMenuAfterGameOver()
    {
        if (session == null || session.ActiveRun != null ||
            !TryBeginTerminalAction())
            return;

        RestoreRuntimeState();
        ClearVictoryActions();
        if (!enabled)
            enabled = true;

        sceneLoader(MenuSceneName);
    }

    private void ClearVictoryActions()
    {
        if (victoryActions == null) return;
        victoryActions.SetActive(false);
        Destroy(victoryActions);
        victoryActions = null;
    }

    private bool TryBeginTerminalAction()
    {
        if (terminalActionRequested)
            return false;

        terminalActionRequested = true;
        SetButtonInteractable(restartButton, false);
        SetButtonInteractable(menuButton, false);
        return true;
    }

    private void RestoreRuntimeState()
    {
        Time.timeScale = 1f;
        SetGameplayInputBlocked(false);
    }

    private void DisposeActiveBoardRuntime()
    {
        HideTutorialCard();
        fieldNotes?.ClearDiscoveryFeedback();
        if (activeBoardPresenter != null)
            activeBoardPresenter.Dispose();
        activeBoardPresenter = null;
        DisposeIntentUi();
        activePlayerView = null;
        if (activeBoardRuntime != null)
            activeBoardRuntime.Dispose();

        activeBoardRuntime = null;
        activeBoardRequest = null;
        if (boardScript != null)
            boardScript.ClearActiveRequest();
    }

    private static void SetButtonInteractable(GameObject target, bool interactable)
    {
        if (target == null)
            return;

        Button button = target.GetComponent<Button>();
        if (button != null)
            button.interactable = interactable;
    }

    private void EnsurePersistence()
    {
#if UNITY_EDITOR
        if (authoringLaunchRequired && (authoringContext == null || authoringContext.IsDisposed))
            throw new InvalidOperationException("Authoring persistence is unavailable; normal storage is forbidden.");
#endif
        if (lifecycle != null)
            return;

        saveStore = new FileSystemSaveStore(
    #if UNITY_EDITOR
            authoringContext != null ? authoringContext.SaveRoot :
    #endif
            GetPersistenceRoot(), inventoryContent: GroundPickupContent.Load());
        SaveStoreResult<ProfileState> profileResult = saveStore.LoadProfile();
        ProfileState profile = profileResult.IsSuccess
            ? profileResult.Data
            : session.Profile;

        if (profileResult.Type != SaveStoreResultType.Missing && profileResult.IsFailure)
            Debug.LogError("Profile load failed: " + profileResult.Type);

        if (!ReferenceEquals(profile, session.Profile))
        {
            session.OnRunStarted -= OnRunStarted;
            session.OnRunAbandoned -= OnRunAbandoned;
            session.OnHealthRestored -= OnHealthRestored;
            session = new GameSession(profile);
            session.OnRunStarted += OnRunStarted;
            session.OnRunAbandoned += OnRunAbandoned;
            session.OnHealthRestored += OnHealthRestored;
        }

        lifecycle = new RunLifecycleService(session, saveStore);
        EnsureFieldNotes();
        worldDefinition = null;
        worldMap = null;
    }

    private bool TryStartNewGame()
    {
        ProfileState currentProfile = session.Profile;
        ProfileState freshProfile = new ProfileState(
            currentProfile.ProfileId,
            currentProfile.WorldDefinitionId,
            currentProfile.WorldDefinitionVersion);
        nextRunSequence = checked(nextRunSequence + 1);
        RunStateConfiguration configuration = new RunStateConfiguration(
            InitialHealth,
            InitialSatiety,
            0,
            OpeningWarmUpOriginNodeId,
            inventoryContent: GroundPickupContent.Load());
        RunState freshRun = new RunState(
            freshProfile.ProfileId + "-run-" + System.Guid.NewGuid().ToString("N"),
            12345 + nextRunSequence,
            configuration);

        SaveStoreResult resetResult = saveStore.ResetGame(freshProfile, freshRun);
        if (resetResult.IsFailure)
        {
            Debug.LogError("New game reset failed: " + resetResult.Type);
            return false;
        }

        session.OnRunStarted -= OnRunStarted;
        session.OnRunAbandoned -= OnRunAbandoned;
        session.OnHealthRestored -= OnHealthRestored;
        session = new GameSession(freshProfile);
        session.OnRunStarted += OnRunStarted;
        session.OnRunAbandoned += OnRunAbandoned;
        session.OnHealthRestored += OnHealthRestored;
        lifecycle = new RunLifecycleService(session, saveStore);
        EnsureFieldNotes();
        worldDefinition = null;
        worldMap = null;
        session.ContinueRun(freshRun);
        return true;
    }

    private bool TryEnsureWorldMap()
    {
        EnsurePersistence();
        if (worldMap != null)
            return true;

        if (worldDefinitionJson == null
    #if UNITY_EDITOR
            && authoringContext == null
    #endif
            )
        {
            Debug.LogError("World definition JSON is not assigned on GameManager.");
            return false;
        }

        try
        {
            worldDefinition =
#if UNITY_EDITOR
                authoringContext != null ? authoringContext.World :
#endif
                WorldDefinitionJson.Deserialize(worldDefinitionJson.text);
            worldMap = new WorldMapService(
                worldDefinition,
                session,
                saveStore,
                RadioTowerLandmark.CreateToolSources(worldDefinition));
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError("World definition could not be initialized: " + exception.Message);
            return false;
        }
    }

    private bool TryEnterCurrentWorldNode()
    {
        if (!TryEnsureWorldMap())
            return false;

        WorldMapCommandResult pendingDiscovery = worldMap.RetryPendingDiscovery();
        if (!pendingDiscovery.IsSuccess)
        {
            Debug.LogError("Discovery recovery failed: " + pendingDiscovery.ErrorMessage);
            return false;
        }

        WorldMapCommandResult arrival = worldMap.ReconcileCompletedTravel();
        if (!arrival.IsSuccess)
        {
            Debug.LogError("Arrival recovery failed: " + arrival.ErrorMessage);
            return false;
        }

        WorldMapCommandResult result = worldMap.EnterCurrentNode();
        if (result.IsSuccess)
            return true;

        Debug.LogError(
            "Current world node entry failed: " + result.Status +
            (string.IsNullOrEmpty(result.ErrorMessage)
                ? string.Empty
                : " (" + result.ErrorMessage + ")"));
        return false;
    }

    private bool TryStartOpeningWarmUp()
    {
        if (!TryEnsureWorldMap())
            return false;

        RunState run = session.ActiveRun;
        if (run == null || run.Status != RunStatus.Active ||
            run.ActiveLeg != null ||
            !string.Equals(run.WorldNodeId, OpeningWarmUpOriginNodeId, StringComparison.Ordinal))
        {
            Debug.LogError("Opening warm-up cannot start from the current run checkpoint.");
            return false;
        }

        if (!worldDefinition.TryGetEdge(OpeningWarmUpEdgeId, out WorldEdgeDefinition openingEdge) ||
            !string.Equals(openingEdge.FromNodeId, OpeningWarmUpOriginNodeId, StringComparison.Ordinal))
        {
            Debug.LogError("Opening warm-up route is missing or has an invalid origin.");
            return false;
        }

        SaveStoreResult result = worldMap.Travel.StartRoute(OpeningWarmUpEdgeId);
        if (result.IsFailure)
        {
            Debug.LogError("Opening warm-up checkpoint failed: " + result.Type);
            return false;
        }

        return true;
    }

    private void SetRouteChoices(IReadOnlyList<WorldMapExitOption> choices)
    {
        routeChoices = choices ?? NoRouteChoices;
        UpdatePresentationBlocks();
        OnRouteChoicesChanged?.Invoke(routeChoices);
    }

    internal static string GetPersistenceRoot()
    {
#if UNITY_EDITOR
        if (instance != null && instance.authoringLaunchRequired)
            return (instance.authoringContext ?? throw new InvalidOperationException("Authoring storage is fenced.")).RetainedSaveRoot;
        if (BoardAuthoringTestContext.IsRequested)
            return (BoardAuthoringTestContext.Active ?? throw new InvalidOperationException("Unclaimed authoring persistence.")).SaveRoot;
#endif
        return string.IsNullOrEmpty(PersistenceRootOverride)
            ? PersistencePathProvider.GetSaveRoot()
            : PersistenceRootOverride;
    }

#if UNITY_EDITOR
    private void EndAuthoringTest()
    {
        authoringContext?.End(this);
        CancelInvoke(nameof(HideLevelImage));
        SetGameplayInputBlocked(true);
        if (activeBoardPresenter != null && activeBoardPresenter.Coordinator.Gate.State != PresentationGateState.Idle)
            StartCoroutine(ReleaseAuthoringBoardAfterCommand(activeBoardRuntime, activeBoardPresenter));
        else
            DisposeActiveBoardRuntime();
        Time.timeScale = 1f;
    }

    private System.Collections.IEnumerator ReleaseAuthoringBoardAfterCommand(BoardRuntime runtime, BoardEventPresenter presenter)
    {
        while (ReferenceEquals(activeBoardRuntime, runtime) && !runtime.IsDisposed &&
            presenter.Coordinator.Gate.State != PresentationGateState.Idle)
            yield return null;
        if (ReferenceEquals(activeBoardRuntime, runtime)) DisposeActiveBoardRuntime();
    }
#endif
}
