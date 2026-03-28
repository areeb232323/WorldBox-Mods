using System;
using System.Collections.Generic;
using WorldForge.Algorithms;
using WorldForge.Config;

namespace WorldForge.Core
{
    /// <summary>
    /// Generates continent shapes using plate tectonics-inspired Voronoi tessellation
    /// with Perlin noise distortion for organic coastlines.
    /// </summary>
    public class ContinentGenerator
    {
        private readonly GeneratorConfig _config;

        public ContinentGenerator(GeneratorConfig config)
        {
            _config = config;
        }

        /// <summary>
        /// Generates evenly-spaced continent center points using Poisson disk sampling.
        /// </summary>
        public VoronoiDiagram.Site[] GenerateContinentCenters()
        {
            var points = PoissonDiskSampling.GenerateN(
                _config.Width, _config.Height, _config.ContinentCount, _config.Seed);

            var sites = new VoronoiDiagram.Site[points.Count];
            for (int i = 0; i < points.Count; i++)
                sites[i] = new VoronoiDiagram.Site(points[i].X, points[i].Y, i);

            return sites;
        }

        /// <summary>
        /// Per-plate velocity vectors computed during GeneratePlates().
        /// Index by plate ID. Used by MountainChainGenerator to distinguish
        /// convergent (mountain-building) from divergent (rift/trench) boundaries.
        /// </summary>
        public float[] PlateVelocityX { get; private set; }
        public float[] PlateVelocityY { get; private set; }

        /// <summary>
        /// Generates tectonic plate boundaries from continent centers.
        /// Also computes per-plate velocity vectors for convergent/divergent classification.
        /// Returns the Voronoi cell map and detected boundary tiles.
        /// </summary>
        public (int[,] plateMap, bool[,] boundaries) GeneratePlates()
        {
            var sites = GenerateContinentCenters();
            var noise = new PerlinNoise(_config.Seed + 500);
            var voronoi = VoronoiDiagram.GenerateDistorted(
                _config.Width, _config.Height, sites, noise, _config.ContinentDistortionStrength);

            bool[,] boundaries = VoronoiDiagram.DetectBoundaries(voronoi.CellMap);

            // Generate random velocity vector per plate
            var rng = new Random(_config.Seed + 600);
            int plateCount = sites.Length;
            PlateVelocityX = new float[plateCount];
            PlateVelocityY = new float[plateCount];
            for (int i = 0; i < plateCount; i++)
            {
                float angle = (float)(rng.NextDouble() * 2.0 * Math.PI);
                float speed = 0.5f + (float)rng.NextDouble() * 0.5f; // 0.5–1.0
                PlateVelocityX[i] = (float)Math.Cos(angle) * speed;
                PlateVelocityY[i] = (float)Math.Sin(angle) * speed;
            }

            return (voronoi.CellMap, boundaries);
        }

        /// <summary>
        /// Generates continent centers for preset modes.
        /// </summary>
        public VoronoiDiagram.Site[] GenerateSingleContinentCenter()
        {
            return new[]
            {
                new VoronoiDiagram.Site(_config.Width / 2f, _config.Height / 2f, 0)
            };
        }

        /// <summary>
        /// Generates many closely-spaced island centers for archipelago mode.
        /// </summary>
        public VoronoiDiagram.Site[] GenerateArchipelagoCenters(int islandCount = 20)
        {
            var points = PoissonDiskSampling.GenerateN(
                _config.Width, _config.Height, islandCount, _config.Seed);

            var sites = new VoronoiDiagram.Site[points.Count];
            for (int i = 0; i < points.Count; i++)
                sites[i] = new VoronoiDiagram.Site(points[i].X, points[i].Y, i);

            return sites;
        }
    }
}
