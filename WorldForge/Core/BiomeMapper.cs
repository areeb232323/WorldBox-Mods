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
        /// Generates a moisture map using Perlin noise with a bonus for proximity to water.
        /// </summary>
        /// <param name="heightmap">Terrain heightmap for determining water proximity</param>
        public float[,] GenerateMoistureMap(float[,] heightmap)
        {
            int width = _config.Width;
            int height = _config.Height;
            var moistureMap = new float[width, height];
            float seaLevel = _config.SeaLevel;

            // Pre-compute water proximity bonus using distance transform approximation
            var waterProximity = ComputeWaterProximity(heightmap, seaLevel, maxDistance: 30);

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    float noise = _moistureNoise.FBm(x, y, 4, 0.5f, 2f, 0.012f);
                    float moisture = (noise + 1f) * 0.5f; // Normalize to [0, 1]
                    moisture += waterProximity[x, y] * 0.3f; // Water proximity bonus
                    moistureMap[x, y] = MathUtils.Clamp01(moisture + _config.MoistureBias);
                }
            }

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
