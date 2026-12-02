using System;
using System.Linq;
using HallowBlaze.Core.Board.Primitives;
using HallowBlaze.Editor.BoardAuthoring;
using HallowBlaze.Presentation.Runtime;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HallowBlaze.Tests.EditMode
{
    /// <summary>Starts a disposable puzzle in Unity's Play Mode scene copy, preserving unsaved Editor scenes without saving or replacing them.</summary>
    [InitializeOnLoad]
    public static class StoneLurePrototypeLauncher
    {
        private const string RecoveryKey = "HallowBlaze.StonePrototype.Recovery";
        private const string FixtureType = "HallowBlaze.Tests.PlayMode.StoneLurePuzzleFixture, HallowBlaze.Tests.PlayMode";
        private const string BootstrapScene = "Assets/Scenes/Main.unity";

        static StoneLurePrototypeLauncher()
        {
            EditorApplication.playModeStateChanged += StateChanged;
            if (HasRecovery && !EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.delayCall += Recover;
        }

        /// <summary>Gets whether this launch still owns its pending start, running session or recovery.</summary>
        public static bool HasRecovery => SessionState.GetString(RecoveryKey, "") != "";
        /// <summary>Gets a controlled refusal or recovery error; a failed recovery retains its original scene metadata.</summary>
        public static string LastMessage { get; private set; } = "";

        /// <summary>Gets detached walkable cells; the isolated upper cell is a legal but inaudible throw destination.</summary>
        public static GridPosition[] WalkableCells => Enumerable.Range(1, 6).Select(column => new GridPosition(column, 2))
            .Concat(new[] { new GridPosition(3, 3), new GridPosition(1, 4) }).ToArray();

        /// <summary>Builds a transient template for sandbox ownership only; the fixture adds the existing Listener archetype without changing the authoring catalog.</summary>
        public static string TemplateJson
        {
            get
            {
                JObject data = BoardTemplateDocument.NewTemplate("prototype.stone-passage", "prototype.stone-passage.config",
                    OrdinaryBoardContent.CreateAuthoringCatalog()).Snapshot();
                data["schemaVersion"] = 2;
                data["configuration"]["allowedContentIds"] = new JArray("legacy.floor", "legacy.player", "legacy.wall", "legacy.food", OrdinaryBoardContent.ExitTerrainId);
                var entities = (JArray)data["variants"][0]["entities"];
                for (int column = 0; column < 8; column++)
                    for (int row = 0; row < 8; row++)
                    {
                        entities.Add(Entity(100 + column * 8 + row, "Terrain", column == 6 && row == 2 ?
                            OrdinaryBoardContent.ExitTerrainId : "legacy.floor", column, row));
                        if (!WalkableCells.Contains(new GridPosition(column, row)))
                            entities.Add(Entity(300 + column * 8 + row, "Obstacle", "legacy.wall", column, row));
                    }
                entities.Add(Entity(1, "Actor", "legacy.player", 1, 2));
                entities.Add(Entity(500, "Item", "legacy.food", 2, 2));
                entities.Add(Entity(501, "Item", "legacy.food", 5, 2));
                data["variants"][0]["items"] = new JArray(new[] { 500, 501 }.Select(id => new JObject
                { ["instanceId"] = "prototype.ground." + id, ["entityId"] = id, ["itemDefinitionId"] = "legacy.food",
                    ["resourceFamilyId"] = "food", ["sourceId"] = null, ["initiallyObservable"] = true }));
                data["outcomes"] = new JArray(new JObject { ["id"] = "stone-passage.exit", ["name"] = "Passage",
                    ["exitEntityId"] = 150, ["optional"] = false });
                return data.ToString();
            }
        }

        private static JObject Entity(int id, string layer, string content, int column, int row) => new JObject
        { ["id"] = id, ["layer"] = layer, ["contentId"] = content, ["x"] = column, ["y"] = row };

        internal static bool CanRestoreScenes(bool customOptions, EnterPlayModeOptions options) =>
            !customOptions || (options & EnterPlayModeOptions.DisableSceneReload) == 0;

        /// <summary>Opens the explicit owner playtest without saving or modifying any project scene, prefab, profile or production supply.</summary>
        [MenuItem("HallowBlaze/Stone Prototype/Start")]
        public static void Launch()
        {
            if (!TryLaunch(() => EditorUtility.DisplayDialog("Stone passage prototype",
                "Seed 511. Three carried stones, two ground piles. Isolated temporary run.", "Start", "Cancel")) && LastMessage != "")
                Debug.LogWarning(LastMessage);
        }

        internal static bool TryLaunch(Func<bool> confirm, Action enterPlay = null)
        {
            LastMessage = "";
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                BoardAuthoringTestContext.IsRequested || BoardTestPlayLauncher.HasRecovery || HasRecovery)
            { LastMessage = "Finish the active Editor test or recovery before starting the stone prototype."; return false; }
            if (!CanRestoreScenes(EditorSettings.enterPlayModeOptionsEnabled, EditorSettings.enterPlayModeOptions))
            { LastMessage = "The prototype requires Reload Scene to preserve Editor contents. No setting was changed."; return false; }
            if (Type.GetType(FixtureType) == null)
            { LastMessage = "The PlayMode prototype assembly is not available."; return false; }
            SceneAsset bootstrap = AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapScene);
            if (bootstrap == null) { LastMessage = "The controlled bootstrap scene is unavailable."; return false; }
            if (confirm == null || !confirm()) return false;
            var recovery = new JObject
            {
                ["startScene"] = EditorSceneManager.playModeStartScene == null ? "" : AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),
                ["started"] = false,
                ["scenes"] = CaptureScenes()
            };
            BoardAuthoringTestContext.PrepareLocal(TemplateJson, "base", 511, 100, 100, false, BoardAuthoringTestContext.CreateSaveRootPath());
            SessionState.SetString(RecoveryKey, recovery.ToString());
            try
            {
                EditorSceneManager.playModeStartScene = bootstrap;
                (enterPlay ?? (() => EditorApplication.isPlaying = true))();
                return true;
            }
            catch { BoardAuthoringTestContext.Cancel(); Recover(); throw; }
        }

        private static JArray CaptureScenes() => new JArray(Enumerable.Range(0, SceneManager.sceneCount).Select(index =>
        {
            Scene scene = SceneManager.GetSceneAt(index);
            return new JObject { ["path"] = scene.path, ["loaded"] = scene.isLoaded,
                ["active"] = scene == SceneManager.GetActiveScene(), ["dirty"] = scene.isDirty };
        }));

        internal static void EnterPreparedPlayScene()
        {
            if (!HasRecovery || !EditorApplication.isPlaying) return;
            JObject recovery = JObject.Parse(SessionState.GetString(RecoveryKey, ""));
            if ((bool)recovery["started"]) return;
            recovery["started"] = true;
            SessionState.SetString(RecoveryKey, recovery.ToString());
            foreach (GameObject root in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(owner => owner.parent == null).Select(owner => owner.gameObject).ToArray())
                if ((root.hideFlags & HideFlags.DontSave) == 0) root.SetActive(false);
        }

        private static void StateChanged(PlayModeStateChange state)
        {
            if (!HasRecovery) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                JObject recovery = JObject.Parse(SessionState.GetString(RecoveryKey, ""));
                if (!(bool)recovery["started"])
                { LastMessage = "The isolated BeforeSceneLoad bootstrap did not run; the session was stopped."; EditorApplication.isPlaying = false; }
                else
                {
                    try
                    {
                        if (!SceneManager.SetActiveScene(SceneManager.CreateScene("Stone prototype"))) throw new InvalidOperationException("Cannot activate the prototype scene.");
                        Type.GetType(FixtureType, true).GetMethod("StartOwnerSession").Invoke(null, null);
                    }
                    catch (Exception error) { LastMessage = error.ToString(); Debug.LogException(error); EditorApplication.isPlaying = false; }
                }
            }
            if (state == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Recover;
        }

        /// <summary>Stops only this prototype; pending cancellation and Stop never close or replace an Editor scene.</summary>
        [MenuItem("HallowBlaze/Stone Prototype/Stop")]
        public static void Stop()
        {
            if (!HasRecovery) return;
            BoardAuthoringTestContext.Cancel();
            if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = false;
            else Recover();
        }

        internal static void Recover()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            string saved = SessionState.GetString(RecoveryKey, "");
            if (saved == "") return;
            JObject recovery = JObject.Parse(saved);
            BoardAuthoringTestContext.Cancel();
            string start = (string)recovery["startScene"];
            EditorSceneManager.playModeStartScene = start == "" ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(start);
            if (!JToken.DeepEquals(recovery["scenes"], CaptureScenes()))
            { LastMessage = "Unity has not restored the original scene setup and dirty state. No scenes were saved, closed or replaced."; return; }
            SessionState.EraseString(RecoveryKey);
            LastMessage = "";
        }
    }
}