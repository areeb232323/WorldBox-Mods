using System;
using WorldBoxMods.Shared.CrossMod;
using WorldForge.Algorithms;
using WorldForge.Config;
using WorldForge.History;
using WorldForge.Utils;

namespace WorldForge.Core
{
    /// <summary>
    /// Main orchestrator that chains all generation stages into a complete world.
    /// Pipeline: continents → heightmap → mountains → biomes → rivers → civilizations.
    /// </summary>
    public class WorldGenerator
    {
        /// <summary>
        /// When true, the next map generation will use WorldForge instead of vanilla.
        /// Set by the UI when the user clicks "Generate" in the WorldForge window.
        /// </summary>
        public static bool IsWorldForgeActive { get; set; }

        /// <summary>
        /// The last generated world data, ready to be applied to the game map.
        /// </summary>
        public static WorldData LastGeneratedWorld { get; set; }

        /// <summary>
        /// Applies the last generated WorldForge world data to the actual game tiles.
        /// Called from the Harmony postfix on MapGenerator.prepare().
        /// </summary>
        public static void ApplyToWorld()
        {
            if (LastGeneratedWorld == null) return;

            var data = LastGeneratedWorld;
            int width = MapBox.width;
            int height = MapBox.height;

            for (int x = 0; x < width && x < data.Config.Width; x++)
            {
                for (int y = 0; y < height && y < data.Config.Height; y++)
                {
                    var tile = World.world.GetTile(x, y);
                    if (tile == null) continue;

                    float h = data.Heightmap[x, y];
                    tile.Height = (int)(h * 255);

                    // Set main tile type and biome overlay
                    if (data.Biomes != null)
                    {
                        bool hasRiver = data.Rivers?.RiverWidth != null
                                        && x < data.Rivers.RiverWidth.GetLength(0)
                                        && y < data.Rivers.RiverWidth.GetLength(1)
                                        && data.Rivers.RiverWidth[x, y] > 0;
                        TileMapper.ApplyBiomeToTile(tile, data.Biomes[x, y], hasRiver);
                    }
                    else
                    {
                        tile.setTileType(TileMapper.HeightToTileType(h, data.Config));
                        TileMapper.ApplyTopTile(tile, null);
                    }
                }
            }

            // Force visual refresh so the new tiles render immediately
            try
            {
                World.world.redrawTiles();
            }
            catch (System.Exception ex)
            {
                UnityEngine.Debug.LogWarning($"[WorldForge] redrawTiles failed: {ex.Message}");
            }

            PublishCrossModData(data, includeHistory: true);

            IsWorldForgeActive = false;
            LastGeneratedWorld = null;
            UnityEngine.Debug.Log("[WorldForge] Applied world data to game map");
        }

        public static void PublishCrossModData(WorldData data, bool includeHistory)
        {
            ExportOceanFields(data);
            if (includeHistory)
                WorldHistoryRuntime.SetGeneratedHistory(data?.Config, data?.History);
        }

        /// <summary>
        /// Exports ocean depth and nutrient runoff data to the shared OceanFieldData class
        /// so OceanBox can initialize its NPZD grid with better starting conditions.
        /// </summary>
        private static void ExportOceanFields(WorldData data)
        {
            if (data?.Heightmap == null || data.Config == null)
            {
                OceanFieldData.Clear();
                return;
            }

            int w = data.Config.Width;
            int h = data.Config.Height;
            float seaLevel = data.Config.SeaLevel;

            var depth = new float[w, h];
            var runoff = new float[w, h];
            var temperature = data.Temperature;
            var moisture = data.Moisture;
            var coralMask = new bool[w, h];
            var trenchMask = new bool[w, h];
            var fishBias = new float[w, h];
            var depthClass = new OceanDepthClass[w, h];

            // Compute ocean depth: how far below sea level each tile is (0 = land, 0-1 = depth)
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    float elevation = data.Heightmap[x, y];
                    if (elevation < seaLevel)
                    {
                        depth[x, y] = (seaLevel - elevation) / seaLevel;
                        depthClass[x, y] = ClassifyDepth(depth[x, y]);
                    }
                    else
                    {
                        depthClass[x, y] = OceanDepthClass.Land;
                    }
                    // else 0 (land)
                }
            }

            // Compute nutrient runoff: higher near river mouths (where rivers meet ocean)
            if (data.Rivers?.Rivers != null)
            {
                foreach (var river in data.Rivers.Rivers)
                {
                    if (river.Count < 2) continue;

                    // The last point of a river is its mouth (where it reaches sea level)
                    var (mx, my) = river[river.Count - 1];
                    if (mx < 0 || mx >= w || my < 0 || my >= h) continue;

                    // Only mark as runoff if the mouth is at or below sea level
                    if (data.Heightmap[mx, my] >= seaLevel) continue;

                    // Spread nutrient runoff in a radius around the river mouth
                    int radius = 8;
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        for (int dy = -radius; dy <= radius; dy++)
                        {
                            int nx = mx + dx;
                            int ny = my + dy;
                            if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                            if (depth[nx, ny] <= 0f) continue; // skip land

                            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                            if (dist > radius) continue;

                            float falloff = 1f - dist / radius;
                            runoff[nx, ny] = Math.Max(runoff[nx, ny], falloff);
                        }
                    }
                }
            }

            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    if (depth[x, y] <= 0f)
                        continue;

                    float tempValue = temperature != null ? temperature[x, y] : 0.5f;
                    float moistureValue = moisture != null ? moisture[x, y] : 0.5f;
                    bool nearLand = IsNearLand(depth, x, y, 3);
                    bool plateBoundary = data.PlateBoundaries != null &&
                                         x < data.PlateBoundaries.GetLength(0) &&
                                         y < data.PlateBoundaries.GetLength(1) &&
                                         data.PlateBoundaries[x, y];

                    // Check if this is a divergent plate boundary (spreading → trench)
                    bool isDivergent = false;
                    if (plateBoundary && data.PlateMap != null &&
                        data.PlateVelocityX != null && data.PlateVelocityY != null)
                    {
                        isDivergent = IsDivergentBoundary(data, x, y);
                    }

                    coralMask[x, y] = data.Config.GenerateCoralReefs &&
                                      nearLand &&
                                      depth[x, y] > 0.02f &&
                                      depth[x, y] < 0.22f &&
                                      tempValue > 0.55f;

                    // Trenches form at very deep ocean OR at divergent plate boundaries
                    trenchMask[x, y] = data.Config.GenerateTrenches &&
                                       (depth[x, y] > 0.78f ||
                                        (plateBoundary && depth[x, y] > 0.55f) ||
                                        (isDivergent && depth[x, y] > 0.35f));

                    float productivity = (data.Config.OceanHealth * 0.45f) +
                                         (data.Config.SeedOceanNutrients ? runoff[x, y] * 0.45f : 0f) +
                                         (coralMask[x, y] ? 0.18f : 0f) +
                                         (depthClass[x, y] == OceanDepthClass.Shelf ? 0.12f : 0f) +
                                         (moistureValue * 0.08f) -
                                         (trenchMask[x, y] ? 0.12f : 0f);

                    fishBias[x, y] = data.Config.SpawnInitialFishBiomass ? Clamp01(productivity) : 0f;
                }
            }

            OceanFieldData.OceanDepth = depth;
            OceanFieldData.NutrientRunoff = data.Config.SeedOceanNutrients ? runoff : new float[w, h];
            OceanFieldData.Temperature = temperature;
            OceanFieldData.Moisture = moisture;
            OceanFieldData.CoralMask = coralMask;
            OceanFieldData.TrenchMask = trenchMask;
            OceanFieldData.InitialFishBias = fishBias;
            OceanFieldData.DepthClass = depthClass;
            OceanFieldData.Width = w;
            OceanFieldData.Height = h;
            OceanFieldData.HasData = true;

            UnityEngine.Debug.Log($"[WorldForge] Exported ocean fields: {w}x{h}");
        }

        private static OceanDepthClass ClassifyDepth(float normalizedDepth)
        {
            if (normalizedDepth <= 0f) return OceanDepthClass.Land;
            if (normalizedDepth >= 0.7f) return OceanDepthClass.Abyssal;
            if (normalizedDepth >= 0.28f) return OceanDepthClass.Pelagic;
            return OceanDepthClass.Shelf;
        }

        private static bool IsNearLand(float[,] depth, int cx, int cy, int radius)
        {
            int width = depth.GetLength(0);
            int height = depth.GetLength(1);
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    int nx = cx + dx;
                    int ny = cy + dy;
                    if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                        continue;
                    if (depth[nx, ny] <= 0f)
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Checks if a plate boundary tile is divergent (plates moving apart).
        /// </summary>
        private static bool IsDivergentBoundary(WorldData data, int x, int y)
        {
            int w = data.Config.Width;
            int h = data.Config.Height;
            int plateA = data.PlateMap[x, y];
            int[] dx = { -1, 0, 1, 0 };
            int[] dy = { 0, -1, 0, 1 };

            for (int d = 0; d < 4; d++)
            {
                int nx = x + dx[d];
                int ny = y + dy[d];
                if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;

                int plateB = data.PlateMap[nx, ny];
                if (plateB == plateA) continue;
                if (plateA >= data.PlateVelocityX.Length || plateB >= data.PlateVelocityX.Length)
                    continue;

                float bnx = nx - x;
                float bny = ny - y;
                float relVX = data.PlateVelocityX[plateA] - data.PlateVelocityX[plateB];
                float relVY = data.PlateVelocityY[plateA] - data.PlateVelocityY[plateB];
                float dot = relVX * bnx + relVY * bny;

                return dot < -0.1f; // Divergent if plates moving apart
            }

            return false;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        private readonly GeneratorConfig _config;

        public WorldGenerator(GeneratorConfig config)
        {
            _config = config;
        }

        /// <summary>
        /// Complete result of world generation containing all terrain data layers.
        /// </summary>
        public class WorldData
        {
            public float[,] Heightmap;
            public BiomeType[,] Biomes;
            public float[,] Temperature;
            public float[,] Moisture;
            public int[,] PlateMap;
            public bool[,] PlateBoundaries;
            public float[] PlateVelocityX;
            public float[] PlateVelocityY;
            public RiverGenerator.RiverResult Rivers;
            public System.Collections.Generic.List<CivPlacer.CivLocation> Civilizations;
            public HistoryTimeline History;
            public GeneratorConfig Config;
        }

        /// <summary>
        /// Generates a complete world using the configured parameters.
        /// This is the primary entry point for map generation.
        /// </summary>
        public WorldData Generate(bool includeHistory = true)
        {
            var result = new WorldData { Config = _config };

            // Stage 1: Generate continent layout and plate tectonics
            var continentGen = new ContinentGenerator(_config);
            var sites = continentGen.GenerateContinentCenters();
            var (plateMap, boundaries) = continentGen.GeneratePlates();
            result.PlateMap = plateMap;
            result.PlateBoundaries = boundaries;
            result.PlateVelocityX = continentGen.PlateVelocityX;
            result.PlateVelocityY = continentGen.PlateVelocityY;

            // Stage 2: Generate base heightmap shaped by continents
            var heightGen = new HeightmapGenerator(_config);
            result.Heightmap = heightGen.GenerateWithContinents(sites);

            // Stage 3: Apply mountain chains along plate boundaries
            // Uses plate velocity vectors to build mountains at convergent boundaries
            // and create rifts at divergent boundaries
            var mountainGen = new MountainChainGenerator(_config);
            mountainGen.ApplyMountains(result.Heightmap, boundaries, plateMap,
                                        continentGen.PlateVelocityX, continentGen.PlateVelocityY);
            mountainGen.AddVolcanicPeaks(result.Heightmap, boundaries);

            // Stage 4: Smooth terrain for natural transitions
            result.Heightmap = CellularAutomata.SmoothHeightmap(result.Heightmap, 2);
            WorldBoxMods.Shared.MathUtils.Normalize(result.Heightmap);

            // Stage 5: Generate biome layers
            var biomeMapper = new BiomeMapper(_config);
            result.Temperature = biomeMapper.GenerateTemperatureMap();
            result.Moisture = biomeMapper.GenerateMoistureMap(result.Heightmap);
            result.Biomes = biomeMapper.ClassifyBiomes(
                result.Heightmap, result.Temperature, result.Moisture);

            // Stage 6: Generate rivers
            var riverGen = new RiverGenerator(_config);
            result.Rivers = riverGen.Generate(result.Heightmap);

            // Stage 7: Place civilizations (optional)
            if (_config.PlaceCivilizations)
            {
                var civPlacer = new CivPlacer(_config);
                result.Civilizations = civPlacer.PlaceCivilizations(
                    result.Heightmap, result.Biomes, result.Rivers.RiverWidth);
            }

            GenerateHistory(result, includeHistory);

            return result;
        }

        /// <summary>
        /// Generates a Pangaea-style world (single supercontinent).
        /// </summary>
        public WorldData GeneratePangaea(bool includeHistory = true)
        {
            var result = new WorldData { Config = _config };

            var heightGen = new HeightmapGenerator(_config);
            result.Heightmap = heightGen.GenerateSingleContinent();

            // Use a single-cell Voronoi for plate boundaries (ring around continent)
            var continentGen = new ContinentGenerator(_config);
            var (plateMap, boundaries) = continentGen.GeneratePlates();
            result.PlateMap = plateMap;
            result.PlateBoundaries = boundaries;
            result.PlateVelocityX = continentGen.PlateVelocityX;
            result.PlateVelocityY = continentGen.PlateVelocityY;

            var mountainGen = new MountainChainGenerator(_config);
            mountainGen.ApplyMountains(result.Heightmap, boundaries, plateMap,
                                        continentGen.PlateVelocityX, continentGen.PlateVelocityY);
            result.Heightmap = CellularAutomata.SmoothHeightmap(result.Heightmap, 2);
            WorldBoxMods.Shared.MathUtils.Normalize(result.Heightmap);

            var biomeMapper = new BiomeMapper(_config);
            result.Temperature = biomeMapper.GenerateTemperatureMap();
            result.Moisture = biomeMapper.GenerateMoistureMap(result.Heightmap);
            result.Biomes = biomeMapper.ClassifyBiomes(
                result.Heightmap, result.Temperature, result.Moisture);

            var riverGen = new RiverGenerator(_config);
            result.Rivers = riverGen.Generate(result.Heightmap);

            if (_config.PlaceCivilizations)
            {
                var civPlacer = new CivPlacer(_config);
                result.Civilizations = civPlacer.PlaceCivilizations(
                    result.Heightmap, result.Biomes, result.Rivers.RiverWidth);
            }

            GenerateHistory(result, includeHistory);

            return result;
        }

        /// <summary>
        /// Generates an archipelago-style world (many small islands).
        /// </summary>
        public WorldData GenerateArchipelago(bool includeHistory = true)
        {
            var result = new WorldData { Config = _config };

            var heightGen = new HeightmapGenerator(_config);
            result.Heightmap = heightGen.GenerateArchipelago();

            var continentGen = new ContinentGenerator(_config);
            var (plateMap, boundaries) = continentGen.GeneratePlates();
            result.PlateMap = plateMap;
            result.PlateBoundaries = boundaries;
            result.PlateVelocityX = continentGen.PlateVelocityX;
            result.PlateVelocityY = continentGen.PlateVelocityY;

            result.Heightmap = CellularAutomata.SmoothHeightmap(result.Heightmap, 3);
            WorldBoxMods.Shared.MathUtils.Normalize(result.Heightmap);

            var biomeMapper = new BiomeMapper(_config);
            result.Temperature = biomeMapper.GenerateTemperatureMap();
            result.Moisture = biomeMapper.GenerateMoistureMap(result.Heightmap);
            result.Biomes = biomeMapper.ClassifyBiomes(
                result.Heightmap, result.Temperature, result.Moisture);

            var riverGen = new RiverGenerator(_config);
            result.Rivers = riverGen.Generate(result.Heightmap);

            GenerateHistory(result, includeHistory);

            return result;
        }

        public WorldData GeneratePreview()
        {
            return Generate(includeHistory: false);
        }

        private void GenerateHistory(WorldData result, bool includeHistory)
        {
            if (!includeHistory || _config.HistoryYears <= 0 || result == null)
                return;

            var historyGenerator = new HistoryGenerator(_config);
            result.History = historyGenerator.Generate(result);
        }
    }
}
