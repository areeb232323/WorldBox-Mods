using System;
using WorldForge.Algorithms;
using WorldForge.Config;
using WorldBoxMods.Shared;

namespace WorldForge.Core
{
    /// <summary>
    /// Generates 2D heightmaps using fractal Brownian motion (fBm) with support
    /// for multi-continent shapes via Voronoi cell seeding and radial falloff.
    /// </summary>
    public class HeightmapGenerator
    {
        private readonly GeneratorConfig _config;
        private readonly PerlinNoise _noise;

        public HeightmapGenerator(GeneratorConfig config)
        {
            _config = config;
            _noise = new PerlinNoise(config.Seed);
        }

        /// <summary>
        /// Generates a basic fBm heightmap normalized to [0, 1].
        /// </summary>
        public float[,] GenerateBase()
        {
            return _noise.GenerateHeightmap(
                _config.Width,
                _config.Height,
                _config.NoiseOctaves,
                _config.NoisePersistence,
                _config.NoiseLacunarity,
                _config.NoiseScale);
        }

        /// <summary>
        /// Generates a heightmap shaped by Voronoi-based continent masks.
        /// Each continent center has elevated terrain that falls off toward cell edges,
        /// creating distinct landmasses separated by ocean.
        /// </summary>
        /// <param name="continentSites">Pre-computed continent center positions</param>
        public float[,] GenerateWithContinents(VoronoiDiagram.Site[] continentSites)
        {
            float[,] baseHeight = GenerateBase();
            int width = _config.Width;
            int height = _config.Height;

            // Generate distorted Voronoi for organic continent shapes
            var voronoi = VoronoiDiagram.GenerateDistorted(
                width, height, continentSites, _noise, _config.ContinentDistortionStrength);

            // Create continent elevation mask from Voronoi distance field
            // Tiles closer to their continent center are elevated, edges taper to ocean
            var result = new float[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    // Invert distance: center of continent = high, edges = low
                    float continentMask = 1f - voronoi.DistanceField[x, y];
                    continentMask = MathUtils.Clamp01(continentMask * 1.5f);

                    // Blend base noise with continent shape
                    result[x, y] = baseHeight[x, y] * 0.4f + continentMask * 0.6f;

                    // Add fine detail noise for coastline variation
                    float detail = _noise.FBm(x * 0.03f, y * 0.03f, 3, 0.5f, 2f, 1f);
                    result[x, y] += detail * 0.1f;
                }
            }

            MathUtils.Normalize(result);
            return result;
        }

        /// <summary>
        /// Generates a single-continent heightmap with radial falloff (for Pangaea preset).
        /// </summary>
        public float[,] GenerateSingleContinent()
        {
            float[,] heightmap = GenerateBase();
            MathUtils.ApplyRadialFalloff(heightmap, 2.5f);
            MathUtils.Normalize(heightmap);
            return heightmap;
        }

        /// <summary>
        /// Generates an archipelago-style heightmap with many small islands.
        /// Uses high-frequency noise and aggressive sea level.
        /// </summary>
        public float[,] GenerateArchipelago()
        {
            int width = _config.Width;
            int height = _config.Height;
            var map = new float[width, height];
            var islandNoise = new PerlinNoise(_config.Seed + 1);

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    // High-frequency base terrain
                    float base1 = _noise.FBm(x, y, 4, 0.5f, 2.5f, 0.015f);
                    // Secondary island spots
                    float spots = islandNoise.FBm(x, y, 3, 0.6f, 2.0f, 0.005f);
                    // Combine: spots create island clusters
                    float val = base1 * 0.5f + spots * 0.5f;
                    // Push most terrain below sea level for many islands
                    map[x, y] = val - 0.15f;
                }
            }

            MathUtils.ApplyRadialFalloff(map, 2f);
            MathUtils.Normalize(map);
            return map;
        }
    }
}
