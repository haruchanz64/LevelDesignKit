# LevelDesignKit

Editor-only 2D & 3D level design placement suite for Unity 6 (`6000.0+`).

**Repository:** https://github.com/haruchanz64/LevelDesignKit

## Features
- **Asset & Prefab Palette Workbench** (`Tools > Level Design Kit > Palette Workbench`): Browse, search, favorite, categorize, and drag-and-drop 3D models/prefabs, 2D prefabs, 2D sprites, and Tilemap `TileBase` assets with live `AssetPreview` thumbnails and one-click folder scanning.
- **Scene View Overlay & EditorTool**: Dockable **Level Design Kit** Scene View overlay + `Level Design Placement` tool with live wireframe/disc/line/cell previews and `Ctrl+Scroll` rotation / `Shift+Scroll` radius shortcuts.
- **3D Placement**: Physics raycast surface snapping, surface normal alignment, grid snapping, and randomized yaw/scale.
- **2D Placement**: Z-plane snapping, sorting layer/order overrides, automatic `SpriteRenderer` instantiation for bare sprites, and direct `Tilemap` painting/rect-fill/flood-fill/erasing.
- **Multi-Object Brushes**: `Stamp`, `BrushScatter`, `LinePath`, `RectFill`, `TilemapPaint`, and `Eraser` — all backed by Unity `Undo`.
- **Zero Runtime Overhead**: Entirely Editor-only (`LevelDesignKit.Editor`).

## Quick Start
1. Open **Tools > Level Design Kit > Generate Sample Scene & Palette** (after importing the `Sample Scene` sample, or directly from the package) or open **Tools > Level Design Kit > Palette Workbench**.
2. Create or assign a `PlacementPaletteAsset`, drag prefabs/models/sprites/tiles into the dropzone, or click **Scan Folder...**.
3. Click **Activate Scene Tool** (or select **Level Design Placement** in the Scene View toolbar) and start placing!

## Shortcuts (When Tool Active)
- **Left Click / Drag**: Place, paint, or drag Line/Rect stroke.
- **Right Click** (in Tilemap Paint) or **Eraser Mode**: Erase objects or tiles.
- **`Ctrl + Scroll`**: Rotate preview yaw (3D) or 90° Z-step (2D).
- **`Shift + Scroll`**: Adjust brush / eraser radius.
