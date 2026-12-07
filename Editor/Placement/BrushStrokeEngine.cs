using System;
using System.Collections.Generic;
using LevelDesignKit.Editor.Core;
using UnityEngine;

namespace LevelDesignKit.Editor.Placement
{
    /// <summary>
    /// Generates placement point distributions for Scatter, Line/Path, and Rectangular Grid brushes.
    /// </summary>
    public static class BrushStrokeEngine
    {
        /// <summary>
        /// Generates up to <paramref name="maxCount"/> points within <paramref name="radius"/> of
        /// <paramref name="center"/>, enforcing <paramref name="minSpacing"/> between points.
        /// </summary>
        public static List<Vector3> GenerateScatterPoints(
            Vector3 center,
            float radius,
            float minSpacing,
            int maxCount,
            DimensionMode mode,
            System.Random rng)
        {
            var points = new List<Vector3>();
            if (maxCount <= 0 || radius <= 0f)
            {
                return points;
            }

            rng ??= new System.Random();
            float spacingSq = minSpacing * minSpacing;
            int maxAttempts = Mathf.Max(maxCount * 16, 32);

            for (int attempt = 0; attempt < maxAttempts && points.Count < maxCount; attempt++)
            {
                double angle = rng.NextDouble() * Math.PI * 2.0;
                double dist = Math.Sqrt(rng.NextDouble()) * radius;
                float dx = (float)(Math.Cos(angle) * dist);
                float dyOrZ = (float)(Math.Sin(angle) * dist);

                Vector3 candidate = mode == DimensionMode.Mode2D
                    ? new Vector3(center.x + dx, center.y + dyOrZ, center.z)
                    : new Vector3(center.x + dx, center.y, center.z + dyOrZ);

                bool tooClose = false;
                for (int i = 0; i < points.Count; i++)
                {
                    if ((points[i] - candidate).sqrMagnitude < spacingSq)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (!tooClose)
                {
                    points.Add(candidate);
                }
            }

            return points;
        }

        /// <summary>
        /// Generates evenly spaced points along the segment from <paramref name="start"/> to <paramref name="end"/>.
        /// </summary>
        public static List<Vector3> GenerateLinePoints(Vector3 start, Vector3 end, float spacing)
        {
            var points = new List<Vector3>();
            float safeSpacing = Mathf.Max(0.05f, spacing);
            Vector3 delta = end - start;
            float length = delta.magnitude;

            if (length < 0.001f)
            {
                points.Add(start);
                return points;
            }

            int steps = Mathf.Max(1, Mathf.FloorToInt(length / safeSpacing));
            Vector3 dir = delta / length;
            for (int i = 0; i <= steps; i++)
            {
                float d = i * safeSpacing;
                if (d > length + 0.001f)
                {
                    break;
                }

                points.Add(start + dir * d);
            }

            return points;
        }

        /// <summary>
        /// Generates a rectangular grid of points between <paramref name="cornerA"/> and <paramref name="cornerB"/>.
        /// Uses XY in <see cref="DimensionMode.Mode2D"/> and XZ in <see cref="DimensionMode.Mode3D"/>.
        /// </summary>
        public static List<Vector3> GenerateRectGridPoints(
            Vector3 cornerA,
            Vector3 cornerB,
            Vector3 stepSize,
            DimensionMode mode,
            int maxCells = 4096)
        {
            var points = new List<Vector3>();
            float stepX = Mathf.Max(0.05f, stepSize.x);
            float stepSecond = Mathf.Max(0.05f, mode == DimensionMode.Mode2D ? stepSize.y : stepSize.z);

            float minX = Mathf.Min(cornerA.x, cornerB.x);
            float maxX = Mathf.Max(cornerA.x, cornerB.x);

            float minSecond = mode == DimensionMode.Mode2D
                ? Mathf.Min(cornerA.y, cornerB.y)
                : Mathf.Min(cornerA.z, cornerB.z);
            float maxSecond = mode == DimensionMode.Mode2D
                ? Mathf.Max(cornerA.y, cornerB.y)
                : Mathf.Max(cornerA.z, cornerB.z);

            int countX = Mathf.FloorToInt((maxX - minX) / stepX + 0.0001f) + 1;
            int countSecond = Mathf.FloorToInt((maxSecond - minSecond) / stepSecond + 0.0001f) + 1;

            for (int ix = 0; ix < countX; ix++)
            {
                float x = minX + ix * stepX;
                for (int isec = 0; isec < countSecond; isec++)
                {
                    if (points.Count >= maxCells)
                    {
                        return points;
                    }

                    float second = minSecond + isec * stepSecond;
                    Vector3 p = mode == DimensionMode.Mode2D
                        ? new Vector3(x, second, cornerA.z)
                        : new Vector3(x, cornerA.y, second);
                    points.Add(p);
                }
            }

            return points;
        }
    }
}
