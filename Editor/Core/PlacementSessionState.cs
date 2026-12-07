using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LevelDesignKit.Editor.Core
{
    /// <summary>
    /// Shared Editor session state synchronizing the Palette Workbench, Scene View Overlay, and EditorTool.
    /// </summary>
    public sealed class PlacementSessionState : ScriptableSingleton<PlacementSessionState>
    {
        [SerializeField] private PlacementPaletteAsset activePalette;
        [SerializeField] private string selectedItemId;
        [SerializeField] private List<string> multiSelectedItemIds = new List<string>();
        [SerializeField] private PlacementSettings settings = new PlacementSettings();
        [SerializeField] private Transform customParentContainer;
        [SerializeField] private Tilemap targetTilemap;

        /// <summary>
        /// Raised whenever palette selection, tool mode, or placement settings change.
        /// </summary>
        public event Action StateChanged;

        public PlacementPaletteAsset ActivePalette => activePalette;
        public PlacementSettings Settings => settings ?? (settings = new PlacementSettings());
        public Transform CustomParentContainer => customParentContainer;
        public Tilemap TargetTilemap => targetTilemap;
        public IReadOnlyList<string> MultiSelectedItemIds => multiSelectedItemIds;

        public PaletteItem SelectedItem =>
            activePalette != null ? activePalette.FindById(selectedItemId) : null;

        public void SetActivePalette(PlacementPaletteAsset palette)
        {
            if (activePalette == palette)
            {
                return;
            }

            activePalette = palette;
            if (activePalette != null && SelectedItem == null && activePalette.Items.Count > 0)
            {
                selectedItemId = activePalette.Items[0]?.id;
                multiSelectedItemIds.Clear();
                if (!string.IsNullOrEmpty(selectedItemId))
                {
                    multiSelectedItemIds.Add(selectedItemId);
                }
            }

            NotifyChanged();
        }

        public void SelectItem(PaletteItem item, bool additive = false)
        {
            if (item == null)
            {
                selectedItemId = null;
                multiSelectedItemIds.Clear();
                NotifyChanged();
                return;
            }

            selectedItemId = item.id;
            if (!additive)
            {
                multiSelectedItemIds.Clear();
                multiSelectedItemIds.Add(item.id);
            }
            else if (!multiSelectedItemIds.Contains(item.id))
            {
                multiSelectedItemIds.Add(item.id);
            }

            // Auto-switch to TilemapPaint when a Tile2D is selected in Stamp mode.
            if (item.kind == PaletteItemKind.Tile2D &&
                Settings.toolMode != PlacementToolMode.TilemapPaint &&
                Settings.toolMode != PlacementToolMode.Eraser)
            {
                Settings.dimensionMode = DimensionMode.Mode2D;
                Settings.toolMode = PlacementToolMode.TilemapPaint;
            }
            else if (item.kind == PaletteItemKind.Sprite2D || item.kind == PaletteItemKind.Prefab2D)
            {
                Settings.dimensionMode = DimensionMode.Mode2D;
            }

            NotifyChanged();
        }

        public List<PaletteItem> GetSelectedItems()
        {
            var result = new List<PaletteItem>();
            if (activePalette == null)
            {
                return result;
            }

            for (int i = 0; i < multiSelectedItemIds.Count; i++)
            {
                PaletteItem found = activePalette.FindById(multiSelectedItemIds[i]);
                if (found != null && found.IsValid)
                {
                    result.Add(found);
                }
            }

            if (result.Count == 0 && SelectedItem != null && SelectedItem.IsValid)
            {
                result.Add(SelectedItem);
            }

            return result;
        }

        public void SetCustomParentContainer(Transform parent)
        {
            customParentContainer = parent;
            NotifyChanged();
        }

        public void SetTargetTilemap(Tilemap tilemap)
        {
            targetTilemap = tilemap;
            NotifyChanged();
        }

        public void NotifyChanged()
        {
            Settings.Validate();
            StateChanged?.Invoke();
        }
    }
}
