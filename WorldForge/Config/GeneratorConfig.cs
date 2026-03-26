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

        // --- Civilization placement ---
        public bool PlaceCivilizations { get; set; } = false;
        public int CivilizationCount { get; set; } = 4;
        public float MinCivDistance { get; set; } = 40f;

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
