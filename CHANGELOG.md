# Changelog

## [1.0.0] - 2026-12-07
### Added
- `PlacementPaletteAsset` ScriptableObject for organizing 3D prefabs/models, 2D prefabs, 2D sprites, and Tilemap `TileBase` assets with categories, tags, favorites, and per-item placement overrides.
- `GridAndSurfaceSnapper` and `BrushStrokeEngine` for 3D raycast surface snapping, normal alignment, grid snapping, 2D Z-plane snapping, Poisson-style scatter, line/path placement, and rectangular grid fill.
- `ObjectPlacementExecutor` and `TilemapPlacementBridge` with full `Undo` support, prefab link preservation, and automatic `SpriteRenderer` / `Grid` + `Tilemap` creation.
- `LevelPlacementEditorTool` (`EditorTool`) and `LevelDesignSceneOverlay` (`Overlay`) for direct Scene View placement, live wireframe/handle previews, and keyboard/scroll shortcuts.
- UI Toolkit `LevelDesignPaletteWindow` workbench with folder scanning, drag-and-drop asset ingestion, thumbnail previews, search/category/kind filtering, and `QuickStartGuideWindow`.
- `Samples~/SampleScene` programmatic demo generator (`Tools/Level Design Kit/Generate Sample Scene & Palette`) and NUnit EditMode tests.
