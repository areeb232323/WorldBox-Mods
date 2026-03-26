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
        /// Generates tectonic plate boundaries from continent centers.
        /// Returns the Voronoi cell map and detected boundary tiles.
        /// </summary>
        public (int[,] plateMap, bool[,] boundaries) GeneratePlates()
        {
            var sites = GenerateContinentCenters();
            var noise = new PerlinNoise(_config.Seed + 500);
            var voronoi = VoronoiDiagram.GenerateDistorted(
                _config.Width, _config.Height, sites, noise, _config.ContinentDistortionStrength);

            bool[,] boundaries = VoronoiDiagram.DetectBoundaries(voronoi.CellMap);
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
