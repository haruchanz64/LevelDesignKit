using System.Collections.Generic;
using LevelDesignKit.Editor.Core;
using LevelDesignKit.Editor.Placement;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LevelDesignKit.Tests
{
    public sealed class TilemapAndPlacementTests
    {
        private readonly List<Object> _cleanupObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _cleanupObjects.Count - 1; i >= 0; i--)
            {
                if (_cleanupObjects[i] != null)
                {
                    Object.DestroyImmediate(_cleanupObjects[i]);
                }
            }

            _cleanupObjects.Clear();
        }

        [Test]
        public void PaletteAsset_AutoClassifiesAndFiltersAssets()
        {
            var palette = ScriptableObject.CreateInstance<PlacementPaletteAsset>();
            _cleanupObjects.Add(palette);

            var go3D = new GameObject("Cube3D");
            go3D.AddComponent<MeshRenderer>();
            _cleanupObjects.Add(go3D);

            var tex = new Texture2D(8, 8);
            _cleanupObjects.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), Vector2.one * 0.5f);
            sprite.name = "WallSprite";
            _cleanupObjects.Add(sprite);

            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = "FloorTile";
            _cleanupObjects.Add(tile);

            PaletteItem item3D = palette.AddAsset(go3D, "Props");
            PaletteItem itemSprite = palette.AddAsset(sprite, "2D");
            PaletteItem itemTile = palette.AddAsset(tile, "Tiles");

            Assert.AreEqual(PaletteItemKind.Prefab3D, item3D.kind);
            Assert.AreEqual(PaletteItemKind.Sprite2D, itemSprite.kind);
            Assert.AreEqual(PaletteItemKind.Tile2D, itemTile.kind);

            itemTile.isFavorite = true;

            List<PaletteItem> favs = palette.QueryItems(favoritesOnly: true);
            Assert.AreEqual(1, favs.Count);
            Assert.AreEqual(itemTile.id, favs[0].id);

            List<PaletteItem> wallSearch = palette.QueryItems(searchQuery: "Wall");
            Assert.AreEqual(1, wallSearch.Count);
            Assert.AreEqual(itemSprite.id, wallSearch[0].id);
        }

        [Test]
        public void ObjectPlacementExecutor_PlacesSpriteAndSupportsUndoAndErase()
        {
            var tex = new Texture2D(8, 8);
            _cleanupObjects.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), Vector2.one * 0.5f);
            sprite.name = "TestSprite";
            _cleanupObjects.Add(sprite);

            var root = new GameObject("TestContainer");
            _cleanupObjects.Add(root);

            var item = new PaletteItem
            {
                displayName = "TestSprite",
                asset = sprite,
                kind = PaletteItemKind.Sprite2D,
                category = "Decor"
            };
            var settings = new PlacementSettings
            {
                dimensionMode = DimensionMode.Mode2D,
                autoGroupByCategory = false,
                overrideSortingOrder = true,
                sortingOrder = 7
            };

            Undo.IncrementCurrentGroup();
            GameObject placed = ObjectPlacementExecutor.PlaceItem(
                item, new Vector3(3f, 4f, 0f), Quaternion.identity, Vector3.one, root.transform, settings);

            Assert.IsNotNull(placed);
            var sr = placed.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(sr);
            Assert.AreEqual(7, sr.sortingOrder);

            int erased = ObjectPlacementExecutor.EraseInRadius(
                new Vector3(3f, 4f, 0f), 1.5f, DimensionMode.Mode2D, item, root.transform);
            Assert.AreEqual(1, erased);
            Assert.IsTrue(placed == null);
        }

        [Test]
        public void TilemapPlacementBridge_PaintsRectAndFloodFills()
        {
            var gridGo = new GameObject("TestGrid");
            gridGo.AddComponent<Grid>();
            _cleanupObjects.Add(gridGo);

            var tmGo = new GameObject("TestTilemap");
            tmGo.transform.SetParent(gridGo.transform, false);
            Tilemap tilemap = tmGo.AddComponent<Tilemap>();
            _cleanupObjects.Add(tmGo);

            var tileA = ScriptableObject.CreateInstance<Tile>();
            var tileB = ScriptableObject.CreateInstance<Tile>();
            _cleanupObjects.Add(tileA);
            _cleanupObjects.Add(tileB);

            int painted = TilemapPlacementBridge.PaintRect(tilemap, new Vector3Int(0, 0, 0), new Vector3Int(2, 1, 0), tileA);
            Assert.AreEqual(6, painted);
            Assert.AreEqual(tileA, tilemap.GetTile(new Vector3Int(1, 1, 0)));

            int filled = TilemapPlacementBridge.FloodFill(tilemap, new Vector3Int(0, 0, 0), tileB, 64);
            Assert.AreEqual(6, filled);
            Assert.AreEqual(tileB, tilemap.GetTile(new Vector3Int(2, 1, 0)));
        }
    }
}
