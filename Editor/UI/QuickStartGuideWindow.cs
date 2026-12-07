using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace LevelDesignKit.Editor.UI
{
    /// <summary>
    /// Auto-opening Quick Start Guide shown once when LevelDesignKit is first added to a Unity project.
    /// </summary>
    [InitializeOnLoad]
    public sealed class QuickStartGuideWindow : EditorWindow
    {
        private const string PackageId = "com.haruchanz64.level-design-kit";
        private static string ShownPrefKey => $"HaruChanZ64.QuickStartShown.{PackageId}.{Application.dataPath.GetHashCode()}";

        static QuickStartGuideWindow()
        {
            if (Application.isBatchMode)
            {
                return;
            }

            if (!EditorPrefs.GetBool(ShownPrefKey, false))
            {
                EditorApplication.delayCall += () =>
                {
                    if (!EditorPrefs.GetBool(ShownPrefKey, false))
                    {
                        EditorPrefs.SetBool(ShownPrefKey, true);
                        OpenWindow();
                    }
                };
            }
        }

        public static void OpenWindow()
        {
            var window = GetWindow<QuickStartGuideWindow>(true, "Level Design Kit — Quick Start");
            window.minSize = new Vector2(460f, 340f);
            window.maxSize = new Vector2(640f, 520f);
            window.Show();
        }

        private void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            root.style.paddingTop = 14;
            root.style.paddingBottom = 14;
            root.style.paddingLeft = 16;
            root.style.paddingRight = 16;

            var title = new Label("Level Design Kit — Quick Start Guide");
            title.style.fontSize = 16;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.marginBottom = 4;
            root.Add(title);

            var sub = new Label("Editor-only 2D & 3D placement suite for models, prefabs, sprites, and Tilemaps.");
            sub.style.whiteSpace = WhiteSpace.Normal;
            sub.style.marginBottom = 12;
            sub.style.opacity = 0.8f;
            root.Add(sub);

            var scroll = new ScrollView { style = { flexGrow = 1 } };
            string[] steps =
            {
                "1. Open Tools > Level Design Kit > Palette Workbench.",
                "2. Create a PlacementPaletteAsset (or run Tools > Level Design Kit > Generate Sample Scene & Palette).",
                "3. Drag 3D prefabs/models, 2D sprites, or Tilemap tiles into the palette dropzone, or click Scan Folder.",
                "4. Click Activate Scene Tool (or pick Level Design Placement in the Scene View toolbar) and start placing.",
                "5. Use Ctrl+Scroll to rotate previews and Shift+Scroll to resize Brush/Eraser radius."
            };

            for (int i = 0; i < steps.Length; i++)
            {
                var lbl = new Label(steps[i]);
                lbl.style.whiteSpace = WhiteSpace.Normal;
                lbl.style.marginBottom = 8;
                scroll.Add(lbl);
            }

            root.Add(scroll);

            var openBtn = new Button(() =>
            {
                LevelDesignPaletteWindow.OpenWindow();
                Close();
            })
            {
                text = "Open Palette Workbench"
            };
            openBtn.style.height = 28;
            root.Add(openBtn);
        }
    }
}
