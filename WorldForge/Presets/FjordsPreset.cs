using WorldForge.Config;

namespace WorldForge.Presets
{
    /// <summary>
    /// Fjords: rugged coastlines with deep inlets, tall mountains, and dense forests.
    /// Inspired by Scandinavian geography with high moisture and cold temperatures.
    /// </summary>
    public class FjordsPreset : PresetBase
    {
        public override string Name => "Fjords";
        public override string Description => "Rugged coastlines with deep inlets, tall mountains, and dense boreal forests.";

        public override GeneratorConfig CreateConfig(int seed)
        {
            return new GeneratorConfig
            {
                Seed = seed,
                Width = 256,
                Height = 256,
                ContinentCount = 3,
                SeaLevel = 0.45f,
                OceanPercentage = 0.5f,
                MountainDensity = 0.8f,
                MountainHeight = 0.95f,
                MountainWidth = 12f,
                RiverDensity = 0.8f,
                MaxRivers = 35,
                NoiseOctaves = 7,
                NoisePersistence = 0.55f,
                NoiseLacunarity = 2.2f,
                NoiseScale = 0.012f,
                ContinentDistortionStrength = 40f,
                TemperatureBias = -0.2f,
                MoistureBias = 0.15f,
                PlaceCivilizations = true,
                CivilizationCount = 4
            };
        }
    }
}
