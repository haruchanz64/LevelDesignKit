using System;
using System.Collections.Generic;
using LevelDesignKit.Editor.Core;
using LevelDesignKit.Editor.Placement;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LevelDesignKit.Editor.SceneTools
{
    /// <summary>
    /// Interactive Scene View placement tool supporting Stamp, Scatter Brush, Line/Path,
    /// Rectangular Grid Fill, Tilemap Paint, and Eraser with live Handle previews and Undo grouping.
    /// </summary>
    [EditorTool("Level Design Placement")]
    public sealed class LevelPlacementEditorTool : EditorTool
    {
        private readonly System.Random _rng = new System.Random();
        private GUIContent _toolbarIcon;

        private bool _isDraggingStroke;
        private Vector3 _dragStartPos;
        private Vector3 _lastScatterPos;
        private Vector3Int _dragStartCell;
        private int _activeUndoGroup = -1;

        public override GUIContent toolbarIcon
        {
            get
            {
                if (_toolbarIcon == null)
                {
                    Texture icon = EditorGUIUtility.IconContent("Grid.PaintTool").image;
                    _toolbarIcon = new GUIContent("Level Design Placement", icon, "Place 2D/3D models, sprites, and tiles in the Scene View.");
                }

                return _toolbarIcon;
            }
        }

        public override void OnToolGUI(EditorWindow window)
        {
            if (!(window is SceneView sceneView))
            {
                return;
            }

            PlacementSessionState session = PlacementSessionState.instance;
            PlacementSettings settings = session.Settings;
            Event evt = Event.current;
            int controlId = GUIUtility.GetControlID(FocusType.Passive);

            if (evt.type == EventType.Layout)
            {
                HandleUtility.AddDefaultControl(controlId);
                return;
            }

            // Allow camera orbit/pan with Alt+Mouse or middle/right drag (except right-click Tilemap erase).
            if (evt.alt && evt.type != EventType.Repaint)
            {
                return;
            }

            if (evt.type == EventType.ScrollWheel && (evt.control || evt.shift))
            {
                HandleScrollShortcut(evt, settings, session);
                sceneView.Repaint();
                return;
            }

            Ray ray = HandleUtility.GUIPointToWorldRay(evt.mousePosition);
            if (!GridAndSurfaceSnapper.TryResolvePlacementPose(ray, settings, out Vector3 hitPos, out Quaternion hitRot))
            {
                return;
            }

            if (evt.type == EventType.MouseMove || evt.type == EventType.MouseDrag)
            {
                sceneView.Repaint();
            }

            switch (settings.toolMode)
            {
                case PlacementToolMode.Stamp:
                    HandleStamp(evt, session, settings, hitPos, hitRot, controlId);
                    break;
                case PlacementToolMode.BrushScatter:
                    HandleBrushScatter(evt, session, settings, hitPos, hitRot, controlId);
                    break;
                case PlacementToolMode.LinePath:
                    HandleLinePath(evt, session, settings, hitPos, hitRot, controlId);
                    break;
                case PlacementToolMode.RectFill:
                    HandleRectFill(evt, session, settings, hitPos, hitRot, controlId);
                    break;
                case PlacementToolMode.TilemapPaint:
                    HandleTilemapPaint(evt, session, settings, hitPos, controlId);
                    break;
                case PlacementToolMode.Eraser:
                    HandleEraser(evt, session, settings, hitPos, controlId);
                    break;
            }

            if (evt.type == EventType.Repaint)
            {
                DrawPreviewHandles(session, settings, hitPos, hitRot);
            }
        }

        private static void HandleScrollShortcut(Event evt, PlacementSettings settings, PlacementSessionState session)
        {
            float delta = evt.delta.y > 0f ? -1f : 1f;
            if (evt.control)
            {
                float step = settings.dimensionMode == DimensionMode.Mode2D ? 90f : 15f;
                settings.previewYawOffset = Mathf.Repeat(settings.previewYawOffset + delta * step, 360f);
                session.NotifyChanged();
                evt.Use();
            }
            else if (evt.shift)
            {
                if (settings.toolMode == PlacementToolMode.Eraser)
                {
                    settings.eraseRadius = Mathf.Clamp(settings.eraseRadius + delta * 0.25f, 0.25f, 50f);
                }
                else
                {
                    settings.brushRadius = Mathf.Clamp(settings.brushRadius + delta * 0.25f, 0.25f, 50f);
                }

                session.NotifyChanged();
                evt.Use();
            }
        }

        private void HandleStamp(Event evt, PlacementSessionState session, PlacementSettings settings, Vector3 hitPos, Quaternion hitRot, int controlId)
        {
            if (evt.type == EventType.MouseDown && evt.button == 0)
            {
                GUIUtility.hotControl = controlId;
                PaletteItem item = session.SelectedItem;
                if (item != null && item.IsValid && item.kind != PaletteItemKind.Tile2D)
                {
                    GridAndSurfaceSnapper.ApplyItemOffsetsAndRandomization(
                        hitPos, hitRot, item, settings, false, _rng,
                        out Vector3 pos, out Quaternion rot, out Vector3 scale);
                    Transform parent = ObjectPlacementExecutor.ResolveParentContainer(session.CustomParentContainer, item, settings);
                    ObjectPlacementExecutor.PlaceItem(item, pos, rot, scale, parent, settings, $"Stamp {item.displayName}");
                }

                evt.Use();
            }
            else if (evt.type == EventType.MouseUp && evt.button == 0 && GUIUtility.hotControl == controlId)
            {
                GUIUtility.hotControl = 0;
                evt.Use();
            }
        }

        private void HandleBrushScatter(Event evt, PlacementSessionState session, PlacementSettings settings, Vector3 hitPos, Quaternion hitRot, int controlId)
        {
            if (evt.type == EventType.MouseDown && evt.button == 0)
            {
                GUIUtility.hotControl = controlId;
                _isDraggingStroke = true;
                Undo.IncrementCurrentGroup();
                _activeUndoGroup = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("Scatter Brush Stroke");

                ExecuteScatterAt(session, settings, hitPos, hitRot);
                _lastScatterPos = hitPos;
                evt.Use();
            }
            else if (evt.type == EventType.MouseDrag && evt.button == 0 && _isDraggingStroke)
            {
                if (Vector3.Distance(_lastScatterPos, hitPos) >= Mathf.Max(0.25f, settings.brushRadius * 0.5f))
                {
                    ExecuteScatterAt(session, settings, hitPos, hitRot);
                    _lastScatterPos = hitPos;
                }

                evt.Use();
            }
            else if (evt.type == EventType.MouseUp && evt.button == 0 && _isDraggingStroke)
            {
                _isDraggingStroke = false;
                GUIUtility.hotControl = 0;
                if (_activeUndoGroup >= 0)
                {
                    Undo.CollapseUndoOperations(_activeUndoGroup);
                    _activeUndoGroup = -1;
                }

                evt.Use();
            }
        }

        private void ExecuteScatterAt(PlacementSessionState session, PlacementSettings settings, Vector3 center, Quaternion baseRot)
        {
            List<PaletteItem> items = session.GetSelectedItems();
            items.RemoveAll(i => i == null || !i.IsValid || i.kind == PaletteItemKind.Tile2D);
            if (items.Count == 0)
            {
                return;
            }

            List<Vector3> points = BrushStrokeEngine.GenerateScatterPoints(
                center, settings.brushRadius, settings.minSpacing, settings.maxStrokeCount, settings.dimensionMode, _rng);

            for (int i = 0; i < points.Count; i++)
            {
                Vector3 samplePos = points[i];
                Quaternion sampleRot = baseRot;

                if (settings.dimensionMode == DimensionMode.Mode3D && settings.snapToSurface)
                {
                    Ray downRay = new Ray(samplePos + Vector3.up * 25f, Vector3.down);
                    if (Physics.Raycast(downRay, out RaycastHit hit, 100f, settings.surfaceLayerMask))
                    {
                        samplePos = hit.point;
                        if (settings.alignToSurfaceNormal && settings.normalBlend > 0.001f)
                        {
                            Vector3 up = Vector3.Slerp(Vector3.up, hit.normal.normalized, settings.normalBlend);
                            sampleRot = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, settings.previewYawOffset, 0f);
                        }
                    }
                }

                PaletteItem item = ObjectPlacementExecutor.PickWeightedItem(items, _rng);
                GridAndSurfaceSnapper.ApplyItemOffsetsAndRandomization(
                    samplePos, sampleRot, item, settings, true, _rng,
                    out Vector3 finalPos, out Quaternion finalRot, out Vector3 finalScale);
                Transform parent = ObjectPlacementExecutor.ResolveParentContainer(session.CustomParentContainer, item, settings);
                ObjectPlacementExecutor.PlaceItem(item, finalPos, finalRot, finalScale, parent, settings, "Scatter Paint");
            }
        }

        private void HandleLinePath(Event evt, PlacementSessionState session, PlacementSettings settings, Vector3 hitPos, Quaternion hitRot, int controlId)
        {
            if (evt.type == EventType.MouseDown && evt.button == 0)
            {
                GUIUtility.hotControl = controlId;
                _isDraggingStroke = true;
                _dragStartPos = hitPos;
                evt.Use();
            }
            else if (evt.type == EventType.MouseDrag && evt.button == 0 && _isDraggingStroke)
            {
                evt.Use();
            }
            else if (evt.type == EventType.MouseUp && evt.button == 0 && _isDraggingStroke)
            {
                _isDraggingStroke = false;
                GUIUtility.hotControl = 0;

                List<PaletteItem> items = session.GetSelectedItems();
                items.RemoveAll(i => i == null || !i.IsValid || i.kind == PaletteItemKind.Tile2D);
                if (items.Count > 0)
                {
                    Undo.IncrementCurrentGroup();
                    int group = Undo.GetCurrentGroup();
                    Undo.SetCurrentGroupName("Line Placement");

                    List<Vector3> points = BrushStrokeEngine.GenerateLinePoints(_dragStartPos, hitPos, settings.lineSpacing);
                    Vector3 dir = (hitPos - _dragStartPos);
                    Quaternion lineRot = hitRot;
                    if (settings.alignLineToDirection && dir.sqrMagnitude > 0.001f)
                    {
                        lineRot = settings.dimensionMode == DimensionMode.Mode2D
                            ? Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg)
                            : Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z).normalized, Vector3.up);
                    }

                    for (int i = 0; i < points.Count; i++)
                    {
                        PaletteItem item = ObjectPlacementExecutor.PickWeightedItem(items, _rng);
                        GridAndSurfaceSnapper.ApplyItemOffsetsAndRandomization(
                            points[i], lineRot, item, settings, true, _rng,
                            out Vector3 pos, out Quaternion rot, out Vector3 scale);
                        Transform parent = ObjectPlacementExecutor.ResolveParentContainer(session.CustomParentContainer, item, settings);
                        ObjectPlacementExecutor.PlaceItem(item, pos, rot, scale, parent, settings, "Line Place");
                    }

                    Undo.CollapseUndoOperations(group);
                }

                evt.Use();
            }
        }

        private void HandleRectFill(Event evt, PlacementSessionState session, PlacementSettings settings, Vector3 hitPos, Quaternion hitRot, int controlId)
        {
            if (evt.type == EventType.MouseDown && evt.button == 0)
            {
                GUIUtility.hotControl = controlId;
                _isDraggingStroke = true;
                _dragStartPos = hitPos;
                evt.Use();
            }
            else if (evt.type == EventType.MouseDrag && evt.button == 0 && _isDraggingStroke)
            {
                evt.Use();
            }
            else if (evt.type == EventType.MouseUp && evt.button == 0 && _isDraggingStroke)
            {
                _isDraggingStroke = false;
                GUIUtility.hotControl = 0;

                List<PaletteItem> items = session.GetSelectedItems();
                items.RemoveAll(i => i == null || !i.IsValid || i.kind == PaletteItemKind.Tile2D);
                if (items.Count > 0)
                {
                    Undo.IncrementCurrentGroup();
                    int group = Undo.GetCurrentGroup();
                    Undo.SetCurrentGroupName("Rect Grid Fill");

                    List<Vector3> points = BrushStrokeEngine.GenerateRectGridPoints(
                        _dragStartPos, hitPos, settings.gridSize, settings.dimensionMode);

                    for (int i = 0; i < points.Count; i++)
                    {
                        PaletteItem item = ObjectPlacementExecutor.PickWeightedItem(items, _rng);
                        GridAndSurfaceSnapper.ApplyItemOffsetsAndRandomization(
                            points[i], hitRot, item, settings, true, _rng,
                            out Vector3 pos, out Quaternion rot, out Vector3 scale);
                        Transform parent = ObjectPlacementExecutor.ResolveParentContainer(session.CustomParentContainer, item, settings);
                        ObjectPlacementExecutor.PlaceItem(item, pos, rot, scale, parent, settings, "Rect Fill");
                    }

                    Undo.CollapseUndoOperations(group);
                }

                evt.Use();
            }
        }

        private void HandleTilemapPaint(Event evt, PlacementSessionState session, PlacementSettings settings, Vector3 hitPos, int controlId)
        {
            Tilemap tilemap = session.TargetTilemap;
            if (tilemap == null && (evt.type == EventType.MouseDown && (evt.button == 0 || evt.button == 1)))
            {
                tilemap = TilemapPlacementBridge.FindOrCreateTilemap(settings.targetTilemapLayerName, settings.tilemapCellSize);
                session.SetTargetTilemap(tilemap);
            }

            if (tilemap == null)
            {
                return;
            }

            Vector3Int cell = tilemap.WorldToCell(hitPos);
            PaletteItem item = session.SelectedItem;
            TileBase tile = item != null ? item.asset as TileBase : null;

            if (evt.type == EventType.MouseDown && (evt.button == 0 || evt.button == 1))
            {
                GUIUtility.hotControl = controlId;
                _isDraggingStroke = true;
                _dragStartCell = cell;

                if (!evt.shift)
                {
                    TilemapPlacementBridge.PaintCell(tilemap, cell, evt.button == 1 ? null : tile);
                }

                evt.Use();
            }
            else if (evt.type == EventType.MouseDrag && (evt.button == 0 || evt.button == 1) && _isDraggingStroke)
            {
                if (!evt.shift)
                {
                    TilemapPlacementBridge.PaintCell(tilemap, cell, evt.button == 1 ? null : tile);
                }

                evt.Use();
            }
            else if (evt.type == EventType.MouseUp && (evt.button == 0 || evt.button == 1) && _isDraggingStroke)
            {
                if (evt.shift)
                {
                    TilemapPlacementBridge.PaintRect(tilemap, _dragStartCell, cell, evt.button == 1 ? null : tile);
                }

                _isDraggingStroke = false;
                GUIUtility.hotControl = 0;
                evt.Use();
            }
        }

        private void HandleEraser(Event evt, PlacementSessionState session, PlacementSettings settings, Vector3 hitPos, int controlId)
        {
            if (evt.type == EventType.MouseDown && evt.button == 0)
            {
                GUIUtility.hotControl = controlId;
                _isDraggingStroke = true;
                Undo.IncrementCurrentGroup();
                _activeUndoGroup = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("Erase Level Objects");

                EraseAt(session, settings, hitPos);
                evt.Use();
            }
            else if (evt.type == EventType.MouseDrag && evt.button == 0 && _isDraggingStroke)
            {
                EraseAt(session, settings, hitPos);
                evt.Use();
            }
            else if (evt.type == EventType.MouseUp && evt.button == 0 && _isDraggingStroke)
            {
                _isDraggingStroke = false;
                GUIUtility.hotControl = 0;
                if (_activeUndoGroup >= 0)
                {
                    Undo.CollapseUndoOperations(_activeUndoGroup);
                    _activeUndoGroup = -1;
                }

                evt.Use();
            }
        }

        private static void EraseAt(PlacementSessionState session, PlacementSettings settings, Vector3 hitPos)
        {
            PaletteItem filter = settings.eraseMatchingOnly ? session.SelectedItem : null;
            ObjectPlacementExecutor.EraseInRadius(
                hitPos, settings.eraseRadius, settings.dimensionMode, filter, session.CustomParentContainer);

            if (session.TargetTilemap != null && (filter == null || filter.kind == PaletteItemKind.Tile2D))
            {
                Vector3Int cell = session.TargetTilemap.WorldToCell(hitPos);
                TilemapPlacementBridge.PaintCell(session.TargetTilemap, cell, null);
            }
        }

        private void DrawPreviewHandles(PlacementSessionState session, PlacementSettings settings, Vector3 hitPos, Quaternion hitRot)
        {
            Vector3 normal = settings.dimensionMode == DimensionMode.Mode2D ? Vector3.forward : (hitRot * Vector3.up);

            if (settings.toolMode == PlacementToolMode.Eraser)
            {
                Handles.color = new Color(1f, 0.3f, 0.3f, 0.85f);
                Handles.DrawWireDisc(hitPos, normal, settings.eraseRadius);
                return;
            }

            if (settings.toolMode == PlacementToolMode.BrushScatter)
            {
                Handles.color = new Color(0.25f, 0.85f, 1f, 0.85f);
                Handles.DrawWireDisc(hitPos, normal, settings.brushRadius);
                return;
            }

            if (settings.toolMode == PlacementToolMode.LinePath && _isDraggingStroke)
            {
                Handles.color = new Color(0.35f, 1f, 0.55f, 0.9f);
                Handles.DrawLine(_dragStartPos, hitPos, 2f);
                List<Vector3> pts = BrushStrokeEngine.GenerateLinePoints(_dragStartPos, hitPos, settings.lineSpacing);
                for (int i = 0; i < pts.Count; i++)
                {
                    Handles.DrawWireCube(pts[i], Vector3.one * 0.25f);
                }

                return;
            }

            if (settings.toolMode == PlacementToolMode.RectFill && _isDraggingStroke)
            {
                Handles.color = new Color(1f, 0.8f, 0.25f, 0.9f);
                List<Vector3> pts = BrushStrokeEngine.GenerateRectGridPoints(_dragStartPos, hitPos, settings.gridSize, settings.dimensionMode, 256);
                for (int i = 0; i < pts.Count; i++)
                {
                    Handles.DrawWireCube(pts[i], settings.gridSize * 0.85f);
                }

                return;
            }

            if (settings.toolMode == PlacementToolMode.TilemapPaint && session.TargetTilemap != null)
            {
                Vector3Int cell = session.TargetTilemap.WorldToCell(hitPos);
                Vector3 cellCenter = session.TargetTilemap.GetCellCenterWorld(cell);
                Handles.color = new Color(0.3f, 0.9f, 0.4f, 0.9f);
                Handles.DrawWireCube(cellCenter, session.TargetTilemap.cellSize);
                return;
            }

            // Stamp preview
            Handles.color = new Color(0.3f, 0.85f, 1f, 0.9f);
            using (new Handles.DrawingScope(Matrix4x4.TRS(hitPos, hitRot, Vector3.one)))
            {
                Handles.DrawWireCube(Vector3.up * (settings.dimensionMode == DimensionMode.Mode2D ? 0f : 0.5f), settings.gridSize * 0.9f);
                Handles.ArrowHandleCap(0, Vector3.zero, Quaternion.LookRotation(Vector3.forward), 0.7f, EventType.Repaint);
            }
        }
    }
}
