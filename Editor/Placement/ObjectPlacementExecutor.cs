using System;
using System.Collections.Generic;
using LevelDesignKit.Editor.Core;
using UnityEditor;
using UnityEngine;

namespace LevelDesignKit.Editor.Placement
{
    /// <summary>
    /// Instantiates prefabs, 3D models, and 2D sprites into the active scene with full Undo support,
    /// hierarchy grouping, and radius-based erasing.
    /// </summary>
    public static class ObjectPlacementExecutor
    {
        /// <summary>
        /// Resolves or creates the target parent transform for placed objects.
        /// </summary>
        public static Transform ResolveParentContainer(
            Transform explicitParent,
            PaletteItem item,
            PlacementSettings settings)
        {
            Transform root = explicitParent;
            if (root == null)
            {
                string rootName = string.IsNullOrWhiteSpace(settings?.defaultContainerName)
                    ? "LevelDesign_Placed"
                    : settings.defaultContainerName.Trim();

                GameObject existing = GameObject.Find(rootName);
                if (existing == null)
                {
                    existing = new GameObject(rootName);
                    Undo.RegisterCreatedObjectUndo(existing, "Create LevelDesign Container");
                }

                root = existing.transform;
            }

            if (settings != null && settings.autoGroupByCategory && item != null && !string.IsNullOrWhiteSpace(item.category))
            {
                string catName = item.category.Trim();
                Transform child = root.Find(catName);
                if (child == null)
                {
                    var catGo = new GameObject(catName);
                    Undo.RegisterCreatedObjectUndo(catGo, "Create Category Group");
                    catGo.transform.SetParent(root, false);
                    child = catGo.transform;
                }

                return child;
            }

            return root;
        }

        /// <summary>
        /// Places a single <see cref="PaletteItem"/> into the scene and registers Undo.
        /// </summary>
        public static GameObject PlaceItem(
            PaletteItem item,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale,
            Transform parent,
            PlacementSettings settings,
            string undoName = "Place Level Object")
        {
            if (item == null || !item.IsValid)
            {
                return null;
            }

            GameObject instance = null;

            if (item.asset is GameObject prefabOrModel)
            {
                instance = PrefabUtility.InstantiatePrefab(prefabOrModel) as GameObject;
                if (instance == null)
                {
                    instance = UnityEngine.Object.Instantiate(prefabOrModel);
                }
            }
            else if (item.asset is Sprite sprite)
            {
                instance = new GameObject(sprite.name);
                var sr = instance.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
            }
            else
            {
                return null;
            }

            Undo.RegisterCreatedObjectUndo(instance, undoName);

            if (parent != null)
            {
                instance.transform.SetParent(parent, true);
            }

            instance.transform.SetPositionAndRotation(position, rotation);
            instance.transform.localScale = scale;
            GameObjectUtility.EnsureUniqueNameForSibling(instance);

            if (item.overrideLayer)
            {
                SetLayerRecursive(instance, item.defaultLayer);
            }

            ApplySortingOverrides(instance, item, settings);
            return instance;
        }

        /// <summary>
        /// Picks a weighted random item from <paramref name="items"/>.
        /// </summary>
        public static PaletteItem PickWeightedItem(IReadOnlyList<PaletteItem> items, System.Random rng)
        {
            if (items == null || items.Count == 0)
            {
                return null;
            }

            if (items.Count == 1)
            {
                return items[0];
            }

            float totalWeight = 0f;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].IsValid)
                {
                    totalWeight += Mathf.Max(0.01f, items[i].weight);
                }
            }

            if (totalWeight <= 0f)
            {
                return items[0];
            }

            double roll = (rng ?? new System.Random()).NextDouble() * totalWeight;
            float accum = 0f;
            for (int i = 0; i < items.Count; i++)
            {
                PaletteItem candidate = items[i];
                if (candidate == null || !candidate.IsValid)
                {
                    continue;
                }

                accum += Mathf.Max(0.01f, candidate.weight);
                if (roll <= accum)
                {
                    return candidate;
                }
            }

            return items[items.Count - 1];
        }

        /// <summary>
        /// Erases placed objects within <paramref name="radius"/> of <paramref name="center"/> using <see cref="Undo.DestroyObjectImmediate"/>.
        /// </summary>
        public static int EraseInRadius(
            Vector3 center,
            float radius,
            DimensionMode mode,
            PaletteItem filterItem = null,
            Transform containerRoot = null)
        {
            if (radius <= 0f)
            {
                return 0;
            }

            float radiusSq = radius * radius;
            var candidates = new List<GameObject>();

            if (containerRoot != null)
            {
                CollectDescendants(containerRoot, candidates);
            }
            else
            {
                string defaultRootName = "LevelDesign_Placed";
                GameObject defaultRoot = GameObject.Find(defaultRootName);
                if (defaultRoot != null)
                {
                    CollectDescendants(defaultRoot.transform, candidates);
                }
            }

            int erased = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                GameObject go = candidates[i];
                if (go == null)
                {
                    continue;
                }

                // Skip category group empty folders when erasing objects.
                if (go.transform.childCount > 0 && go.GetComponent<Renderer>() == null && !PrefabUtility.IsPartOfAnyPrefab(go))
                {
                    continue;
                }

                if (filterItem != null && filterItem.asset != null)
                {
                    if (filterItem.asset is GameObject prefabAsset)
                    {
                        if (PrefabUtility.GetCorrespondingObjectFromSource(go) != prefabAsset)
                        {
                            continue;
                        }
                    }
                    else if (filterItem.asset is Sprite spriteAsset)
                    {
                        var sr = go.GetComponent<SpriteRenderer>();
                        if (sr == null || sr.sprite != spriteAsset)
                        {
                            continue;
                        }
                    }
                }

                Vector3 diff = go.transform.position - center;
                float distSq = mode == DimensionMode.Mode2D
                    ? (diff.x * diff.x + diff.y * diff.y)
                    : (diff.x * diff.x + diff.z * diff.z + diff.y * diff.y);

                if (distSq <= radiusSq)
                {
                    Undo.DestroyObjectImmediate(go);
                    erased++;
                }
            }

            return erased;
        }

        private static void CollectDescendants(Transform root, List<GameObject> output)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                bool isPrefabRoot = PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject);
                output.Add(child.gameObject);
                if (!isPrefabRoot)
                {
                    CollectDescendants(child, output);
                }
            }
        }

        private static void ApplySortingOverrides(GameObject instance, PaletteItem item, PlacementSettings settings)
        {
            SpriteRenderer[] renderers = instance.GetComponentsInChildren<SpriteRenderer>(true);
            if (renderers.Length == 0)
            {
                return;
            }

            bool applyItem = item != null && item.overrideSorting;
            bool applySettings = settings != null && settings.overrideSortingOrder;
            if (!applyItem && !applySettings)
            {
                return;
            }

            string layerName = applyItem ? item.defaultSortingLayer : settings.sortingLayerName;
            int order = applyItem ? item.defaultSortingOrder : settings.sortingOrder;

            for (int i = 0; i < renderers.Length; i++)
            {
                if (!string.IsNullOrEmpty(layerName))
                {
                    renderers[i].sortingLayerName = layerName;
                }

                renderers[i].sortingOrder = order;
            }
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                SetLayerRecursive(t.GetChild(i).gameObject, layer);
            }
        }
    }
}
