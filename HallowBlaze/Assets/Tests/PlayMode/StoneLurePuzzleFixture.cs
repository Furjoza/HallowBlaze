using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Core.Board.State;
using HallowBlaze.Core.Session;
using HallowBlaze.Core.State;
using HallowBlaze.Core.Turns.Contracts;
using HallowBlaze.Presentation.Runtime;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif
using EntityId = HallowBlaze.Core.Board.Primitives.EntityId;

namespace HallowBlaze.Tests.PlayMode
{
    /// <summary>Disposable playable Listener passage using only the existing composer, command source, resolver and presentation owners.</summary>
    public sealed class StoneLurePuzzleFixture : MonoBehaviour, IRunHud, ITurnFeedback, IBoardOutcomeSink, IDisposable
    {
        private readonly List<GameObject> owned = new List<GameObject>();
        private readonly List<GameEvent> events = new List<GameEvent>();
        private readonly Dictionary<EntityId, (Text Count, SpriteRenderer[] Pebbles)> pileViews =
            new Dictionary<EntityId, (Text Count, SpriteRenderer[] Pebbles)>();
        private PcCommandSource source;
        private ToolHudPresenter hotbar;
        private Text status;
        private Vector2 viewport;
        private bool disposed, finished;
#if UNITY_EDITOR
        private BoardAuthoringTestContext sandbox;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void EnterPreparedPlayScene()
    {
        Type launcher = Type.GetType("HallowBlaze.Tests.EditMode.StoneLurePrototypeLauncher, HallowBlaze.Tests.EditMode", true);
        try
        {
        launcher.GetMethod("EnterPreparedPlayScene", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            .Invoke(null, null);
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.isPlaying = false; }
    }
#endif

        /// <summary>Gets the single real runtime; the fixture has no alternate planner or command executor.</summary>
        public BoardRuntime Runtime { get; private set; }
        /// <summary>Gets the existing shared input, targeting, inventory, intent and event presentation owner.</summary>
        public BoardEventPresenter Presenter { get; private set; }
        /// <summary>Gets the three-stone run, owned only by this transient fixture.</summary>
        public RunState Run { get; private set; }
        /// <summary>Gets the actual ordered feedback events; no human prediction or verdict is inferred from them.</summary>
        public IReadOnlyList<GameEvent> Events => events.AsReadOnly();
        /// <summary>Gets whether the real exit event completed the passage.</summary>
        public bool Completed { get; private set; }
        /// <summary>Gets the fixture camera, framed independently of scene-authored cameras.</summary>
        public Camera Camera { get; private set; }
        /// <summary>Gets the transient resource/outcome display.</summary>
        public GameObject Root { get; private set; }
        /// <summary>Gets an external event log path only for an explicitly launched owner session.</summary>
        public string EventLogPath { get; private set; }

        /// <summary>Starts only the already-prepared isolated owner session; never boots normal gameplay or accesses a real profile.</summary>
        public static void StartOwnerSession()
        {
            var owner = new GameObject("Stone passage owner fixture");
            var fixture = owner.AddComponent<StoneLurePuzzleFixture>();
            try { fixture.Initialize(true); }
            catch { Destroy(owner); throw; }
        }

        /// <summary>Composes the reproducible seed-511 board with one stone per pocket, one in the bag, and two explicit ground piles.</summary>
        /// <param name="ownerSession">Requires and claims the existing external authoring sandbox; false is a transient automated fixture.</param>
        public void Initialize(bool ownerSession = false)
        {
            if (Runtime != null || disposed) throw new InvalidOperationException("A puzzle fixture has one lifetime.");
#if UNITY_EDITOR
            if (ownerSession)
            {
                sandbox = BoardAuthoringTestContext.Claim(this);
                Run = sandbox.CreateInitialRun();
                EventLogPath = Path.Combine(sandbox.SaveRoot, "stone-passage-events.jsonl");
            }
#endif
            InventoryContent content = GroundPickupContent.Load();
            Run ??= new RunState("stone-puzzle", 511, new RunStateConfiguration(100, 100, 0, "start", inventoryContent: content));
            Run.RestoreInventoryState(content, 0, new[]
            {
                new InventoryPlacement(new ItemInstanceState("puzzle.left", StoneItemContent.DefinitionId), InventoryContainer.LeftPocket),
                new InventoryPlacement(new ItemInstanceState("puzzle.right", StoneItemContent.DefinitionId), InventoryContainer.RightPocket),
                new InventoryPlacement(new ItemInstanceState("puzzle.bag", StoneItemContent.DefinitionId), InventoryContainer.MainGrid)
            });
            if (EventSystem.current == null) Own(new GameObject("Puzzle EventSystem", typeof(EventSystem), typeof(StandaloneInputModule)));
            Camera = Own(new GameObject("Puzzle camera", typeof(Camera))).GetComponent<Camera>();
            Camera.tag = "MainCamera"; Camera.orthographic = true; Camera.transform.position = new Vector3(3.5f, 3.5f, -10);
            Camera.backgroundColor = new Color32(23, 28, 24, 255);
            GridPosition[] walkable = ReadWalkableCells();
            var layout = new List<LegacyBoardView>();
            for (int column = 0; column < 8; column++)
                for (int row = 0; row < 8; row++)
                {
                    Add(layout, LegacyBoardContentKind.Floor, column, row, "Tiles/Floor1");
                    if (!walkable.Contains(new GridPosition(column, row))) Add(layout, LegacyBoardContentKind.Wall, column, row, "Tiles/OuterWall1");
                }
            Add(layout, LegacyBoardContentKind.Player, 1, 2, "Player");
            Add(layout, LegacyBoardContentKind.Listener, 3, 2, "Shambler10");
            Add(layout, LegacyBoardContentKind.Exit, 6, 2, "Tiles/Exit");
            Add(layout, LegacyBoardContentKind.Food, 2, 2, "Tiles/Boulder");
            Add(layout, LegacyBoardContentKind.Food, 5, 2, "Tiles/Boulder");
            BoardRequest request = null;
#if UNITY_EDITOR
            if (sandbox != null) request = BoardRequest.CreateFromRun(Run, sandbox.World);
#endif
            request ??= new BoardRequest(Run.RunId, Run.RunSeed, Run.WorldNodeId, Run.CurrentDay, Run.GetBoardSeed(), "forest", "temperate", 1);
            Runtime = LegacyBoardRuntimeComposer.Compose(request, Run, new GridBounds(0, 0, 7, 7), layout);
            foreach (var pile in new[] { (Cell: new GridPosition(2, 2), Quantity: 3), (Cell: new GridPosition(5, 2), Quantity: 2) })
            {
                BoardEntityState ground = Runtime.BoardState.GetEntities().Single(entity => entity.Definition.ContentId == "legacy.food" && entity.Position.Equals(pile.Cell));
                Runtime.BoardState.TryRemove(ground.Id);
                Runtime.BoardState.TryAdd(new BoardEntityState(ground.Id, new BoardEntityDefinition(BoardLayer.Item, EntityKind.Item,
                    StoneItemContent.DefinitionId), ground.Position));
                var item = new GroundItemState(ground.Id, "puzzle.ground." + pile.Cell.X, StoneItemContent.DefinitionId, pile.Quantity);
                Runtime.BoardState.TryBindGroundItem(item);
                BuildPileView(item);
            }
            var intentOwner = Own(new GameObject("Puzzle locked intents"));
            EnemyIntentPresenter intents = intentOwner.AddComponent<EnemyIntentPresenter>();
            Presenter = new BoardEventPresenter(Runtime, this, this, this, diagnostic => Debug.LogError(diagnostic.Code),
                moveDuration: 0.08f, intents: intents, itemSprite: _ => Sprite("Tiles/Boulder"));
            source = new PcCommandSource();
            Root = Own(new GameObject("Puzzle status", typeof(RectTransform), typeof(Canvas)));
            Root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            Root.GetComponent<Canvas>().sortingOrder = 80;
            var label = new GameObject("State", typeof(RectTransform), typeof(Text)); label.transform.SetParent(Root.transform, false);
            status = label.GetComponent<Text>(); status.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            status.fontSize = 16; status.alignment = TextAnchor.MiddleCenter; status.color = Color.white;
            status.raycastTarget = false;
            RectTransform rect = status.rectTransform; rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 1); rect.anchoredPosition = new Vector2(0, -4); rect.sizeDelta = new Vector2(-16, 86);
            hotbar = new ToolHudPresenter(Run, transform, new Vector2(Screen.width, Screen.height));
            hotbar.BindInventory(Presenter.QuickDisplay, () => Presenter.InventoryScreen.TryOpen(), () => Presenter.Coordinator.CanSubmit && !finished);
            Presenter.SynchronizeFromState();
            Presenter.Coordinator.Gate.SetBlocked(PresentationInputBlock.Setup, false);
            Resize(new Vector2(Screen.width, Screen.height));
            Refresh(Run.Health, Run.Satiety);
            WriteEvent("Start", null);
        }

        private static GridPosition[] ReadWalkableCells()
        {
            Type launcher = Type.GetType("HallowBlaze.Tests.EditMode.StoneLurePrototypeLauncher, HallowBlaze.Tests.EditMode", true);
            return (GridPosition[])launcher.GetProperty("WalkableCells").GetValue(null);
        }

        private GameObject Own(GameObject owner) { owned.Add(owner); owner.transform.SetParent(transform, true); return owner; }
        private void BuildPileView(GroundItemState pile)
        {
            GameObject view = Runtime.Views[pile.EntityId];
            SpriteRenderer original = view.GetComponent<SpriteRenderer>();
            original.enabled = false;
            var offsets = new[] { new Vector2(-0.17f, -0.12f), new Vector2(0.15f, -0.13f), new Vector2(-0.02f, 0.12f) };
            var pebbles = new SpriteRenderer[offsets.Length];
            for (int index = 0; index < offsets.Length; index++)
            {
                var pebble = new GameObject("Collectible pebble " + (index + 1), typeof(SpriteRenderer));
                pebble.transform.SetParent(view.transform, false);
                pebble.transform.localPosition = offsets[index];
                pebble.transform.localScale = Vector3.one * 0.26f;
                pebbles[index] = pebble.GetComponent<SpriteRenderer>();
                pebbles[index].sprite = original.sprite;
                pebbles[index].sortingOrder = 1;
            }
            var countOwner = new GameObject("Pile quantity", typeof(RectTransform), typeof(Canvas), typeof(Text));
            countOwner.transform.SetParent(view.transform, false);
            countOwner.transform.localPosition = new Vector3(0.24f, -0.27f, -0.1f);
            countOwner.transform.localScale = Vector3.one * 0.0125f;
            ((RectTransform)countOwner.transform).sizeDelta = new Vector2(32, 24);
            Canvas canvas = countOwner.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 2;
            Text count = countOwner.GetComponent<Text>();
            count.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            count.fontSize = 24;
            count.alignment = TextAnchor.MiddleCenter;
            count.color = Color.white;
            count.raycastTarget = false;
            pileViews.Add(pile.EntityId, (count, pebbles));
        }

        private void Add(List<LegacyBoardView> layout, LegacyBoardContentKind kind, int column, int row, string prefab)
        {
            var owner = Own(new GameObject(kind + " " + column + "." + row));
            owner.transform.position = new Vector3(column, row, 0);
            SpriteRenderer renderer = owner.AddComponent<SpriteRenderer>(); renderer.sprite = Sprite(prefab);
            renderer.sortingOrder = kind == LegacyBoardContentKind.Floor ? -10 : 0;
            layout.Add(new LegacyBoardView(owner, kind, new GridPosition(column, row)));
        }

        private static Sprite Sprite(string prefab)
        {
#if UNITY_EDITOR
            string path = "Assets/Prefabs/" + prefab + ".prefab";
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || asset.GetComponentInChildren<SpriteRenderer>(true) == null)
                throw new InvalidOperationException("Missing prototype sprite: " + path);
            Sprite sprite = asset.GetComponentInChildren<SpriteRenderer>(true).sprite;
            if (sprite != null) return sprite;
            Animator animator = asset.GetComponentInChildren<Animator>(true);
            foreach (AnimationClip clip in animator?.runtimeAnimatorController?.animationClips ?? Array.Empty<AnimationClip>())
                foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    if (binding.type != typeof(SpriteRenderer)) continue;
                    sprite = AnimationUtility.GetObjectReferenceCurve(clip, binding).Select(frame => frame.value).OfType<Sprite>().FirstOrDefault();
                    if (sprite != null) return sprite;
                }
            throw new InvalidOperationException("No authored sprite or animation frame: " + path);
#else
            throw new InvalidOperationException("The isolated prototype requires the Editor.");
#endif
        }

        private async void Update()
        {
            if (disposed || Runtime == null || finished) return;
            try
            {
                if (!Presenter.Coordinator.CanSubmit || !source.TryTakeCommand(out PlayerCommand command)) return;
                WriteEvent("BeforeCommand", null, command);
                CommandSubmission submission = await Presenter.SubmitAsync(command);
                WriteEvent("Submission:" + submission.Status, null, command);
            }
            catch (Exception error) { Debug.LogException(error, this); }
        }
        private void LateUpdate()
        {
            if (disposed || Runtime == null) return;
            Vector2 size = new Vector2(Screen.width, Screen.height);
            if (size != viewport) Resize(size);
            Root.SetActive(!Presenter.StoneAim.IsOpen);
            Refresh(Run.Health, Run.Satiety);
        }

        /// <summary>Reserves existing status/hotbar bands and frames the complete unmodified 8x8 board.</summary>
        public void Resize(Vector2 size)
        {
            viewport = size;
            float height = Mathf.Max(1, size.y - 164);
            Camera.rect = new Rect(0, 68 / size.y, 1, height / size.y);
            Camera.orthographicSize = Mathf.Max(4.5f, 4.5f * height / size.x);
            hotbar.Resize(size);
        }

        /// <summary>Displays actual resources, finite stock, paid resolutions and the currently retained intent without computing a plan.</summary>
        public void Refresh(int health, int food)
        {
            if (status == null || Runtime == null) return;
            string intent = Runtime.Listeners.Single().LockedIntent?.Kind.ToString() ?? "None";
            status.text = (finished ? Completed ? "PASSAGE COMPLETE" : "RUN ENDED" : "STONE PASSAGE") + "   Seed 511\nHealth " + health + "   Satiety " + food +
                "   Stones " + Run.Inventory.Placements.Sum(placement => placement.Item.Quantity) + "   Turns " + Presenter.Coordinator.ResolutionCount + "\nListener: " + intent;
            foreach (var entry in pileViews)
            {
                if (!Runtime.BoardState.TryGetGroundItem(entry.Key, out GroundItemState pile)) continue;
                entry.Value.Count.text = pile.Quantity.ToString(System.Globalization.CultureInfo.InvariantCulture);
                for (int index = 0; index < entry.Value.Pebbles.Length; index++)
                    entry.Value.Pebbles[index].gameObject.SetActive(index < pile.Quantity);
            }
            hotbar?.Refresh();
        }
        /// <summary>Records only a real rejected command; rejection never becomes a human success/failure claim.</summary>
        public void ShowRejection(CommandRejectionCode reason) => WriteEvent("Rejected:" + reason, null);
        /// <summary>Retains the real event and external owner-session evidence without changing authoritative state.</summary>
        public void ShowEvent(GameEvent gameEvent) { events.Add(gameEvent); WriteEvent(gameEvent.EventType, gameEvent); }
        /// <summary>Stops input only after the actual board-exit/death outcome; no production travel or player checkpoint is invoked.</summary>
        public bool TryNotify(BoardRequest request, GameEvent outcome)
        {
            finished = true;
            Completed = outcome is ExitReachedEvent;
            WriteEvent(outcome.EventType, outcome);
            return true;
        }

        private void WriteEvent(string kind, GameEvent gameEvent, PlayerCommand command = null)
        {
            if (EventLogPath == null) return;
            Runtime.BoardState.TryGetEntity(Runtime.PlayerId, out BoardEntityState player);
            var listener = Runtime.Listeners.Single();
            Runtime.BoardState.TryGetEntity(listener.ActorId, out BoardEntityState actor);
            var row = new JObject { ["event"] = kind, ["eventData"] = gameEvent == null ? null : JToken.FromObject(gameEvent),
                ["command"] = command == null ? null : JToken.FromObject(command),
                ["turns"] = Presenter.Coordinator.ResolutionCount, ["health"] = Run.Health, ["satiety"] = Run.Satiety,
                ["player"] = player.Position.X + "." + player.Position.Y, ["listener"] = actor.Position.X + "." + actor.Position.Y,
                ["lockedIntent"] = listener.LockedIntent == null ? null : JToken.FromObject(listener.LockedIntent),
                ["inventory"] = JArray.FromObject(Run.Inventory.Placements.Select(placement => placement.Item)) };
            File.AppendAllText(EventLogPath, row.ToString(Newtonsoft.Json.Formatting.None) + Environment.NewLine);
        }

        private void OnDestroy() => Dispose();
        /// <summary>Releases only this temporary board, owned views and sandbox claim; project assets and player files remain untouched.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true; hotbar?.Dispose(); Presenter?.Dispose(); Runtime?.Dispose();
#if UNITY_EDITOR
            sandbox?.End(this);
#endif
            foreach (GameObject owner in owned) if (owner != null) Destroy(owner);
            owned.Clear();
            pileViews.Clear();
        }
    }
}