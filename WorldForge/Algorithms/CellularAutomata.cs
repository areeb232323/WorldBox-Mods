using System;

namespace WorldForge.Algorithms
{
    /// <summary>
    /// Cellular automata for smoothing terrain features like coastlines, caves, and islands.
    /// Applies neighbor-count-based rules iteratively to produce natural-looking shapes
    /// from noisy input data.
    /// </summary>
    public static class CellularAutomata
    {
        /// <summary>
        /// Smooths a boolean map (land/water) using cellular automata rules.
        /// A cell becomes land if it has >= <paramref name="birthThreshold"/> land neighbors,
        /// and stays land if it has >= <paramref name="survivalThreshold"/> land neighbors.
        /// </summary>
        /// <param name="map">Input boolean map (true = land, false = water)</param>
        /// <param name="iterations">Number of smoothing passes (3-5 recommended)</param>
        /// <param name="birthThreshold">Neighbors needed to create land (default 5)</param>
        /// <param name="survivalThreshold">Neighbors needed to keep land (default 4)</param>
        public static bool[,] Smooth(bool[,] map, int iterations = 4,
                                      int birthThreshold = 5, int survivalThreshold = 4)
        {
            int width = map.GetLength(0);
            int height = map.GetLength(1);
            var current = (bool[,])map.Clone();
            var next = new bool[width, height];

            for (int iter = 0; iter < iterations; iter++)
            {
                for (int x = 0; x < width; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        int neighbors = CountLandNeighbors(current, x, y);

                        if (current[x, y])
                            next[x, y] = neighbors >= survivalThreshold;
                        else
                            next[x, y] = neighbors >= birthThreshold;
                    }
                }

                // Swap buffers
                var tmp = current;
                current = next;
                next = tmp;
            }

            return current;
        }

        /// <summary>
        /// Smooths a float heightmap by averaging each cell with its neighbors.
        /// Produces softer terrain transitions and reduces noise artifacts.
        /// </summary>
        /// <param name="map">Input heightmap (values 0-1)</param>
        /// <param name="iterations">Number of smoothing passes</param>
        public static float[,] SmoothHeightmap(float[,] map, int iterations = 3)
        {
            int width = map.GetLength(0);
            int height = map.GetLength(1);
            var current = (float[,])map.Clone();
            var next = new float[width, height];

            for (int iter = 0; iter < iterations; iter++)
            {
                for (int x = 0; x < width; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        float sum = 0f;
                        int count = 0;

                        for (int dx = -1; dx <= 1; dx++)
                        {
                            for (int dy = -1; dy <= 1; dy++)
                            {
                                int nx = x + dx;
                                int ny = y + dy;
                                if (nx >= 0 && nx < width && ny >= 0 && ny < height)
                                {
                                    sum += current[nx, ny];
                                    count++;
                                }
                            }
                        }

                        next[x, y] = sum / count;
                    }
                }

                var tmp = current;
                current = next;
                next = tmp;
            }

            return current;
        }

        /// <summary>
        /// Converts a float heightmap to a boolean land/water map using a threshold.
        /// </summary>
        public static bool[,] ThresholdMap(float[,] heightmap, float seaLevel = 0.4f)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            var result = new bool[width, height];

            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    result[x, y] = heightmap[x, y] > seaLevel;

            return result;
        }

        private static int CountLandNeighbors(bool[,] map, int cx, int cy)
        {
            int width = map.GetLength(0);
            int height = map.GetLength(1);
            int count = 0;

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;

                    int nx = cx + dx;
                    int ny = cy + dy;

                    // Out-of-bounds cells count as land (prevents shrinking at edges)
                    if (nx < 0 || nx >= width || ny < 0 || ny >= height)
                        count++;
                    else if (map[nx, ny])
                        count++;
                }
            }

            return count;
        }
    }
}
