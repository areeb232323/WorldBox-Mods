using System;

namespace WorldForge.Config
{
    /// <summary>
    /// All configurable parameters for procedural world generation.
    /// Each preset populates an instance of this class with tuned values.
    /// </summary>
    public class GeneratorConfig
    {
        // --- World dimensions ---
        public int Width { get; set; } = 256;
        public int Height { get; set; } = 256;

        // --- Seed ---
        public int Seed { get; set; } = 42;

        // --- Terrain shape ---
        public int NoiseOctaves { get; set; } = 6;
        public float NoisePersistence { get; set; } = 0.5f;
        public float NoiseLacunarity { get; set; } = 2.0f;
        public float NoiseScale { get; set; } = 0.008f;

        // --- Ocean ---
        public float SeaLevel { get; set; } = 0.4f;
        public float OceanPercentage { get; set; } = 0.6f;

        // --- Continents ---
        public int ContinentCount { get; set; } = 4;
        public float ContinentDistortionStrength { get; set; } = 25f;

        // --- Mountains ---
        public float MountainDensity { get; set; } = 0.5f;
        public float MountainHeight { get; set; } = 0.85f;
        public float MountainWidth { get; set; } = 8f;

        // --- Rivers ---
        public float RiverDensity { get; set; } = 0.5f;
        public float RiverSourceThreshold { get; set; } = 0.7f;
        public int MaxRivers { get; set; } = 20;

        // --- Biomes ---
        public float TemperatureBias { get; set; } = 0f;
        public float MoistureBias { get; set; } = 0f;

        // --- Wind and moisture ---
        /// <summary>
        /// Prevailing wind direction in degrees (0 = east, 90 = north, 180 = west, 270 = south).
        /// Default 180 = westerly winds (west-to-east), creating rain shadows on east side of mountains.
        /// </summary>
        public float WindDirection { get; set; } = 180f;
        /// <summary>
        /// How strongly moisture decays over land as wind sweeps across it.
        /// Higher values create drier interiors.
        /// </summary>
        public float WindMoistureDecay { get; set; } = 0.03f;
        /// <summary>
        /// How much moisture is dumped on the windward side of mountains (orographic lift).
        /// </summary>
        public float OrographicLiftStrength { get; set; } = 0.4f;
        /// <summary>
        /// How sharply moisture drops on the leeward side of mountains (rain shadow).
        /// </summary>
        public float RainShadowStrength { get; set; } = 0.6f;

        // --- Civilization placement ---
        public bool PlaceCivilizations { get; set; } = false;
        public int CivilizationCount { get; set; } = 4;
        public float MinCivDistance { get; set; } = 40f;

        // --- Cross-mod world sliders ---
        public float CivilizationDensity { get; set; } = 0.6f;
        public float ChaosLevel { get; set; } = 0.4f;
        public float OceanHealth { get; set; } = 0.7f;
        public float ResourceScarcity { get; set; } = 0.5f;
        public float NavalImportance { get; set; } = 0.6f;
        public float HazardFrequency { get; set; } = 0.3f;

        // --- History and world prelude ---
        public int HistoryYears { get; set; } = 300;
        public float RuinsDensity { get; set; } = 0.6f;
        public int ArtifactCount { get; set; } = 12;
        public bool HistoryContinues { get; set; } = false;

        // --- OceanBox export knobs ---
        public bool SeedOceanNutrients { get; set; } = true;
        public bool GenerateCoralReefs { get; set; } = true;
        public bool GenerateTrenches { get; set; } = true;
        public bool SpawnInitialFishBiomass { get; set; } = true;

        // --- Height thresholds for tile type mapping ---
        public float DeepOceanThreshold { get; set; } = 0.25f;
        public float ShallowOceanThreshold { get; set; } = 0.40f;
        public float BeachThreshold { get; set; } = 0.44f;
        public float PlainsThreshold { get; set; } = 0.60f;
        public float HillsThreshold { get; set; } = 0.75f;
        public float MountainThreshold { get; set; } = 0.85f;
        // Above MountainThreshold = snow peaks

        /// <summary>
        /// Creates a deep copy of this config for preset modification.
        /// </summary>
        public GeneratorConfig Clone()
        {
            return (GeneratorConfig)MemberwiseClone();
        }
    }
}
