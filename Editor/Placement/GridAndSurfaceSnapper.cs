using System;
using LevelDesignKit.Editor.Core;
using UnityEngine;

namespace LevelDesignKit.Editor.Placement
{
    /// <summary>
    /// Pure placement math for 2D/3D grid snapping, raycast surface alignment, and transform randomization.
    /// </summary>
    public static class GridAndSurfaceSnapper
    {
        public delegate bool RaycastDelegate(Ray ray, out Vector3 point, out Vector3 normal);

        /// <summary>
        /// Snaps a world position to the nearest grid increment around <paramref name="origin"/>.
        /// </summary>
        public static Vector3 SnapToGrid(Vector3 position, Vector3 gridSize, Vector3 origin)
        {
            float sx = gridSize.x > 0.0001f ? Mathf.Round((position.x - origin.x) / gridSize.x) * gridSize.x + origin.x : position.x;
            float sy = gridSize.y > 0.0001f ? Mathf.Round((position.y - origin.y) / gridSize.y) * gridSize.y + origin.y : position.y;
            float sz = gridSize.z > 0.0001f ? Mathf.Round((position.z - origin.z) / gridSize.z) * gridSize.z + origin.z : position.z;
            return new Vector3(sx, sy, sz);
        }

        /// <summary>
        /// Resolves a base placement position and orientation from a Scene View ray.
        /// Uses <paramref name="customRaycaster"/> when provided, or Unity's <see cref="Physics.Raycast(Ray, out RaycastHit, float, int)"/>.
        /// </summary>
        public static bool TryResolvePlacementPose(
            Ray ray,
            PlacementSettings settings,
            out Vector3 position,
            out Quaternion rotation,
            RaycastDelegate customRaycaster = null)
        {
            settings ??= new PlacementSettings();

            if (settings.dimensionMode == DimensionMode.Mode2D)
            {
                var plane2D = new Plane(Vector3.forward, new Vector3(0f, 0f, settings.plane2DZ));
                if (!plane2D.Raycast(ray, out float enter) || enter < 0f)
                {
                    position = Vector3.zero;
                    rotation = Quaternion.identity;
                    return false;
                }

                position = ray.GetPoint(enter);
                if (settings.snapToGrid)
                {
                    position = SnapToGrid(position, settings.gridSize, settings.gridOrigin);
                    position.z = settings.plane2DZ;
                }

                rotation = Quaternion.Euler(0f, 0f, settings.previewYawOffset);
                return true;
            }

            // 3D Mode: try surface raycast first if enabled, otherwise intersect Y = gridOrigin.y ground plane.
            Vector3 hitPoint;
            Vector3 hitNormal = Vector3.up;
            bool hitSurface = false;

            if (settings.snapToSurface)
            {
                if (customRaycaster != null)
                {
                    hitSurface = customRaycaster(ray, out hitPoint, out hitNormal);
                }
                else if (Physics.Raycast(ray, out RaycastHit hit, 1000f, settings.surfaceLayerMask))
                {
                    hitSurface = true;
                    hitPoint = hit.point;
                    hitNormal = hit.normal;
                }
                else
                {
                    hitPoint = Vector3.zero;
                }
            }
            else
            {
                hitPoint = Vector3.zero;
            }

            if (!hitSurface)
            {
                var groundPlane = new Plane(Vector3.up, new Vector3(0f, settings.gridOrigin.y, 0f));
                if (!groundPlane.Raycast(ray, out float enter) || enter < 0f)
                {
                    position = Vector3.zero;
                    rotation = Quaternion.identity;
                    return false;
                }

                hitPoint = ray.GetPoint(enter);
                hitNormal = Vector3.up;
            }

            if (settings.snapToGrid)
            {
                Vector3 snapped = SnapToGrid(hitPoint, settings.gridSize, settings.gridOrigin);
                // Preserve exact surface Y when snapping onto an angled or elevated surface.
                position = hitSurface ? new Vector3(snapped.x, hitPoint.y, snapped.z) : snapped;
            }
            else
            {
                position = hitPoint;
            }

            Quaternion baseAlign = Quaternion.identity;
            if (settings.alignToSurfaceNormal && settings.normalBlend > 0.001f)
            {
                Vector3 blendedUp = Vector3.Slerp(Vector3.up, hitNormal.normalized, settings.normalBlend);
                baseAlign = Quaternion.FromToRotation(Vector3.up, blendedUp);
            }

            rotation = baseAlign * Quaternion.Euler(0f, settings.previewYawOffset, 0f);
            return true;
        }

        /// <summary>
        /// Applies item pivot/rotation offsets and optional brush yaw/scale randomization.
        /// </summary>
        public static void ApplyItemOffsetsAndRandomization(
            Vector3 basePosition,
            Quaternion baseRotation,
            PaletteItem item,
            PlacementSettings settings,
            bool allowRandomization,
            System.Random rng,
            out Vector3 finalPosition,
            out Quaternion finalRotation,
            out Vector3 finalScale)
        {
            finalRotation = baseRotation;
            finalScale = item != null ? item.defaultScale : Vector3.one;

            if (item != null)
            {
                finalRotation *= Quaternion.Euler(item.localRotationOffset);
            }

            if (allowRandomization && settings != null && rng != null)
            {
                if (settings.randomYaw)
                {
                    float minYaw = Mathf.Min(settings.yawRange.x, settings.yawRange.y);
                    float maxYaw = Mathf.Max(settings.yawRange.x, settings.yawRange.y);
                    float yaw = minYaw + (float)rng.NextDouble() * (maxYaw - minYaw);

                    if (settings.dimensionMode == DimensionMode.Mode2D)
                    {
                        finalRotation *= Quaternion.Euler(0f, 0f, yaw);
                    }
                    else
                    {
                        finalRotation *= Quaternion.Euler(0f, yaw, 0f);
                    }
                }

                if (settings.randomScale)
                {
                    float minScale = Mathf.Max(0.05f, Mathf.Min(settings.scaleRange.x, settings.scaleRange.y));
                    float maxScale = Mathf.Max(minScale, Mathf.Max(settings.scaleRange.x, settings.scaleRange.y));
                    float factor = minScale + (float)rng.NextDouble() * (maxScale - minScale);
                    finalScale *= factor;
                }
            }

            Vector3 pivot = item != null ? item.pivotOffset : Vector3.zero;
            finalPosition = basePosition + finalRotation * pivot;
        }
    }
}
