using WorldForge.Config;

namespace WorldForge.Presets
{
    /// <summary>
    /// Archipelago world with many small islands scattered across a vast ocean.
    /// </summary>
    public class ArchipelagoPreset : PresetBase
    {
        public override string Name => "Archipelago";
        public override string Description => "Dozens of small islands in a vast ocean. Naval gameplay and island-hopping.";

        public override GeneratorConfig CreateConfig(int seed)
        {
            return new GeneratorConfig
            {
                Seed = seed,
                Width = 256,
                Height = 256,
                ContinentCount = 15,
                SeaLevel = 0.55f,
                OceanPercentage = 0.75f,
                MountainDensity = 0.3f,
                RiverDensity = 0.2f,
                MaxRivers = 10,
                NoiseOctaves = 5,
                NoisePersistence = 0.6f,
                NoiseLacunarity = 2.5f,
                NoiseScale = 0.015f,
                ContinentDistortionStrength = 15f,
                PlaceCivilizations = true,
                CivilizationCount = 8
            };
        }
    }
}
