using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HallowBlaze.Core.World;
using HallowBlaze.Core.World.Validation;
using HallowBlaze.Presentation.Runtime;
using UnityEditor;
using UnityEngine;

namespace HallowBlaze.Editor.BoardAuthoring
{
    internal sealed class RouteSketchWindow : EditorWindow
    {
        private enum Tool { Select, Add, Connect }
        private static readonly Color CanvasColor = new Color(0.13f, 0.16f, 0.17f);
        private static readonly Color RoadColor = new Color(0.59f, 0.68f, 0.70f);
        private static readonly Color SelectionColor = new Color(0.34f, 0.84f, 0.75f);
        private static readonly Color GoalColor = new Color(0.99f, 0.73f, 0.39f);
        private static readonly int CanvasControl = "RouteSketchCanvas".GetHashCode();
        [SerializeField] private List<string> pathA = new List<string>();
        [SerializeField] private List<string> pathB = new List<string>();
        [SerializeField] private string serializedSketch;
        [SerializeField] private string sourcePath;
        [SerializeField] private bool dirty;
        private RouteSketch sketch;
        private WorldGraphValidationResult validation;
        [SerializeField] private string nodeId;
        [SerializeField] private string roadId;
        [SerializeField] private string originId;
        [SerializeField] private string boardLibrary;
        [SerializeField] private BoardTestPlaySettings pathSettings = new BoardTestPlaySettings();
        private string connectionStart;
        private string draggedNode;
        private Vector2 dragOrigin;
        private Vector2Int dragCell;
        private Vector2Int dragStartCell;
        private float dragScale;
        [SerializeField] private int segmentIndex;
        private Tool tool;
        private Vector2 scroll;
        private Vector2 inspectorScroll;
        private Vector2 windowOrigin;
        private Vector2 atlasOrigin;
        private float atlasScale;
        private Rect canvasRect;
        private float zoom = 1f;
        private Vector2 mapOffset;
        private bool panning;
        private bool diagnosticsOpen = true;
        private string error;
        private BoardRouteTestSnapshot expeditionPreview;
        private Vector2 expeditionScroll;

        [MenuItem("HallowBlaze/Authoring/Route Sketch")]
        private static void ShowWindow() => GetWindow<RouteSketchWindow>("Route Sketch").Show();

        private void OnEnable()
        {
            minSize = new Vector2(700, 500);
            saveChangesMessage = "Save the route sketch?";
            try
            {
                if (!string.IsNullOrEmpty(serializedSketch))
                {
                    sketch = RouteSketch.Read(serializedSketch);
                    if (!sketch.World.TryGetNode(originId, out _)) { originId = sketch.World.StartNodeId; ResetPaths(); }
                    if (!sketch.World.TryGetNode(nodeId, out _)) nodeId = originId;
                    if (sketch.World.TryGetEdge(roadId, out var road)) segmentIndex = Mathf.Clamp(segmentIndex, 0, road.SegmentCount - 1);
                    else SelectRoad(null);
                    UpdateState(dirty);
                }
                else CopyPrototype();
            }
            catch (Exception exception) { error = exception.Message; }
        }

        private void OnGUI()
        {
            windowOrigin = GUIUtility.GUIToScreenPoint(Vector2.zero);
            DrawToolbar();
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (sketch == null) return;
            using (new EditorGUI.DisabledScope(SketchPlayBlocked))
            using (var view = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = view.scrollPosition;
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
                    {
                        DrawTools();
                        DrawMap(GUILayoutUtility.GetRect(200f, 382f, GUILayout.ExpandWidth(true)));
                    }
                    using (var inspector = new EditorGUILayout.ScrollViewScope(inspectorScroll, GUILayout.Width(305f), GUILayout.Height(407f)))
                    {
                        inspectorScroll = inspector.scrollPosition;
                        DrawInspector();
                    }
                }
                DrawPaths();
                DrawDiagnostics();
            }
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                using (new EditorGUI.DisabledScope(SketchPlayBlocked))
                {
                    if (GUILayout.Button("Copy Prototype", EditorStyles.toolbarButton)) Run(() => { if (ConfirmReplace()) CopyPrototype(); });
                    if (ToolbarIcon("FolderOpened Icon", "Open Route Sketch")) Run(OpenDialog);
                    using (new EditorGUI.DisabledScope(sketch == null))
                    {
                        if (ToolbarIcon("SaveActive", "Save Route Sketch as a new revision")) Save(false);
                        if (GUILayout.Button("Save As", EditorStyles.toolbarButton)) Save(true);
                    }
                }
                if (BoardTestPlayLauncher.HasSketchRecovery && GUILayout.Button("Stop Test", EditorStyles.toolbarButton))
                    BoardTestPlayLauncher.Stop(UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo);
                GUILayout.FlexibleSpace();
                GUILayout.Label((string.IsNullOrEmpty(sourcePath) ? "Untitled sketch" : Path.GetFileName(sourcePath)) + (dirty ? " *" : ""),
                    EditorStyles.miniLabel);
            }
        }

        private static bool ToolbarIcon(string icon, string tooltip) => GUILayout.Button(
            new GUIContent(EditorGUIUtility.IconContent(icon).image, tooltip), EditorStyles.toolbarButton, GUILayout.Width(26));

        private void DrawTools()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                Tool next = (Tool)GUILayout.Toolbar((int)tool, new[] {
                    new GUIContent("Select", "Select or drag a node"),
                    new GUIContent("Add Node", "Click an empty atlas cell"),
                    new GUIContent("Connect", "Click a source, then a destination") }, EditorStyles.toolbarButton);
                if (next != tool) { tool = next; connectionStart = null; }
                if (GUILayout.Button(new GUIContent("Fit", "Fit the entire atlas to the window"), EditorStyles.toolbarButton, GUILayout.Width(44f)))
                {
                    ResetView();
                    Repaint();
                }
            }
        }

        private void DrawMap(Rect area)
        {
            if (area.width <= 30f || area.height <= 30f) return;
            if (Event.current.type == EventType.Repaint)
                canvasRect = new Rect(GUIUtility.GUIToScreenPoint(area.position) - windowOrigin, area.size);
            GUI.BeginGroup(area);
            try { DrawAtlas(new Rect(Vector2.zero, area.size)); }
            finally { GUI.EndGroup(); }
        }

        private void DrawAtlas(Rect area)
        {
            var world = sketch.World;
            var nodes = world.Nodes;
            if (nodes.Count == 0) return;
            var lower = new Vector2(Mathf.Min(-4f, nodes.Min(node => node.AtlasX) - 1f), Mathf.Min(-1f, nodes.Min(node => node.AtlasY) - 1f));
            var upper = new Vector2(Mathf.Max(4f, nodes.Max(node => node.AtlasX) + 1f), Mathf.Max(9f, nodes.Max(node => node.AtlasY) + 1f));
            float scale = zoom * Mathf.Min(52f, (area.width - 30f) / (upper.x - lower.x), (area.height - 30f) / (upper.y - lower.y));
            if (scale <= 0f) return;
            Vector2 origin = area.center + mapOffset - scale * new Vector2((lower.x + upper.x) / 2f, -(lower.y + upper.y) / 2f);
            Vector2 Position(WorldNodeDefinition node) => origin + scale * (node.NodeId == draggedNode
                ? new Vector2(dragCell.x, -dragCell.y) : new Vector2(node.AtlasX, -node.AtlasY));

            int control = GUIUtility.GetControlID(CanvasControl, FocusType.Passive, area);
            var current = Event.current;
            if (current.type == EventType.Repaint)
            {
                atlasOrigin = GUIUtility.GUIToScreenPoint(origin) - windowOrigin;
                atlasScale = scale;
                EditorGUI.DrawRect(area, CanvasColor);
                if (scale >= 10f)
                {
                    var grid = new Color(0.25f, 0.30f, 0.31f);
                    for (float column = area.xMin + Mathf.Repeat(origin.x - area.xMin, scale); column < area.xMax; column += scale)
                        EditorGUI.DrawRect(new Rect(column, area.yMin, 1f, area.height), grid);
                    for (float row = area.yMin + Mathf.Repeat(origin.y - area.yMin, scale); row < area.yMax; row += scale)
                        EditorGUI.DrawRect(new Rect(area.xMin, row, area.width, 1f), grid);
                }
                Handles.BeginGUI();
                try
                {
                    foreach (var road in world.Edges)
                        if (world.TryGetNode(road.FromNodeId, out var from) && world.TryGetNode(road.ToNodeId, out var to) &&
                            RoadStroke(Position(from), Position(to), out var start, out var tip))
                            DrawArrow(start, tip, road.EdgeId == roadId ? SelectionColor : RoadColor);
                }
                finally { Handles.EndGUI(); }
                var label = new GUIStyle(EditorStyles.whiteMiniLabel) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip };
                foreach (var node in nodes)
                {
                    Vector2 center = Position(node);
                    if (!area.Contains(center)) continue;
                    Color color = node.NodeId == nodeId || node.NodeId == connectionStart ? SelectionColor :
                        node.NodeId == world.GoalNodeId ? GoalColor : RoadColor;
                    float width = Mathf.Min(112f, area.width);
                    EditorGUI.DrawRect(NodeMarker(center), color);
                    var caption = new Rect(Mathf.Clamp(center.x - width / 2f, area.xMin, area.xMax - width),
                        center.y + (center.y + 24f > area.yMax ? -22f : 7f), width, 15f);
                    string name = ShortLabel(node.NodeId);
                    if (node.NodeId == world.GoalNodeId) name += " (Goal)";
                    GUI.Label(caption, new GUIContent(name, sketch.Label(node.NodeId)), label);
                }
            }

            if (!GUI.enabled)
            {
                if (GUIUtility.hotControl == control)
                {
                    GUIUtility.hotControl = 0;
                    draggedNode = null;
                    panning = false;
                }
                return;
            }

            switch (current.GetTypeForControl(control))
            {
                case EventType.ScrollWheel when GUIUtility.hotControl == 0 && area.Contains(current.mousePosition):
                    float nextZoom = Mathf.Clamp(zoom * Mathf.Pow(1.15f, -current.delta.y), 0.5f, 6f);
                    Vector2 relative = current.mousePosition - area.center;
                    mapOffset = relative - (relative - mapOffset) * (nextZoom / zoom);
                    zoom = nextZoom;
                    current.Use();
                    Repaint();
                    break;
                case EventType.MouseDown when current.button == 2 && area.Contains(current.mousePosition):
                    panning = true;
                    GUIUtility.hotControl = control;
                    current.Use();
                    break;
                case EventType.MouseDown when current.button == 0 && area.Contains(current.mousePosition):
                    GUI.FocusControl(null);
                    var marker = PickNode(current.mousePosition, area, nodes, Position, markerOnly: true);
                    var hit = marker ?? PickNode(current.mousePosition, area, nodes, Position, markerOnly: false);
                    string selectedRoad = tool == Tool.Select && marker == null
                        ? PickRoad(current.mousePosition, world, Position) : null;
                    if (tool == Tool.Add && hit == null)
                    {
                        Vector2 coordinate = (current.mousePosition - origin) / scale;
                        Run(() => { nodeId = sketch.AddNode(Mathf.RoundToInt(coordinate.x), Mathf.RoundToInt(-coordinate.y)); Changed(); });
                        tool = Tool.Select;
                    }
                    else if (tool == Tool.Connect && hit != null)
                    {
                        if (connectionStart == null) connectionStart = hit.NodeId;
                        else if (connectionStart != hit.NodeId)
                        {
                            string from = connectionStart;
                            Run(() => { SelectRoad(sketch.Connect(from, hit.NodeId)); Changed(); });
                            connectionStart = null;
                        }
                        nodeId = hit.NodeId;
                    }
                    else if (selectedRoad != null)
                    {
                        if (roadId != selectedRoad) SelectRoad(selectedRoad);
                    }
                    else if (tool == Tool.Select && hit != null)
                    {
                        SelectRoad(null);
                        nodeId = draggedNode = hit.NodeId;
                        dragOrigin = current.mousePosition;
                        dragScale = scale;
                        dragStartCell = dragCell = new Vector2Int(hit.AtlasX, hit.AtlasY);
                        GUIUtility.hotControl = control;
                    }
                    else if (tool == Tool.Select)
                        SelectRoad(null);
                    current.Use();
                    Repaint();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == control && panning:
                    mapOffset += current.delta;
                    current.Use();
                    Repaint();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == control && draggedNode != null:
                    Vector2 movement = (current.mousePosition - dragOrigin) / dragScale;
                    dragCell = dragStartCell + new Vector2Int(Mathf.RoundToInt(movement.x), Mathf.RoundToInt(-movement.y));
                    current.Use();
                    Repaint();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == control:
                    if (draggedNode != null && dragCell != dragStartCell)
                        Run(() => { sketch.MoveNode(draggedNode, dragCell.x, dragCell.y); Changed(); });
                    draggedNode = null;
                    panning = false;
                    GUIUtility.hotControl = 0;
                    current.Use();
                    Repaint();
                    break;
            }
        }

        private static Rect NodeMarker(Vector2 center) => new Rect(center.x - 5f, center.y - 5f, 10f, 10f);

        private static WorldNodeDefinition PickNode(Vector2 point, Rect area, IReadOnlyList<WorldNodeDefinition> nodes,
            Func<WorldNodeDefinition, Vector2> position, bool markerOnly) => nodes
            .Select(node => (Node: node, Center: position(node)))
            .Where(item => area.Contains(item.Center) &&
                (markerOnly ? NodeMarker(item.Center).Contains(point) : (item.Center - point).sqrMagnitude <= 144f))
            .OrderBy(item => (item.Center - point).sqrMagnitude)
            .Select(item => item.Node).FirstOrDefault();

        private static string PickRoad(Vector2 point, WorldDefinition world, Func<WorldNodeDefinition, Vector2> position)
        {
            float nearest = 7f;
            string selected = null;
            foreach (var edge in world.Edges)
            {
                if (!world.TryGetNode(edge.FromNodeId, out var from) || !world.TryGetNode(edge.ToNodeId, out var to) ||
                    !RoadStroke(position(from), position(to), out var start, out var tip)) continue;
                float distance = HandleUtility.DistancePointLine(point, start, tip);
                if (distance >= nearest) continue;
                nearest = distance;
                selected = edge.EdgeId;
            }
            return selected;
        }

        private static bool RoadStroke(Vector2 from, Vector2 to, out Vector2 start, out Vector2 tip)
        {
            Vector2 delta = to - from;
            if (delta.sqrMagnitude < 64f) { start = tip = default; return false; }
            float length = delta.magnitude;
            Vector2 along = delta / length;
            Vector2 offset = new Vector2(-along.y, along.x) * 7f;
            start = from + along * Mathf.Min(8f, length / 4f) + offset;
            tip = to - along * Mathf.Min(10f, length / 4f) + offset;
            return true;
        }

        private static void DrawArrow(Vector2 start, Vector2 tip, Color color)
        {
            Vector2 along = (tip - start).normalized;
            Vector2 across = new Vector2(-along.y, along.x);
            Vector2 arrowBase = tip - along * Mathf.Min(8f, (tip - start).magnitude);
            using (new Handles.DrawingScope(color))
            {
                Handles.DrawAAPolyLine(2f, start, tip);
                Handles.DrawAAConvexPolygon(tip, arrowBase + across * 4f, arrowBase - across * 4f);
            }
        }

        private void DrawInspector()
        {
            var world = sketch.World;
            EditorGUILayout.LabelField("Node", EditorStyles.boldLabel);
            var nodeIds = world.Nodes.Select(node => node.NodeId).ToArray();
            nodeId = Choose("Node", nodeId, nodeIds, ShortLabel);
            if (world.TryGetNode(nodeId, out var node))
            {
                DrawLabel(nodeId);
                var cell = new Vector2Int(node.AtlasX, node.AtlasY);
                Vector2Int next = EditorGUILayout.Vector2IntField("Atlas cell", cell);
                if (next != cell) Run(() => { sketch.MoveNode(nodeId, next.x, next.y); Changed(); });
                EditorGUILayout.LabelField("Distance layer", node.DistanceLayer.ToString());
                using (new EditorGUI.DisabledScope(nodeId == world.GoalNodeId))
                    if (GUILayout.Button("Set As Goal")) Run(() => { sketch.SetGoal(nodeId); ResetPaths(); Changed(); });
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Directed Road", EditorStyles.boldLabel);
            var edgeIds = world.Edges.Select(edge => edge.EdgeId).ToArray();
            int choice = EditorGUILayout.Popup("Road", Array.IndexOf(edgeIds, roadId) + 1,
                new[] { "No road selected" }.Concat(edgeIds.Select(RoadLabel)).ToArray());
            string nextRoad = choice == 0 ? null : edgeIds[choice - 1];
            if (roadId != nextRoad) SelectRoad(nextRoad);
            if (!world.TryGetEdge(roadId, out var road)) return;
            DrawLabel(roadId);
            EditorGUILayout.LabelField(new GUIContent(ShortLabel(road.FromNodeId) + " > " + ShortLabel(road.ToNodeId),
                road.FromNodeId + " > " + road.ToNodeId), EditorStyles.miniLabel);
            string[] biomes = { null, RouteSketch.ForestBiome, RouteSketch.ColdBiome };
            int currentBiome = Array.IndexOf(biomes, sketch.RoadBiome(roadId));
            int nextBiome = EditorGUILayout.Popup("Road Biome", currentBiome, biomes.Select(RouteSketch.BiomeName).ToArray());
            if (nextBiome != currentBiome) Run(() => { sketch.SetRoadBiome(roadId, biomes[nextBiome]); Changed(); });
            string[] segments = road.Segments.Select((item, index) => (index + 1) + ". " + ShortLabel(item.SegmentId)).ToArray();
            segmentIndex = EditorGUILayout.Popup("Board", Mathf.Clamp(segmentIndex, 0, segments.Length - 1), segments);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (Icon("Toolbar Plus", "Append board", true))
                    Run(() => { sketch.AddSegment(roadId); segmentIndex = road.SegmentCount; Changed(); });
                if (Icon("Toolbar Minus", "Remove selected board", road.SegmentCount > 1))
                    Run(() => { sketch.RemoveSegment(roadId, segmentIndex); segmentIndex = Math.Min(segmentIndex, road.SegmentCount - 2); Changed(); });
                if (Icon("scrollup", "Move board earlier", segmentIndex > 0 && segmentIndex < road.SegmentCount)) MoveBoard(-1);
                if (Icon("scrolldown", "Move board later", segmentIndex < road.SegmentCount - 1)) MoveBoard(1);
            }
            if (!sketch.World.TryGetEdge(roadId, out road)) return;
            if (GUILayout.Button("Preview Atlas Supply"))
                Run(() => EditorUtility.DisplayDialog(RoadLabel(roadId),
                    BoardRouteTestSnapshot.PreviewSketchRoadSupply(sketch, roadId, boardLibrary), "OK"));
            var segment = road.Segments[segmentIndex];
            DrawLabel(segment.SegmentId);
            EditorGUILayout.LabelField(segment.GenerationConfigurationId + " / " + segment.GenerationVersion, EditorStyles.miniLabel);
            var lessons = (EditorGUILayout.Toggle("Teach Movement Cost", (segment.Lessons & SegmentLessons.Movement) != 0) ?
                SegmentLessons.Movement : SegmentLessons.None) |
                (EditorGUILayout.Toggle("Teach Eating", (segment.Lessons & SegmentLessons.Food) != 0) ? SegmentLessons.Food : SegmentLessons.None);
            if (lessons != segment.Lessons) Run(() => { sketch.SetLessons(segment.SegmentId, lessons); Changed(); });
            if (GUILayout.Button("Target in Board Editor"))
                Run(() => BoardAuthoringWindow.OpenSketchTarget(sketch, segment.SegmentId));
            if (GUILayout.Button(new GUIContent("Remove Road", "Remove only the selected direction and its boards")))
                Run(() => ConfirmRemoveRoad(road));
        }

        private void ConfirmRemoveRoad(WorldEdgeDefinition road)
        {
            if (!EditorUtility.DisplayDialog("Remove Directed Road", "Remove " + RoadLabel(road.EdgeId) +
                " and its " + road.SegmentCount + " board(s) from this sketch? Other directions will stay.", "Remove", "Cancel")) return;
            if (!sketch.RemoveRoad(road.EdgeId)) return;
            TrimPath(pathA, road.EdgeId);
            TrimPath(pathB, road.EdgeId);
            SelectRoad(null);
            Changed();
        }

        private static void TrimPath(List<string> path, string removedRoad)
        {
            int first = path.IndexOf(removedRoad);
            if (first >= 0) path.RemoveRange(first, path.Count - first);
        }

        private static bool Icon(string name, string tooltip, bool enabled)
        {
            using (new EditorGUI.DisabledScope(!enabled))
                return GUILayout.Button(new GUIContent(EditorGUIUtility.IconContent(name).image, tooltip), GUILayout.Width(30f));
        }

        private void MoveBoard(int delta) => Run(() =>
        {
            if (sketch.MoveSegment(roadId, segmentIndex, segmentIndex + delta)) { segmentIndex += delta; Changed(); }
        });

        private void DrawLabel(string id)
        {
            string before = sketch.Label(id);
            string after = EditorGUILayout.DelayedTextField("Name", before == id ? "" : before);
            if (after != (before == id ? "" : before)) Run(() => { sketch.Rename(id, after); Changed(); });
            EditorGUILayout.SelectableLabel(id, EditorStyles.miniLabel, GUILayout.Height(EditorGUIUtility.singleLineHeight));
        }

        private void DrawPaths()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Compare Paths", EditorStyles.boldLabel);
            string[] nodes = sketch.World.Nodes.Select(node => node.NodeId).ToArray();
            string next = Choose("Origin", originId, nodes, ShortLabel);
            if (originId != next) { originId = next; ResetPaths(); }
            EditorGUILayout.LabelField("Goal", ShortLabel(sketch.World.GoalNodeId));
            DrawPath("A", pathA);
            DrawPath("B", pathB);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent(string.IsNullOrEmpty(boardLibrary) ? "No board library" : Path.GetFileName(boardLibrary), boardLibrary));
                if (GUILayout.Button("Choose Board Library", GUILayout.Width(150f)))
                {
                    string folder = EditorUtility.OpenFolderPanel("Sandbox Board Library", boardLibrary ?? DialogDirectory, "");
                    if (!string.IsNullOrEmpty(folder)) { boardLibrary = folder; expeditionPreview = null; }
                }
                if (!string.IsNullOrEmpty(boardLibrary) && GUILayout.Button("Clear", GUILayout.Width(48f)))
                { boardLibrary = null; expeditionPreview = null; }
            }
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(boardLibrary) || string.IsNullOrEmpty(sourcePath) || dirty))
                if (GUILayout.Button("Carry Assignments From Revision")) Run(CarryAssignments);
            pathSettings.Seed = EditorGUILayout.IntField("Seed", pathSettings.Seed);
            pathSettings.Health = EditorGUILayout.IntField("Health", pathSettings.Health);
            pathSettings.Food = EditorGUILayout.IntField("Food", pathSettings.Food);
            pathSettings.EquipAxe = EditorGUILayout.Toggle("Start With Axe", pathSettings.EquipAxe);
            DrawExpedition();
        }

        private void DrawExpedition()
        {
            if (GUILayout.Button("Preview Expedition")) Run(() =>
            {
                expeditionPreview = null;
                expeditionPreview = BoardRouteTestSnapshot.CaptureExpedition(sketch, boardLibrary);
                expeditionScroll = Vector2.zero;
            });
            if (expeditionPreview == null) return;
            EditorGUILayout.LabelField(expeditionPreview.Describe(pathSettings), EditorStyles.wordWrappedLabel);
            if (!string.IsNullOrEmpty(expeditionPreview.MissingAssignments))
            {
                EditorGUILayout.LabelField("Segments Without Saved Assignments", EditorStyles.boldLabel);
                using (var view = new EditorGUILayout.ScrollViewScope(expeditionScroll, GUILayout.Height(110f)))
                {
                    expeditionScroll = view.scrollPosition;
                    EditorGUILayout.SelectableLabel(expeditionPreview.MissingAssignments, EditorStyles.wordWrappedLabel,
                        GUILayout.Height(Mathf.Max(102f, EditorStyles.wordWrappedLabel.CalcHeight(
                            new GUIContent(expeditionPreview.MissingAssignments), Mathf.Max(200f, position.width - 44f)))));
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Play Expedition")) Run(() =>
                {
                    if (BoardTestPlayLauncher.TryLaunchSketch(expeditionPreview, pathSettings, _ => true,
                        UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo)) expeditionPreview = null;
                    else error = BoardTestPlayLauncher.LastMessage;
                });
                if (GUILayout.Button("Close Preview")) expeditionPreview = null;
            }
        }

        private void DrawPath(string name, List<string> path)
        {
            if (originId == null) return;
            var measure = sketch.MeasurePath(originId, path);
            string[] roads = measure.ReachesGoal ? Array.Empty<string>() :
                sketch.World.GetOutgoingEdges(measure.End).Select(edge => edge.EdgeId).ToArray();
            using (new EditorGUILayout.HorizontalScope())
            {
                string total = path.Count == 0 && !measure.ReachesGoal ? "Not selected" : measure.Roads + " roads / " + measure.Boards + " boards";
                GUILayout.Label(name + "   " + total, GUILayout.Width(145f));
                using (new EditorGUI.DisabledScope(roads.Length == 0))
                {
                    string status = measure.ReachesGoal ? "Goal reached" : roads.Length == 0 ? "No outgoing roads from " : "Add road from ";
                    int selected = EditorGUILayout.Popup(0, new[] { measure.ReachesGoal ? status : status + ShortLabel(measure.End) }
                        .Concat(roads.Select(id => RoadLabel(id) + " | " + RoadBiomeLabel(id))).ToArray());
                    if (selected > 0) { path.Add(roads[selected - 1]); Repaint(); }
                }
                if (Icon("Toolbar Minus", "Remove last road", path.Count > 0)) { path.RemoveAt(path.Count - 1); Repaint(); }
                using (new EditorGUI.DisabledScope(path.Count == 0))
                    if (GUILayout.Button("Play Path " + name, GUILayout.Width(92f))) Run(() => LaunchPath(path));
            }
            if (path.Count > 0)
                EditorGUILayout.LabelField(PathLabel(path), EditorStyles.wordWrappedMiniLabel);
        }

        private string PathLabel(IEnumerable<string> path) => string.Join(" > ", path.Select(id =>
            sketch.World.TryGetEdge(id, out var edge) ? ShortLabel(edge.ToNodeId) + " (" + RoadBiomeLabel(id) + ")" : id));

        private string RoadBiomeLabel(string id) => RouteSketch.BiomeName(sketch.RoadBiome(id));

        private static bool SketchPlayBlocked => BoardTestPlayLauncher.HasRecovery || EditorApplication.isPlayingOrWillChangePlaymode;

        private void CarryAssignments()
        {
            string path = EditorUtility.OpenFilePanel("Choose Earlier Route Sketch Revision", DialogDirectory, "json");
            if (string.IsNullOrEmpty(path)) return;
            var previous = Store(path).OpenRouteSketch(path);
            var library = new BoardDocumentStore(boardLibrary, Path.GetDirectoryName(Application.dataPath));
            string report = library.CarrySketchAssignments(previous, sketch, OrdinaryBoardContent.CreateAuthoringCatalog());
            expeditionPreview = null;
            EditorUtility.DisplayDialog("Carry Sketch Assignments", report, "OK");
        }

        private void LaunchPath(List<string> path)
        {
            var snapshot = BoardRouteTestSnapshot.CaptureSketch(sketch, originId, path.ToArray(), boardLibrary);
            if (!BoardTestPlayLauncher.TryLaunchSketch(snapshot, pathSettings,
                preview => EditorUtility.DisplayDialog("Play Sketch Path", preview, "Start", "Cancel"),
                UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo))
                error = BoardTestPlayLauncher.LastMessage;
        }

        private void DrawDiagnostics()
        {
            EditorGUILayout.Space();
            diagnosticsOpen = EditorGUILayout.Foldout(diagnosticsOpen, validation.IsValid ? "Graph Validation: Passed" :
                "Graph Validation: " + validation.Diagnostics.Count + " issues", true);
            if (!diagnosticsOpen) return;
            foreach (var item in validation.Diagnostics)
                EditorGUILayout.HelpBox(item.Code + " | " + item.Subject + "\n" + item.Reason, MessageType.Warning);
        }

        private static string Choose(string label, string current, string[] ids, Func<string, string> format)
        {
            if (ids.Length == 0) return null;
            return ids[EditorGUILayout.Popup(label, Math.Max(0, Array.IndexOf(ids, current)), ids.Select(format).ToArray())];
        }

        private string ShortLabel(string id)
        {
            string label = sketch.Label(id);
            int separator = id.IndexOf('.');
            return label == id && id.Length == separator + 33 && separator >= 0 ? id.Substring(0, separator + 7) : label;
        }

        private string RoadLabel(string id) => sketch.World.TryGetEdge(id, out var road) ?
            (sketch.Label(id) == id ? "" : sketch.Label(id) + " | ") + ShortLabel(road.FromNodeId) + " > " +
            ShortLabel(road.ToNodeId) + " (" + road.SegmentCount + ")" : id;

        private void SelectRoad(string id) { roadId = id; segmentIndex = 0; }
        private void ResetPaths() { pathA.Clear(); pathB.Clear(); }
        private void ResetView() { zoom = 1f; mapOffset = Vector2.zero; }
        private void CopyPrototype() => SetDocument(RouteSketch.Copy(WorldDefinitionJson.Deserialize(File.ReadAllText(
            Path.Combine(Application.dataPath, "GameData/World/prototype-world.json")))), null, false);

        private void SetDocument(RouteSketch next, string path, bool modified)
        {
            sketch = next;
            sourcePath = path;
            nodeId = originId = sketch.World.StartNodeId;
            SelectRoad(null);
            ResetPaths();
            ResetView();
            tool = Tool.Select;
            connectionStart = null;
            UpdateState(modified);
        }

        private void Changed() => UpdateState(true);

        private void UpdateState(bool modified)
        {
            expeditionPreview = null;
            serializedSketch = sketch.ToJson();
            validation = sketch.Validate();
            dirty = hasUnsavedChanges = modified;
            Repaint();
        }

        private bool ConfirmReplace()
        {
            if (!dirty) return true;
            int choice = EditorUtility.DisplayDialogComplex("Unsaved Route Sketch", "Save the route sketch before replacing it?", "Save", "Cancel", "Discard");
            return choice == 2 || choice == 0 && Save(false);
        }

        private string DialogDirectory => string.IsNullOrEmpty(sourcePath) ? Path.GetTempPath() : Path.GetDirectoryName(sourcePath);
        private static BoardDocumentStore Store(string path) => new BoardDocumentStore(Path.GetDirectoryName(path), Path.GetDirectoryName(Application.dataPath));

        private void OpenDialog()
        {
            if (!ConfirmReplace()) return;
            string path = EditorUtility.OpenFilePanel("Open Route Sketch", DialogDirectory, "json");
            if (string.IsNullOrEmpty(path)) return;
            OpenDocument(path);
        }

        private void OpenDocument(string path)
        {
            SetDocument(Store(path).OpenRouteSketch(path), path, false);
        }

        private void SaveDocument(string path)
        {
            Store(path).SaveRouteSketch(sketch, path);
            sourcePath = path;
            UpdateState(false);
        }

        private bool Save(bool saveAs) => Run(() =>
        {
            if (!saveAs && !dirty && !string.IsNullOrEmpty(sourcePath)) return;
            string name = string.IsNullOrEmpty(sourcePath) ? "Journey" : Path.GetFileName(sourcePath);
            if (name.EndsWith(RouteSketch.Extension, StringComparison.OrdinalIgnoreCase))
                name = name.Substring(0, name.Length - RouteSketch.Extension.Length) + "-next";
            string path = EditorUtility.SaveFilePanel("Save New Route Sketch Revision", DialogDirectory, name + ".route-sketch", "json");
            if (string.IsNullOrEmpty(path)) return;
            if (!path.EndsWith(RouteSketch.Extension, StringComparison.OrdinalIgnoreCase))
                path = Path.ChangeExtension(path, null) + RouteSketch.Extension;
            SaveDocument(path);
        }) && !dirty;

        public override void SaveChanges() { if (Save(false)) base.SaveChanges(); }

        public override void DiscardChanges()
        {
            dirty = false;
            base.DiscardChanges();
        }

        private bool Run(Action action)
        {
            try { error = null; action(); return true; }
            catch (Exception exception) { error = exception.Message; Repaint(); return false; }
        }
    }
}