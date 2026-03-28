namespace OceanBox.Ecosystem
{
    /// <summary>
    /// Tunable parameters for the NPZD (Nutrients-Phytoplankton-Zooplankton-Detritus)
    /// ocean ecosystem simulation. All values are per NPZD tick (~60 game ticks).
    /// </summary>
    public class NPZDParams
    {
        // Phytoplankton growth
        public float MaxGrowthRate = 0.5f;           // Max phytoplankton growth rate
        public float NutrientHalfSaturation = 0.5f;  // Michaelis-Menten half-saturation constant
        public float OptimalTemperature = 20f;         // Optimal temp for growth (°C)
        public float TemperatureRange = 10f;           // Gaussian spread for temp effect

        // Grazing (zooplankton eating phytoplankton)
        public float MaxGrazingRate = 0.3f;
        public float GrazingHalfSaturation = 0.4f;
        public float GrazingEfficiency = 0.7f;        // Fraction of grazed P that becomes Z

        // Mortality
        public float PhytoplanktonMortality = 0.05f;
        public float ZooplanktonMortality = 0.08f;
        public float FishNaturalMortality = 0.02f;

        // Detritus
        public float RemineralizationRate = 0.1f;     // D -> N recycling rate
        public float EgestionRate = 0.3f;             // Fraction of grazing not assimilated -> D

        // Oxygen
        public float PhotosynthesisO2Rate = 0.4f;     // P production generates O2
        public float RespirationO2Rate = 0.15f;       // Z + F consume O2
        public float DecompositionO2Rate = 0.2f;      // D decomposition consumes O2
        public float O2MixingCoefficient = 0.05f;     // Rate of O2 exchange with atmosphere
        public float O2Saturation = 8.0f;             // Atmospheric equilibrium O2 level
        public float DeadZoneO2Threshold = 2.0f;      // O2 below this = dead zone

        // Fish biomass
        public float FishGrowthRate = 0.1f;           // Fish growth from available P
        public float FishGrowthHalfSat = 1.0f;        // P level for half-max fish growth

        // Diffusion
        public float DiffusionCoefficient = 0.02f;    // 4-neighbor mixing rate per tick
        public float VerticalMixingCoefficient = 0.08f; // Additional nutrient/oxygen exchange from weak stratification
        public float StratificationDiffusionPenalty = 0.6f;
        public float DeepNutrientReservoirRate = 0.18f;
        public float StratificationRelaxation = 0.08f;

        // Nutrient sources
        public float BaseNutrientRunoff = 0.01f;      // Background coastal nutrient input
        public float CityPopulationRunoffFactor = 0.001f; // Per-capita city nutrient contribution
        public float PollutionPerPop = 0.02f;          // Pollution load per unit population

        // Fish
        public float FishFoodEfficiency = 0.3f;       // Efficiency of converting P to fish biomass

        // Simulation
        public float DtClamp = 1.0f;                  // Time step (keep at 1 for Euler stability)
        public int NPZDTickInterval = 60;             // Game ticks between NPZD updates
        public int CellSize = 8;                       // Tiles per grid cell (8x8)
    }
}
