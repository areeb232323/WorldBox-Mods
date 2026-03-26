using System;

namespace WorldBoxMods.Shared
{
    /// <summary>
    /// Common math utilities shared across WorldForge and OceanBox.
    /// </summary>
    public static class MathUtils
    {
        /// <summary>
        /// Linearly interpolates between two values.
        /// </summary>
        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Clamp01(t);
        }

        /// <summary>
        /// Unclamped linear interpolation.
        /// </summary>
        public static float LerpUnclamped(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        /// <summary>
        /// Returns the interpolation factor that produces <paramref name="value"/> between <paramref name="a"/> and <paramref name="b"/>.
        /// </summary>
        public static float InverseLerp(float a, float b, float value)
        {
            if (Math.Abs(a - b) < float.Epsilon)
                return 0f;
            return Clamp01((value - a) / (b - a));
        }

        /// <summary>
        /// Remaps a value from one range to another.
        /// </summary>
        public static float Remap(float value, float fromMin, float fromMax, float toMin, float toMax)
        {
            float t = InverseLerp(fromMin, fromMax, value);
            return LerpUnclamped(toMin, toMax, t);
        }

        /// <summary>
        /// Clamps a value between 0 and 1.
        /// </summary>
        public static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        /// <summary>
        /// Clamps a value between min and max.
        /// </summary>
        public static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        /// <summary>
        /// Ken Perlin's improved fade function: 6t^5 - 15t^4 + 10t^3.
        /// Produces smoother interpolation than linear with zero first and second derivatives at 0 and 1.
        /// </summary>
        public static float Fade(float t)
        {
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        /// <summary>
        /// Computes the Euclidean distance between two 2D points.
        /// </summary>
        public static float Distance(float x1, float y1, float x2, float y2)
        {
            float dx = x2 - x1;
            float dy = y2 - y1;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Squared distance (avoids sqrt for comparison purposes).
        /// </summary>
        public static float DistanceSquared(float x1, float y1, float x2, float y2)
        {
            float dx = x2 - x1;
            float dy = y2 - y1;
            return dx * dx + dy * dy;
        }

        /// <summary>
        /// Normalizes an entire 2D float array to the [0, 1] range.
        /// </summary>
        public static void Normalize(float[,] map)
        {
            int width = map.GetLength(0);
            int height = map.GetLength(1);
            float min = float.MaxValue;
            float max = float.MinValue;

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (map[x, y] < min) min = map[x, y];
                    if (map[x, y] > max) max = map[x, y];
                }
            }

            float range = max - min;
            if (range < float.Epsilon) return;

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    map[x, y] = (map[x, y] - min) / range;
                }
            }
        }

        /// <summary>
        /// Applies a radial gradient falloff centered on the map.
        /// Tiles near the edges receive lower values, creating island/continent shapes.
        /// </summary>
        public static void ApplyRadialFalloff(float[,] map, float falloffStrength = 3f)
        {
            int width = map.GetLength(0);
            int height = map.GetLength(1);
            float centerX = width / 2f;
            float centerY = height / 2f;
            float maxDist = Distance(0, 0, centerX, centerY);

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    float dist = Distance(x, y, centerX, centerY) / maxDist;
                    float falloff = 1f - (float)Math.Pow(dist, falloffStrength);
                    falloff = Clamp01(falloff);
                    map[x, y] *= falloff;
                }
            }
        }
    }
}
