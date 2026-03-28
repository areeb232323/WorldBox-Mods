using System;
using System.Collections.Generic;

namespace OceanBox.Utils
{
    /// <summary>
    /// A* pathfinding adapted for water tiles.
    /// Finds shortest paths across ocean while avoiding land.
    /// Used by ships and large sea creatures.
    /// </summary>
    public static class OceanPathfinding
    {
        private static readonly int[] DX = { -1, 0, 1, -1, 1, -1, 0, 1 };
        private static readonly int[] DY = { -1, -1, -1, 0, 0, 1, 1, 1 };
        private static readonly float[] COST = { 1.414f, 1f, 1.414f, 1f, 1f, 1.414f, 1f, 1.414f };

        /// <summary>
        /// Finds a path from start to goal across water tiles using A*.
        /// </summary>
        /// <param name="isWater">Function that returns true if a tile is navigable water</param>
        /// <param name="width">Map width</param>
        /// <param name="height">Map height</param>
        /// <param name="startX">Start X</param>
        /// <param name="startY">Start Y</param>
        /// <param name="goalX">Goal X</param>
        /// <param name="goalY">Goal Y</param>
        /// <param name="maxIterations">Safety limit to prevent infinite search</param>
        /// <returns>List of tile coordinates forming the path, or empty if no path found</returns>
        public static List<(int x, int y)> FindPath(Func<int, int, bool> isWater,
                                                      int width, int height,
                                                      int startX, int startY,
                                                      int goalX, int goalY,
                                                      int maxIterations = 10000)
        {
            return FindPath(isWater, width, height, startX, startY, goalX, goalY, null, maxIterations);
        }

        public static List<(int x, int y)> FindPath(Func<int, int, bool> isWater,
                                                      int width, int height,
                                                      int startX, int startY,
                                                      int goalX, int goalY,
                                                      Func<int, int, float> extraCost,
                                                      int maxIterations = 10000)
        {
            var openSet = new SortedSet<(float f, int x, int y)>();
            var gScore = new Dictionary<(int, int), float>();
            var cameFrom = new Dictionary<(int, int), (int, int)>();
            var closed = new HashSet<(int, int)>();

            var start = (startX, startY);
            var goal = (goalX, goalY);
            gScore[start] = 0;
            float h = Heuristic(startX, startY, goalX, goalY);
            openSet.Add((h, startX, startY));

            int iterations = 0;

            while (openSet.Count > 0 && iterations < maxIterations)
            {
                iterations++;
                var (_, cx, cy) = openSet.Min;
                openSet.Remove(openSet.Min);

                var current = (cx, cy);
                if (current == goal)
                    return ReconstructPath(cameFrom, current);

                if (closed.Contains(current)) continue;
                closed.Add(current);

                for (int d = 0; d < 8; d++)
                {
                    int nx = cx + DX[d];
                    int ny = cy + DY[d];
                    if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;

                    var neighbor = (nx, ny);
                    if (closed.Contains(neighbor)) continue;
                    if (!isWater(nx, ny) && neighbor != goal) continue;

                    float penalty = extraCost?.Invoke(nx, ny) ?? 0f;
                    if (float.IsNaN(penalty) || float.IsInfinity(penalty) || penalty >= 10000f)
                        continue;

                    float tentativeG = gScore[current] + COST[d] + penalty;
                    if (!gScore.ContainsKey(neighbor) || tentativeG < gScore[neighbor])
                    {
                        gScore[neighbor] = tentativeG;
                        cameFrom[neighbor] = current;
                        float f = tentativeG + Heuristic(nx, ny, goalX, goalY);
                        openSet.Add((f, nx, ny));
                    }
                }
            }

            return new List<(int x, int y)>(); // No path found
        }

        private static float Heuristic(int x1, int y1, int x2, int y2)
        {
            // Octile distance heuristic
            int dx = Math.Abs(x2 - x1);
            int dy = Math.Abs(y2 - y1);
            return Math.Max(dx, dy) + 0.414f * Math.Min(dx, dy);
        }

        private static List<(int x, int y)> ReconstructPath(
            Dictionary<(int, int), (int, int)> cameFrom, (int x, int y) current)
        {
            var path = new List<(int x, int y)> { current };
            while (cameFrom.ContainsKey(current))
            {
                current = cameFrom[current];
                path.Add(current);
            }
            path.Reverse();
            return path;
        }
    }
}
