using WorldForge.Config;

namespace WorldForge.Presets
{
    /// <summary>
    /// Pangaea world with a single massive supercontinent surrounded by ocean.
    /// </summary>
    public class PangaeaPreset : PresetBase
    {
        public override string Name => "Pangaea";
        public override string Description => "One massive supercontinent with inland seas and diverse terrain.";

        public override GeneratorConfig CreateConfig(int seed)
        {
            return new GeneratorConfig
            {
                Seed = seed,
                Width = 256,
                Height = 256,
                ContinentCount = 1,
                SeaLevel = 0.35f,
                OceanPercentage = 0.4f,
                MountainDensity = 0.6f,
                RiverDensity = 0.7f,
                MaxRivers = 30,
                NoiseOctaves = 6,
                NoisePersistence = 0.45f,
                NoiseLacunarity = 2.0f,
                NoiseScale = 0.007f,
                ContinentDistortionStrength = 20f,
                PlaceCivilizations = true,
                CivilizationCount = 6
            };
        }
    }
}
