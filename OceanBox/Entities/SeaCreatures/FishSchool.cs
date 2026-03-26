using System;

namespace OceanBox.Entities.SeaCreatures
{
    /// <summary>
    /// Ambient fish schools that swim in groups across ocean tiles.
    /// Serve as the primary food source for the fishing economy.
    /// Fish populations regenerate over time but can be depleted by overfishing.
    /// </summary>
    public class FishSchool : SeaCreatureBase
    {
        public int FishCount { get; set; }
        public int MaxFish { get; set; }
        public float RegenerationRate { get; set; }
        private int _ticksSinceHarvest;
        private Random _rng;

        public FishSchool(int startX, int startY, int seed)
        {
            Id = "oceanbox_fish_school";
            DisplayName = "Fish School";
            TileX = startX;
            TileY = startY;
            MaxHealth = 10f;
            Health = MaxHealth;
            Speed = 1.5f;
            MaxFish = 50;
            FishCount = MaxFish;
            RegenerationRate = 0.02f;
            _rng = new Random(seed);
        }

        public override void Update()
        {
            switch (CurrentState)
            {
                case AIState.Wandering:
                    Wander();
                    break;
                case AIState.Fleeing:
                    Flee();
                    break;
                default:
                    CurrentState = AIState.Wandering;
                    break;
            }

            Regenerate();
        }

        /// <summary>
        /// Harvests fish from this school (called by fishing boats).
        /// Returns the number of fish actually caught.
        /// </summary>
        public int Harvest(int amount)
        {
            int caught = Math.Min(amount, FishCount);
            FishCount -= caught;
            _ticksSinceHarvest = 0;

            if (FishCount <= 0)
            {
                CurrentState = AIState.Fleeing;
            }

            return caught;
        }

        /// <summary>
        /// Whether this school has enough fish to be worth targeting.
        /// </summary>
        public bool IsViable => FishCount > MaxFish * 0.1f;

        private void Wander()
        {
            // Move in a random direction, biased toward staying in the same area
            int dx = _rng.Next(-1, 2);
            int dy = _rng.Next(-1, 2);
            if (CanMoveTo(TileX + dx, TileY + dy))
            {
                TileX += dx;
                TileY += dy;
            }
        }

        private void Flee()
        {
            // Move away quickly, then resume wandering after a delay
            int dx = _rng.Next(-2, 3);
            int dy = _rng.Next(-2, 3);
            if (CanMoveTo(TileX + dx, TileY + dy))
            {
                TileX += dx;
                TileY += dy;
            }

            _ticksSinceHarvest++;
            if (_ticksSinceHarvest > 30)
                CurrentState = AIState.Wandering;
        }

        private void Regenerate()
        {
            _ticksSinceHarvest++;
            if (_ticksSinceHarvest > 10 && FishCount < MaxFish)
            {
                FishCount += (int)(MaxFish * RegenerationRate);
                if (FishCount > MaxFish)
                    FishCount = MaxFish;
            }
        }
    }
}
