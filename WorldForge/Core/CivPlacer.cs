using System;
using System.Collections.Generic;
using WorldForge.Algorithms;
using WorldForge.Config;
using WorldBoxMods.Shared;

namespace WorldForge.Core
{
    /// <summary>
    /// Places civilizations at strategic starting locations on generated maps.
    /// Prefers coastal positions near rivers on fertile (non-desert, non-mountain) land,
    /// with minimum spacing between kingdoms.
    /// </summary>
    public class CivPlacer
    {
        private readonly GeneratorConfig _config;

        public CivPlacer(GeneratorConfig config)
        {
            _config = config;
        }

        /// <summary>
        /// A scored candidate location for civilization placement.
        /// </summary>
        public struct CivLocation
        {
            public int X;
            public int Y;
            public float Score;
        }

        /// <summary>
        /// Finds optimal civilization starting positions based on terrain quality.
        /// </summary>
        /// <param name="heightmap">Terrain heightmap</param>
        /// <param name="biomes">Biome classification map</param>
        /// <param name="riverWidth">River width map (0 = no river)</param>
        public List<CivLocation> PlaceCivilizations(float[,] heightmap, BiomeType[,] biomes,
                                                      int[,] riverWidth)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);
            float seaLevel = _config.SeaLevel;

            // Step 1: Score every land tile for desirability
            var scores = new float[width, height];
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (heightmap[x, y] <= seaLevel) continue;

                    float score = 0f;
                    var biome = biomes[x, y];

                    // Fertile biomes score higher
                    switch (biome)
                    {
                        case BiomeType.Grassland: score += 3f; break;
                        case BiomeType.TemperateForest: score += 2.5f; break;
                        case BiomeType.TropicalRainforest: score += 2f; break;
                        case BiomeType.Savanna: score += 1.5f; break;
                        case BiomeType.Taiga: score += 1f; break;
                        case BiomeType.Desert: score += 0.2f; break;
                        case BiomeType.Tundra: score += 0.3f; break;
                        case BiomeType.Snow: score += 0.1f; break;
                        default: break;
                    }

                    // Coastal bonus
                    if (IsCoastal(heightmap, x, y, seaLevel))
                        score += 2f;

                    // River proximity bonus
                    if (riverWidth != null && riverWidth[x, y] > 0)
                        score += 1.5f;

                    scores[x, y] = score;
                }
            }

            // Step 2: Find top candidates using Poisson disk sampling for spacing
            var candidates = PoissonDiskSampling.GenerateN(
                width, height, _config.CivilizationCount * 5, _config.Seed + 600);

            var scoredCandidates = new List<CivLocation>();
            foreach (var pt in candidates)
            {
                int px = (int)pt.X;
                int py = (int)pt.Y;
                if (px < 0 || px >= width || py < 0 || py >= height) continue;
                if (scores[px, py] < 1f) continue;

                scoredCandidates.Add(new CivLocation { X = px, Y = py, Score = scores[px, py] });
            }

            scoredCandidates.Sort((a, b) => b.Score.CompareTo(a.Score));

            // Step 3: Select top N with minimum distance constraint
            var selected = new List<CivLocation>();
            float minDistSq = _config.MinCivDistance * _config.MinCivDistance;

            foreach (var candidate in scoredCandidates)
            {
                if (selected.Count >= _config.CivilizationCount) break;

                bool tooClose = false;
                foreach (var existing in selected)
                {
                    if (MathUtils.DistanceSquared(candidate.X, candidate.Y, existing.X, existing.Y) < minDistSq)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (!tooClose)
                    selected.Add(candidate);
            }

            return selected;
        }

        private bool IsCoastal(float[,] heightmap, int cx, int cy, float seaLevel)
        {
            int width = heightmap.GetLength(0);
            int height = heightmap.GetLength(1);

            for (int dx = -2; dx <= 2; dx++)
            {
                for (int dy = -2; dy <= 2; dy++)
                {
                    int nx = cx + dx;
                    int ny = cy + dy;
                    if (nx < 0 || nx >= width || ny < 0 || ny >= height) continue;
                    if (heightmap[nx, ny] <= seaLevel) return true;
                }
            }
            return false;
        }
    }
}
