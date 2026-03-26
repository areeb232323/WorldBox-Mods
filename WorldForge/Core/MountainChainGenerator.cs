using System;
using WorldForge.Algorithms;
using WorldForge.Config;
using WorldBoxMods.Shared;

namespace WorldForge.Core
{
    /// <summary>
    /// Generates coherent mountain ranges along tectonic plate boundaries.
    /// Uses Voronoi cell edges as plate boundaries and elevates terrain along them
    /// with noise-based variation for natural-looking mountain chains.
    /// </summary>
    public class MountainChainGenerator
    {
        private readonly GeneratorConfig _config;
        private readonly PerlinNoise _noise;

        public MountainChainGenerator(GeneratorConfig config)
        {
            _config = config;
            _noise = new PerlinNoise(config.Seed + 400);
        }

        /// <summary>
        /// Applies mountain chains to a heightmap along Voronoi plate boundaries.
        /// </summary>
        /// <param name="heightmap">Existing heightmap to modify in-place</param>
        /// <param name="plateBoundaries">Boolean map of plate boundary tiles</param>
        public void ApplyMountains(float[,] heightmap, bool[,] plateBoundaries)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            float mountainWidth = _config.MountainWidth;

            // Compute distance from each land tile to the nearest plate boundary
            var boundaryDistance = ComputeBoundaryDistance(plateBoundaries, (int)mountainWidth + 2);

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    // Only elevate land tiles
                    if (heightmap[x, y] < _config.SeaLevel) continue;

                    float dist = boundaryDistance[x, y];
                    if (dist > mountainWidth) continue;

                    // Mountain profile: highest at boundary, tapering outward
                    float profile = 1f - (dist / mountainWidth);
                    profile = profile * profile; // Quadratic falloff for steep peaks

                    // Noise variation along the chain to break up uniform ridges
                    float chainNoise = _noise.FBm(x, y, 3, 0.5f, 2f, 0.02f);
                    chainNoise = (chainNoise + 1f) * 0.5f;

                    // Apply density: some boundaries have no mountains
                    float densityNoise = _noise.FBm(x * 0.005f, y * 0.005f, 2, 0.5f, 2f, 1f);
                    if (densityNoise < (1f - _config.MountainDensity * 2f))
                        continue;

                    float elevation = profile * chainNoise * _config.MountainHeight;
                    heightmap[x, y] = Math.Min(1f, heightmap[x, y] + elevation * 0.4f);
                }
            }
        }

        /// <summary>
        /// Adds isolated volcanic peaks at random plate boundary points.
        /// </summary>
        public void AddVolcanicPeaks(float[,] heightmap, bool[,] plateBoundaries, int count = 5)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            var rng = new Random(_config.Seed + 401);
            var boundaryTiles = new System.Collections.Generic.List<(int x, int y)>();

            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    if (plateBoundaries[x, y] && heightmap[x, y] > _config.SeaLevel)
                        boundaryTiles.Add((x, y));

            if (boundaryTiles.Count == 0) return;

            for (int i = 0; i < count && boundaryTiles.Count > 0; i++)
            {
                var (px, py) = boundaryTiles[rng.Next(boundaryTiles.Count)];
                int radius = rng.Next(3, 8);

                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        int nx = px + dx;
                        int ny = py + dy;
                        if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;

                        float dist = MathUtils.Distance(px, py, nx, ny);
                        if (dist > radius) continue;

                        float peak = (1f - dist / radius);
                        peak = peak * peak * 0.95f; // Steep volcanic cone
                        heightmap[nx, ny] = Math.Min(1f, heightmap[nx, ny] + peak);
                    }
                }
            }
        }

        private float[,] ComputeBoundaryDistance(bool[,] boundaries, int maxDistance)
        {
            int width = boundaries.GetLength(0);
            int height = boundaries.GetLength(1);
            var distance = new float[width, height];
            var queue = new System.Collections.Generic.Queue<(int x, int y, int dist)>();

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (boundaries[x, y])
                    {
                        distance[x, y] = 0;
                        queue.Enqueue((x, y, 0));
                    }
                    else
                    {
                        distance[x, y] = maxDistance + 1;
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
                    if (distance[nx, ny] <= dist + 1) continue;

                    distance[nx, ny] = dist + 1;
                    queue.Enqueue((nx, ny, dist + 1));
                }
            }

            return distance;
        }
    }
}
