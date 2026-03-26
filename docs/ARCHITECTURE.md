# Architecture

## System Overview

```mermaid
graph TB
    subgraph WorldForge["WorldForge - Map Generator"]
        WF_UI[Generator UI] --> WF_ORCH[WorldGenerator Orchestrator]
        WF_ORCH --> WF_CONT[ContinentGenerator]
        WF_ORCH --> WF_HM[HeightmapGenerator]
        WF_ORCH --> WF_MT[MountainChainGenerator]
        WF_ORCH --> WF_BM[BiomeMapper]
        WF_ORCH --> WF_RV[RiverGenerator]
        WF_ORCH --> WF_CV[CivPlacer]
        WF_ORCH --> WF_TM[TileMapper]

        WF_CONT --> ALG_PS[PoissonDiskSampling]
        WF_CONT --> ALG_VR[VoronoiDiagram]
        WF_HM --> ALG_PN[PerlinNoise]
        WF_MT --> ALG_VR
        WF_RV --> ALG_FF[FlowField]
        WF_HM --> ALG_CA[CellularAutomata]
    end

    subgraph OceanBox["OceanBox - Naval Mod"]
        OB_MGR[OceanManager] --> OB_FISH[FishingSystem]
        OB_MGR --> OB_TRADE[TradeSystem]
        OB_MGR --> OB_PIRATE[PirateSystem]
        OB_MGR --> OB_BIOME[OceanBiomeSystem]
        OB_MGR --> OB_COMBAT[NavalCombatManager]

        OB_ENT[Entities] --> OB_CREA[SeaCreatures]
        OB_ENT --> OB_SHIP[Ships]

        OB_PWR[God Powers] --> OB_TSUN[Tsunami]
        OB_PWR --> OB_WHRL[Whirlpool]
        OB_PWR --> OB_KRAK[Summon Kraken]
    end

    subgraph Shared["Shared Library"]
        SH_MATH[MathUtils]
        SH_EXT[Extensions]
    end

    WF_TM -->|Writes tiles| WB[WorldBox Game API]
    OB_MGR -->|Reads/writes entities| WB
    OB_PWR -->|Registers powers| WB
    WorldForge --> Shared
    OceanBox --> Shared
```

## Generation Pipeline

The WorldForge map generator follows a staged pipeline where each stage builds on the previous:

### Stage 1: Continental Layout
- **PoissonDiskSampling** generates evenly-spaced continent centers
- **VoronoiDiagram** creates tectonic plate regions from those centers
- Noise distortion is applied to Voronoi boundaries for organic coastlines

### Stage 2: Heightmap
- **PerlinNoise** with fBm generates base terrain
- Voronoi distance field shapes continent elevation (center = high, edges = low)
- Additional detail noise adds coastline variation

### Stage 3: Mountains
- Voronoi cell boundaries = tectonic plate boundaries
- **MountainChainGenerator** elevates terrain along boundaries
- Volcanic peaks added at random boundary points

### Stage 4: Smoothing
- **CellularAutomata** smooths terrain for natural transitions
- Heightmap is renormalized to [0, 1]

### Stage 5: Biomes
- Temperature gradient: latitude-based with noise variation
- Moisture: Perlin noise + water proximity bonus (BFS flood)
- **Whittaker diagram** classification: temp × moisture → biome type

### Stage 6: Rivers
- **FlowField** computes steepest-descent flow direction
- Rivers traced from high-elevation sources to ocean
- Drainage basin merging where rivers meet
- Width scales with accumulated flow

### Stage 7: Civilizations (Optional)
- Tiles scored by biome fertility, coastal access, river proximity
- **PoissonDiskSampling** ensures minimum spacing
- Top-scored positions selected for kingdom placement

## OceanBox Entity System

### Sea Creature AI States
```
Idle ──→ Wandering ──→ Hunting ──→ Fleeing
  ↑          │              │
  └──────────┘              ↓
                       Migrating
```

### Ship State Machine
```
Docked ──→ Sailing ──→ Trading/Fishing
  ↑           │
  │           ↓
  └──── InCombat ──→ Fleeing ──→ Sinking
```

## Key Design Decisions

1. **Pure algorithms separate from game API**: All generation algorithms (Perlin, Voronoi, etc.) have zero dependency on WorldBox, making them testable and reusable.

2. **Configurable thresholds**: Height-to-tile mapping uses configurable thresholds rather than hardcoded values, allowing presets and user customization.

3. **Graceful degradation**: All Harmony patches use try-catch to prevent game crashes when WorldBox updates change internal APIs.

4. **Performance-first entity management**: Ships and creatures use pooled updates with configurable tick intervals rather than per-frame processing.
