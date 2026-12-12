using System;
using System.Collections.Generic;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.Generation;
using HallowBlaze.Core.Generation.Landmarks;
using HallowBlaze.Core.Generation.Pipeline;
using HallowBlaze.Core.Generation.Validation;
using HallowBlaze.Core.Random;
using HallowBlaze.Core.Session;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Resolution;
using HallowBlaze.Presentation.Runtime;
using UnityEngine;
using EntityId = HallowBlaze.Core.Board.Primitives.EntityId;

public class BoardManager : MonoBehaviour
{
    [Serializable]
    public class Count
    {
        public int minimum;
        public int maximum;

        public Count(int min, int max)
        {
            minimum = min;
            maximum = max;
        }
    }

    public int columns = 8;
    public int rows = 8;
    public Count wallCount = new Count(5, 9);
    public Count foodCount = new Count(1, 5);
    public Count aidCount = new Count(0, 1);
    public Count buriedCount = new Count(0, 1);
    public GameObject exit;
    public GameObject[] floorTiles;
    public GameObject[] wallTiles;
    public GameObject[] groundFoodTiles;
    public GameObject bushFoodTiles;
    public GameObject[] buriedFoodTiles;
    public GameObject[] aidTiles;
    public GameObject[] enemyTiles;
    public GameObject[] outerWallTiles;

    private Transform boardHolder;
    private readonly List<Vector3> gridPositions = new List<Vector3>();
    private DeterministicRandomStream gameplayRandom;
    private DeterministicRandomStream cosmeticRandom;
    private System.Random legacyGameplayRandom;
    private BoardRequest activeRequest;
    private BoardRuntime activeRuntime;
    private BoardBlueprint activeBlueprint;
    private BoardGenerationResult activeGenerationResult;
    private LandmarkBoard activeLandmark;

    private void InitialiseList()
    {
        gridPositions.Clear();
        for (int x = 1; x < columns - 1; x++)
        {
            for (int y = 1; y < rows - 1; y++)
                gridPositions.Add(new Vector3(x, y, 0f));
        }
    }

    private void BoardSetup(Transform targetHolder, ICollection<LegacyBoardView> layout)
    {
        RequirePrefabs(floorTiles, nameof(floorTiles));
        RequirePrefabs(outerWallTiles, nameof(outerWallTiles));

        for (int x = -1; x < columns + 1; x++)
        {
            for (int y = -1; y < rows + 1; y++)
            {
                bool isOuterWall = x == -1 || x == columns || y == -1 || y == rows;
                GameObject[] choices = isOuterWall ? outerWallTiles : floorTiles;
                GameObject prefab = choices[cosmeticRandom.NextInt(0, choices.Length)];
                GameObject instance = Instantiate(
                    prefab,
                    new Vector3(x, y, 0f),
                    Quaternion.identity,
                    targetHolder);
                layout.Add(new LegacyBoardView(
                    instance,
                    isOuterWall
                        ? LegacyBoardContentKind.OuterWall
                        : LegacyBoardContentKind.Floor,
                    new GridPosition(x, y)));
            }
        }
    }

    private Vector3 RandomPosition()
    {
        if (gridPositions.Count == 0)
        {
            throw new BoardRuntimeCompositionException(
                BoardRuntimeDiagnosticCode.InvalidInput,
                "generator:no-free-position");
        }

        int randomIndex = NextGameplayInt(0, gridPositions.Count);
        Vector3 randomPosition = gridPositions[randomIndex];
        gridPositions.RemoveAt(randomIndex);
        return randomPosition;
    }

    private void LayoutObjectAtRandom(
        GameObject[] tileArray,
        int minimum,
        int maximum,
        LegacyBoardContentKind contentKind,
        Transform targetHolder,
        ICollection<LegacyBoardView> layout)
    {
        int objectCount = legacyGameplayRandom != null
            ? legacyGameplayRandom.Next(minimum, maximum + 1)
            : gameplayRandom.NextIntInclusive(minimum, maximum);
        if (objectCount > 0)
            RequirePrefabs(tileArray, contentKind.ToString());

        for (int index = 0; index < objectCount; index++)
        {
            Vector3 randomPosition = RandomPosition();
            GameObject tileChoice = tileArray[NextGameplayInt(0, tileArray.Length)];
            int? enemyDamage = contentKind == LegacyBoardContentKind.Enemy
                ? ReadEnemyDamage(tileChoice) : (int?)null;
            GameObject instance = Instantiate(
                tileChoice,
                randomPosition,
                Quaternion.identity,
                targetHolder);
            layout.Add(new LegacyBoardView(
                instance,
                ResolveContentKind(tileChoice, contentKind),
                new GridPosition((int)randomPosition.x, (int)randomPosition.y),
                enemyDamage));

            if (contentKind == LegacyBoardContentKind.Wall &&
                NextGameplayInt(0, 100) > 90)
            {
                if (bushFoodTiles == null)
                {
                    throw new BoardRuntimeCompositionException(
                        BoardRuntimeDiagnosticCode.InvalidInput,
                        "prefab:BushFood");
                }

                GameObject bushFood = Instantiate(
                    bushFoodTiles,
                    randomPosition,
                    Quaternion.identity,
                    targetHolder);
                layout.Add(new LegacyBoardView(
                    bushFood,
                    LegacyBoardContentKind.BushFood,
                    new GridPosition((int)randomPosition.x, (int)randomPosition.y)));
            }
        }
    }

    private int NextGameplayInt(int minimumInclusive, int maximumExclusive)
    {
        return legacyGameplayRandom != null
            ? legacyGameplayRandom.Next(minimumInclusive, maximumExclusive)
            : gameplayRandom.NextInt(minimumInclusive, maximumExclusive);
    }

    private static int ReadEnemyDamage(GameObject prefab)
    {
        Enemy enemy = prefab.GetComponent<Enemy>();
        if (enemy == null || (enemy.playerDamage != 10 && enemy.playerDamage != 20))
            throw new BoardRuntimeCompositionException(BoardRuntimeDiagnosticCode.InvalidInput,
                "prefab:Enemy:missing-or-unsupported-damage:" + prefab.name);
        return enemy.playerDamage;
    }

    /// <summary>
    /// Creates and validates the addressed layout before publishing one authoritative runtime.
    /// Ordinary version 5 adds medical supply; versions 1-4, checkpoint and legacy boards retain their generation.
    /// Authored landmarks require the exact durably selected template/version/variant and use the same runtime/resolver.
    /// A failed setup destroys its staged views and leaves no active request or runtime.
    /// Ordinary enemy rules come from the catalog; legacy variants retain prefab 10/20 HP data.
    /// Initial domain plans exist before activation.
    /// Independent addressed layout/cosmetic streams keep presentation draws out of gameplay; v1/v2 migrations retain seeded legacy layout.
    /// </summary>
    /// <param name="request">The immutable run, node, and generation inputs for this board.</param>
    /// <param name="runState">The active run referenced by <paramref name="request"/>.</param>
    /// <param name="playerView">The scene-owned player view at its initial grid position.</param>
    /// <returns>The complete runtime owned for this board lifetime.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> or <paramref name="runState"/> is null.
    /// </exception>
    /// <exception cref="BoardRuntimeCompositionException">Input identity, layout bounds or view mappings are invalid.</exception>
    /// <exception cref="BoardGenerationException">The ordinary candidate does not pass the independent validator.</exception>
    public BoardRuntime SetupScene(
        BoardRequest request,
        RunState runState,
        GameObject playerView) => SetupSceneForBiome(request, runState, playerView, false);

    internal BoardRuntime SetupSceneForBiome(BoardRequest request, RunState runState, GameObject playerView, bool snowFloor)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));
        if (runState == null)
            throw new ArgumentNullException(nameof(runState));
        ReleaseCurrentBoard();
#if UNITY_EDITOR
        if (BoardAuthoringTestContext.IsRequested)
        {
            BoardAuthoringTestContext context = BoardAuthoringTestContext.Active ??
                throw new InvalidOperationException("The authoring context must be claimed before board setup.");
            snowFloor = context.UsesSnowFloor(request.Address?.EdgeId);
            LandmarkBoard snapshot = context.CreateBoard(request, runState);
            if (snapshot != null)
                return SetupOrdinaryScene(request, runState, playerView, snapshot, RadioTowerLandmark.Load(), snowFloor);
        }
#endif
        if (request.Address?.GenerationConfigurationId == RadioTowerLandmark.ConfigurationId)
        {
            LandmarkRecord selection = runState.ActiveLandmark;
            RadioTowerLandmark content = RadioTowerLandmark.Load();
            LandmarkTemplate template = content.ReadTemplate();
            if (selection == null || !selection.Address.Equals(request.Address) || selection.TemplateId != template.Id ||
                selection.TemplateVersion != template.Version)
                throw new BoardRuntimeCompositionException(BoardRuntimeDiagnosticCode.InvalidInput, "landmark:selection-not-checkpointed");
            return SetupOrdinaryScene(request, runState, playerView, template.CreateBoard(request.Address, selection.VariantId), content);
        }
        if (request.Address != null && request.Address.GenerationConfigurationId == OrdinaryBoardGenerator.ConfigurationId)
            return SetupOrdinaryScene(request, runState, playerView, snowFloor: snowFloor);
        if (request.Address != null && (request.Address.GenerationConfigurationId != "legacy.board.v1" ||
            request.Address.GenerationVersion != 1))
            throw new BoardRuntimeCompositionException(BoardRuntimeDiagnosticCode.InvalidInput, "generator:unsupported-identity");
        if (columns < 1 || rows < 1)
        {
            throw new BoardRuntimeCompositionException(
                BoardRuntimeDiagnosticCode.InvalidInput,
                "bounds:" + columns + "x" + rows);
        }

        var provider = new RandomStreamProvider(request.RunSeed);
        cosmeticRandom = provider.Create(BoardRandomStreams.CosmeticId(request));
        bool legacy = runState.RandomAlgorithmId == RunState.LegacyRandomAlgorithmId;
        legacyGameplayRandom = legacy ? new System.Random(request.BoardSeed) : null;
        gameplayRandom = legacy ? null : new RandomStreamProvider(request.RunSeed,
            runState.RandomAlgorithmId, runState.RandomAlgorithmVersion).Create(BoardRandomStreams.LayoutId(request));
        Transform stagingHolder = new GameObject("Board").transform;
        stagingHolder.gameObject.SetActive(false);
        var layout = new List<LegacyBoardView>();

        try
        {
            BoardSetup(stagingHolder, layout);
            InitialiseList();
            LayoutObjectAtRandom(
                wallTiles,
                wallCount.minimum,
                wallCount.maximum,
                LegacyBoardContentKind.Wall,
                stagingHolder,
                layout);
            LayoutObjectAtRandom(
                groundFoodTiles,
                foodCount.minimum,
                foodCount.maximum,
                LegacyBoardContentKind.Food,
                stagingHolder,
                layout);
            LayoutObjectAtRandom(
                buriedFoodTiles,
                buriedCount.minimum,
                buriedCount.maximum,
                LegacyBoardContentKind.BuriedFood,
                stagingHolder,
                layout);
            LayoutObjectAtRandom(
                aidTiles,
                aidCount.minimum,
                aidCount.maximum,
                LegacyBoardContentKind.Aid,
                stagingHolder,
                layout);

            int enemyCount = (int)Mathf.Log(request.LegacyDifficultyLevel, 2f);
            LayoutObjectAtRandom(
                enemyTiles,
                enemyCount,
                enemyCount,
                LegacyBoardContentKind.Enemy,
                stagingHolder,
                layout);

            if (exit == null)
            {
                throw new BoardRuntimeCompositionException(
                    BoardRuntimeDiagnosticCode.InvalidInput,
                    "prefab:Exit");
            }

            Vector3 exitPosition = new Vector3(columns - 1, rows - 1, 0f);
            GameObject exitView = Instantiate(
                exit,
                exitPosition,
                Quaternion.identity,
                stagingHolder);
            layout.Add(new LegacyBoardView(
                exitView,
                LegacyBoardContentKind.Exit,
                new GridPosition(columns - 1, rows - 1)));

            if (playerView != null)
            {
                layout.Add(new LegacyBoardView(
                    playerView,
                    LegacyBoardContentKind.Player,
                    ToGridPosition(playerView.transform.position)));
            }

            if (snowFloor)
                foreach (LegacyBoardView entry in layout)
                    if (entry.Kind == LegacyBoardContentKind.Floor)
                        foreach (var renderer in entry.View.GetComponentsInChildren<SpriteRenderer>(true))
                            renderer.sprite = OrdinaryBoardContent.ApplyPaintedFloor("ordinary.floor.snow", renderer.sprite);

            BoardRuntime runtime = LegacyBoardRuntimeComposer.Compose(
                request,
                runState,
                new GridBounds(0, 0, columns - 1, rows - 1),
                layout, snowFloor: snowFloor);

            boardHolder = stagingHolder;
            activeRequest = request;
            activeRuntime = runtime;
            var counts = new Dictionary<string, int>(StringComparer.Ordinal) { ["food"] = 0, ["medical"] = 0 };
            foreach (LegacyBoardView entry in layout)
            {
                if (entry.Kind == LegacyBoardContentKind.Food) counts["food"]++;
                if (entry.Kind == LegacyBoardContentKind.Aid) counts["medical"]++;
            }
            initialResourceCounts = new System.Collections.ObjectModel.ReadOnlyDictionary<string, int>(counts);
            stagingHolder.gameObject.SetActive(true);
            return runtime;
        }
        catch
        {
            DestroyBoardHolder(stagingHolder);
            activeRequest = null;
            activeRuntime = null;
            throw;
        }
    }

    /// <summary>Gets the request that identifies the currently generated board.</summary>
    public BoardRequest ActiveRequest => activeRequest;

    /// <summary>Gets the immutable accepted ordinary blueprint, or null for legacy setup and released/failed boards.</summary>
    public BoardBlueprint ActiveBlueprint => activeBlueprint;

    private IReadOnlyDictionary<string, int> initialResourceCounts;

    /// <summary>Gets only the observable initial supply of the active board.</summary>
    public IReadOnlyDictionary<string, int> InitialResourceCounts => initialResourceCounts;

    /// <summary>Gets the accepted version-2 attempt history, or null for retained/failed/released boards.</summary>
    public BoardGenerationResult ActiveGenerationResult => activeGenerationResult;

    /// <summary>Gets the complete active runtime, or null when startup failed or the board was released.</summary>
    public BoardRuntime ActiveRuntime => activeRuntime;

    /// <summary>Gets the exact authored board used by the active runtime, or null for ordinary/released boards.</summary>
    public LandmarkBoard ActiveLandmark => activeRuntime == null ? null : activeLandmark;

    internal void ClearActiveRequest()
    {
        ReleaseCurrentBoard();
    }

    internal void RefreshSourceToolArt(GameObject view, GroundToolState tool)
    {
        if (activeBlueprint == null) return;
        if (activeLandmark?.IsShared == true)
        {
            foreach (SpriteRenderer sprite in view.GetComponentsInChildren<SpriteRenderer>(true))
                sprite.enabled = tool.DefinitionId == ObstacleClearingRules.AxeDefinitionId;
            return;
        }
        foreach (BoardItemSpawn spawn in activeBlueprint.Items)
        {
            if (!spawn.EntityId.Equals(tool.EntityId) ||
                !RadioTowerLandmark.MatchesAxeSource(activeRequest?.Address, spawn.SourceId, spawn.ItemDefinitionId)) continue;
            foreach (SpriteRenderer sprite in view.GetComponentsInChildren<SpriteRenderer>(true))
                sprite.enabled = tool.DefinitionId == spawn.ItemDefinitionId;
            return;
        }
    }

    private BoardRuntime SetupOrdinaryScene(BoardRequest request, RunState runState, GameObject playerView,
        LandmarkBoard landmark = null, RadioTowerLandmark landmarkContent = null, bool snowFloor = false)
    {
        if (columns != 8 || rows != 8 || playerView == null ||
            !BoardOutcomeIdentityGuard.ValidateRequest(request, runState, out _))
            throw new BoardRuntimeCompositionException(BoardRuntimeDiagnosticCode.InvalidInput, "ordinary:bounds-player-or-identity");
        BoardValidationCatalog catalog = landmark == null ? OrdinaryBoardContent.CreateCatalog() :
            landmark.IsShared ? OrdinaryBoardContent.CreateAuthoringCatalog() : RadioTowerLandmark.CreateCatalog();
        BoardGenerationConfig config = landmark?.Blueprint.Config ?? OrdinaryBoardContent.CreateConfiguration(request.Address);
        BoardGenerationResult generation = landmark == null && config.Version >= 2 && config.Version <= BoardGenerationPipeline.OrdinaryConfigurationVersion
            ? BoardGenerationPipeline.GenerateOrdinary(new BoardGenerationRequest(request.Address, config, catalog, request.RunSeed)) : null;
        if (generation != null && !generation.IsSuccess)
            throw new InvalidOperationException("Ordinary generation exhausted its attempts and fallbacks: " + generation);
        BoardBlueprint blueprint = landmark?.Blueprint ?? generation?.Blueprint ?? OrdinaryBoardGenerator.Generate(request.Address, config, catalog, request.RunSeed);
        if (generation != null && generation.Attempts.Count > 1)
            Debug.LogWarning("Board generation recovery: " + generation);
        RequirePrefabs(floorTiles, nameof(floorTiles));
        RequirePrefabs(outerWallTiles, nameof(outerWallTiles));
        if (exit == null)
            throw new BoardRuntimeCompositionException(BoardRuntimeDiagnosticCode.InvalidInput, "prefab:Exit");
        cosmeticRandom = new RandomStreamProvider(request.RunSeed).Create(BoardRandomStreams.CosmeticId(request));
        Transform stagingHolder = new GameObject("Board").transform;
        stagingHolder.gameObject.SetActive(false);
        var views = new Dictionary<EntityId, GameObject>();
        Vector3 previousPlayerPosition = playerView.transform.position;
        int previousToolSequence = runState.ToolInstanceSequence;
        var previousTools = new List<ToolInstanceState>();
        foreach (ToolSlotState slot in runState.ToolSlots) previousTools.Add(slot.Instance);
        try
        {
            if (landmark != null)
                for (int horizontal = 0; horizontal < 8; horizontal++)
                    for (int vertical = 0; vertical < 8; vertical++)
                    {
                        bool hasTerrain = false;
                        foreach (BoardEntityState entity in blueprint.Entities)
                            if (entity.Definition.Layer == BoardLayer.Terrain && entity.Position.Equals(new GridPosition(horizontal, vertical))) hasTerrain = true;
                        if (!hasTerrain) Instantiate(outerWallTiles[cosmeticRandom.NextInt(0, outerWallTiles.Length)],
                            new Vector3(horizontal, vertical, 0), Quaternion.identity, stagingHolder);
                    }
            for (int coordinateX = -1; coordinateX <= 8; coordinateX++)
                for (int coordinateY = -1; coordinateY <= 8; coordinateY++)
                    if (coordinateX == -1 || coordinateX == 8 || coordinateY == -1 || coordinateY == 8)
                        Instantiate(outerWallTiles[cosmeticRandom.NextInt(0, outerWallTiles.Length)],
                            new Vector3(coordinateX, coordinateY, 0), Quaternion.identity, stagingHolder);
            foreach (BoardEntityState entity in blueprint.Entities)
            {
                Vector3 position = new Vector3(entity.Position.X, entity.Position.Y, 0);
                GameObject view;
                if (entity.Definition.Kind.Equals(EntityKind.Player))
                {
                    SetPlayerPosition(playerView, position);
                    view = playerView;
                }
                else if (entity.Definition.ContentId == StoneItemContent.DefinitionId)
                    view = CreateGroundStoneView(position, stagingHolder);
                else if (landmark?.IsShared == true && entity.Definition.ContentId == OrdinaryBoardContent.BuriedCacheId)
                {
                    view = new GameObject(entity.Definition.ContentId);
                    view.transform.SetParent(stagingHolder, false);
                    view.transform.position = position;
                }
                else
                {
                    bool shovel = landmark?.IsShared == true && entity.Definition.ContentId == ShovelRules.DefinitionId;
                    string visualId = shovel ? ObstacleClearingRules.AxeDefinitionId : entity.Definition.ContentId;
                    GameObject prefab = landmarkContent?.FindPrefab(visualId) ?? ResolveOrdinaryPrefab(entity.Definition);
                    view = Instantiate(prefab, position, Quaternion.identity, stagingHolder);
                    if (shovel)
                        foreach (var renderer in view.GetComponentsInChildren<SpriteRenderer>(true)) renderer.enabled = false;
                    string floorAppearance = OrdinaryBoardContent.FloorAppearanceId(entity.Definition.ContentId,
                        snowFloor && landmark?.IsShared != false && entity.Definition.Layer == BoardLayer.Terrain);
                    if (OrdinaryBoardContent.PaintedFloors.ContainsKey(floorAppearance))
                        foreach (var renderer in view.GetComponentsInChildren<SpriteRenderer>(true))
                            renderer.sprite = OrdinaryBoardContent.ApplyPaintedFloor(floorAppearance, renderer.sprite);
                    if (entity.Definition.ContentId == OrdinaryBoardContent.BerryFoodId && request.Address.GenerationVersion < 6)
                    {
                        RequirePrefabs(wallTiles, nameof(wallTiles));
                        SpriteRenderer foliage = wallTiles[0].GetComponent<SpriteRenderer>();
                        SpriteRenderer berries = view.GetComponent<SpriteRenderer>();
                        var bush = new GameObject("Berry bush", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                        bush.transform.SetParent(view.transform, false);
                        bush.sprite = foliage.sprite;
                        bush.sharedMaterial = foliage.sharedMaterial;
                        bush.color = foliage.color;
                        bush.sortingLayerID = berries.sortingLayerID;
                        bush.sortingOrder = berries.sortingOrder - 1;
                    }
                }
                views.Add(entity.Id, view);
                if (entity.Definition.Traits.IsExit)
                    Instantiate(exit, position, Quaternion.identity, stagingHolder);
            }
            var groundTools = new List<GroundToolState>();
            var depletedTools = new List<EntityId>();
            var replacements = new Dictionary<EntityId, ToolInstanceState>();
            if (landmark != null)
            {
                foreach (BoardItemSpawn spawn in blueprint.Items)
                    if (spawn.ResourceFamilyId == "tools")
                    {
                        string sourceId = RadioTowerLandmark.MatchesAxeSource(request.Address, spawn.SourceId, spawn.ItemDefinitionId)
                            ? spawn.SourceId : null;
                        if (runState.IsToolSourceTaken(sourceId))
                        {
                            depletedTools.Add(spawn.EntityId);
                            ToolInstanceState replacement = runState.GetToolSourceReplacement(sourceId, request.Address.LegId);
                            if (replacement == null) views[spawn.EntityId].SetActive(false);
                            else replacements.Add(spawn.EntityId, replacement);
                            continue;
                        }
                        ToolInstanceState instance = runState.CreateToolInstance(ToolContentCatalog.Load()[spawn.ItemDefinitionId]);
                        groundTools.Add(new GroundToolState(spawn.EntityId, instance.InstanceId, instance.DefinitionId, instance.Charges, sourceId));
                    }
                foreach (LandmarkOutcomeDefinition outcome in landmark.Outcomes)
                    foreach (BoardEntityState entity in blueprint.Entities)
                        if (entity.Id.Equals(outcome.ExitEntityId)) CreateLandmarkLabel(outcome.Name,
                            new Vector3(entity.Position.X, entity.Position.Y + 0.55f, -0.1f), stagingHolder);
            }
            BoardRuntime runtime = BlueprintBoardRuntimeComposer.Compose(request, runState, blueprint, catalog, views,
                groundTools: groundTools, landmark: landmark, snowFloor: snowFloor && landmark?.IsShared != false);
            foreach (EntityId depletedTool in depletedTools)
            {
                if (!runtime.BoardState.TryGetEntity(depletedTool, out BoardEntityState authored) || !runtime.BoardState.TryRemove(depletedTool))
                    throw new InvalidOperationException("A depleted tool source must have a removable item entity.");
                if (replacements.TryGetValue(depletedTool, out ToolInstanceState replacement) &&
                    !runtime.BoardState.TryAddGroundTool(new BoardEntityState(depletedTool,
                        new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item, replacement.DefinitionId), authored.Position),
                        new GroundToolState(depletedTool, replacement.InstanceId, replacement.DefinitionId, replacement.Charges)))
                    throw new InvalidOperationException("A fixed source replacement must be restored at its original cell.");
            }
            boardHolder = stagingHolder;
            activeRequest = request;
            activeBlueprint = blueprint;
            activeGenerationResult = generation;
            activeLandmark = landmark;
            activeRuntime = runtime;
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            if (generation != null)
            {
                counts.Add("food", 0);
                counts.Add("medical", 0);
                if (request.Address.GenerationVersion >= 7) counts.Add("stones", 0);
            }
            foreach (InitialResourceManifestEntry entry in blueprint.InitialResources)
                if (entry.ObservableItemCount > 0) counts[entry.ResourceFamilyId] = entry.ObservableItemCount;
            initialResourceCounts = new System.Collections.ObjectModel.ReadOnlyDictionary<string, int>(counts);
            stagingHolder.gameObject.SetActive(true);
            return runtime;
        }
        catch
        {
            if (landmark != null) runState.RestoreToolState(previousToolSequence, previousTools);
            SetPlayerPosition(playerView, previousPlayerPosition);
            DestroyBoardHolder(stagingHolder);
            throw;
        }
    }

    private static GameObject CreateGroundStoneView(Vector3 position, Transform parent)
    {
        SpriteRenderer source = RadioTowerLandmark.Load().FindPrefab(BoulderPushAction.ContentId).GetComponentInChildren<SpriteRenderer>(true);
        if (source == null || source.sprite == null || source.sprite.bounds.size.sqrMagnitude == 0)
            throw new BoardRuntimeCompositionException(BoardRuntimeDiagnosticCode.InvalidInput, "prefab:stone:sprite");
        var view = new GameObject("Ground stone", typeof(SpriteRenderer));
        view.transform.SetParent(parent, false);
        view.transform.position = position;
        Vector3 size = source.sprite.bounds.size;
        view.transform.localScale = Vector3.one * (0.3f / Mathf.Max(size.x, size.y));
        SpriteRenderer renderer = view.GetComponent<SpriteRenderer>();
        renderer.sprite = source.sprite;
        renderer.sharedMaterial = source.sharedMaterial;
        renderer.color = source.color;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder;
        return view;
    }

    private static void CreateLandmarkLabel(string text, Vector3 position, Transform parent)
    {
        var owner = new GameObject("Landmark goal");
        owner.transform.SetParent(parent, false);
        owner.transform.position = position;
        TextMesh label = owner.AddComponent<TextMesh>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 32;
        label.characterSize = 0.08f;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.color = Color.white;
        label.text = text;
        MeshRenderer renderer = owner.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = label.font.material;
        renderer.sortingLayerName = "Units";
        renderer.sortingOrder = 31;
        Vector3 size = renderer.bounds.size;
        owner.transform.localScale = Vector3.one * Mathf.Min(1, 1.9f / Mathf.Max(0.001f, size.x), 0.25f / Mathf.Max(0.001f, size.y));
    }

    private GameObject ResolveOrdinaryPrefab(BoardEntityDefinition definition)
    {
        if (definition.ContentId == FirstAidInteractionAction.ContentId)
        {
            RequirePrefabs(aidTiles, nameof(aidTiles));
            return aidTiles[cosmeticRandom.NextInt(0, aidTiles.Length)];
        }
        if (definition.ContentId == OrdinaryBoardContent.BerryFoodId || definition.ContentId == "legacy.bush-food")
        {
            if (bushFoodTiles == null)
                throw new BoardRuntimeCompositionException(BoardRuntimeDiagnosticCode.InvalidInput, "prefab:berries");
            return bushFoodTiles;
        }
        if (definition.ContentId == OrdinaryBoardContent.CarrotFoodId)
        {
            RequirePrefabs(buriedFoodTiles, nameof(buriedFoodTiles));
            foreach (GameObject candidate in buriedFoodTiles)
                if (candidate.CompareTag("Carrot")) return candidate;
            throw new BoardRuntimeCompositionException(BoardRuntimeDiagnosticCode.InvalidInput, "prefab:carrot");
        }
        GameObject[] choices;
        if (definition.Layer == BoardLayer.Terrain) choices = floorTiles;
        else if (definition.Layer == BoardLayer.Obstacle) choices = wallTiles;
        else if (definition.Kind.Equals(EntityKind.Enemy))
        {
            int damage = definition.ContentId == OrdinaryBoardContent.Enemy10Id || definition.ContentId == OrdinaryBoardContent.ListenerId ? 10 : 20;
            RequirePrefabs(enemyTiles, nameof(enemyTiles));
            var matching = new List<GameObject>();
            foreach (GameObject candidate in enemyTiles)
                if (ReadEnemyDamage(candidate) == damage) matching.Add(candidate);
            choices = matching.ToArray();
        }
        else
        {
            RequirePrefabs(groundFoodTiles, nameof(groundFoodTiles));
            var matching = new List<GameObject>();
            bool soda = definition.ContentId == "legacy.soda";
            foreach (GameObject candidate in groundFoodTiles)
                if (candidate.CompareTag("Soda") == soda) matching.Add(candidate);
            choices = matching.ToArray();
        }
        RequirePrefabs(choices, definition.ContentId);
        return choices[cosmeticRandom.NextInt(0, choices.Length)];
    }

    private static void SetPlayerPosition(GameObject playerView, Vector3 position)
    {
        Rigidbody2D body = playerView.GetComponent<Rigidbody2D>();
        if (body != null) body.position = new Vector2(position.x, position.y);
        playerView.transform.position = position;
    }

    private static LegacyBoardContentKind ResolveContentKind(
        GameObject prefab,
        LegacyBoardContentKind fallback)
    {
        if (fallback == LegacyBoardContentKind.Food && prefab != null && prefab.CompareTag("Soda"))
            return LegacyBoardContentKind.Soda;
        return fallback;
    }

    private static void RequirePrefabs(GameObject[] prefabs, string category)
    {
        if (prefabs == null || prefabs.Length == 0)
        {
            throw new BoardRuntimeCompositionException(
                BoardRuntimeDiagnosticCode.InvalidInput,
                "prefab:" + category);
        }

        for (int index = 0; index < prefabs.Length; index++)
        {
            if (prefabs[index] == null)
            {
                throw new BoardRuntimeCompositionException(
                    BoardRuntimeDiagnosticCode.InvalidInput,
                    "prefab:" + category + "[" + index + "]");
            }
        }
    }

    private static GridPosition ToGridPosition(Vector3 position)
    {
        int x = Mathf.RoundToInt(position.x);
        int y = Mathf.RoundToInt(position.y);
        if (!Mathf.Approximately(position.x, x) || !Mathf.Approximately(position.y, y))
        {
            throw new BoardRuntimeCompositionException(
                BoardRuntimeDiagnosticCode.ViewPositionMismatch,
                "player:view(" + position.x + ", " + position.y + ")");
        }

        return new GridPosition(x, y);
    }

    private void ReleaseCurrentBoard()
    {
        if (activeRuntime != null)
            activeRuntime.Dispose();

        activeRuntime = null;
        activeRequest = null;
        activeBlueprint = null;
        initialResourceCounts = null;
        activeGenerationResult = null;
        activeLandmark = null;
        if (boardHolder != null)
        {
            DestroyBoardHolder(boardHolder);
            boardHolder = null;
        }
    }

    private static void DestroyBoardHolder(Transform holder)
    {
        if (holder == null)
            return;

        holder.gameObject.SetActive(false);
        if (Application.isPlaying)
            UnityEngine.Object.Destroy(holder.gameObject);
        else
            UnityEngine.Object.DestroyImmediate(holder.gameObject);
    }

    private void OnDestroy()
    {
        ReleaseCurrentBoard();
    }
}
