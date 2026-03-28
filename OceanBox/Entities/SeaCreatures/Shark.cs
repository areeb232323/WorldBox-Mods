using System;

namespace OceanBox.Entities.SeaCreatures
{
    /// <summary>
    /// Predatory sea creature that hunts fish schools and attacks small boats.
    /// Sharks patrol ocean areas and become aggressive when fish or ships are nearby.
    /// </summary>
    public class Shark : SeaCreatureBase
    {
        public float AttackDamage { get; set; }
        public int DetectionRange { get; set; }
        private int _targetX;
        private int _targetY;
        private bool _hasTarget;
        private int _huntCooldown;
        private Random _rng;

        public Shark(int startX, int startY, int seed)
        {
            Id = "oceanbox_shark";
            DisplayName = "Shark";
            TileX = startX;
            TileY = startY;
            MaxHealth = 80f;
            Health = MaxHealth;
            Speed = 2.0f;
            AttackDamage = 15f;
            DetectionRange = 20;
            _rng = new Random(seed);
            CurrentState = AIState.Wandering;
        }

        public override void Update()
        {
            switch (CurrentState)
            {
                case AIState.Wandering:
                    Wander();
                    ScanForPrey();
                    break;
                case AIState.Hunting:
                    Hunt();
                    break;
                case AIState.Fleeing:
                    Flee();
                    break;
            }

            if (_huntCooldown > 0)
                _huntCooldown--;
        }

        public void SetTarget(int x, int y)
        {
            _targetX = x;
            _targetY = y;
            _hasTarget = true;
            CurrentState = AIState.Hunting;
        }

        private void Wander()
        {
            int dx = _rng.Next(-1, 2);
            int dy = _rng.Next(-1, 2);
            int newX = TileX + dx;
            int newY = TileY + dy;
            if (CanMoveTo(newX, newY))
            {
                TileX = newX;
                TileY = newY;
                SyncActorPosition();
            }
        }

        private void ScanForPrey()
        {
            if (_huntCooldown > 0) return;

            var manager = Core.OceanManager.Instance;
            if (manager?.Fishing == null) return;

            float bestDist = (float)DetectionRange * DetectionRange;
            int bestX = -1, bestY = -1;

            // Scan fish schools
            foreach (var school in manager.Fishing.FishSchools)
            {
                if (!school.IsViable) continue;
                float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                    TileX, TileY, school.TileX, school.TileY);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestX = school.TileX;
                    bestY = school.TileY;
                }
            }

            // Scan fishing boats (weaker targets)
            foreach (var boat in manager.Fishing.FishingBoats)
            {
                if (boat.CurrentState == Ships.ShipBase.ShipState.Sinking ||
                    boat.CurrentState == Ships.ShipBase.ShipState.Docked) continue;
                float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                    TileX, TileY, boat.TileX, boat.TileY);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestX = boat.TileX;
                    bestY = boat.TileY;
                }
            }

            if (bestX >= 0)
                SetTarget(bestX, bestY);
        }

        private void Hunt()
        {
            if (!_hasTarget)
            {
                CurrentState = AIState.Wandering;
                return;
            }

            MoveToward(_targetX, _targetY);

            if (Math.Abs(TileX - _targetX) <= 1 && Math.Abs(TileY - _targetY) <= 1)
            {
                // Attack nearby targets
                var manager = Core.OceanManager.Instance;
                if (manager?.Fishing != null)
                {
                    // Attack fish school
                    var school = manager.Fishing.FindNearestFishSchool(TileX, TileY, 3f);
                    if (school != null)
                        school.Harvest(5);

                    // Attack fishing boat if in range
                    foreach (var boat in manager.Fishing.FishingBoats)
                    {
                        float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                            TileX, TileY, boat.TileX, boat.TileY);
                        if (d <= 4f)
                        {
                            boat.TakeDamage(AttackDamage);
                            break;
                        }
                    }
                }

                _hasTarget = false;
                _huntCooldown = 20;
                CurrentState = AIState.Wandering;
            }
        }

        private void Flee()
        {
            int dx = _rng.Next(-1, 2) * 2;
            int dy = _rng.Next(-1, 2) * 2;
            int newX = TileX + dx;
            int newY = TileY + dy;
            if (CanMoveTo(newX, newY))
            {
                TileX = newX;
                TileY = newY;
                SyncActorPosition();
            }

            if (Health > MaxHealth * 0.5f)
                CurrentState = AIState.Wandering;
        }

        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            if (Health > 0 && Health < MaxHealth * 0.3f)
                CurrentState = AIState.Fleeing;
        }
    }
}
