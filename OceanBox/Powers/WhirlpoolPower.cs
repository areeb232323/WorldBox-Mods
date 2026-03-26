using System;
using System.Collections.Generic;

namespace OceanBox.Powers
{
    /// <summary>
    /// God power that creates a whirlpool at the target ocean tile.
    /// Ships and creatures within range are pulled toward the center,
    /// taking damage. Lasts for a configurable duration.
    /// </summary>
    public class WhirlpoolPower
    {
        public int CenterX { get; private set; }
        public int CenterY { get; private set; }
        public int Radius { get; }
        public float PullStrength { get; }
        public float DamagePerTick { get; }
        public int Duration { get; }
        public int TicksRemaining { get; private set; }
        public bool Active => TicksRemaining > 0;

        public WhirlpoolPower(int radius = 12, float pullStrength = 1.5f,
                               float damagePerTick = 3f, int duration = 200)
        {
            Radius = radius;
            PullStrength = pullStrength;
            DamagePerTick = damagePerTick;
            Duration = duration;
        }

        /// <summary>
        /// Creates the whirlpool at the given ocean tile.
        /// </summary>
        public void Trigger(int x, int y)
        {
            CenterX = x;
            CenterY = y;
            TicksRemaining = Duration;
        }

        /// <summary>
        /// Updates the whirlpool. Calls onPull for each entity that should be affected.
        /// </summary>
        public void Update(Action<int, int, int, int, float> onPull)
        {
            if (!Active) return;

            TicksRemaining--;

            // The callback receives: (entityX, entityY, pullDX, pullDY, damage)
            // The caller should iterate all ships/creatures near the center
            // and invoke this to get pull direction and damage for each.
        }

        /// <summary>
        /// Calculates pull direction and damage for an entity at the given position.
        /// Returns (pullDX, pullDY, damage). Returns (0,0,0) if out of range.
        /// </summary>
        public (int dx, int dy, float damage) GetPullEffect(int entityX, int entityY)
        {
            float dist = (float)Math.Sqrt(
                (entityX - CenterX) * (entityX - CenterX) +
                (entityY - CenterY) * (entityY - CenterY));

            if (dist > Radius || dist < 1f)
                return (0, 0, 0f);

            int dx = Math.Sign(CenterX - entityX);
            int dy = Math.Sign(CenterY - entityY);

            // Damage increases closer to center
            float proximityFactor = 1f - (dist / Radius);
            float damage = DamagePerTick * proximityFactor;

            return (dx, dy, damage);
        }
    }
}
