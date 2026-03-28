using System;
using WorldForge.Algorithms;
using WorldForge.Config;
using WorldBoxMods.Shared;

namespace WorldForge.Core
{
    /// <summary>
    /// Biome types that map to WorldBox's built-in biome system.
    /// </summary>
    public enum BiomeType
    {
        DeepOcean,
        ShallowOcean,
        Beach,
        Desert,
        Savanna,
        Grassland,
        TemperateForest,
        TropicalRainforest,
        Taiga,
        Tundra,
        Snow,
        Mountain,
        SnowPeak
    }

    /// <summary>
    /// Assigns biomes to tiles based on a simplified Whittaker diagram.
    /// Uses temperature (latitude-based) and moisture (noise + water proximity)
    /// to classify each tile into a biome type.
    /// </summary>
    public class BiomeMapper
    {
        private readonly GeneratorConfig _config;
        private readonly PerlinNoise _moistureNoise;

        public BiomeMapper(GeneratorConfig config)
        {
            _config = config;
            _moistureNoise = new PerlinNoise(config.Seed + 100);
        }

        /// <summary>
        /// Generates a temperature map based on latitude (equator = hot, poles = cold)
        /// with local Perlin noise variation.
        /// </summary>
        public float[,] GenerateTemperatureMap()
        {
            int width = _config.Width;
            int height = _config.Height;
            var tempMap = new float[width, height];
            var tempNoise = new PerlinNoise(_config.Seed + 200);
            float equator = height / 2f;

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    // Base temperature: hot at equator, cold at poles
                    float latitudeFactor = 1f - Math.Abs(y - equator) / equator;
                    // Local variation from noise
                    float variation = tempNoise.FBm(x, y, 3, 0.5f, 2f, 0.01f) * 0.2f;
                    tempMap[x, y] = MathUtils.Clamp01(latitudeFactor + variation + _config.TemperatureBias);
                }
            }

            return tempMap;
        }

        /// <summary>
        /// Generates a moisture map using wind sweep with orographic precipitation and rain shadow.
        /// Prevailing wind carries moisture from oceans; mountains cause orographic lift on the
        /// windward side (high precipitation) and rain shadow on the leeward side (dry).
        /// </summary>
        /// <param name="heightmap">Terrain heightmap for determining water proximity and elevation</param>
        public float[,] GenerateMoistureMap(float[,] heightmap)
        {
            int width = _config.Width;
            int height = _config.Height;
            var moistureMap = new float[width, height];
            float seaLevel = _config.SeaLevel;

            // Pre-compute water proximity bonus using distance transform approximation
            var waterProximity = ComputeWaterProximity(heightmap, seaLevel, maxDistance: 30);

            // Base moisture from noise + water proximity
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    float noise = _moistureNoise.FBm(x, y, 4, 0.5f, 2f, 0.012f);
                    float moisture = (noise + 1f) * 0.5f;
                    moisture += waterProximity[x, y] * 0.3f;
                    moistureMap[x, y] = MathUtils.Clamp01(moisture);
                }
            }

            // Wind sweep pass: simulate prevailing wind carrying moisture across the map
            // Wind direction in radians (config is degrees: 180 = west-to-east)
            float windRad = _config.WindDirection * (float)Math.PI / 180f;
            float windDX = (float)Math.Cos(windRad); // Direction wind blows FROM
            float windDY = (float)Math.Sin(windRad);

            // Determine sweep order based on wind direction
            // We sweep in the direction the wind is GOING (opposite of where it blows from)
            int startX = windDX >= 0 ? 0 : width - 1;
            int endX = windDX >= 0 ? width : -1;
            int stepX = windDX >= 0 ? 1 : -1;
            int startY = windDY >= 0 ? 0 : height - 1;
            int endY = windDY >= 0 ? height : -1;
            int stepY = windDY >= 0 ? 1 : -1;

            // Wind sweep: primarily along X axis (prevailing wind), with Y influence
            float decay = _config.WindMoistureDecay;
            float liftStrength = _config.OrographicLiftStrength;
            float shadowStrength = _config.RainShadowStrength;

            // Carry moisture along the dominant wind axis
            bool primaryX = Math.Abs(windDX) >= Math.Abs(windDY);

            if (primaryX)
            {
                // Sweep columns in wind direction
                for (int y = 0; y != endY; y += stepY)
                {
                    float carriedMoisture = 0f;
                    for (int x = startX; x != endX; x += stepX)
                    {
                        float elevation = heightmap[x, y];
                        bool isWater = elevation <= seaLevel;

                        if (isWater)
                        {
                            // Ocean tiles replenish carried moisture
                            carriedMoisture = Math.Max(carriedMoisture, 0.85f);
                            carriedMoisture = Math.Min(carriedMoisture + 0.1f, 1f);
                        }
                        else
                        {
                            // Check for elevation gradient (is this tile higher than previous?)
                            int prevX = x - stepX;
                            if (prevX >= 0 && prevX < width)
                            {
                                float elevChange = elevation - heightmap[prevX, y];

                                if (elevChange > 0.02f)
                                {
                                    // Windward slope: orographic lift dumps moisture
                                    float liftDump = elevChange * liftStrength * carriedMoisture * 3f;
                                    moistureMap[x, y] = MathUtils.Clamp01(moistureMap[x, y] + liftDump);
                                    carriedMoisture = Math.Max(0f, carriedMoisture - liftDump * 0.8f);
                                }
                                else if (elevChange < -0.02f)
                                {
                                    // Leeward slope: rain shadow reduces moisture
                                    float shadowReduction = Math.Abs(elevChange) * shadowStrength;
                                    moistureMap[x, y] *= MathUtils.Clamp01(1f - shadowReduction);
                                }
                            }

                            // Add carried moisture contribution to this cell
                            moistureMap[x, y] = MathUtils.Clamp01(
                                moistureMap[x, y] + carriedMoisture * 0.15f);

                            // Decay moisture over land
                            carriedMoisture = Math.Max(0f, carriedMoisture - decay);
                        }
                    }
                }
            }
            else
            {
                // Sweep rows in wind direction (for N/S prevailing winds)
                for (int x = 0; x != endX; x += stepX)
                {
                    float carriedMoisture = 0f;
                    for (int y = startY; y != endY; y += stepY)
                    {
                        float elevation = heightmap[x, y];
                        bool isWater = elevation <= seaLevel;

                        if (isWater)
                        {
                            carriedMoisture = Math.Max(carriedMoisture, 0.85f);
                            carriedMoisture = Math.Min(carriedMoisture + 0.1f, 1f);
                        }
                        else
                        {
                            int prevY = y - stepY;
                            if (prevY >= 0 && prevY < height)
                            {
                                float elevChange = elevation - heightmap[x, prevY];

                                if (elevChange > 0.02f)
                                {
                                    float liftDump = elevChange * liftStrength * carriedMoisture * 3f;
                                    moistureMap[x, y] = MathUtils.Clamp01(moistureMap[x, y] + liftDump);
                                    carriedMoisture = Math.Max(0f, carriedMoisture - liftDump * 0.8f);
                                }
                                else if (elevChange < -0.02f)
                                {
                                    float shadowReduction = Math.Abs(elevChange) * shadowStrength;
                                    moistureMap[x, y] *= MathUtils.Clamp01(1f - shadowReduction);
                                }
                            }

                            moistureMap[x, y] = MathUtils.Clamp01(
                                moistureMap[x, y] + carriedMoisture * 0.15f);
                            carriedMoisture = Math.Max(0f, carriedMoisture - decay);
                        }
                    }
                }
            }

            // Apply bias last
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    moistureMap[x, y] = MathUtils.Clamp01(moistureMap[x, y] + _config.MoistureBias);

            return moistureMap;
        }

        /// <summary>
        /// Classifies each tile into a biome using temperature and moisture (Whittaker diagram).
        /// </summary>
        public BiomeType[,] ClassifyBiomes(float[,] heightmap, float[,] temperatureMap, float[,] moistureMap)
        {
            int width = _config.Width;
            int height = _config.Height;
            var biomes = new BiomeType[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    float h = heightmap[x, y];

                    // Water tiles
                    if (h <= _config.DeepOceanThreshold)
                    {
                        biomes[x, y] = BiomeType.DeepOcean;
                        continue;
                    }
                    if (h <= _config.ShallowOceanThreshold)
                    {
                        biomes[x, y] = BiomeType.ShallowOcean;
                        continue;
                    }
                    if (h <= _config.BeachThreshold)
                    {
                        biomes[x, y] = BiomeType.Beach;
                        continue;
                    }

                    // Elevation-based overrides
                    if (h >= _config.MountainThreshold)
                    {
                        biomes[x, y] = BiomeType.SnowPeak;
                        continue;
                    }
                    if (h >= _config.HillsThreshold)
                    {
                        biomes[x, y] = BiomeType.Mountain;
                        continue;
                    }

                    // Whittaker classification for land tiles
                    float temp = temperatureMap[x, y];
                    float moisture = moistureMap[x, y];
                    biomes[x, y] = ClassifyWhittaker(temp, moisture);
                }
            }

            return biomes;
        }

        /// <summary>
        /// Simplified Whittaker biome classification from temperature and moisture.
        /// </summary>
        private static BiomeType ClassifyWhittaker(float temperature, float moisture)
        {
            if (temperature > 0.8f)
            {
                if (moisture > 0.6f) return BiomeType.TropicalRainforest;
                if (moisture > 0.3f) return BiomeType.Savanna;
                return BiomeType.Desert;
            }
            if (temperature > 0.5f)
            {
                if (moisture > 0.6f) return BiomeType.TemperateForest;
                if (moisture > 0.3f) return BiomeType.Grassland;
                return BiomeType.Desert;
            }
            if (temperature > 0.2f)
            {
                if (moisture > 0.5f) return BiomeType.Taiga;
                return BiomeType.Tundra;
            }
            return BiomeType.Snow;
        }

        /// <summary>
        /// Approximates distance to the nearest water tile for moisture calculation.
        /// Uses a simple BFS-like flood from ocean tiles.
        /// </summary>
        private float[,] ComputeWaterProximity(float[,] heightmap, float seaLevel, int maxDistance)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            var proximity = new float[width, height];
            var queue = new System.Collections.Generic.Queue<(int x, int y, int dist)>();
            var visited = new bool[width, height];

            // Seed all water tiles
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (heightmap[x, y] <= seaLevel)
                    {
                        proximity[x, y] = 1f;
                        visited[x, y] = true;
                        queue.Enqueue((x, y, 0));
                    }
                }
            }

            int[] dx = { -1, 0, 1, 0 };
            int[] dy = { 0, -1, 0, 1 };

            while (queue.Count > 0)
            {
                var (cx, cy, dist) = queue.Dequeue();
                if (dist >= maxDistance) continue;

                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d];
                    int ny = cy + dy[d];
                    if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                    if (visited[nx, ny]) continue;

                    visited[nx, ny] = true;
                    proximity[nx, ny] = 1f - (float)(dist + 1) / maxDistance;
                    queue.Enqueue((nx, ny, dist + 1));
                }
            }

            return proximity;
        }
    }
}
