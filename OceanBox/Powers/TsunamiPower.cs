using System;

namespace OceanBox.Powers
{
    /// <summary>
    /// God power that unleashes a tsunami wave from the target point.
    /// The wave radiates outward, flooding land tiles temporarily,
    /// damaging coastal buildings, and pushing ships and creatures away.
    /// </summary>
    public class TsunamiPower
    {
        public int OriginX { get; private set; }
        public int OriginY { get; private set; }
        public float WaveRadius { get; private set; }
        public float MaxRadius { get; }
        public float WaveSpeed { get; }
        public float Damage { get; }
        public bool Active { get; private set; }

        public TsunamiPower(float maxRadius = 40f, float waveSpeed = 2f, float damage = 50f)
        {
            MaxRadius = maxRadius;
            WaveSpeed = waveSpeed;
            Damage = damage;
        }

        /// <summary>
        /// Triggers the tsunami at the given tile position.
        /// </summary>
        public void Trigger(int x, int y)
        {
            OriginX = x;
            OriginY = y;
            WaveRadius = 0f;
            Active = true;
        }

        /// <summary>
        /// Advances the wave each tick. Returns tiles currently hit by the wavefront.
        /// </summary>
        public void Update(Action<int, int, float> onTileHit)
        {
            if (!Active) return;

            WaveRadius += WaveSpeed;
            if (WaveRadius >= MaxRadius)
            {
                Active = false;
                return;
            }

            // Iterate tiles on the wavefront ring
            float innerR = WaveRadius - WaveSpeed;
            int scanRadius = (int)Math.Ceiling(WaveRadius);

            for (int dx = -scanRadius; dx <= scanRadius; dx++)
            {
                for (int dy = -scanRadius; dy <= scanRadius; dy++)
                {
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dist >= innerR && dist <= WaveRadius)
                    {
                        // Damage falls off with distance
                        float falloff = 1f - (dist / MaxRadius);
                        float tileDamage = Damage * falloff;
                        onTileHit(OriginX + dx, OriginY + dy, tileDamage);
                    }
                }
            }
        }
    }
}
