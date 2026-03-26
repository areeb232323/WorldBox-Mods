using System;
using System.Collections.Generic;

namespace WorldForge.Algorithms
{
    /// <summary>
    /// Flow field simulation for generating realistic river systems.
    /// Computes water flow direction and accumulation across a heightmap
    /// using steepest-descent routing with drainage basin tracking.
    /// </summary>
    public static class FlowField
    {
        /// <summary>
        /// Direction offsets for the 8 cardinal and diagonal neighbors.
        /// </summary>
        private static readonly int[] DX = { -1, 0, 1, -1, 1, -1, 0, 1 };
        private static readonly int[] DY = { -1, -1, -1, 0, 0, 1, 1, 1 };

        /// <summary>
        /// Computes the flow accumulation map from a heightmap.
        /// Each cell's value represents how many upstream cells drain through it.
        /// High-accumulation cells are where rivers form.
        /// </summary>
        public static int[,] ComputeFlowAccumulation(float[,] heightmap)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            var flowDir = new int[width, height]; // Index into DX/DY arrays, -1 = sink
            var accumulation = new int[width, height];

            // Step 1: Compute flow direction (steepest descent)
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    float maxDrop = 0f;
                    int bestDir = -1;

                    for (int d = 0; d < 8; d++)
                    {
                        int nx = x + DX[d];
                        int ny = y + DY[d];
                        if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                            continue;

                        float drop = heightmap[x, y] - heightmap[nx, ny];
                        // Diagonal neighbors are further away, normalize the drop
                        if (d == 0 || d == 2 || d == 5 || d == 7)
                            drop /= 1.414f;

                        if (drop > maxDrop)
                        {
                            maxDrop = drop;
                            bestDir = d;
                        }
                    }

                    flowDir[x, y] = bestDir;
                    accumulation[x, y] = 1; // Each cell contributes 1 unit of water
                }
            }

            // Step 2: Sort cells by height (highest first) for top-down accumulation
            var cells = new List<(int x, int y, float h)>(width * height);
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    cells.Add((x, y, heightmap[x, y]));

            cells.Sort((a, b) => b.h.CompareTo(a.h));

            // Step 3: Propagate flow accumulation downhill
            foreach (var (cx, cy, _) in cells)
            {
                int dir = flowDir[cx, cy];
                if (dir < 0) continue;

                int nx = cx + DX[dir];
                int ny = cy + DY[dir];
                if (nx >= 0 && nx < width && ny >= 0 && ny < height)
                    accumulation[nx, ny] += accumulation[cx, cy];
            }

            return accumulation;
        }

        /// <summary>
        /// Traces a single river path from a source point downhill to the ocean or a sink.
        /// Returns the list of tile coordinates forming the river.
        /// </summary>
        /// <param name="heightmap">Terrain heightmap</param>
        /// <param name="startX">River source X</param>
        /// <param name="startY">River source Y</param>
        /// <param name="seaLevel">Height threshold below which water is ocean</param>
        /// <param name="rng">Random for slight path variation</param>
        public static List<(int x, int y)> TraceRiver(float[,] heightmap, int startX, int startY,
                                                        float seaLevel = 0.4f, Random rng = null)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            var path = new List<(int x, int y)>();
            var visited = new HashSet<(int, int)>();

            int cx = startX;
            int cy = startY;

            while (true)
            {
                if (cx < 0 || cx >= width || cy < 0 || cy >= height)
                    break;
                if (visited.Contains((cx, cy)))
                    break; // Prevent infinite loops
                if (heightmap[cx, cy] <= seaLevel)
                    break; // Reached ocean

                path.Add((cx, cy));
                visited.Add((cx, cy));

                // Find steepest descent neighbor
                float maxDrop = 0f;
                int bestX = -1, bestY = -1;

                for (int d = 0; d < 8; d++)
                {
                    int nx = cx + DX[d];
                    int ny = cy + DY[d];
                    if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                        continue;
                    if (visited.Contains((nx, ny)))
                        continue;

                    float drop = heightmap[cx, cy] - heightmap[nx, ny];
                    // Add slight random perturbation for natural-looking rivers
                    if (rng != null)
                        drop += (float)(rng.NextDouble() * 0.02 - 0.01);

                    if (drop > maxDrop)
                    {
                        maxDrop = drop;
                        bestX = nx;
                        bestY = ny;
                    }
                }

                if (bestX < 0)
                    break; // Local minimum (lake)

                cx = bestX;
                cy = bestY;
            }

            return path;
        }
    }
}
