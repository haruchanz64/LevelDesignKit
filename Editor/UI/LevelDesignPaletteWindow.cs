using System;
using System.Collections.Generic;
using LevelDesignKit.Editor.Core;
using LevelDesignKit.Editor.Placement;
using LevelDesignKit.Editor.SceneTools;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace LevelDesignKit.Editor.UI
{
    /// <summary>
    /// UI Toolkit workbench for browsing 2D/3D prefabs, models, sprites, and tiles,
    /// configuring snap/brush settings, and activating Scene View placement tools.
    /// </summary>
    public sealed class LevelDesignPaletteWindow : EditorWindow
    {
        private const string StyleSheetPath = "Packages/com.haruchanz64.level-design-kit/Editor/UI/LevelDesignKitStyles.uss";

        private ObjectField _paletteField;
        private TextField _searchField;
        private DropdownField _kindFilterField;
        private DropdownField _categoryFilterField;
        private Toggle _favoritesToggle;
        private VisualElement _gridContainer;
        private VisualElement _inspectorContainer;
        private Label _statusLabel;

        private string _searchQuery = string.Empty;
        private string _kindFilter = "All";
        private string _categoryFilter = "All";
        private bool _favoritesOnly;

        [MenuItem("Tools/Level Design Kit/Palette Workbench", false, 145)]
        public static void OpenWindow()
        {
            var window = GetWindow<LevelDesignPaletteWindow>("Level Design Kit");
            window.minSize = new Vector2(680f, 440f);
            window.Show();
        }

        private void OnEnable()
        {
            PlacementSessionState.instance.StateChanged += OnSessionStateChanged;
        }

        private void OnDisable()
        {
            PlacementSessionState.instance.StateChanged -= OnSessionStateChanged;
        }

        private void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            root.Clear();
            root.AddToClassList("ldk-root");

            StyleSheet sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath);
            if (sheet != null)
            {
                root.styleSheets.Add(sheet);
            }

            BuildToolbar(root);

            var mainSplit = new VisualElement();
            mainSplit.AddToClassList("ldk-main-split");
            root.Add(mainSplit);

            BuildLeftPane(mainSplit);
            BuildRightPane(mainSplit);

            _statusLabel = new Label("Ready. Drag prefabs, 3D models, sprites, or Tilemap tiles into the palette.");
            _statusLabel.AddToClassList("ldk-status");
            root.Add(_statusLabel);

            RefreshAll();
        }

        private void BuildToolbar(VisualElement root)
        {
            var toolbar = new VisualElement();
            toolbar.AddToClassList("ldk-toolbar");

            var title = new Label("Level Design Kit");
            title.AddToClassList("ldk-toolbar-title");
            toolbar.Add(title);

            _paletteField = new ObjectField
            {
                objectType = typeof(PlacementPaletteAsset),
                allowSceneObjects = false,
                value = PlacementSessionState.instance.ActivePalette
            };
            _paletteField.style.minWidth = 190;
            _paletteField.style.flexGrow = 1;
            _paletteField.RegisterValueChangedCallback(evt =>
            {
                PlacementSessionState.instance.SetActivePalette(evt.newValue as PlacementPaletteAsset);
            });
            toolbar.Add(_paletteField);

            var newPaletteBtn = new Button(CreateNewPalette) { text = "New Palette" };
            newPaletteBtn.style.marginLeft = 4;
            toolbar.Add(newPaletteBtn);

            var scanFolderBtn = new Button(ScanFolderIntoPalette) { text = "Scan Folder..." };
            scanFolderBtn.style.marginLeft = 4;
            toolbar.Add(scanFolderBtn);

            var activateBtn = new Button(() =>
            {
                ToolManager.SetActiveTool<LevelPlacementEditorTool>();
                SceneView.lastActiveSceneView?.Focus();
                SetStatus("Activated Level Design Placement tool in Scene View.");
            })
            {
                text = "Activate Scene Tool"
            };
            activateBtn.style.marginLeft = 6;
            toolbar.Add(activateBtn);

            root.Add(toolbar);
        }

        private void BuildLeftPane(VisualElement parent)
        {
            var left = new VisualElement();
            left.AddToClassList("ldk-left-pane");

            var filterRow = new VisualElement();
            filterRow.AddToClassList("ldk-filter-row");

            _searchField = new TextField { value = _searchQuery };
            _searchField.style.flexGrow = 1;
            _searchField.RegisterValueChangedCallback(evt =>
            {
                _searchQuery = evt.newValue ?? string.Empty;
                RefreshGrid();
            });
            filterRow.Add(_searchField);

            _kindFilterField = new DropdownField(
                new List<string> { "All", "Prefab3D", "Prefab2D", "Sprite2D", "Tile2D" },
                0);
            _kindFilterField.style.width = 95;
            _kindFilterField.style.marginLeft = 4;
            _kindFilterField.RegisterValueChangedCallback(evt =>
            {
                _kindFilter = evt.newValue;
                RefreshGrid();
            });
            filterRow.Add(_kindFilterField);

            _categoryFilterField = new DropdownField(new List<string> { "All" }, 0);
            _categoryFilterField.style.width = 105;
            _categoryFilterField.style.marginLeft = 4;
            _categoryFilterField.RegisterValueChangedCallback(evt =>
            {
                _categoryFilter = evt.newValue;
                RefreshGrid();
            });
            filterRow.Add(_categoryFilterField);

            _favoritesToggle = new Toggle("★") { value = _favoritesOnly, tooltip = "Favorites Only" };
            _favoritesToggle.style.marginLeft = 4;
            _favoritesToggle.RegisterValueChangedCallback(evt =>
            {
                _favoritesOnly = evt.newValue;
                RefreshGrid();
            });
            filterRow.Add(_favoritesToggle);

            left.Add(filterRow);

            var dropzone = new Label("Drop Prefabs, 3D Models, Sprites, or Tiles here to add to Palette");
            dropzone.AddToClassList("ldk-dropzone");
            dropzone.RegisterCallback<DragUpdatedEvent>(evt =>
            {
                if (DragAndDrop.objectReferences != null && DragAndDrop.objectReferences.Length > 0)
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                }
            });
            dropzone.RegisterCallback<DragPerformEvent>(evt =>
            {
                DragAndDrop.AcceptDrag();
                AddObjectsToPalette(DragAndDrop.objectReferences);
            });
            left.Add(dropzone);

            var scroll = new ScrollView { style = { flexGrow = 1 } };
            _gridContainer = new VisualElement();
            _gridContainer.AddToClassList("ldk-grid");
            scroll.Add(_gridContainer);
            left.Add(scroll);

            parent.Add(left);
        }

        private void BuildRightPane(VisualElement parent)
        {
            var right = new ScrollView();
            right.AddToClassList("ldk-right-pane");
            _inspectorContainer = right;
            parent.Add(right);
        }

        private void OnSessionStateChanged()
        {
            RefreshAll();
        }

        private void RefreshAll()
        {
            if (_paletteField != null)
            {
                _paletteField.SetValueWithoutNotify(PlacementSessionState.instance.ActivePalette);
            }

            RefreshCategoryChoices();
            RefreshGrid();
            RefreshInspector();
        }

        private void RefreshCategoryChoices()
        {
            if (_categoryFilterField == null)
            {
                return;
            }

            var choices = new List<string> { "All" };
            PlacementPaletteAsset palette = PlacementSessionState.instance.ActivePalette;
            if (palette != null)
            {
                choices.AddRange(palette.GetCategories());
            }

            _categoryFilterField.choices = choices;
            if (!choices.Contains(_categoryFilter))
            {
                _categoryFilter = "All";
            }

            _categoryFilterField.SetValueWithoutNotify(_categoryFilter);
        }

        private void RefreshGrid()
        {
            if (_gridContainer == null)
            {
                return;
            }

            _gridContainer.Clear();
            PlacementSessionState session = PlacementSessionState.instance;
            PlacementPaletteAsset palette = session.ActivePalette;

            if (palette == null)
            {
                _gridContainer.Add(new Label("No active PlacementPaletteAsset. Click 'New Palette' or assign one above."));
                return;
            }

            PaletteItemKind? kindFilter = null;
            if (Enum.TryParse(_kindFilter, out PaletteItemKind parsedKind))
            {
                kindFilter = parsedKind;
            }

            List<PaletteItem> items = palette.QueryItems(_searchQuery, kindFilter, _categoryFilter, _favoritesOnly);
            if (items.Count == 0)
            {
                _gridContainer.Add(new Label("No matching palette items."));
                return;
            }

            var selectedIds = new HashSet<string>(session.MultiSelectedItemIds);

            for (int i = 0; i < items.Count; i++)
            {
                PaletteItem item = items[i];
                var card = new VisualElement();
                card.AddToClassList("ldk-card");
                if (selectedIds.Contains(item.id))
                {
                    card.AddToClassList("ldk-card-selected");
                }

                Texture2D preview = AssetPreview.GetAssetPreview(item.asset) ?? AssetPreview.GetMiniThumbnail(item.asset);
                var thumb = new Image { image = preview, scaleMode = ScaleMode.ScaleToFit };
                thumb.AddToClassList("ldk-card-thumb");
                card.Add(thumb);

                var title = new Label(item.displayName);
                title.AddToClassList("ldk-card-title");
                card.Add(title);

                string star = item.isFavorite ? "★ " : string.Empty;
                var badge = new Label($"{star}{item.kind}");
                badge.AddToClassList("ldk-card-badge");
                card.Add(badge);

                card.RegisterCallback<MouseDownEvent>(evt =>
                {
                    if (evt.button == 0)
                    {
                        bool additive = evt.ctrlKey || evt.commandKey;
                        session.SelectItem(item, additive);
                    }
                });

                _gridContainer.Add(card);
            }
        }

        private void RefreshInspector()
        {
            if (_inspectorContainer == null)
            {
                return;
            }

            _inspectorContainer.Clear();
            PlacementSessionState session = PlacementSessionState.instance;
            PlacementSettings settings = session.Settings;

            AddSectionHeader(_inspectorContainer, "Placement Mode");

            var dimField = new EnumField("Dimension", settings.dimensionMode);
            dimField.RegisterValueChangedCallback(evt =>
            {
                settings.dimensionMode = (DimensionMode)evt.newValue;
                session.NotifyChanged();
            });
            _inspectorContainer.Add(dimField);

            var toolField = new EnumField("Tool Mode", settings.toolMode);
            toolField.RegisterValueChangedCallback(evt =>
            {
                settings.toolMode = (PlacementToolMode)evt.newValue;
                session.NotifyChanged();
            });
            _inspectorContainer.Add(toolField);

            AddSectionHeader(_inspectorContainer, "Snapping & Alignment");

            var gridToggle = new Toggle("Snap to Grid") { value = settings.snapToGrid };
            gridToggle.RegisterValueChangedCallback(evt =>
            {
                settings.snapToGrid = evt.newValue;
                session.NotifyChanged();
            });
            _inspectorContainer.Add(gridToggle);

            var gridSizeField = new Vector3Field("Grid Size") { value = settings.gridSize };
            gridSizeField.RegisterValueChangedCallback(evt =>
            {
                settings.gridSize = evt.newValue;
                session.NotifyChanged();
            });
            _inspectorContainer.Add(gridSizeField);

            if (settings.dimensionMode == DimensionMode.Mode3D)
            {
                var surfToggle = new Toggle("Snap to Surface") { value = settings.snapToSurface };
                surfToggle.RegisterValueChangedCallback(evt =>
                {
                    settings.snapToSurface = evt.newValue;
                    session.NotifyChanged();
                });
                _inspectorContainer.Add(surfToggle);

                var alignToggle = new Toggle("Align to Normal") { value = settings.alignToSurfaceNormal };
                alignToggle.RegisterValueChangedCallback(evt =>
                {
                    settings.alignToSurfaceNormal = evt.newValue;
                    session.NotifyChanged();
                });
                _inspectorContainer.Add(alignToggle);
            }
            else
            {
                var zPlaneField = new FloatField("2D Plane Z") { value = settings.plane2DZ };
                zPlaneField.RegisterValueChangedCallback(evt =>
                {
                    settings.plane2DZ = evt.newValue;
                    session.NotifyChanged();
                });
                _inspectorContainer.Add(zPlaneField);

                var sortToggle = new Toggle("Override Sorting Order") { value = settings.overrideSortingOrder };
                sortToggle.RegisterValueChangedCallback(evt =>
                {
                    settings.overrideSortingOrder = evt.newValue;
                    session.NotifyChanged();
                });
                _inspectorContainer.Add(sortToggle);

                var sortOrderField = new IntegerField("Sorting Order") { value = settings.sortingOrder };
                sortOrderField.RegisterValueChangedCallback(evt =>
                {
                    settings.sortingOrder = evt.newValue;
                    session.NotifyChanged();
                });
                _inspectorContainer.Add(sortOrderField);
            }

            AddSectionHeader(_inspectorContainer, "Brush & Variation");

            var radiusField = new FloatField("Brush Radius") { value = settings.brushRadius };
            radiusField.RegisterValueChangedCallback(evt =>
            {
                settings.brushRadius = evt.newValue;
                session.NotifyChanged();
            });
            _inspectorContainer.Add(radiusField);

            var spacingField = new FloatField("Min Spacing") { value = settings.minSpacing };
            spacingField.RegisterValueChangedCallback(evt =>
            {
                settings.minSpacing = evt.newValue;
                session.NotifyChanged();
            });
            _inspectorContainer.Add(spacingField);

            var randYawToggle = new Toggle("Random Yaw/Angle") { value = settings.randomYaw };
            randYawToggle.RegisterValueChangedCallback(evt =>
            {
                settings.randomYaw = evt.newValue;
                session.NotifyChanged();
            });
            _inspectorContainer.Add(randYawToggle);

            var randScaleToggle = new Toggle("Random Scale") { value = settings.randomScale };
            randScaleToggle.RegisterValueChangedCallback(evt =>
            {
                settings.randomScale = evt.newValue;
                session.NotifyChanged();
            });
            _inspectorContainer.Add(randScaleToggle);

            AddSectionHeader(_inspectorContainer, "Scene Targets");

            var parentField = new ObjectField("Parent Container")
            {
                objectType = typeof(Transform),
                allowSceneObjects = true,
                value = session.CustomParentContainer
            };
            parentField.RegisterValueChangedCallback(evt => session.SetCustomParentContainer(evt.newValue as Transform));
            _inspectorContainer.Add(parentField);

            var tilemapField = new ObjectField("Target Tilemap")
            {
                objectType = typeof(Tilemap),
                allowSceneObjects = true,
                value = session.TargetTilemap
            };
            tilemapField.RegisterValueChangedCallback(evt => session.SetTargetTilemap(evt.newValue as Tilemap));
            _inspectorContainer.Add(tilemapField);

            PaletteItem selected = session.SelectedItem;
            if (selected != null)
            {
                AddSectionHeader(_inspectorContainer, $"Item: {selected.displayName}");

                var catField = new TextField("Category") { value = selected.category };
                catField.RegisterValueChangedCallback(evt =>
                {
                    selected.category = evt.newValue;
                    EditorUtility.SetDirty(session.ActivePalette);
                    RefreshCategoryChoices();
                });
                _inspectorContainer.Add(catField);

                var favToggle = new Toggle("Favorite") { value = selected.isFavorite };
                favToggle.RegisterValueChangedCallback(evt =>
                {
                    selected.isFavorite = evt.newValue;
                    EditorUtility.SetDirty(session.ActivePalette);
                    RefreshGrid();
                });
                _inspectorContainer.Add(favToggle);

                var weightField = new FloatField("Scatter Weight") { value = selected.weight };
                weightField.RegisterValueChangedCallback(evt =>
                {
                    selected.weight = Mathf.Max(0.01f, evt.newValue);
                    EditorUtility.SetDirty(session.ActivePalette);
                });
                _inspectorContainer.Add(weightField);

                var removeBtn = new Button(() =>
                {
                    if (session.ActivePalette != null && session.ActivePalette.RemoveItem(selected.id))
                    {
                        session.SelectItem(null);
                    }
                })
                {
                    text = "Remove From Palette"
                };
                removeBtn.style.marginTop = 6;
                _inspectorContainer.Add(removeBtn);
            }
        }

        private static void AddSectionHeader(VisualElement parent, string text)
        {
            var header = new Label(text);
            header.AddToClassList("ldk-section-header");
            parent.Add(header);
        }

        private void CreateNewPalette()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "Create Placement Palette",
                "LevelPlacementPalette",
                "asset",
                "Choose a location for the new PlacementPaletteAsset.");

            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var palette = CreateInstance<PlacementPaletteAsset>();
            AssetDatabase.CreateAsset(palette, path);
            AssetDatabase.SaveAssets();
            PlacementSessionState.instance.SetActivePalette(palette);
            SetStatus($"Created palette at {path}");
        }

        private void ScanFolderIntoPalette()
        {
            PlacementPaletteAsset palette = PlacementSessionState.instance.ActivePalette;
            if (palette == null)
            {
                SetStatus("Assign or create a PlacementPaletteAsset first.");
                return;
            }

            string folder = EditorUtility.OpenFolderPanel("Scan Assets Folder", Application.dataPath, string.Empty);
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }

            string normalizedDataPath = Application.dataPath.Replace('\\', '/');
            string normalizedFolder = folder.Replace('\\', '/');
            if (!normalizedFolder.StartsWith(normalizedDataPath, StringComparison.OrdinalIgnoreCase))
            {
                SetStatus("Selected folder must be inside the project's Assets/ directory.");
                return;
            }

            string relativeFolder = "Assets" + normalizedFolder.Substring(normalizedDataPath.Length);
            string[] guids = AssetDatabase.FindAssets("t:Prefab t:Model t:Sprite t:TileBase", new[] { relativeFolder });

            int added = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                Object obj = AssetDatabase.LoadAssetAtPath<Object>(assetPath);
                if (obj != null && palette.AddAsset(obj) != null)
                {
                    added++;
                }
            }

            AssetDatabase.SaveAssets();
            PlacementSessionState.instance.NotifyChanged();
            SetStatus($"Scanned '{relativeFolder}': {added} item(s) processed.");
        }

        private void AddObjectsToPalette(Object[] objects)
        {
            PlacementPaletteAsset palette = PlacementSessionState.instance.ActivePalette;
            if (palette == null)
            {
                SetStatus("Assign or create a PlacementPaletteAsset before dropping assets.");
                return;
            }

            int added = 0;
            for (int i = 0; i < objects.Length; i++)
            {
                if (palette.AddAsset(objects[i]) != null)
                {
                    added++;
                }
            }

            if (added > 0)
            {
                AssetDatabase.SaveAssets();
                PlacementSessionState.instance.NotifyChanged();
            }

            SetStatus($"Added/updated {added} item(s) in palette.");
        }

        private void SetStatus(string message)
        {
            if (_statusLabel != null)
            {
                _statusLabel.text = message;
            }
        }
    }
}
