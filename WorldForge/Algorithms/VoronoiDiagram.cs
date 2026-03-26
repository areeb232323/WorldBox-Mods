using System;
using System.Collections.Generic;
using WorldBoxMods.Shared;

namespace WorldForge.Algorithms
{
    /// <summary>
    /// Voronoi diagram generator for continent boundaries, biome regions,
    /// and tectonic plate simulation. Uses brute-force nearest-site assignment
    /// which is efficient enough for typical WorldBox map sizes.
    /// </summary>
    public class VoronoiDiagram
    {
        /// <summary>
        /// Represents a seed point (site) in the Voronoi diagram.
        /// </summary>
        public struct Site
        {
            public float X;
            public float Y;
            public int Id;

            public Site(float x, float y, int id)
            {
                X = x;
                Y = y;
                Id = id;
            }
        }

        /// <summary>
        /// Result of Voronoi tessellation containing cell assignments and distance fields.
        /// </summary>
        public class VoronoiResult
        {
            /// <summary>Cell ID for each pixel — which site it belongs to.</summary>
            public int[,] CellMap;

            /// <summary>Distance from each pixel to its nearest site (normalized 0-1).</summary>
            public float[,] DistanceField;

            /// <summary>The sites used to generate this diagram.</summary>
            public Site[] Sites;
        }

        /// <summary>
        /// Generates a Voronoi diagram by assigning each cell to its nearest site.
        /// </summary>
        /// <param name="width">Map width in tiles</param>
        /// <param name="height">Map height in tiles</param>
        /// <param name="sites">Seed points for the Voronoi cells</param>
        /// <returns>Cell assignments and distance field</returns>
        public static VoronoiResult Generate(int width, int height, Site[] sites)
        {
            var cellMap = new int[width, height];
            var distanceField = new float[width, height];
            float maxDist = 0f;

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    float minDist = float.MaxValue;
                    int closestSite = 0;

                    for (int i = 0; i < sites.Length; i++)
                    {
                        float dist = MathUtils.DistanceSquared(x, y, sites[i].X, sites[i].Y);
                        if (dist < minDist)
                        {
                            minDist = dist;
                            closestSite = sites[i].Id;
                        }
                    }

                    cellMap[x, y] = closestSite;
                    distanceField[x, y] = (float)Math.Sqrt(minDist);
                    if (distanceField[x, y] > maxDist)
                        maxDist = distanceField[x, y];
                }
            }

            // Normalize distances to [0, 1]
            if (maxDist > float.Epsilon)
            {
                for (int x = 0; x < width; x++)
                    for (int y = 0; y < height; y++)
                        distanceField[x, y] /= maxDist;
            }

            return new VoronoiResult
            {
                CellMap = cellMap,
                DistanceField = distanceField,
                Sites = sites
            };
        }

        /// <summary>
        /// Generates a Voronoi diagram with noise-distorted boundaries.
        /// The noise distortion creates organic, natural-looking region edges
        /// instead of the harsh straight lines of pure Voronoi.
        /// </summary>
        public static VoronoiResult GenerateDistorted(int width, int height, Site[] sites,
                                                       PerlinNoise noise, float distortionStrength = 20f)
        {
            var cellMap = new int[width, height];
            var distanceField = new float[width, height];
            float maxDist = 0f;

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    // Apply noise-based displacement to the lookup coordinate
                    float nx = x + noise.Sample(x * 0.05f, y * 0.05f) * distortionStrength;
                    float ny = y + noise.Sample(x * 0.05f + 100, y * 0.05f + 100) * distortionStrength;

                    float minDist = float.MaxValue;
                    int closestSite = 0;

                    for (int i = 0; i < sites.Length; i++)
                    {
                        float dist = MathUtils.DistanceSquared(nx, ny, sites[i].X, sites[i].Y);
                        if (dist < minDist)
                        {
                            minDist = dist;
                            closestSite = sites[i].Id;
                        }
                    }

                    cellMap[x, y] = closestSite;
                    distanceField[x, y] = (float)Math.Sqrt(minDist);
                    if (distanceField[x, y] > maxDist)
                        maxDist = distanceField[x, y];
                }
            }

            if (maxDist > float.Epsilon)
            {
                for (int x = 0; x < width; x++)
                    for (int y = 0; y < height; y++)
                        distanceField[x, y] /= maxDist;
            }

            return new VoronoiResult
            {
                CellMap = cellMap,
                DistanceField = distanceField,
                Sites = sites
            };
        }

        /// <summary>
        /// Detects boundary tiles between Voronoi cells.
        /// Returns a boolean map where true = tile is on a cell boundary.
        /// Used for placing mountain chains along tectonic plate edges.
        /// </summary>
        public static bool[,] DetectBoundaries(int[,] cellMap)
        {
            int width = cellMap.GetLength(0);
            int height = cellMap.GetLength(1);
            var boundaries = new bool[width, height];

            for (int x = 1; x < width - 1; x++)
            {
                for (int y = 1; y < height - 1; y++)
                {
                    int cell = cellMap[x, y];
                    if (cellMap[x - 1, y] != cell || cellMap[x + 1, y] != cell ||
                        cellMap[x, y - 1] != cell || cellMap[x, y + 1] != cell)
                    {
                        boundaries[x, y] = true;
                    }
                }
            }

            return boundaries;
        }
    }
}
