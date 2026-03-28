using System;

namespace OceanBox.Ecosystem
{
    /// <summary>
    /// Coarse spatial grid overlaid on the map for NPZD simulation.
    /// Each cell covers CellSize x CellSize tiles and stores ecosystem state.
    /// </summary>
    public class OceanGrid
    {
        public enum DepthBand
        {
            Shelf = 0,
            Pelagic = 1,
            Abyssal = 2
        }

        /// <summary>
        /// Per-cell ecosystem state variables.
        /// </summary>
        public struct Cell
        {
            public float Nutrients;       // N - dissolved nutrients
            public float Phytoplankton;   // P - microscopic plants
            public float Zooplankton;     // Z - microscopic animals
            public float Detritus;        // D - dead organic matter
            public float Oxygen;          // O2 - dissolved oxygen
            public float FishBiomass;     // F - fish population density
            public float PredatorBiomass; // R - higher trophic predators
            public float Temperature;     // Environmental temperature
            public float NutrientRunoff;  // External nutrient input rate
            public float PollutionLoad;   // External pollution from nearby cities
            public float MeanDepth;       // 0-1 normalized average depth
            public float Stratification;  // 0-1 vertical layering strength
            public float TrendNutrients;  // Short-term delta for tooltips
            public float TrendOxygen;     // Short-term delta for tooltips
            public float TrendFishBiomass;// Short-term delta for tooltips
            public int LastUpdatedTick;   // Game tick when this cell was last simulated
            public bool IsOcean;          // Whether this cell contains ocean
            public bool IsCoastal;        // Adjacent to land
            public bool IsDeadZone;       // O2 below threshold
            public bool HasBloom;         // Phytoplankton bloom active
            public bool IsUpwelling;      // Deep nutrient upwelling zone
            public bool HasStormInfluence;
            public bool HasTsunamiInfluence;
            public bool HasWhirlpoolInfluence;
            public DepthBand DepthClass;  // Shelf / pelagic / abyssal classification

            /// <summary>Computed cell ID from grid position (cx * gridWidth + cy).</summary>
            public int CellId(int gridWidth) => CellGridX * gridWidth + CellGridY;

            /// <summary>Grid X coordinate, set during initialization.</summary>
            public int CellGridX;
            /// <summary>Grid Y coordinate, set during initialization.</summary>
            public int CellGridY;

            /// <summary>Center world X coordinate of this cell.</summary>
            public float CenterWorldX(int cellSize) => (CellGridX + 0.5f) * cellSize;
            /// <summary>Center world Y coordinate of this cell.</summary>
            public float CenterWorldY(int cellSize) => (CellGridY + 0.5f) * cellSize;
        }

        public Cell[,] Cells { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public int CellSize { get; private set; }

        public OceanGrid(int cellSize)
        {
            CellSize = cellSize;
        }

        /// <summary>
        /// Initializes the grid from the current world map.
        /// Scans tiles in each cell to determine ocean coverage and coastal status.
        /// </summary>
        public void Initialize(int mapWidth, int mapHeight, Func<int, int, bool> isOcean,
                               Func<int, int, float> getDepth)
        {
            Width = (mapWidth + CellSize - 1) / CellSize;
            Height = (mapHeight + CellSize - 1) / CellSize;
            Cells = new Cell[Width, Height];

            for (int cx = 0; cx < Width; cx++)
            {
                for (int cy = 0; cy < Height; cy++)
                {
                    Cells[cx, cy] = BuildCellFromMap(cx, cy, mapWidth, mapHeight, isOcean, getDepth, default);
                }
            }
        }

        /// <summary>
        /// Converts tile coordinates to grid cell coordinates.
        /// </summary>
        public (int cx, int cy) TileToCell(int tileX, int tileY)
        {
            return (tileX / CellSize, tileY / CellSize);
        }

        /// <summary>
        /// Returns the cell at grid coordinates, or null if out of bounds.
        /// </summary>
        public Cell? GetCell(int cx, int cy)
        {
            if (cx < 0 || cx >= Width || cy < 0 || cy >= Height) return null;
            return Cells[cx, cy];
        }

        /// <summary>
        /// Returns the cell containing the given tile coordinates.
        /// </summary>
        public Cell? GetCellAtTile(int tileX, int tileY)
        {
            var (cx, cy) = TileToCell(tileX, tileY);
            return GetCell(cx, cy);
        }

        public void RefreshRegionAroundTile(int tileX, int tileY, int mapWidth, int mapHeight,
            Func<int, int, bool> isOcean, Func<int, int, float> getDepth)
        {
            var (cx, cy) = TileToCell(tileX, tileY);
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    RefreshCell(cx + dx, cy + dy, mapWidth, mapHeight, isOcean, getDepth);
                }
            }
        }

        private void RefreshCell(int cx, int cy, int mapWidth, int mapHeight,
            Func<int, int, bool> isOcean, Func<int, int, float> getDepth)
        {
            if (cx < 0 || cx >= Width || cy < 0 || cy >= Height)
                return;

            var previous = Cells[cx, cy];
            Cells[cx, cy] = BuildCellFromMap(cx, cy, mapWidth, mapHeight, isOcean, getDepth, previous);
        }

        private Cell BuildCellFromMap(int cx, int cy, int mapWidth, int mapHeight,
            Func<int, int, bool> isOcean, Func<int, int, float> getDepth, Cell previous)
        {
            int oceanTiles = 0;
            int landNeighbor = 0;
            float totalDepth = 0f;
            int total = 0;

            for (int dx = 0; dx < CellSize; dx++)
            {
                for (int dy = 0; dy < CellSize; dy++)
                {
                    int tx = cx * CellSize + dx;
                    int ty = cy * CellSize + dy;
                    if (tx >= mapWidth || ty >= mapHeight)
                        continue;

                    total++;
                    if (isOcean(tx, ty))
                    {
                        oceanTiles++;
                        totalDepth += getDepth(tx, ty);
                    }
                    else
                    {
                        landNeighbor++;
                    }
                }
            }

            bool cellIsOcean = total > 0 && oceanTiles > total / 2;
            bool cellIsCoastal = cellIsOcean && landNeighbor > 0;
            float avgDepth = oceanTiles > 0 ? totalDepth / oceanTiles : 0f;
            DepthBand depthClass = ClassifyDepth(avgDepth);
            float temperature = EstimateTemperature(cy);
            float stratification = EstimateStratification(avgDepth, temperature, cellIsCoastal);

            // Detect upwelling: where deep water meets shelf (depth boundary zones)
            bool isUpwelling = cellIsOcean && depthClass == DepthBand.Shelf && avgDepth > 0.25f;

            if (!cellIsOcean)
            {
                return new Cell
                {
                    Temperature = temperature,
                    MeanDepth = avgDepth,
                    Stratification = stratification,
                    DepthClass = depthClass,
                    CellGridX = cx,
                    CellGridY = cy
                };
            }

            if (previous.IsOcean)
            {
                previous.IsCoastal = cellIsCoastal;
                previous.MeanDepth = avgDepth;
                previous.DepthClass = depthClass;
                previous.Temperature = temperature;
                previous.Stratification = Clamp01(previous.Stratification * 0.7f + stratification * 0.3f);
                if (cellIsCoastal)
                    previous.NutrientRunoff = Math.Max(previous.NutrientRunoff, 0.02f);
                return previous;
            }

            float initN = cellIsCoastal ? 3.0f : 1.0f;
            float initP = 1.0f;
            float initZ = 0.5f;
            float initD = 0.1f;
            float initO2 = 7.0f;
            float initF = cellIsCoastal ? 2.0f : depthClass == DepthBand.Abyssal ? 0.3f : 0.7f;
            float initR = depthClass == DepthBand.Abyssal ? 0.6f : cellIsCoastal ? 0.15f : 0.35f;

            return new Cell
            {
                Nutrients = initN,
                Phytoplankton = initP,
                Zooplankton = initZ,
                Detritus = initD,
                Oxygen = initO2,
                FishBiomass = initF,
                PredatorBiomass = initR,
                Temperature = temperature,
                NutrientRunoff = cellIsCoastal ? 0.02f : 0f,
                PollutionLoad = 0f,
                MeanDepth = avgDepth,
                Stratification = stratification,
                TrendNutrients = 0f,
                TrendOxygen = 0f,
                TrendFishBiomass = 0f,
                LastUpdatedTick = 0,
                IsOcean = true,
                IsCoastal = cellIsCoastal,
                IsDeadZone = false,
                HasBloom = false,
                IsUpwelling = isUpwelling,
                HasStormInfluence = false,
                HasTsunamiInfluence = false,
                HasWhirlpoolInfluence = false,
                DepthClass = depthClass,
                CellGridX = cx,
                CellGridY = cy
            };
        }

        private float EstimateTemperature(int cellY)
        {
            float latFraction = Height <= 0 ? 0f : Math.Abs((float)cellY / Height - 0.5f) * 2f;
            return 25f - latFraction * 15f;
        }

        private static float EstimateStratification(float avgDepth, float temperature, bool isCoastal)
        {
            return Clamp01(0.15f + avgDepth * 0.55f + (temperature - 10f) / 40f - (isCoastal ? 0.2f : 0f));
        }

        private static DepthBand ClassifyDepth(float normalizedDepth)
        {
            if (normalizedDepth >= 0.66f) return DepthBand.Abyssal;
            if (normalizedDepth >= 0.33f) return DepthBand.Pelagic;
            return DepthBand.Shelf;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
