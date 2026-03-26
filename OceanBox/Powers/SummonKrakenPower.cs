using System;
using OceanBox.Entities.SeaCreatures;

namespace OceanBox.Powers
{
    /// <summary>
    /// God power that summons a Kraken at the target deep ocean tile.
    /// The Kraken attacks nearby ships and sea creatures, creating
    /// chaos in the surrounding waters.
    /// </summary>
    public class SummonKrakenPower
    {
        public float MinDepthRequired { get; } = 0.6f;
        public int CooldownTicks { get; } = 500;
        public int TicksSinceLastUse { get; private set; }
        public bool IsReady => TicksSinceLastUse >= CooldownTicks;

        private Kraken _activeKraken;

        public SummonKrakenPower()
        {
            TicksSinceLastUse = CooldownTicks; // Ready on start
        }

        /// <summary>
        /// Attempts to summon a Kraken at the target tile.
        /// Returns the Kraken if successful, null otherwise.
        /// </summary>
        public Kraken TrySummon(int x, int y, float depth, int seed)
        {
            if (!IsReady) return null;
            if (depth < MinDepthRequired) return null;
            if (_activeKraken != null && _activeKraken.Health > 0) return null;

            _activeKraken = new Kraken(x, y, seed);
            TicksSinceLastUse = 0;
            return _activeKraken;
        }

        /// <summary>
        /// Updates the cooldown timer.
        /// </summary>
        public void Update()
        {
            if (TicksSinceLastUse < CooldownTicks)
                TicksSinceLastUse++;

            if (_activeKraken != null && _activeKraken.Health <= 0)
                _activeKraken = null;
        }
    }
}
