using System;

namespace OceanBox.Powers
{
    /// <summary>
    /// God power that raises or lowers the sea floor, changing ocean depth
    /// and potentially creating new islands or submerging coastal land.
    /// </summary>
    public class SeaFloorPower
    {
        public enum Mode
        {
            Raise,
            Lower
        }

        public int BrushRadius { get; set; } = 5;
        public float StrengthPerTick { get; set; } = 0.02f;

        /// <summary>
        /// Applies the sea floor modification at the given center.
        /// Calls onModify for each tile with the depth change amount.
        /// </summary>
        public void Apply(int centerX, int centerY, Mode mode,
                          Action<int, int, float> onModify)
        {
            float sign = mode == Mode.Raise ? -1f : 1f;

            for (int dx = -BrushRadius; dx <= BrushRadius; dx++)
            {
                for (int dy = -BrushRadius; dy <= BrushRadius; dy++)
                {
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist > BrushRadius) continue;

                    // Smooth falloff from center
                    float falloff = 1f - (dist / BrushRadius);
                    falloff = falloff * falloff; // Quadratic falloff
                    float change = sign * StrengthPerTick * falloff;

                    onModify(centerX + dx, centerY + dy, change);
                }
            }
        }
    }
}
