using System;
using LevelDesignKit.Editor.Core;
using LevelDesignKit.Editor.Placement;
using NUnit.Framework;
using UnityEngine;

namespace LevelDesignKit.Tests
{
    public sealed class GridAndSurfaceSnapperTests
    {
        [Test]
        public void SnapToGrid_SnapsAroundCustomOrigin()
        {
            Vector3 snapped = GridAndSurfaceSnapper.SnapToGrid(
                new Vector3(2.4f, 1.1f, -3.7f),
                new Vector3(1f, 0.5f, 2f),
                new Vector3(0.5f, 0f, 0f));

            Assert.AreEqual(2.5f, snapped.x, 0.001f);
            Assert.AreEqual(1.0f, snapped.y, 0.001f);
            Assert.AreEqual(-4.0f, snapped.z, 0.001f);
        }

        [Test]
        public void TryResolvePlacementPose_Mode2D_IntersectsTargetZPlaneAndSnaps()
        {
            var settings = new PlacementSettings
            {
                dimensionMode = DimensionMode.Mode2D,
                plane2DZ = 5f,
                snapToGrid = true,
                gridSize = new Vector3(1f, 1f, 1f),
                previewYawOffset = 90f
            };

            var ray = new Ray(new Vector3(1.3f, 2.7f, -10f), Vector3.forward);
            bool ok = GridAndSurfaceSnapper.TryResolvePlacementPose(ray, settings, out Vector3 pos, out Quaternion rot);

            Assert.IsTrue(ok);
            Assert.AreEqual(1f, pos.x, 0.001f);
            Assert.AreEqual(3f, pos.y, 0.001f);
            Assert.AreEqual(5f, pos.z, 0.001f);
            Assert.AreEqual(90f, rot.eulerAngles.z, 0.1f);
        }

        [Test]
        public void TryResolvePlacementPose_Mode3D_AlignsToCustomSurfaceNormal()
        {
            var settings = new PlacementSettings
            {
                dimensionMode = DimensionMode.Mode3D,
                snapToSurface = true,
                snapToGrid = false,
                alignToSurfaceNormal = true,
                normalBlend = 1f
            };

            Vector3 slopeNormal = new Vector3(0f, 1f, 1f).normalized;
            var ray = new Ray(new Vector3(0f, 10f, 0f), Vector3.down);

            bool ok = GridAndSurfaceSnapper.TryResolvePlacementPose(
                ray,
                settings,
                out Vector3 pos,
                out Quaternion rot,
                (Ray r, out Vector3 pt, out Vector3 n) =>
                {
                    pt = new Vector3(2.2f, 4.5f, -1.1f);
                    n = slopeNormal;
                    return true;
                });

            Assert.IsTrue(ok);
            Assert.AreEqual(2.2f, pos.x, 0.001f);
            Assert.AreEqual(4.5f, pos.y, 0.001f);
            Assert.AreEqual(-1.1f, pos.z, 0.001f);
            Assert.Greater(Vector3.Dot(rot * Vector3.up, slopeNormal), 0.999f);
        }

        [Test]
        public void ApplyItemOffsetsAndRandomization_RespectsScaleBounds()
        {
            var item = new PaletteItem
            {
                pivotOffset = new Vector3(0f, 0.5f, 0f),
                defaultScale = Vector3.one
            };
            var settings = new PlacementSettings
            {
                dimensionMode = DimensionMode.Mode3D,
                randomYaw = true,
                yawRange = new Vector2(0f, 360f),
                randomScale = true,
                scaleRange = new Vector2(0.8f, 1.2f)
            };

            var rng = new System.Random(42);
            for (int i = 0; i < 20; i++)
            {
                GridAndSurfaceSnapper.ApplyItemOffsetsAndRandomization(
                    Vector3.zero, Quaternion.identity, item, settings, true, rng,
                    out Vector3 pos, out _, out Vector3 scale);

                Assert.AreEqual(0.5f, pos.y, 0.001f);
                Assert.GreaterOrEqual(scale.x, 0.8f - 0.001f);
                Assert.LessOrEqual(scale.x, 1.2f + 0.001f);
            }
        }
    }
}
