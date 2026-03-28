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
        /// Uses plate velocity vectors to distinguish convergent boundaries (mountains)
        /// from divergent boundaries (rifts/trenches). Falls back to uniform treatment
        /// if plate data is unavailable.
        /// </summary>
        /// <param name="heightmap">Existing heightmap to modify in-place</param>
        /// <param name="plateBoundaries">Boolean map of plate boundary tiles</param>
        /// <param name="plateMap">Voronoi cell map (plate ID per tile), optional</param>
        /// <param name="plateVelocityX">Per-plate X velocity, optional</param>
        /// <param name="plateVelocityY">Per-plate Y velocity, optional</param>
        public void ApplyMountains(float[,] heightmap, bool[,] plateBoundaries,
                                    int[,] plateMap = null, float[] plateVelocityX = null,
                                    float[] plateVelocityY = null)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            float mountainWidth = _config.MountainWidth;
            bool hasPlateData = plateMap != null && plateVelocityX != null && plateVelocityY != null;

            // Pre-compute convergence map at boundary tiles if plate data is available
            // Positive = convergent (plates moving toward each other), negative = divergent
            float[,] convergence = null;
            if (hasPlateData)
                convergence = ComputeConvergenceMap(plateBoundaries, plateMap, plateVelocityX, plateVelocityY);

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

                    // Check convergence: skip mountains at divergent boundaries
                    float convergenceFactor = 1f;
                    if (convergence != null)
                    {
                        // Find the nearest boundary tile to get its convergence value
                        float nearestConv = GetNearestBoundaryConvergence(
                            convergence, plateBoundaries, x, y, (int)mountainWidth + 2);

                        if (nearestConv < -0.1f)
                        {
                            // Divergent boundary: create rift (lower terrain slightly)
                            float riftDepth = Math.Abs(nearestConv) * 0.15f * (1f - dist / mountainWidth);
                            heightmap[x, y] = Math.Max(0f, heightmap[x, y] - riftDepth);
                            continue;
                        }

                        // Scale mountain height by convergence strength
                        convergenceFactor = Math.Max(0.2f, Math.Min(1.5f, nearestConv + 0.5f));
                    }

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

                    float elevation = profile * chainNoise * _config.MountainHeight * convergenceFactor;
                    heightmap[x, y] = Math.Min(1f, heightmap[x, y] + elevation * 0.4f);
                }
            }
        }

        /// <summary>
        /// Computes the convergence value at each plate boundary tile.
        /// Positive values = plates converging (collision → mountains),
        /// negative = plates diverging (spreading → rifts/trenches).
        /// </summary>
        private float[,] ComputeConvergenceMap(bool[,] boundaries, int[,] plateMap,
                                                 float[] velX, float[] velY)
        {
            int width = boundaries.GetLength(0);
            int height = boundaries.GetLength(1);
            var conv = new float[width, height];
            int[] dx = { -1, 0, 1, 0 };
            int[] dy = { 0, -1, 0, 1 };

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (!boundaries[x, y]) continue;

                    int plateA = plateMap[x, y];

                    // Find an adjacent cell belonging to a different plate
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + dx[d];
                        int ny = y + dy[d];
                        if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;

                        int plateB = plateMap[nx, ny];
                        if (plateB == plateA) continue;
                        if (plateA >= velX.Length || plateB >= velX.Length) continue;

                        // Boundary normal points from A toward B
                        float bnx = nx - x;
                        float bny = ny - y;

                        // Relative velocity of plate A toward plate B
                        float relVX = velX[plateA] - velX[plateB];
                        float relVY = velY[plateA] - velY[plateB];

                        // Dot product: positive = convergent, negative = divergent
                        conv[x, y] = relVX * bnx + relVY * bny;
                        break; // Use first neighbor from a different plate
                    }
                }
            }

            return conv;
        }

        /// <summary>
        /// Finds the convergence value of the nearest boundary tile within a radius.
        /// </summary>
        private float GetNearestBoundaryConvergence(float[,] convergence, bool[,] boundaries,
                                                      int cx, int cy, int maxDist)
        {
            int width = boundaries.GetLength(0);
            int height = boundaries.GetLength(1);

            if (boundaries[cx, cy])
                return convergence[cx, cy];

            // Simple spiral search for nearest boundary
            for (int r = 1; r <= maxDist; r++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    for (int dy = -r; dy <= r; dy++)
                    {
                        if (Math.Abs(dx) != r && Math.Abs(dy) != r) continue; // Only check perimeter
                        int nx = cx + dx;
                        int ny = cy + dy;
                        if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                        if (boundaries[nx, ny])
                            return convergence[nx, ny];
                    }
                }
            }

            return 0f; // No boundary found nearby — neutral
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
