using System;
using UnityEngine;

namespace LevelDesignKit.Editor.Core
{
    /// <summary>
    /// Workspace dimension mode controlling raycast plane, grid axes, and 2D/3D defaults.
    /// </summary>
    public enum DimensionMode
    {
        Mode3D = 0,
        Mode2D = 1
    }

    /// <summary>
    /// Active Scene View placement/painting tool mode.
    /// </summary>
    public enum PlacementToolMode
    {
        Stamp = 0,
        BrushScatter = 1,
        LinePath = 2,
        RectFill = 3,
        TilemapPaint = 4,
        Eraser = 5
    }

    /// <summary>
    /// Serializable configuration for snapping, brushes, 2D layers, and hierarchy organization.
    /// </summary>
    [Serializable]
    public sealed class PlacementSettings
    {
        [Header("Mode")]
        public DimensionMode dimensionMode = DimensionMode.Mode3D;
        public PlacementToolMode toolMode = PlacementToolMode.Stamp;

        [Header("Grid & Surface Snapping")]
        public bool snapToGrid = true;
        public Vector3 gridSize = Vector3.one;
        public Vector3 gridOrigin = Vector3.zero;
        public bool snapToSurface = true;
        public LayerMask surfaceLayerMask = ~0;
        public bool alignToSurfaceNormal = true;
        [Range(0f, 1f)] public float normalBlend = 1f;
        public float previewYawOffset;

        [Header("2D & Tilemap")]
        public float plane2DZ;
        public bool overrideSortingOrder;
        public string sortingLayerName = "Default";
        public int sortingOrder;
        public string targetTilemapLayerName = "Ground";
        public Vector3 tilemapCellSize = Vector3.one;

        [Header("Brush / Scatter / Line / Rect")]
        [Min(0.25f)] public float brushRadius = 3f;
        [Min(0.1f)] public float minSpacing = 1f;
        [Range(1, 64)] public int maxStrokeCount = 12;
        public bool randomYaw;
        public Vector2 yawRange = new Vector2(0f, 360f);
        public bool randomScale;
        public Vector2 scaleRange = new Vector2(0.85f, 1.15f);
        public float lineSpacing = 1.5f;
        public bool alignLineToDirection = true;

        [Header("Eraser")]
        [Min(0.25f)] public float eraseRadius = 2.5f;
        public bool eraseMatchingOnly;

        [Header("Hierarchy Organization")]
        public string defaultContainerName = "LevelDesign_Placed";
        public bool autoGroupByCategory = true;

        /// <summary>
        /// Clamps numeric fields to safe ranges.
        /// </summary>
        public void Validate()
        {
            gridSize.x = Mathf.Max(0.05f, gridSize.x);
            gridSize.y = Mathf.Max(0.05f, gridSize.y);
            gridSize.z = Mathf.Max(0.05f, gridSize.z);
            tilemapCellSize.x = Mathf.Max(0.05f, tilemapCellSize.x);
            tilemapCellSize.y = Mathf.Max(0.05f, tilemapCellSize.y);
            tilemapCellSize.z = Mathf.Max(0.05f, tilemapCellSize.z);
            brushRadius = Mathf.Max(0.25f, brushRadius);
            minSpacing = Mathf.Max(0.1f, minSpacing);
            maxStrokeCount = Mathf.Clamp(maxStrokeCount, 1, 64);
            lineSpacing = Mathf.Max(0.1f, lineSpacing);
            eraseRadius = Mathf.Max(0.25f, eraseRadius);
            normalBlend = Mathf.Clamp01(normalBlend);
        }
    }
}
