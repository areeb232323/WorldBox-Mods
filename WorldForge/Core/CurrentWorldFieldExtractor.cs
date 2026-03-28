using System;
using System.Collections.Generic;
using UnityEngine;
using WorldForge.Algorithms;
using WorldForge.Config;

namespace WorldForge.Core
{
    /// <summary>
    /// Extracts approximate climate/elevation fields from the currently loaded WorldBox map
    /// so WorldForge can preview and apply post-process biome transforms without replacing
    /// the full world generation pipeline.
    /// </summary>
    public static class CurrentWorldFieldExtractor
    {
        public static WorldGenerator.WorldData Extract(GeneratorConfig templateConfig)
        {
            if (World.world == null || MapBox.width <= 0 || MapBox.height <= 0)
                return null;

            int width = MapBox.width;
            int height = MapBox.height;
            var config = templateConfig?.Clone() ?? new GeneratorConfig();
            config.Width = width;
            config.Height = height;

            var heightmap = new float[width, height];
            var rawElevation = new float[width, height];
            var waterMask = new bool[width, height];
            var mountainMask = new bool[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    var tile = World.world.GetTile(x, y);
                    if (tile == null)
                        continue;

                    float raw = tile.Height / 255f;
                    bool isWater = tile.Type.ocean;
                    waterMask[x, y] = isWater;
                    mountainMask[x, y] = !isWater && (tile.Type.mountains || raw >= config.HillsThreshold);
                    rawElevation[x, y] = raw;

                    if (isWater)
                    {
                        heightmap[x, y] = Math.Min(config.ShallowOceanThreshold - 0.02f, raw * 0.6f);
                    }
                    else
                    {
                        heightmap[x, y] = Math.Max(config.BeachThreshold + 0.01f, raw);
                    }
                }
            }

            var temperature = GenerateTemperature(heightmap, rawElevation, waterMask, config);
            var moisture = GenerateMoisture(heightmap, rawElevation, waterMask, mountainMask, config);
            var biomeMapper = new BiomeMapper(config);
            var biomes = biomeMapper.ClassifyBiomes(heightmap, temperature, moisture);

            return new WorldGenerator.WorldData
            {
                Config = config,
                Heightmap = heightmap,
                Temperature = temperature,
                Moisture = moisture,
                Biomes = biomes
            };
        }

        private static float[,] GenerateTemperature(float[,] heightmap, float[,] rawElevation, bool[,] waterMask, GeneratorConfig config)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            float equator = (height - 1) * 0.5f;
            var map = new float[width, height];
            var noise = new PerlinNoise(config.Seed + 811);

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    float latitude = equator <= 0f ? 0.5f : 1f - Math.Abs(y - equator) / equator;
                    float elevationPenalty = waterMask[x, y]
                        ? 0f
                        : Math.Max(0f, rawElevation[x, y] - config.PlainsThreshold) * 0.42f;
                    float continentalPenalty = waterMask[x, y] ? 0f : Math.Max(0f, heightmap[x, y] - config.BeachThreshold) * 0.08f;
                    float noiseValue = noise.FBm(x, y, 3, 0.52f, 2f, 0.01f) * 0.12f;

                    map[x, y] = WorldBoxMods.Shared.MathUtils.Clamp01(
                        latitude - elevationPenalty - continentalPenalty + noiseValue + config.TemperatureBias);
                }
            }

            return map;
        }

        private static float[,] GenerateMoisture(float[,] heightmap, float[,] rawElevation, bool[,] waterMask, bool[,] mountainMask, GeneratorConfig config)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            var coastDistance = ComputeDistanceToWater(waterMask, 40);
            var sweep = new float[width, height];
            var result = new float[width, height];
            var noise = new PerlinNoise(config.Seed + 977);

            for (int y = 0; y < height; y++)
            {
                bool sweepWestToEast = y <= height / 2;
                float humidity = 0.35f;
                int start = sweepWestToEast ? 0 : width - 1;
                int end = sweepWestToEast ? width : -1;
                int step = sweepWestToEast ? 1 : -1;

                for (int x = start; x != end; x += step)
                {
                    if (waterMask[x, y])
                    {
                        humidity = 1f;
                        sweep[x, y] = 1f;
                        continue;
                    }

                    float upliftPenalty = mountainMask[x, y]
                        ? 0.18f
                        : Math.Max(0f, rawElevation[x, y] - config.PlainsThreshold) * 0.08f;
                    humidity = Math.Max(0.06f, humidity - 0.04f - upliftPenalty);
                    sweep[x, y] = humidity;

                    if (coastDistance[x, y] <= 3f)
                        humidity = Math.Min(1f, humidity + 0.16f);
                }
            }

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (waterMask[x, y])
                    {
                        result[x, y] = 1f;
                        continue;
                    }

                    float coastBonus = 1f - Math.Min(1f, coastDistance[x, y] / 40f);
                    float noiseValue = (noise.FBm(x, y, 4, 0.55f, 2.1f, 0.012f) + 1f) * 0.5f;
                    float rainShadowPenalty = mountainMask[x, y] ? 0.12f : 0f;
                    float moisture = coastBonus * 0.5f + sweep[x, y] * 0.35f + noiseValue * 0.15f - rainShadowPenalty + config.MoistureBias;
                    result[x, y] = WorldBoxMods.Shared.MathUtils.Clamp01(moisture);
                }
            }

            return result;
        }

        private static float[,] ComputeDistanceToWater(bool[,] waterMask, int maxDistance)
        {
            int width = waterMask.GetLength(0);
            int height = waterMask.GetLength(1);
            var result = new float[width, height];
            var visited = new bool[width, height];
            var queue = new Queue<(int x, int y, int dist)>();

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (!waterMask[x, y])
                        continue;

                    visited[x, y] = true;
                    queue.Enqueue((x, y, 0));
                }
            }

            int[] dx = { -1, 1, 0, 0 };
            int[] dy = { 0, 0, -1, 1 };

            while (queue.Count > 0)
            {
                var (cx, cy, dist) = queue.Dequeue();
                result[cx, cy] = dist;

                if (dist >= maxDistance)
                    continue;

                for (int i = 0; i < dx.Length; i++)
                {
                    int nx = cx + dx[i];
                    int ny = cy + dy[i];
                    if (nx < 0 || nx >= width || ny < 0 || ny >= height || visited[nx, ny])
                        continue;

                    visited[nx, ny] = true;
                    queue.Enqueue((nx, ny, dist + 1));
                }
            }

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (!visited[x, y])
                        result[x, y] = maxDistance;
                }
            }

            return result;
        }
    }
}
