using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LevelDesignKit.Editor.Placement
{
    /// <summary>
    /// Helpers for finding/creating Unity <see cref="Grid"/> + <see cref="Tilemap"/> targets
    /// and painting, rect-filling, flood-filling, or erasing tiles with Undo support.
    /// </summary>
    public static class TilemapPlacementBridge
    {
        /// <summary>
        /// Finds an existing <see cref="Tilemap"/> named <paramref name="layerName"/> or creates a new
        /// <see cref="Grid"/> + <see cref="Tilemap"/> + <see cref="TilemapRenderer"/> hierarchy with Undo.
        /// </summary>
        public static Tilemap FindOrCreateTilemap(string layerName, Vector3 cellSize)
        {
            string safeName = string.IsNullOrWhiteSpace(layerName) ? "Ground" : layerName.Trim();

            Tilemap[] existing = Object.FindObjectsByType<Tilemap>();
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null && string.Equals(existing[i].gameObject.name, safeName, System.StringComparison.OrdinalIgnoreCase))
                {
                    return existing[i];
                }
            }

            Grid grid = Object.FindAnyObjectByType<Grid>();
            if (grid == null)
            {
                var gridGo = new GameObject("LevelGrid");
                Undo.RegisterCreatedObjectUndo(gridGo, "Create Tilemap Grid");
                grid = gridGo.AddComponent<Grid>();
                grid.cellSize = cellSize;
            }

            var tilemapGo = new GameObject(safeName);
            Undo.RegisterCreatedObjectUndo(tilemapGo, "Create Tilemap Layer");
            tilemapGo.transform.SetParent(grid.transform, false);

            var tilemap = tilemapGo.AddComponent<Tilemap>();
            tilemapGo.AddComponent<TilemapRenderer>();
            return tilemap;
        }

        /// <summary>
        /// Paints or erases a single cell on <paramref name="tilemap"/> with Undo.
        /// </summary>
        public static void PaintCell(Tilemap tilemap, Vector3Int cell, TileBase tile)
        {
            if (tilemap == null)
            {
                return;
            }

            if (tilemap.GetTile(cell) == tile)
            {
                return;
            }

            Undo.RecordObject(tilemap, tile != null ? "Paint Tile" : "Erase Tile");
            tilemap.SetTile(cell, tile);
        }

        /// <summary>
        /// Paints or erases all cells inside the inclusive rectangle between <paramref name="cellA"/> and <paramref name="cellB"/>.
        /// </summary>
        public static int PaintRect(Tilemap tilemap, Vector3Int cellA, Vector3Int cellB, TileBase tile, int maxCells = 4096)
        {
            if (tilemap == null)
            {
                return 0;
            }

            int minX = Mathf.Min(cellA.x, cellB.x);
            int maxX = Mathf.Max(cellA.x, cellB.x);
            int minY = Mathf.Min(cellA.y, cellB.y);
            int maxY = Mathf.Max(cellA.y, cellB.y);
            int z = cellA.z;

            Undo.RecordObject(tilemap, tile != null ? "Paint Tile Rect" : "Erase Tile Rect");
            int count = 0;
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    if (count >= maxCells)
                    {
                        return count;
                    }

                    tilemap.SetTile(new Vector3Int(x, y, z), tile);
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Flood-fills contiguous matching tiles starting at <paramref name="startCell"/>, bounded by <paramref name="maxCells"/>.
        /// </summary>
        public static int FloodFill(Tilemap tilemap, Vector3Int startCell, TileBase replacement, int maxCells = 1024)
        {
            if (tilemap == null)
            {
                return 0;
            }

            TileBase target = tilemap.GetTile(startCell);
            if (target == replacement)
            {
                return 0;
            }

            Undo.RecordObject(tilemap, "Flood Fill Tilemap");

            var queue = new Queue<Vector3Int>();
            var visited = new HashSet<Vector3Int>();
            queue.Enqueue(startCell);
            visited.Add(startCell);

            // Bound flood fill on empty cells to tilemap.cellBounds (or a +/-16 window if empty) so it never loops infinitely.
            BoundsInt bounds = tilemap.cellBounds;
            bool hasBounds = bounds.size.x > 0 && bounds.size.y > 0;
            int minX = hasBounds ? Mathf.Min(bounds.xMin, startCell.x) - 2 : startCell.x - 16;
            int maxX = hasBounds ? Mathf.Max(bounds.xMax, startCell.x) + 2 : startCell.x + 16;
            int minY = hasBounds ? Mathf.Min(bounds.yMin, startCell.y) - 2 : startCell.y - 16;
            int maxY = hasBounds ? Mathf.Max(bounds.yMax, startCell.y) + 2 : startCell.y + 16;

            int painted = 0;
            Vector3Int[] neighbors =
            {
                Vector3Int.right,
                Vector3Int.left,
                Vector3Int.up,
                Vector3Int.down
            };

            while (queue.Count > 0 && painted < maxCells)
            {
                Vector3Int cell = queue.Dequeue();
                if (tilemap.GetTile(cell) != target)
                {
                    continue;
                }

                tilemap.SetTile(cell, replacement);
                painted++;

                for (int i = 0; i < neighbors.Length; i++)
                {
                    Vector3Int next = cell + neighbors[i];
                    if (next.x < minX || next.x > maxX || next.y < minY || next.y > maxY)
                    {
                        continue;
                    }

                    if (visited.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            return painted;
        }
    }
}
