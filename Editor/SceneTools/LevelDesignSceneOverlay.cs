using LevelDesignKit.Editor.Core;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEditor.Overlays;
using UnityEngine;
using UnityEngine.UIElements;

namespace LevelDesignKit.Editor.SceneTools
{
    /// <summary>
    /// Floating Scene View overlay providing quick access to 2D/3D mode, placement tool modes,
    /// grid/surface snapping toggles, and the active palette item.
    /// </summary>
    [Overlay(typeof(SceneView), "Level Design Kit", true)]
    public sealed class LevelDesignSceneOverlay : Overlay
    {
        private Label _activeItemLabel;
        private EnumField _dimensionField;
        private EnumField _toolModeField;
        private Toggle _gridSnapToggle;
        private Toggle _surfaceSnapToggle;
        private Button _activateToolButton;

        public override VisualElement CreatePanelContent()
        {
            PlacementSessionState session = PlacementSessionState.instance;
            PlacementSettings settings = session.Settings;

            var root = new VisualElement();
            root.style.width = 215;
            root.style.paddingLeft = 6;
            root.style.paddingRight = 6;
            root.style.paddingTop = 4;
            root.style.paddingBottom = 6;

            _activeItemLabel = new Label();
            _activeItemLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            _activeItemLabel.style.marginBottom = 4;
            _activeItemLabel.style.overflow = Overflow.Hidden;
            _activeItemLabel.style.textOverflow = TextOverflow.Ellipsis;
            root.Add(_activeItemLabel);

            _dimensionField = new EnumField("Mode", settings.dimensionMode);
            _dimensionField.RegisterValueChangedCallback(evt =>
            {
                settings.dimensionMode = (DimensionMode)evt.newValue;
                session.NotifyChanged();
            });
            root.Add(_dimensionField);

            _toolModeField = new EnumField("Tool", settings.toolMode);
            _toolModeField.RegisterValueChangedCallback(evt =>
            {
                settings.toolMode = (PlacementToolMode)evt.newValue;
                session.NotifyChanged();
            });
            root.Add(_toolModeField);

            _gridSnapToggle = new Toggle("Grid Snap") { value = settings.snapToGrid };
            _gridSnapToggle.RegisterValueChangedCallback(evt =>
            {
                settings.snapToGrid = evt.newValue;
                session.NotifyChanged();
            });
            root.Add(_gridSnapToggle);

            _surfaceSnapToggle = new Toggle("Surface Snap") { value = settings.snapToSurface };
            _surfaceSnapToggle.RegisterValueChangedCallback(evt =>
            {
                settings.snapToSurface = evt.newValue;
                session.NotifyChanged();
            });
            root.Add(_surfaceSnapToggle);

            var buttonRow = new VisualElement();
            buttonRow.style.flexDirection = FlexDirection.Row;
            buttonRow.style.marginTop = 6;

            _activateToolButton = new Button(() => ToolManager.SetActiveTool<LevelPlacementEditorTool>())
            {
                text = "Place Tool"
            };
            _activateToolButton.style.flexGrow = 1;
            buttonRow.Add(_activateToolButton);

            var workbenchBtn = new Button(() => EditorApplication.ExecuteMenuItem("Tools/Level Design Kit/Palette Workbench"))
            {
                text = "Palette"
            };
            workbenchBtn.style.flexGrow = 1;
            workbenchBtn.style.marginLeft = 4;
            buttonRow.Add(workbenchBtn);

            root.Add(buttonRow);

            session.StateChanged -= RefreshFromState;
            session.StateChanged += RefreshFromState;
            RefreshFromState();
            return root;
        }

        public override void OnWillBeDestroyed()
        {
            PlacementSessionState.instance.StateChanged -= RefreshFromState;
            base.OnWillBeDestroyed();
        }

        private void RefreshFromState()
        {
            if (_activeItemLabel == null)
            {
                return;
            }

            PlacementSessionState session = PlacementSessionState.instance;
            PlacementSettings settings = session.Settings;

            PaletteItem item = session.SelectedItem;
            _activeItemLabel.text = item != null ? $"Item: {item.displayName}" : "Item: (None Selected)";

            _dimensionField?.SetValueWithoutNotify(settings.dimensionMode);
            _toolModeField?.SetValueWithoutNotify(settings.toolMode);
            _gridSnapToggle?.SetValueWithoutNotify(settings.snapToGrid);
            _surfaceSnapToggle?.SetValueWithoutNotify(settings.snapToSurface);
        }
    }
}
