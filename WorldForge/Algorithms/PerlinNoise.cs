using System;

namespace WorldForge.Algorithms
{
    /// <summary>
    /// Improved Perlin noise implementation based on Ken Perlin's 2002 reference.
    /// Supports multi-octave fractal Brownian motion (fBm) for terrain generation.
    /// </summary>
    public class PerlinNoise
    {
        private readonly int[] _permutation;
        private readonly int[] _p;

        /// <summary>
        /// Creates a new Perlin noise generator with the given seed.
        /// The seed determines the permutation table, ensuring reproducible output.
        /// </summary>
        public PerlinNoise(int seed)
        {
            _permutation = new int[256];
            _p = new int[512];

            var rng = new Random(seed);
            for (int i = 0; i < 256; i++)
                _permutation[i] = i;

            // Fisher-Yates shuffle seeded by the user's seed
            for (int i = 255; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                int tmp = _permutation[i];
                _permutation[i] = _permutation[j];
                _permutation[j] = tmp;
            }

            // Duplicate the permutation table to avoid index wrapping
            for (int i = 0; i < 512; i++)
                _p[i] = _permutation[i & 255];
        }

        /// <summary>
        /// Evaluates 2D Perlin noise at the given coordinates.
        /// Returns a value in approximately the [-1, 1] range.
        /// </summary>
        public float Sample(float x, float y)
        {
            // Find unit grid cell containing the point
            int xi = (int)Math.Floor(x) & 255;
            int yi = (int)Math.Floor(y) & 255;

            // Relative position within the cell
            float xf = x - (float)Math.Floor(x);
            float yf = y - (float)Math.Floor(y);

            // Fade curves for interpolation
            float u = Fade(xf);
            float v = Fade(yf);

            // Hash the 4 corners of the cell
            int aa = _p[_p[xi] + yi];
            int ab = _p[_p[xi] + yi + 1];
            int ba = _p[_p[xi + 1] + yi];
            int bb = _p[_p[xi + 1] + yi + 1];

            // Bilinear interpolation of gradient dot products
            float x1 = Lerp(Gradient(aa, xf, yf), Gradient(ba, xf - 1, yf), u);
            float x2 = Lerp(Gradient(ab, xf, yf - 1), Gradient(bb, xf - 1, yf - 1), u);

            return Lerp(x1, x2, v);
        }

        /// <summary>
        /// Generates a fractal Brownian motion (fBm) noise value by layering multiple octaves.
        /// Each octave adds finer detail at decreasing amplitude.
        /// </summary>
        /// <param name="x">X coordinate</param>
        /// <param name="y">Y coordinate</param>
        /// <param name="octaves">Number of noise layers (more = finer detail, default 6)</param>
        /// <param name="persistence">Amplitude multiplier per octave (default 0.5, lower = smoother)</param>
        /// <param name="lacunarity">Frequency multiplier per octave (default 2.0, higher = more detail)</param>
        /// <param name="scale">Base frequency scale (default 1.0, lower = more zoomed in)</param>
        public float FBm(float x, float y, int octaves = 6, float persistence = 0.5f,
                         float lacunarity = 2.0f, float scale = 1.0f)
        {
            float total = 0f;
            float amplitude = 1f;
            float frequency = scale;
            float maxValue = 0f;

            for (int i = 0; i < octaves; i++)
            {
                total += Sample(x * frequency, y * frequency) * amplitude;
                maxValue += amplitude;
                amplitude *= persistence;
                frequency *= lacunarity;
            }

            return total / maxValue;
        }

        /// <summary>
        /// Generates a 2D heightmap using fBm noise.
        /// Output is normalized to the [0, 1] range.
        /// </summary>
        public float[,] GenerateHeightmap(int width, int height, int octaves = 6,
                                           float persistence = 0.5f, float lacunarity = 2.0f,
                                           float scale = 0.01f)
        {
            var map = new float[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    map[x, y] = FBm(x, y, octaves, persistence, lacunarity, scale);
                }
            }

            // Remap from [-1,1] to [0,1]
            WorldBoxMods.Shared.MathUtils.Normalize(map);
            return map;
        }

        /// <summary>
        /// Ken Perlin's improved fade function: 6t^5 - 15t^4 + 10t^3.
        /// </summary>
        private static float Fade(float t)
        {
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        /// <summary>
        /// Computes the dot product of a pseudorandom gradient vector and the distance vector.
        /// Uses the hash to select one of 4 gradient directions.
        /// </summary>
        private static float Gradient(int hash, float x, float y)
        {
            int h = hash & 3;
            float u = h < 2 ? x : y;
            float v = h < 2 ? y : x;
            return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v);
        }
    }
}
