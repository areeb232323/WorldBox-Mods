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
        public enum PreviewMode
        {
            Biomes,
            Temperature,
            Moisture,
            Elevation
        }

        public Texture2D PreviewTexture { get; private set; }

        /// <summary>
        /// Renders the world data to a preview texture of the given size.
        /// </summary>
        /// <param name="worldData">Generated world data</param>
        /// <param name="previewSize">Texture resolution (square)</param>
        public void RenderPreview(WorldGenerator.WorldData worldData, int previewSize = 200, PreviewMode mode = PreviewMode.Biomes)
        {
            if (worldData?.Heightmap == null)
                return;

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

                    Color color = GetPreviewColor(worldData, mx, my, mode);

                    PreviewTexture.SetPixel(px, previewSize - 1 - py, color);
                }
            }

            PreviewTexture.Apply();
        }

        private static Color GetPreviewColor(WorldGenerator.WorldData worldData, int x, int y, PreviewMode mode)
        {
            switch (mode)
            {
                case PreviewMode.Temperature:
                    return TemperatureToColor(worldData.Temperature?[x, y] ?? 0f);
                case PreviewMode.Moisture:
                    return MoistureToColor(worldData.Moisture?[x, y] ?? 0f);
                case PreviewMode.Elevation:
                    return ElevationToColor(worldData.Heightmap[x, y]);
                default:
                    Color color = worldData.Biomes != null ? BiomeToColor(worldData.Biomes[x, y]) : ElevationToColor(worldData.Heightmap[x, y]);
                    if (worldData.Rivers?.RiverWidth != null
                        && x < worldData.Rivers.RiverWidth.GetLength(0)
                        && y < worldData.Rivers.RiverWidth.GetLength(1)
                        && worldData.Rivers.RiverWidth[x, y] > 0)
                    {
                        color = new Color(0.1f, 0.2f, 0.6f);
                    }

                    return color;
            }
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

        private static Color TemperatureToColor(float value)
        {
            value = Mathf.Clamp01(value);
            if (value < 0.35f)
                return Color.Lerp(new Color(0.08f, 0.22f, 0.72f), new Color(0.52f, 0.8f, 0.96f), value / 0.35f);
            if (value < 0.7f)
                return Color.Lerp(new Color(0.52f, 0.8f, 0.96f), new Color(0.98f, 0.86f, 0.33f), (value - 0.35f) / 0.35f);
            return Color.Lerp(new Color(0.98f, 0.86f, 0.33f), new Color(0.82f, 0.22f, 0.12f), (value - 0.7f) / 0.3f);
        }

        private static Color MoistureToColor(float value)
        {
            value = Mathf.Clamp01(value);
            if (value < 0.4f)
                return Color.Lerp(new Color(0.76f, 0.62f, 0.28f), new Color(0.57f, 0.74f, 0.29f), value / 0.4f);
            if (value < 0.75f)
                return Color.Lerp(new Color(0.57f, 0.74f, 0.29f), new Color(0.17f, 0.56f, 0.25f), (value - 0.4f) / 0.35f);
            return Color.Lerp(new Color(0.17f, 0.56f, 0.25f), new Color(0.08f, 0.31f, 0.2f), (value - 0.75f) / 0.25f);
        }

        private static Color ElevationToColor(float value)
        {
            value = Mathf.Clamp01(value);
            if (value < 0.28f)
                return Color.Lerp(new Color(0.04f, 0.12f, 0.38f), new Color(0.14f, 0.38f, 0.68f), value / 0.28f);
            if (value < 0.46f)
                return Color.Lerp(new Color(0.78f, 0.72f, 0.44f), new Color(0.42f, 0.64f, 0.28f), (value - 0.28f) / 0.18f);
            if (value < 0.78f)
                return Color.Lerp(new Color(0.42f, 0.64f, 0.28f), new Color(0.46f, 0.36f, 0.25f), (value - 0.46f) / 0.32f);
            return Color.Lerp(new Color(0.46f, 0.36f, 0.25f), new Color(0.93f, 0.94f, 0.97f), (value - 0.78f) / 0.22f);
        }
    }
}
