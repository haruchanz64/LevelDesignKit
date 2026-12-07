using System;
using System.Collections.Generic;
using LevelDesignKit.Editor.Core;
using LevelDesignKit.Editor.Placement;
using NUnit.Framework;
using UnityEngine;

namespace LevelDesignKit.Tests
{
    public sealed class BrushStrokeEngineTests
    {
        [Test]
        public void GenerateScatterPoints_EnforcesRadiusAndMinSpacing()
        {
            var center = new Vector3(5f, 0f, -3f);
            float radius = 4f;
            float minSpacing = 1.2f;
            var rng = new System.Random(123);

            List<Vector3> pts = BrushStrokeEngine.GenerateScatterPoints(
                center, radius, minSpacing, 24, DimensionMode.Mode3D, rng);

            Assert.Greater(pts.Count, 1);
            for (int i = 0; i < pts.Count; i++)
            {
                Assert.LessOrEqual(Vector3.Distance(center, pts[i]), radius + 0.001f);
                for (int j = i + 1; j < pts.Count; j++)
                {
                    Assert.GreaterOrEqual(Vector3.Distance(pts[i], pts[j]), minSpacing - 0.001f);
                }
            }
        }

        [Test]
        public void GenerateLinePoints_ProducesExpectedCountAndSpacing()
        {
            List<Vector3> pts = BrushStrokeEngine.GenerateLinePoints(
                Vector3.zero,
                new Vector3(10f, 0f, 0f),
                2.5f);

            Assert.AreEqual(5, pts.Count);
            Assert.AreEqual(0f, pts[0].x, 0.001f);
            Assert.AreEqual(10f, pts[4].x, 0.001f);
        }

        [Test]
        public void GenerateRectGridPoints_2DAnd3DProduceExactCellCounts()
        {
            List<Vector3> grid3D = BrushStrokeEngine.GenerateRectGridPoints(
                new Vector3(0f, 2f, 0f),
                new Vector3(2f, 2f, 3f),
                Vector3.one,
                DimensionMode.Mode3D);

            // 3 (x: 0,1,2) * 4 (z: 0,1,2,3) = 12
            Assert.AreEqual(12, grid3D.Count);
            Assert.AreEqual(2f, grid3D[0].y, 0.001f);

            List<Vector3> grid2D = BrushStrokeEngine.GenerateRectGridPoints(
                new Vector3(0f, 0f, 4f),
                new Vector3(1f, 2f, 4f),
                Vector3.one,
                DimensionMode.Mode2D);

            // 2 (x: 0,1) * 3 (y: 0,1,2) = 6
            Assert.AreEqual(6, grid2D.Count);
            Assert.AreEqual(4f, grid2D[0].z, 0.001f);
        }
    }
}
