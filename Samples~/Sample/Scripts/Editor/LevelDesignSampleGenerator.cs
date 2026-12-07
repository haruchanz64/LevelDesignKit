#if UNITY_EDITOR
using System.IO;
using LevelDesignKit.Editor.Core;
using LevelDesignKit.Editor.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace LevelDesignKit.Samples.SampleScene
{
    /// <summary>
    /// Programmatically generates a ready-to-use SampleScene, 3D prop prefabs, 2D sprite &amp; Tile assets,
    /// and a pre-populated <see cref="PlacementPaletteAsset"/> without committing binary scene bloat.
    /// </summary>
    public static class LevelDesignSampleGenerator
    {
        private const string OutputFolder = "Assets/LevelDesignKitDemo";

        [MenuItem("Tools/Level Design Kit/Generate Sample Scene & Palette", false, 147)]
        public static void GenerateDemo()
        {
            Directory.CreateDirectory(OutputFolder);
            Directory.CreateDirectory($"{OutputFolder}/Prefabs");
            Directory.CreateDirectory($"{OutputFolder}/Sprites");
            Directory.CreateDirectory($"{OutputFolder}/Tiles");

            GameObject cratePrefab = CreatePrimitivePrefab("DemoCrate", PrimitiveType.Cube, new Vector3(1f, 1f, 1f), new Color(0.76f, 0.54f, 0.32f));
            GameObject pillarPrefab = CreatePrimitivePrefab("DemoPillar", PrimitiveType.Cylinder, new Vector3(0.7f, 2f, 0.7f), new Color(0.68f, 0.72f, 0.76f));
            GameObject boulderPrefab = CreatePrimitivePrefab("DemoBoulder", PrimitiveType.Sphere, new Vector3(1.2f, 0.9f, 1.2f), new Color(0.52f, 0.55f, 0.58f));

            Sprite demoSprite = CreateSampleSprite($"{OutputFolder}/Sprites/DemoGrassSprite.png", new Color(0.28f, 0.68f, 0.34f));
            Tile demoTile = CreateSampleTile($"{OutputFolder}/Tiles/DemoGrassTile.asset", demoSprite);

            string palettePath = $"{OutputFolder}/SampleLevelPalette.asset";
            PlacementPaletteAsset palette = AssetDatabase.LoadAssetAtPath<PlacementPaletteAsset>(palettePath);
            if (palette == null)
            {
                palette = ScriptableObject.CreateInstance<PlacementPaletteAsset>();
                AssetDatabase.CreateAsset(palette, palettePath);
            }

            palette.AddAsset(cratePrefab, "Props3D");
            palette.AddAsset(pillarPrefab, "Props3D");
            palette.AddAsset(boulderPrefab, "Props3D");
            palette.AddAsset(demoSprite, "Sprites2D");
            palette.AddAsset(demoTile, "Tiles2D");
            EditorUtility.SetDirty(palette);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground3D";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(5f, 1f, 5f);

            var gridGo = new GameObject("LevelGrid2D");
            gridGo.AddComponent<Grid>();
            var tilemapGo = new GameObject("GroundTilemap");
            tilemapGo.transform.SetParent(gridGo.transform, false);
            Tilemap tilemap = tilemapGo.AddComponent<Tilemap>();
            tilemapGo.AddComponent<TilemapRenderer>();

            string scenePath = $"{OutputFolder}/SampleScene.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            PlacementSessionState.instance.SetActivePalette(palette);
            PlacementSessionState.instance.SetTargetTilemap(tilemap);
            LevelDesignPaletteWindow.OpenWindow();

            Debug.Log($"[LevelDesignKit] Generated sample scene and palette at '{OutputFolder}'.");
        }

        private static GameObject CreatePrimitivePrefab(string name, PrimitiveType type, Vector3 scale, Color color)
        {
            string path = $"{OutputFolder}/Prefabs/{name}.prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                return existing;
            }

            GameObject temp = GameObject.CreatePrimitive(type);
            temp.name = name;
            temp.transform.localScale = scale;

            var renderer = temp.GetComponent<MeshRenderer>();
            if (renderer != null && renderer.sharedMaterial != null)
            {
                var mat = new Material(renderer.sharedMaterial) { color = color };
                AssetDatabase.CreateAsset(mat, $"{OutputFolder}/Prefabs/{name}_Mat.mat");
                renderer.sharedMaterial = mat;
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static Sprite CreateSampleSprite(string pngPath, Color fillColor)
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            var pixels = new Color[32 * 32];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = fillColor;
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(pngPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(pngPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = 32f;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
        }

        private static Tile CreateSampleTile(string tilePath, Sprite sprite)
        {
            Tile existing = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (existing != null)
            {
                return existing;
            }

            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            AssetDatabase.CreateAsset(tile, tilePath);
            return tile;
        }
    }
}
#endif
