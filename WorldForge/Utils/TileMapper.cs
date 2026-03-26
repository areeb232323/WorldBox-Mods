using WorldForge.Config;
using WorldForge.Core;

namespace WorldForge.Utils
{
    /// <summary>
    /// Converts WorldForge generation output into WorldBox tile types.
    /// This is the bridge between our algorithm layer and the game's internal API.
    ///
    /// NOTE: The actual WorldBox tile type names (TileLibrary.ocean, etc.) must be
    /// verified via dnSpy decompilation of Assembly-CSharp.dll. The string identifiers
    /// below are placeholders based on community documentation.
    /// </summary>
    public static class TileMapper
    {
        /// <summary>
        /// WorldBox tile type identifiers (to be verified via decompilation).
        /// </summary>
        public static class TileTypes
        {
            public const string DeepOcean = "deep_ocean";
            public const string ShallowOcean = "shallow_ocean";
            public const string Sand = "sand";
            public const string Grass = "grass";
            public const string Forest = "forest";
            public const string Jungle = "jungle";
            public const string Desert = "desert";
            public const string Snow = "snow";
            public const string Mountain = "mountain";
            public const string Savanna = "savanna";
            public const string Tundra = "tundra";
            public const string Taiga = "taiga";
            public const string Hills = "hills";
            public const string Ice = "ice";
        }

        /// <summary>
        /// Maps a BiomeType enum to the corresponding WorldBox tile type string.
        /// </summary>
        public static string BiomeToTileType(BiomeType biome)
        {
            switch (biome)
            {
                case BiomeType.DeepOcean: return TileTypes.DeepOcean;
                case BiomeType.ShallowOcean: return TileTypes.ShallowOcean;
                case BiomeType.Beach: return TileTypes.Sand;
                case BiomeType.Grassland: return TileTypes.Grass;
                case BiomeType.TemperateForest: return TileTypes.Forest;
                case BiomeType.TropicalRainforest: return TileTypes.Jungle;
                case BiomeType.Desert: return TileTypes.Desert;
                case BiomeType.Savanna: return TileTypes.Savanna;
                case BiomeType.Taiga: return TileTypes.Taiga;
                case BiomeType.Tundra: return TileTypes.Tundra;
                case BiomeType.Snow: return TileTypes.Snow;
                case BiomeType.Mountain: return TileTypes.Mountain;
                case BiomeType.SnowPeak: return TileTypes.Ice;
                default: return TileTypes.Grass;
            }
        }

        /// <summary>
        /// Maps a raw heightmap value to a tile type string using config thresholds.
        /// Used as a fallback when biome classification is not available.
        /// </summary>
        public static string HeightToTileType(float height, GeneratorConfig config)
        {
            if (height <= config.DeepOceanThreshold) return TileTypes.DeepOcean;
            if (height <= config.ShallowOceanThreshold) return TileTypes.ShallowOcean;
            if (height <= config.BeachThreshold) return TileTypes.Sand;
            if (height <= config.PlainsThreshold) return TileTypes.Grass;
            if (height <= config.HillsThreshold) return TileTypes.Hills;
            if (height <= config.MountainThreshold) return TileTypes.Mountain;
            return TileTypes.Snow;
        }
    }
}
