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

        public void Restore(int x, int y, int ticksRemaining)
        {
            Trigger(x, y);
            TicksRemaining = Math.Max(1, Math.Min(Duration, ticksRemaining));
        }

        /// <summary>
        /// Updates the whirlpool. Calls onPull for each entity that should be affected.
        /// </summary>
        public void Update(Action<int, int, int, int, float> onPull)
        {
            if (!Active) return;

            TicksRemaining--;

            if (onPull == null)
                return;

            for (int dx = -Radius; dx <= Radius; dx++)
            {
                for (int dy = -Radius; dy <= Radius; dy++)
                {
                    int x = CenterX + dx;
                    int y = CenterY + dy;
                    var effect = GetPullEffect(x, y);
                    if (effect.damage <= 0f)
                        continue;

                    onPull(x, y, effect.dx, effect.dy, effect.damage);
                }
            }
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

        public float GetAvoidancePenalty(int x, int y)
        {
            float dist = (float)Math.Sqrt(
                (x - CenterX) * (x - CenterX) +
                (y - CenterY) * (y - CenterY));

            if (dist > Radius + 1f)
                return 0f;

            if (dist <= 1f)
                return 250f;

            float proximity = 1f - Math.Min(1f, dist / Radius);
            return 18f + proximity * 48f;
        }
    }
}
