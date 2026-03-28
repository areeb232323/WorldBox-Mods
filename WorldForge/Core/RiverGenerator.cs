using System;
using System.Collections.Generic;
using WorldForge.Algorithms;
using WorldForge.Config;

namespace WorldForge.Core
{
    /// <summary>
    /// Generates realistic river systems by tracing steepest-descent paths
    /// from high-elevation sources to the ocean. Supports drainage basin merging
    /// and flow-based river widening.
    /// </summary>
    public class RiverGenerator
    {
        private readonly GeneratorConfig _config;
        private readonly Random _rng;

        public RiverGenerator(GeneratorConfig config)
        {
            _config = config;
            _rng = new Random(config.Seed + 300);
        }

        /// <summary>
        /// Result of river generation containing paths and flow accumulation data.
        /// </summary>
        public class RiverResult
        {
            /// <summary>All river paths (each path is a list of tile coordinates).</summary>
            public List<List<(int x, int y)>> Rivers;

            /// <summary>Flow accumulation at each tile (higher = wider river).</summary>
            public int[,] FlowAccumulation;

            /// <summary>River width at each river tile (0 = no river, 1-3 = tile width).</summary>
            public int[,] RiverWidth;
        }

        /// <summary>
        /// Generates river systems for the given heightmap.
        /// </summary>
        public RiverResult Generate(float[,] heightmap)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);

            // Step 0: Fill sinks so all cells drain to the ocean (no dead-end rivers)
            var filledHeightmap = FlowField.FillSinks(heightmap);

            // Step 1: Find potential river sources (high elevation tiles)
            var sources = FindRiverSources(heightmap);

            // Step 2: Compute global flow accumulation on the filled heightmap
            int[,] flowAccumulation = FlowField.ComputeFlowAccumulation(filledHeightmap);

            // Step 3: Trace each river from source to ocean
            var rivers = new List<List<(int x, int y)>>();
            var riverTiles = new HashSet<(int, int)>();

            foreach (var source in sources)
            {
                if (rivers.Count >= _config.MaxRivers) break;

                var path = FlowField.TraceRiver(filledHeightmap, source.x, source.y,
                                                 _config.SeaLevel, _rng);

                // Only keep rivers of meaningful length
                if (path.Count < 10) continue;

                // Check if this river merges into an existing one
                for (int i = 0; i < path.Count; i++)
                {
                    if (riverTiles.Contains(path[i]))
                    {
                        // Merge: keep path up to merge point
                        path = path.GetRange(0, i + 1);
                        break;
                    }
                }

                rivers.Add(path);
                foreach (var tile in path)
                    riverTiles.Add(tile);
            }

            // Step 4: Calculate river widths based on flow accumulation
            var riverWidth = new int[width, height];
            foreach (var river in rivers)
            {
                foreach (var (rx, ry) in river)
                {
                    int flow = flowAccumulation[rx, ry];
                    if (flow < 3) riverWidth[rx, ry] = 1;
                    else if (flow < 10) riverWidth[rx, ry] = 2;
                    else riverWidth[rx, ry] = 3;
                }
            }

            return new RiverResult
            {
                Rivers = rivers,
                FlowAccumulation = flowAccumulation,
                RiverWidth = riverWidth
            };
        }

        /// <summary>
        /// Finds high-elevation tiles suitable as river sources.
        /// Uses a probabilistic selection weighted by elevation and river density config.
        /// </summary>
        private List<(int x, int y)> FindRiverSources(float[,] heightmap)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            var sources = new List<(int x, int y)>();

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    float h = heightmap[x, y];
                    if (h < _config.RiverSourceThreshold) continue;

                    // Probability of spawning a river increases with height and density setting
                    float probability = h * _config.RiverDensity * 0.05f;
                    if (_rng.NextDouble() < probability)
                        sources.Add((x, y));
                }
            }

            // Sort by elevation (highest first) for more natural river networks
            sources.Sort((a, b) => heightmap[b.x, b.y].CompareTo(heightmap[a.x, a.y]));
            return sources;
        }
    }
}
