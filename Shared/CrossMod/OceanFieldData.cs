namespace WorldBoxMods.Shared.CrossMod
{
    public enum OceanDepthClass
    {
        Land = 0,
        Shelf = 1,
        Pelagic = 2,
        Abyssal = 3
    }

    /// <summary>
    /// Shared ocean field data exported by WorldForge for OceanBox consumption.
    /// When WorldForge generates a world, it populates this with depth/nutrient data
    /// that OceanBox can use to initialize its NPZD grid with better starting conditions.
    /// </summary>
    public static class OceanFieldData
    {
        /// <summary>Whether WorldForge has exported ocean data for the current world.</summary>
        public static bool HasData { get; set; }

        /// <summary>Ocean depth per tile (0 = land, 0-1 = depth below sea level).</summary>
        public static float[,] OceanDepth { get; set; }

        /// <summary>Nutrient runoff potential per tile (higher near river mouths).</summary>
        public static float[,] NutrientRunoff { get; set; }

        /// <summary>Normalized temperature field exported by WorldForge.</summary>
        public static float[,] Temperature { get; set; }

        /// <summary>Normalized moisture field exported by WorldForge.</summary>
        public static float[,] Moisture { get; set; }

        /// <summary>Warm shallow reef-friendly tiles for ecosystem bootstrapping.</summary>
        public static bool[,] CoralMask { get; set; }

        /// <summary>Deep trench-like tiles exported from world generation.</summary>
        public static bool[,] TrenchMask { get; set; }

        /// <summary>Initial fish productivity bias field.</summary>
        public static float[,] InitialFishBias { get; set; }

        /// <summary>Depth class per tile for shelf/pelagic/abyssal initialization.</summary>
        public static OceanDepthClass[,] DepthClass { get; set; }

        /// <summary>Width of the exported data grid.</summary>
        public static int Width { get; set; }

        /// <summary>Height of the exported data grid.</summary>
        public static int Height { get; set; }

        public static void Clear()
        {
            HasData = false;
            OceanDepth = null;
            NutrientRunoff = null;
            Temperature = null;
            Moisture = null;
            CoralMask = null;
            TrenchMask = null;
            InitialFishBias = null;
            DepthClass = null;
            Width = 0;
            Height = 0;
        }
    }
}
