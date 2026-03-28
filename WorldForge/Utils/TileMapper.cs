using WorldForge.Config;
using WorldForge.Core;

namespace WorldForge.Utils
{
    public static class TileMapper
    {
        /// <summary>
        /// Returns the WorldBox main tile type and optional top (biome) tile type
        /// for a given BiomeType. Verified against decompiled TileLibrary/TopTileLibrary.
        /// </summary>
        public static (string mainType, string topType) BiomeToTileInfo(BiomeType biome)
        {
            switch (biome)
            {
                case BiomeType.DeepOcean: return ("deep_ocean", null);
                case BiomeType.ShallowOcean: return ("close_ocean", null);
                case BiomeType.Beach: return ("sand", null);
                case BiomeType.Grassland: return ("soil_low", null);
                case BiomeType.TemperateForest: return ("soil_high", null);
                case BiomeType.TropicalRainforest: return ("soil_low", "jungle_low");
                case BiomeType.Desert: return ("sand", "desert_low");
                case BiomeType.Savanna: return ("soil_low", "savanna_low");
                case BiomeType.Taiga: return ("soil_high", "permafrost_low");
                case BiomeType.Tundra: return ("soil_low", "permafrost_low");
                case BiomeType.Snow: return ("hills", "snow_block");
                case BiomeType.Mountain: return ("mountains", null);
                case BiomeType.SnowPeak: return ("mountains", "snow_summit");
                default: return ("soil_low", null);
            }
        }

        /// <summary>
        /// Maps a raw heightmap value to a main tile type using config thresholds.
        /// Fallback when biome classification is not available.
        /// </summary>
        public static string HeightToTileType(float height, GeneratorConfig config)
        {
            if (height <= config.DeepOceanThreshold) return "deep_ocean";
            if (height <= config.ShallowOceanThreshold) return "close_ocean";
            if (height <= config.BeachThreshold) return "sand";
            if (height <= config.PlainsThreshold) return "soil_low";
            if (height <= config.HillsThreshold) return "hills";
            if (height <= config.MountainThreshold) return "mountains";
            return "mountains";
        }

        public static void ApplyBiomeToTile(WorldTile tile, BiomeType biome, bool hasRiver)
        {
            if (tile == null)
                return;

            if (hasRiver)
            {
                tile.setTileType("shallow_waters");
                ApplyTopTile(tile, null);
                return;
            }

            var (mainType, topType) = BiomeToTileInfo(biome);
            tile.setTileType(mainType);
            ApplyTopTile(tile, topType);
        }

        public static void ApplyTopTile(WorldTile tile, string topType)
        {
            if (tile == null)
                return;

            if (string.IsNullOrWhiteSpace(topType))
            {
                try
                {
                    tile.setTopTileType(null);
                }
                catch
                {
                    tile.top_type = null;
                }

                return;
            }

            var topTile = AssetManager.top_tiles?.get(topType);
            if (topTile != null)
                tile.setTopTileType(topTile);
        }
    }
}
