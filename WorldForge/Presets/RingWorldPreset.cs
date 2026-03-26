using WorldForge.Config;

namespace WorldForge.Presets
{
    /// <summary>
    /// Ring World: a massive ring of land encircling a central ocean, inspired
    /// by Niven's Ringworld concept adapted to 2D. Creates a donut-shaped
    /// continent with varied biomes along its length.
    /// </summary>
    public class RingWorldPreset : PresetBase
    {
        public override string Name => "Ring World";
        public override string Description => "A ring of land surrounding a vast inner sea.";

        public override GeneratorConfig CreateConfig(int seed)
        {
            return new GeneratorConfig
            {
                Seed = seed,
                Width = 256,
                Height = 256,
                ContinentCount = 8,
                SeaLevel = 0.48f,
                OceanPercentage = 0.55f,
                MountainDensity = 0.4f,
                RiverDensity = 0.5f,
                MaxRivers = 20,
                NoiseOctaves = 5,
                NoisePersistence = 0.5f,
                NoiseLacunarity = 2.0f,
                NoiseScale = 0.01f,
                ContinentDistortionStrength = 35f,
                PlaceCivilizations = true,
                CivilizationCount = 8
            };
        }
    }
}
