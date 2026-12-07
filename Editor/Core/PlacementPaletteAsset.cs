using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace LevelDesignKit.Editor.Core
{
    /// <summary>
    /// Classifies the type of asset stored in a <see cref="PlacementPaletteAsset"/>.
    /// </summary>
    public enum PaletteItemKind
    {
        Prefab3D = 0,
        Prefab2D = 1,
        Sprite2D = 2,
        Tile2D = 3
    }

    /// <summary>
    /// Single placeable entry inside a <see cref="PlacementPaletteAsset"/>.
    /// </summary>
    [Serializable]
    public sealed class PaletteItem
    {
        public string id = Guid.NewGuid().ToString("N");
        public string displayName = "New Item";
        public Object asset;
        public PaletteItemKind kind = PaletteItemKind.Prefab3D;
        public string category = "General";
        public List<string> tags = new List<string>();
        public bool isFavorite;
        [Min(0.01f)] public float weight = 1f;

        [Header("Placement Overrides")]
        public Vector3 pivotOffset = Vector3.zero;
        public Vector3 localRotationOffset = Vector3.zero;
        public Vector3 defaultScale = Vector3.one;
        public bool overrideLayer;
        public int defaultLayer;
        public bool overrideSorting;
        public string defaultSortingLayer = "Default";
        public int defaultSortingOrder;

        /// <summary>
        /// Returns true if the underlying Unity asset reference is valid and non-null.
        /// </summary>
        public bool IsValid => asset != null;

        /// <summary>
        /// Checks whether this item matches the given search text across name, category, and tags.
        /// </summary>
        public bool MatchesSearch(string searchQuery)
        {
            if (string.IsNullOrWhiteSpace(searchQuery))
            {
                return true;
            }

            string q = searchQuery.Trim();
            if (!string.IsNullOrEmpty(displayName) &&
                displayName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            if (!string.IsNullOrEmpty(category) &&
                category.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            if (tags != null)
            {
                for (int i = 0; i < tags.Count; i++)
                {
                    if (!string.IsNullOrEmpty(tags[i]) &&
                        tags[i].IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Reusable ScriptableObject library of 3D models/prefabs, 2D sprites/prefabs, and Tilemap tiles.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelPlacementPalette", menuName = "Level Design Kit/Placement Palette", order = 140)]
    public sealed class PlacementPaletteAsset : ScriptableObject
    {
        [SerializeField] private List<PaletteItem> items = new List<PaletteItem>();

        public IReadOnlyList<PaletteItem> Items => items;

        /// <summary>
        /// Adds an asset to the palette if not already present, auto-detecting its <see cref="PaletteItemKind"/>.
        /// </summary>
        public PaletteItem AddAsset(Object asset, string category = "General")
        {
            if (asset == null || !TryClassifyAsset(asset, out PaletteItemKind detectedKind))
            {
                return null;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].asset == asset)
                {
                    return items[i];
                }
            }

            var item = new PaletteItem
            {
                id = Guid.NewGuid().ToString("N"),
                displayName = asset.name,
                asset = asset,
                kind = detectedKind,
                category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim()
            };

            items.Add(item);
            EditorUtility.SetDirty(this);
            return item;
        }

        /// <summary>
        /// Removes an item by its unique ID.
        /// </summary>
        public bool RemoveItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return false;
            }

            for (int i = items.Count - 1; i >= 0; i--)
            {
                if (items[i] != null && items[i].id == itemId)
                {
                    items.RemoveAt(i);
                    EditorUtility.SetDirty(this);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Finds an item by its unique ID.
        /// </summary>
        public PaletteItem FindById(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return null;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].id == itemId)
                {
                    return items[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Returns all distinct category names present in this palette.
        /// </summary>
        public List<string> GetCategories()
        {
            var set = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && !string.IsNullOrWhiteSpace(items[i].category))
                {
                    set.Add(items[i].category.Trim());
                }
            }

            return set.ToList();
        }

        /// <summary>
        /// Filters palette items by search text, kind, category, and favorites flag.
        /// </summary>
        public List<PaletteItem> QueryItems(
            string searchQuery = null,
            PaletteItemKind? kindFilter = null,
            string categoryFilter = null,
            bool favoritesOnly = false)
        {
            var result = new List<PaletteItem>();
            for (int i = 0; i < items.Count; i++)
            {
                PaletteItem item = items[i];
                if (item == null || !item.IsValid)
                {
                    continue;
                }

                if (favoritesOnly && !item.isFavorite)
                {
                    continue;
                }

                if (kindFilter.HasValue && item.kind != kindFilter.Value)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(categoryFilter) &&
                    !string.Equals(categoryFilter, "All", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(item.category, categoryFilter, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!item.MatchesSearch(searchQuery))
                {
                    continue;
                }

                result.Add(item);
            }

            return result;
        }

        /// <summary>
        /// Determines whether an asset is placeable and classifies it as 3D prefab, 2D prefab, Sprite, or Tile.
        /// </summary>
        public static bool TryClassifyAsset(Object asset, out PaletteItemKind kind)
        {
            if (asset is TileBase)
            {
                kind = PaletteItemKind.Tile2D;
                return true;
            }

            if (asset is Sprite)
            {
                kind = PaletteItemKind.Sprite2D;
                return true;
            }

            if (asset is GameObject go)
            {
                // Classify as 2D prefab when it uses 2D renderers/colliders without 3D mesh renderers.
                bool has2D = go.GetComponentInChildren<SpriteRenderer>(true) != null ||
                             go.GetComponentInChildren<Collider2D>(true) != null;
                bool has3D = go.GetComponentInChildren<MeshRenderer>(true) != null ||
                             go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null;

                kind = (has2D && !has3D) ? PaletteItemKind.Prefab2D : PaletteItemKind.Prefab3D;
                return true;
            }

            kind = default;
            return false;
        }
    }
}
