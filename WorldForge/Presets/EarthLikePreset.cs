using WorldForge.Config;

namespace WorldForge.Presets
{
    /// <summary>
    /// Earth-like world with multiple continents, varied biomes, and realistic geography.
    /// </summary>
    public class EarthLikePreset : PresetBase
    {
        public override string Name => "Earth-like";
        public override string Description => "Multiple continents with diverse biomes, mountain ranges, and river systems.";

        public override GeneratorConfig CreateConfig(int seed)
        {
            return new GeneratorConfig
            {
                Seed = seed,
                Width = 256,
                Height = 256,
                ContinentCount = 5,
                SeaLevel = 0.42f,
                OceanPercentage = 0.6f,
                MountainDensity = 0.5f,
                RiverDensity = 0.6f,
                MaxRivers = 25,
                NoiseOctaves = 6,
                NoisePersistence = 0.5f,
                NoiseLacunarity = 2.0f,
                NoiseScale = 0.008f,
                ContinentDistortionStrength = 30f,
                PlaceCivilizations = true,
                CivilizationCount = 6
            };
        }
    }
}
