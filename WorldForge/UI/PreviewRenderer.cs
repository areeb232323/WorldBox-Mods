using UnityEngine;
using WorldForge.Core;

namespace WorldForge.UI
{
    /// <summary>
    /// Renders a minimap preview of generated world data as a Unity Texture2D.
    /// Color-codes tiles by biome type for quick visual validation before committing.
    /// </summary>
    public class PreviewRenderer
    {
        public Texture2D PreviewTexture { get; private set; }

        /// <summary>
        /// Renders the world data to a preview texture of the given size.
        /// </summary>
        /// <param name="worldData">Generated world data</param>
        /// <param name="previewSize">Texture resolution (square)</param>
        public void RenderPreview(WorldGenerator.WorldData worldData, int previewSize = 200)
        {
            int width = worldData.Heightmap.GetLength(0);
            int height = worldData.Heightmap.GetLength(1);

            if (PreviewTexture == null || PreviewTexture.width != previewSize)
                PreviewTexture = new Texture2D(previewSize, previewSize, TextureFormat.RGBA32, false);

            PreviewTexture.filterMode = FilterMode.Point;

            float xRatio = (float)width / previewSize;
            float yRatio = (float)height / previewSize;

            for (int px = 0; px < previewSize; px++)
            {
                for (int py = 0; py < previewSize; py++)
                {
                    int mx = Mathf.Clamp((int)(px * xRatio), 0, width - 1);
                    int my = Mathf.Clamp((int)(py * yRatio), 0, height - 1);

                    Color color = BiomeToColor(worldData.Biomes[mx, my]);

                    // Overlay rivers in dark blue
                    if (worldData.Rivers != null && worldData.Rivers.RiverWidth[mx, my] > 0)
                        color = new Color(0.1f, 0.2f, 0.6f);

                    PreviewTexture.SetPixel(px, previewSize - 1 - py, color);
                }
            }

            PreviewTexture.Apply();
        }

        /// <summary>
        /// Maps each biome type to a display color for the preview.
        /// </summary>
        private static Color BiomeToColor(BiomeType biome)
        {
            switch (biome)
            {
                case BiomeType.DeepOcean:          return new Color(0.05f, 0.10f, 0.40f);
                case BiomeType.ShallowOcean:       return new Color(0.15f, 0.30f, 0.60f);
                case BiomeType.Beach:              return new Color(0.90f, 0.85f, 0.55f);
                case BiomeType.Desert:             return new Color(0.85f, 0.75f, 0.40f);
                case BiomeType.Savanna:            return new Color(0.70f, 0.75f, 0.30f);
                case BiomeType.Grassland:          return new Color(0.40f, 0.70f, 0.25f);
                case BiomeType.TemperateForest:    return new Color(0.15f, 0.50f, 0.15f);
                case BiomeType.TropicalRainforest: return new Color(0.10f, 0.40f, 0.10f);
                case BiomeType.Taiga:              return new Color(0.20f, 0.40f, 0.30f);
                case BiomeType.Tundra:             return new Color(0.60f, 0.65f, 0.60f);
                case BiomeType.Snow:               return new Color(0.90f, 0.92f, 0.95f);
                case BiomeType.Mountain:           return new Color(0.50f, 0.45f, 0.40f);
                case BiomeType.SnowPeak:           return new Color(0.95f, 0.95f, 0.98f);
                default:                           return Color.magenta;
            }
        }
    }
}
