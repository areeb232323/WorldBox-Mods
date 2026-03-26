using System;
using WorldForge.Algorithms;
using WorldForge.Config;

namespace WorldForge.Core
{
    /// <summary>
    /// Main orchestrator that chains all generation stages into a complete world.
    /// Pipeline: continents → heightmap → mountains → biomes → rivers → civilizations.
    /// </summary>
    public class WorldGenerator
    {
        private readonly GeneratorConfig _config;

        public WorldGenerator(GeneratorConfig config)
        {
            _config = config;
        }

        /// <summary>
        /// Complete result of world generation containing all terrain data layers.
        /// </summary>
        public class WorldData
        {
            public float[,] Heightmap;
            public BiomeType[,] Biomes;
            public float[,] Temperature;
            public float[,] Moisture;
            public int[,] PlateMap;
            public bool[,] PlateBoundaries;
            public RiverGenerator.RiverResult Rivers;
            public System.Collections.Generic.List<CivPlacer.CivLocation> Civilizations;
            public GeneratorConfig Config;
        }

        /// <summary>
        /// Generates a complete world using the configured parameters.
        /// This is the primary entry point for map generation.
        /// </summary>
        public WorldData Generate()
        {
            var result = new WorldData { Config = _config };

            // Stage 1: Generate continent layout and plate tectonics
            var continentGen = new ContinentGenerator(_config);
            var sites = continentGen.GenerateContinentCenters();
            var (plateMap, boundaries) = continentGen.GeneratePlates();
            result.PlateMap = plateMap;
            result.PlateBoundaries = boundaries;

            // Stage 2: Generate base heightmap shaped by continents
            var heightGen = new HeightmapGenerator(_config);
            result.Heightmap = heightGen.GenerateWithContinents(sites);

            // Stage 3: Apply mountain chains along plate boundaries
            var mountainGen = new MountainChainGenerator(_config);
            mountainGen.ApplyMountains(result.Heightmap, boundaries);
            mountainGen.AddVolcanicPeaks(result.Heightmap, boundaries);

            // Stage 4: Smooth terrain for natural transitions
            result.Heightmap = CellularAutomata.SmoothHeightmap(result.Heightmap, 2);
            WorldBoxMods.Shared.MathUtils.Normalize(result.Heightmap);

            // Stage 5: Generate biome layers
            var biomeMapper = new BiomeMapper(_config);
            result.Temperature = biomeMapper.GenerateTemperatureMap();
            result.Moisture = biomeMapper.GenerateMoistureMap(result.Heightmap);
            result.Biomes = biomeMapper.ClassifyBiomes(
                result.Heightmap, result.Temperature, result.Moisture);

            // Stage 6: Generate rivers
            var riverGen = new RiverGenerator(_config);
            result.Rivers = riverGen.Generate(result.Heightmap);

            // Stage 7: Place civilizations (optional)
            if (_config.PlaceCivilizations)
            {
                var civPlacer = new CivPlacer(_config);
                result.Civilizations = civPlacer.PlaceCivilizations(
                    result.Heightmap, result.Biomes, result.Rivers.RiverWidth);
            }

            return result;
        }

        /// <summary>
        /// Generates a Pangaea-style world (single supercontinent).
        /// </summary>
        public WorldData GeneratePangaea()
        {
            var result = new WorldData { Config = _config };

            var heightGen = new HeightmapGenerator(_config);
            result.Heightmap = heightGen.GenerateSingleContinent();

            // Use a single-cell Voronoi for plate boundaries (ring around continent)
            var continentGen = new ContinentGenerator(_config);
            var (plateMap, boundaries) = continentGen.GeneratePlates();
            result.PlateMap = plateMap;
            result.PlateBoundaries = boundaries;

            var mountainGen = new MountainChainGenerator(_config);
            mountainGen.ApplyMountains(result.Heightmap, boundaries);
            result.Heightmap = CellularAutomata.SmoothHeightmap(result.Heightmap, 2);
            WorldBoxMods.Shared.MathUtils.Normalize(result.Heightmap);

            var biomeMapper = new BiomeMapper(_config);
            result.Temperature = biomeMapper.GenerateTemperatureMap();
            result.Moisture = biomeMapper.GenerateMoistureMap(result.Heightmap);
            result.Biomes = biomeMapper.ClassifyBiomes(
                result.Heightmap, result.Temperature, result.Moisture);

            var riverGen = new RiverGenerator(_config);
            result.Rivers = riverGen.Generate(result.Heightmap);

            if (_config.PlaceCivilizations)
            {
                var civPlacer = new CivPlacer(_config);
                result.Civilizations = civPlacer.PlaceCivilizations(
                    result.Heightmap, result.Biomes, result.Rivers.RiverWidth);
            }

            return result;
        }

        /// <summary>
        /// Generates an archipelago-style world (many small islands).
        /// </summary>
        public WorldData GenerateArchipelago()
        {
            var result = new WorldData { Config = _config };

            var heightGen = new HeightmapGenerator(_config);
            result.Heightmap = heightGen.GenerateArchipelago();

            var continentGen = new ContinentGenerator(_config);
            var (plateMap, boundaries) = continentGen.GeneratePlates();
            result.PlateMap = plateMap;
            result.PlateBoundaries = boundaries;

            result.Heightmap = CellularAutomata.SmoothHeightmap(result.Heightmap, 3);
            WorldBoxMods.Shared.MathUtils.Normalize(result.Heightmap);

            var biomeMapper = new BiomeMapper(_config);
            result.Temperature = biomeMapper.GenerateTemperatureMap();
            result.Moisture = biomeMapper.GenerateMoistureMap(result.Heightmap);
            result.Biomes = biomeMapper.ClassifyBiomes(
                result.Heightmap, result.Temperature, result.Moisture);

            var riverGen = new RiverGenerator(_config);
            result.Rivers = riverGen.Generate(result.Heightmap);

            return result;
        }
    }
}
