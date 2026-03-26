using System;
using WorldBoxMods.Shared;

namespace WorldForge.Algorithms
{
    /// <summary>
    /// Diamond-Square algorithm for heightmap generation.
    /// Produces more jagged, fractal terrain compared to Perlin noise.
    /// Useful as an alternative or supplementary heightmap source.
    /// Requires a (2^n + 1) sized grid.
    /// </summary>
    public static class DiamondSquare
    {
        /// <summary>
        /// Generates a heightmap using the Diamond-Square algorithm.
        /// </summary>
        /// <param name="size">Must be 2^n + 1 (e.g., 65, 129, 257, 513)</param>
        /// <param name="roughness">Controls terrain roughness (0.0-1.0, higher = rougher)</param>
        /// <param name="seed">Random seed for reproducibility</param>
        public static float[,] Generate(int size, float roughness = 0.5f, int seed = 42)
        {
            if (!IsPowerOfTwoPlusOne(size))
                throw new ArgumentException($"Size must be 2^n + 1, got {size}");

            var map = new float[size, size];
            var rng = new Random(seed);

            // Seed the four corners
            map[0, 0] = (float)rng.NextDouble();
            map[size - 1, 0] = (float)rng.NextDouble();
            map[0, size - 1] = (float)rng.NextDouble();
            map[size - 1, size - 1] = (float)rng.NextDouble();

            int step = size - 1;
            float scale = roughness;

            while (step > 1)
            {
                int half = step / 2;

                // Diamond step: set center of each square to average of corners + noise
                for (int x = half; x < size; x += step)
                {
                    for (int y = half; y < size; y += step)
                    {
                        float avg = (map[x - half, y - half] +
                                     map[x + half, y - half] +
                                     map[x - half, y + half] +
                                     map[x + half, y + half]) / 4f;
                        map[x, y] = avg + RandomOffset(rng, scale);
                    }
                }

                // Square step: set midpoint of each diamond edge
                for (int x = 0; x < size; x += half)
                {
                    for (int y = (x + half) % step; y < size; y += step)
                    {
                        float sum = 0f;
                        int count = 0;

                        if (x - half >= 0) { sum += map[x - half, y]; count++; }
                        if (x + half < size) { sum += map[x + half, y]; count++; }
                        if (y - half >= 0) { sum += map[x, y - half]; count++; }
                        if (y + half < size) { sum += map[x, y + half]; count++; }

                        map[x, y] = sum / count + RandomOffset(rng, scale);
                    }
                }

                step = half;
                scale *= roughness;
            }

            MathUtils.Normalize(map);
            return map;
        }

        /// <summary>
        /// Generates and resamples to an arbitrary target size (not just 2^n+1).
        /// </summary>
        public static float[,] GenerateResampled(int targetWidth, int targetHeight,
                                                   float roughness = 0.5f, int seed = 42)
        {
            int size = NextPowerOfTwoPlusOne(Math.Max(targetWidth, targetHeight));
            float[,] raw = Generate(size, roughness, seed);

            var result = new float[targetWidth, targetHeight];
            float xRatio = (float)(size - 1) / (targetWidth - 1);
            float yRatio = (float)(size - 1) / (targetHeight - 1);

            for (int x = 0; x < targetWidth; x++)
            {
                for (int y = 0; y < targetHeight; y++)
                {
                    float sx = x * xRatio;
                    float sy = y * yRatio;
                    int ix = (int)sx;
                    int iy = (int)sy;
                    float fx = sx - ix;
                    float fy = sy - iy;

                    int ix1 = Math.Min(ix + 1, size - 1);
                    int iy1 = Math.Min(iy + 1, size - 1);

                    float v00 = raw[ix, iy];
                    float v10 = raw[ix1, iy];
                    float v01 = raw[ix, iy1];
                    float v11 = raw[ix1, iy1];

                    result[x, y] = MathUtils.Lerp(
                        MathUtils.LerpUnclamped(v00, v10, fx),
                        MathUtils.LerpUnclamped(v01, v11, fx), fy);
                }
            }

            return result;
        }

        private static float RandomOffset(Random rng, float scale)
        {
            return ((float)rng.NextDouble() * 2f - 1f) * scale;
        }

        private static bool IsPowerOfTwoPlusOne(int n)
        {
            int v = n - 1;
            return v > 0 && (v & (v - 1)) == 0;
        }

        private static int NextPowerOfTwoPlusOne(int n)
        {
            int v = n - 1;
            v |= v >> 1;
            v |= v >> 2;
            v |= v >> 4;
            v |= v >> 8;
            v |= v >> 16;
            return v + 2;
        }
    }
}
