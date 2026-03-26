using WorldForge.Config;

namespace WorldForge.Presets
{
    /// <summary>
    /// Desert Planet: an arid world with vast deserts, sparse oases, and minimal water.
    /// Inspired by Arrakis/Dune. Small seas rather than oceans, extreme heat.
    /// </summary>
    public class DesertPlanetPreset : PresetBase
    {
        public override string Name => "Desert Planet";
        public override string Description => "An arid world of vast deserts with sparse oases and small inland seas.";

        public override GeneratorConfig CreateConfig(int seed)
        {
            return new GeneratorConfig
            {
                Seed = seed,
                Width = 256,
                Height = 256,
                ContinentCount = 2,
                SeaLevel = 0.25f,
                OceanPercentage = 0.2f,
                MountainDensity = 0.3f,
                RiverDensity = 0.1f,
                MaxRivers = 5,
                NoiseOctaves = 5,
                NoisePersistence = 0.45f,
                NoiseLacunarity = 2.0f,
                NoiseScale = 0.006f,
                ContinentDistortionStrength = 15f,
                TemperatureBias = 0.3f,
                MoistureBias = -0.3f,
                PlaceCivilizations = true,
                CivilizationCount = 3
            };
        }
    }
}
