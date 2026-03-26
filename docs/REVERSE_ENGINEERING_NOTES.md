# Reverse Engineering Notes

This document tracks what we've learned about WorldBox's internal APIs via decompilation of `Assembly-CSharp.dll` using dnSpy.

> **Important**: WorldBox has no official modding API. All information here is derived from reverse engineering and may change with game updates.

## Key Classes to Investigate

| Class | Purpose | Status |
|-------|---------|--------|
| `MapGenerator` | Terrain generation | TODO |
| `WorldTile` | Tile data (biome, height, features) | TODO |
| `MapBox` | World management singleton | TODO |
| `ActorBase` / `Actor` | Entity system | TODO |
| `City` | City behavior and buildings | TODO |
| `Kingdom` | Civilization/faction management | TODO |
| `Race` | Race definitions | TODO |
| `AssetManager` | Sprite and data loading | TODO |
| `PowerLibrary` / `GodPower` | God power registration | TODO |
| `ActorTrait` / `ActorTraitLibrary` | Trait system | TODO |
| `BuildingAsset` | Building definitions | TODO |
| `TileType` / `TopTileType` | Tile type registry | TODO |
| `BiomeAsset` | Biome definitions | TODO |

## Findings

### MapBox (World Singleton)
- **Access**: `MapBox.instance`
- **Tiles list**: TODO — verify field name
- **World size**: TODO
- **Entity spawning**: TODO

### WorldTile
- **Biome access**: TODO
- **Height field**: TODO
- **Type comparison**: TODO (e.g., `tile.Type == TileLibrary.ocean`)

### Entity Spawning
- **Method**: TODO — verify `world.units.createNewUnit()` or similar
- **Parameters**: TODO

### God Power Registration
- **Method**: TODO — verify `AssetManager.powers.add()` or similar
- **GodPower fields**: TODO

## How to Decompile

1. Open dnSpy (64-bit)
2. File → Open → `C:\Program Files (x86)\Steam\steamapps\common\WorldBox\WorldBox_Data\Managed\Assembly-CSharp.dll`
3. Browse the class tree or use Edit → Search (Ctrl+Shift+K) to find classes
4. Right-click a method → Analyze to see callers/callees
