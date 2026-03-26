# Reverse Engineering Notes

Decompiled from `Assembly-CSharp.dll` (WorldBox build 719) using `ilspycmd 9.1.0`.
Assembly is **NOT obfuscated** — 2441 source files with clear class names.

> **Important**: WorldBox has no official modding API. All info here is from decompilation and may change with updates.

---

## Key Classes — Fully Documented

### MapBox (World Singleton)

The central game manager. `MonoBehaviour` on the root GameObject.

```csharp
public class MapBox : MonoBehaviour
{
    public static MapBox instance;          // Global singleton
    public static int width;                // Map width in tiles
    public static int height;              // Map height in tiles
    public static int current_world_seed_id;

    internal WorldTile[,] tiles_map;       // 2D tile grid
    internal WorldTile[] tiles_list;       // Flat tile array

    // Sub-managers (all public)
    public CityManager cities;
    public KingdomManager kingdoms;
    public ActorManager units;
    public BuildingManager buildings;
    public WarManager wars;
    public AllianceManager alliances;
    public ArmyManager armies;
    public ItemManager items;
    public DiplomacyManager diplomacy;
    public ProjectileManager projectiles;
    public TileManager tile_manager;
    internal WorldTilemap tilemap;
    internal IslandsCalculator islands_calculator;
    internal ZoneCalculator zone_calculator;

    // Key methods
    public WorldTile GetTile(int pX, int pY);      // bounds-checked, returns null if OOB
    public WorldTile GetTileSimple(int pX, int pY); // no bounds check
    public void setMapSize(int pWidth, int pHeight);
    public void generateNewMap();                    // uses SmoothLoader pipeline
    public void finishMakingWorld();
}
```

**Access pattern**: `World.world` is a static shortcut to `MapBox.instance`.
```csharp
public static class World
{
    public static MapBox world => MapBox.instance;
}
```

**Map sizes**: Width/height are multiples of 64 (`Config.ZONE_AMOUNT_X * 64`).

---

### WorldTile

Represents a single map tile. Not a MonoBehaviour — pure data.

```csharp
public class WorldTile : IEquatable<WorldTile>, IDisposable
{
    public readonly int x;
    public readonly int y;
    public readonly Vector2Int pos;
    public readonly Vector3 posV3;

    public TileType main_type;         // Base tile type (ground, ocean, etc.)
    public TopTileType top_type;       // Overlay type (biome, road, etc.)
    public WorldTileData data;         // Serialized data (height, type string)

    public int Height { get; set; }    // 0-255, stored in data.height
    public TileTypeBase Type { get; }  // Current effective type (top_type ?? main_type logic)
    public bool is_liquid => Type.liquid;

    // Neighbours
    public WorldTile tile_up, tile_down, tile_left, tile_right;
    public WorldTile[] neighbours;     // Cardinal (4)
    public WorldTile[] neighboursAll;  // All 8 directions

    // Spatial
    public MapRegion region;
    public TileZone zone;
    public MapChunk chunk;
    public Building building;          // Building on this tile (nullable)
    public City zone_city => zone.city;

    // Key methods
    internal bool IsOceanAround();             // Any cardinal neighbour is ocean
    internal bool isGoodForBoat();             // Type.layer_type == TileLayerType.Ocean
    public bool isSameIsland(WorldTile pTile); // Same connected water/land body
    public bool hasUnits();
    public int countUnits();
    public void doUnits(Action<Actor> pAction); // Iterate actors on tile
    public void addUnit(Actor pActor);
    public bool canBuildOn(BuildingAsset pNewTemplate);
    public bool hasBuilding();
}
```

---

### WorldTileData

Serialized per-tile data:
```csharp
public class WorldTileData
{
    public string type;          // Tile type ID string
    public int height;           // 0-255
    public ConwayType conwayType;
    public bool frozen;
    public readonly int tile_id;
}
```

---

### TileTypeBase / TileType

Tile type definitions. `TileType` extends `TileTypeBase` with no additional members.

```csharp
public class TileTypeBase : Asset
{
    // Identity
    public int index_id;
    public string biome_id;
    public BiomeAsset biome_asset;
    public TileRank rank_type;          // Nothing, Low, High

    // Classification booleans
    public bool ocean;
    public bool ground;
    public bool liquid;
    public bool road;
    public bool life;
    public bool grass, sand, rocks, mountains, summit, soil;
    public bool creep, wasteland, grey_goo;

    // Layer
    public TileLayerType layer_type;    // Ground, Ocean, etc.

    // Terrain modification
    public TileType increase_to;        // What this becomes when raised
    public TileType decrease_to;        // What this becomes when lowered
    public string freeze_to_id;

    // Movement
    public float walk_multiplier;       // Speed modifier (1.0 = normal)

    // Ocean-specific
    public bool can_be_filled_with_ocean;
    public bool explodable_by_ocean;

    // Rendering
    public TileSprites sprites;
    public int render_z;

    // Tile tracking
    public HashSetWorldTile hashset;    // All tiles of this type
}
```

**TileLayerType enum**: `Ground`, `Ocean` (confirmed from `isGoodForBoat()` checks).

---

### BiomeAsset

Biome definitions with vegetation, spawning, and spread rules:
```csharp
public class BiomeAsset : Asset
{
    public string tile_low;               // Low-rank tile ID for this biome
    public string tile_high;              // High-rank tile ID

    public bool cold_biome, dark_biome, special_biome;
    public bool spread_biome;
    public int grow_strength;

    // Vegetation pools
    public List<string> pot_trees_spawn;
    public List<string> pot_plants_spawn;
    public List<string> pot_bushes_spawn;
    public List<string> pot_minerals_spawn;

    // Unit spawning
    public List<string> pot_units_spawn;
    public List<string> pot_sapient_units_spawn;

    // Trait injection
    public List<string> spawn_trait_actor;
    public List<string> spawn_trait_subspecies;
    public List<string> spawn_trait_culture;

    // Helper methods
    public void addTree(string pID, int pRateAmount = 1);
    public void addUnit(string pID, int pRateAmount = 1);
    public void addSapientUnit(string pID, int pRateAmount = 1);
    public TopTileType getTile(WorldTile pTile);
}
```

---

### Actor

The main entity class (units, creatures, boats — all are Actors).

```csharp
public class Actor : BaseSimObject, ILoadable<ActorData>, ITraitsOwner<ActorTrait>
{
    internal ActorData data;
    internal ProfessionAsset profession_asset;
    public readonly HashSet<ActorTrait> traits;

    // State
    internal Building inside_building;
    internal bool is_inside_building;
    internal Boat inside_boat;
    internal bool is_inside_boat;
    internal BaseSimObject attackedBy;
    public Actor lover;

    // AI targets
    internal WorldTile beh_tile_target;
    internal Building beh_building_target;
    internal BaseSimObject beh_actor_target;

    // Position (inherited from BaseSimObject)
    // public WorldTile current_tile;
    // public Vector2 current_position;
    // public Kingdom kingdom;
}
```

**BaseSimObject** base class:
```csharp
public class BaseSimObject : NanoObject
{
    public WorldTile current_tile;
    public Vector2 current_position;
    public Vector3 current_scale;
    public Kingdom kingdom;
    internal readonly BaseStats stats;
}
```

---

### ActorAsset

Defines unit types (humans, animals, boats, monsters):
```csharp
public class ActorAsset : BaseUnlockableAsset
{
    // Boat properties
    public bool is_boat;
    public bool is_boat_transport;
    public string boat_type;           // e.g., "fishing", "transport"
    public bool draw_boat_mark;
    public bool force_ocean_creature;
    public bool damaged_by_ocean;

    // Stats
    public int aggression;
    public ActorSize actor_size;
    public string default_attack;

    // AI
    public bool has_ai_system;
    public bool split_ai_update;

    // Costs
    public Dictionary<string, int> cost;  // Resources needed to build

    // Key: boat_texture_id property returns the asset id
}
```

---

### ActorManager (Unit Spawning)

```csharp
public class ActorManager : SimSystemManager<Actor, ActorData>
{
    // Primary creation method
    public Actor createNewUnit(
        string pStatsID,           // ActorAsset ID
        WorldTile pTile,           // Spawn tile
        bool pMiracleSpawn = false,
        float pSpawnHeight = 0f,
        Subspecies pSubspecies = null,
        ...
    );

    // Player-triggered spawn (with sound/effects)
    public Actor spawnNewUnit(string pActorAssetID, WorldTile pTile, ...);
    public Actor spawnNewUnitByPlayer(string pStatsID, WorldTile pTile, ...);
}
```

**Usage**: `World.world.units.createNewUnit("unit_whale", tile);`

---

### Boat

A component attached to boat-type Actors (not a standalone class):
```csharp
public class Boat : ActorSimpleComponent
{
    internal TaxiRequest taxi_request;
    public WorldTile taxi_target;
    internal int last_movement_angle;

    public bool isNearDock();
    public void calculateMovementAngle();
    internal void unloadPassengers(WorldTile pTile, bool pRandomForce = false);
    internal bool hasPassengers();
    internal void addPassenger(Actor pActor);
    internal void removePassenger(Actor pActor);
    public bool isHomeDockFull();
}
```

**Key insight**: Boats ARE Actors with `asset.is_boat == true`. They have a `Boat` component and belong to cities via the Docks system.

---

### Docks (Building Component)

Buildings with docks spawn and manage boats:
```csharp
public class Docks : BaseBuildingComponent
{
    public ListPool<WorldTile> tiles_ocean;   // Adjacent ocean tiles

    public Actor buildBoatFromHere(City pCity);
    public void addBoatToDock(Actor pBoat);
    public bool hasOceanTiles();
    public bool isDockGood();
    public bool isFull(string pType);         // Max 1 boat per type
    public WorldTile getOceanTileInSameOcean(WorldTile pTile);
    public TileIsland getIsland();
}
```

**Boat building flow**: `Docks.buildBoatFromHere()` → checks cost, gets random ocean tile → `World.world.units.createNewUnit()` → `addBoatToDock()`.

---

### City

```csharp
public class City : MetaObject<CityData>
{
    internal Kingdom kingdom;
    public Culture culture;
    public Actor leader;
    public Army army;

    public readonly List<Building> buildings;
    internal readonly List<WorldTile> road_tiles_to_build;
    internal readonly List<TileZone> zones;
    internal readonly HashSet<City> neighbours_cities;
    internal readonly HashSet<Kingdom> neighbours_kingdoms;

    internal float timer_build_boat;       // Boat production cooldown
    internal WorldTile _city_tile;
    internal Vector2 city_center;

    // Resource access via _total_resource_slots dict
    private readonly List<Actor> _boats;   // Boats owned by this city
}
```

---

### Kingdom

```csharp
public class Kingdom : MetaObjectWithTraits<KingdomData, KingdomTrait>
{
    public KingdomAsset asset;
    public bool wild;
    public Actor king;
    public City capital;
    public readonly List<City> cities;
    public readonly List<Building> buildings;
    public int power;
    public AiSystemKingdom ai;
    private bool _has_boats;
}
```

---

### GodPower (Power Registration)

```csharp
public class GodPower : Asset
{
    public string name;
    public bool requires_premium;
    public PowerRank rank;             // Rank0_free, Rank1_common, etc.
    public string path_icon;           // Sprite path

    public bool hold_action;           // Continuous while holding
    public float click_interval;
    public bool show_tool_sizes;

    public string tile_type;           // For terraform powers
    public string top_tile_type;
    public string drop_id;             // For drop powers
    public bool terraform;

    public string sound_drawing;
    public string sound_event;

    // Action delegates (set programmatically)
    // click_action, click_special_action, etc.
}
```

**PowerLibrary** extends `AssetLibrary<GodPower>`:
- Uses `clone(id, template)` to create powers from templates
- Templates: `$template_drops$`, `$template_spawn_actor$`, `$template_terraform_tiles$`, etc.
- Access: `AssetManager.powers` (type `PowerLibrary`)

**PowerTabAsset** for custom UI tabs:
```csharp
public class PowerTabAsset
{
    public string id;
    public MetaType meta_type;
    public bool tab_type_main;
    // Delegates for behavior
}
```

---

### MapGenerator

Static class using `SmoothLoader` pipeline (async step-by-step):
```csharp
public static class MapGenerator
{
    public static MapGenTemplate template;

    public static void prepare();                // Main entry — queues all steps
    // Internal pipeline:
    //   1. schedulePerlinNoiseMap()
    //   2. scheduleUpdateTileTypes()
    //   3. scheduleRandomShapes()
    //   4. generateBiomes()
    //   5. addMountainEdges()
    //   6. freezeMountainTops()
    //   7. spawnVegetation()
    //   8. spawnResources()
}
```

**SmoothLoader**: Queued task runner that prevents frame drops.
```csharp
public static class SmoothLoader
{
    public static void prepare();
    public static void add(MapLoaderAction pAction, string pId, bool pSkipFrame = false, ...);
    public static bool isLoading();
}
```

**Map generation hook point**: `MapGenerator.prepare()` is called inside `MapBox.generateNewMap()`. Harmony Postfix on `MapBox.generateNewMap` or adding steps via `SmoothLoader.add()` after `MapGenerator.prepare()`.

---

### MapAction (Terrain Modification)

```csharp
public static class MapAction
{
    public static void setOcean(WorldTile pTile);
    public static void terraformMain(WorldTile pTile, TileType pType, ...);
    public static void terraformTop(WorldTile pTile, TopTileType pTopType, ...);
    public static void terraformTile(WorldTile pTile, TileType pNewTypeMain, TopTileType pTopType, TerraformOptions pOptions, ...);
    public static void decreaseTile(WorldTile pTile, bool pDamage, ...);
    public static void increaseTile(WorldTile pTile, bool pDamage, ...);
}
```

---

### WorldBehaviourOcean

Simple ocean spread/fill system. Runs each tick:
```csharp
public static class WorldBehaviourOcean
{
    public static HashSetWorldTile tiles;   // All ocean tiles to process
    public static void updateOcean();       // Spreads ocean to fillable tiles
    public static void clear();
}
```

---

## Key Patterns for Modding

### Entity Spawning
```csharp
WorldTile tile = World.world.GetTile(x, y);
Actor unit = World.world.units.createNewUnit("unit_id", tile);
```

### Checking Tile Properties
```csharp
tile.Type.ocean          // Is ocean?
tile.Type.ground         // Is ground?
tile.Type.mountains      // Is mountain?
tile.isGoodForBoat()     // == Type.layer_type == TileLayerType.Ocean
tile.IsOceanAround()     // Any cardinal neighbour is ocean
tile.Height              // 0-255 integer height
```

### Terrain Modification
```csharp
MapAction.setOcean(tile);                        // Convert to ocean
MapAction.terraformMain(tile, tileType);         // Set main tile type
MapAction.terraformTop(tile, topTileType);       // Set biome overlay
```

### Registering God Powers
Powers are added in `PowerLibrary.init()`. To add custom:
1. Clone from a template: `AssetManager.powers.clone("my_power_id", "$template_spawn_actor$")`
2. Configure the `GodPower` fields
3. Register a `PowerTabAsset` if you need a custom tab

### Accessing Cities and Kingdoms
```csharp
World.world.cities      // CityManager — has list of all cities
World.world.kingdoms    // KingdomManager — has list of all kingdoms
city.kingdom            // Kingdom this city belongs to
city.buildings          // List<Building> in this city
kingdom.cities          // List<City> in this kingdom
```

### Hooking Into World Update
The main update loop calls `updateWorldBehaviours(pElapsed)`. Use Harmony Postfix on this or `MapBox.Update` to run per-tick logic.

### Boat System Flow
1. City builds dock building → `Docks` component created
2. `CityBehProduceBoat` triggers `Docks.buildBoatFromHere(city)`
3. Creates Actor with `is_boat = true`, assigns to dock
4. Boat Actor has `Boat` component managing passengers and taxi logic
5. Boats use the game's pathfinding on ocean tiles (`isGoodForBoat()`)

---

## Assets to Register for OceanBox

| Asset Type | Registry | Example |
|-----------|----------|---------|
| Actor (creature/ship) | `AssetManager.actor_library` | Sea creatures, custom boats |
| GodPower | `AssetManager.powers` | Tsunami, Whirlpool, Kraken |
| PowerTab | `AssetManager.power_tabs` | Ocean powers tab |
| Building | `AssetManager.buildings_library` | Fishing docks |
| Tile type | `AssetManager.tiles` | Custom ocean subtypes |
| Biome | `AssetManager.biomes_library` | Coral reef biome |

---

## Decompilation Reference

Full decompiled source: `ilspycmd -p -o <output_dir> Assembly-CSharp.dll`

Total: **2441 .cs files**, clear naming, no obfuscation.

Key file sizes: MapBox (2591 lines), Actor (9702 lines), City (3192 lines), Kingdom (1540 lines), MapGenerator (978 lines), PowerLibrary (3398 lines), WorldTile (1047 lines).
