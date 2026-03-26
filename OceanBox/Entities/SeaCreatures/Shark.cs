using System;

namespace OceanBox.Entities.SeaCreatures
{
    /// <summary>
    /// Predatory sea creature that hunts fish schools and attacks small boats.
    /// Sharks patrol ocean areas and become aggressive when fish or ships are nearby.
    /// They are a natural hazard for fishing boats operating in open water.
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

        /// <summary>
        /// Sets a target for the shark to hunt.
        /// Called by OceanManager when prey is detected nearby.
        /// </summary>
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
            if (CanMoveTo(TileX + dx, TileY + dy))
            {
                TileX += dx;
                TileY += dy;
            }
        }

        private void ScanForPrey()
        {
            if (_huntCooldown > 0) return;
            // TODO: Use OceanManager to find nearby fish schools or small ships
            // within DetectionRange and call SetTarget()
        }

        private void Hunt()
        {
            if (!_hasTarget)
            {
                CurrentState = AIState.Wandering;
                return;
            }

            // Move toward target
            int dx = Math.Sign(_targetX - TileX);
            int dy = Math.Sign(_targetY - TileY);
            if (CanMoveTo(TileX + dx, TileY + dy))
            {
                TileX += dx;
                TileY += dy;
            }

            // Check if reached target
            if (Math.Abs(TileX - _targetX) <= 1 && Math.Abs(TileY - _targetY) <= 1)
            {
                // TODO: Attack the target (fish school or ship)
                _hasTarget = false;
                _huntCooldown = 20;
                CurrentState = AIState.Wandering;
            }
        }

        private void Flee()
        {
            // Sharks rarely flee, but will if near death
            int dx = _rng.Next(-1, 2) * 2;
            int dy = _rng.Next(-1, 2) * 2;
            if (CanMoveTo(TileX + dx, TileY + dy))
            {
                TileX += dx;
                TileY += dy;
            }

            if (Health > MaxHealth * 0.5f)
                CurrentState = AIState.Wandering;
        }

        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            if (Health < MaxHealth * 0.3f)
                CurrentState = AIState.Fleeing;
        }
    }
}
