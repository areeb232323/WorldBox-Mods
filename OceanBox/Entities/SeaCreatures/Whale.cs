using System;

namespace OceanBox.Entities.SeaCreatures
{
    /// <summary>
    /// Large, peaceful sea creature that migrates across oceans in long sweeping paths.
    /// Whales are ambient wildlife that add life to the oceans. They avoid ships
    /// and flee from predators.
    /// </summary>
    public class Whale : SeaCreatureBase
    {
        private int _migrationTargetX;
        private int _migrationTargetY;
        private int _migrationCooldown;
        private Random _rng;

        public Whale(int startX, int startY, int seed)
        {
            Id = "oceanbox_whale";
            DisplayName = "Whale";
            TileX = startX;
            TileY = startY;
            MaxHealth = 200f;
            Health = MaxHealth;
            Speed = 0.8f;
            _rng = new Random(seed);
            CurrentState = AIState.Migrating;
            PickNewMigrationTarget();
        }

        public override void Update()
        {
            switch (CurrentState)
            {
                case AIState.Migrating:
                    Migrate();
                    break;
                case AIState.Idle:
                    _migrationCooldown--;
                    if (_migrationCooldown <= 0)
                    {
                        PickNewMigrationTarget();
                        CurrentState = AIState.Migrating;
                    }
                    break;
                case AIState.Fleeing:
                    Flee();
                    break;
            }
        }

        private void Migrate()
        {
            int dx = Math.Sign(_migrationTargetX - TileX);
            int dy = Math.Sign(_migrationTargetY - TileY);

            // Add slight wobble for natural movement
            if (_rng.NextDouble() < 0.3)
            {
                dx += _rng.Next(-1, 2);
                dy += _rng.Next(-1, 2);
                dx = Math.Sign(dx);
                dy = Math.Sign(dy);
            }

            int newX = TileX + dx;
            int newY = TileY + dy;
            if (CanMoveTo(newX, newY))
            {
                TileX = newX;
                TileY = newY;
                SyncActorPosition();
            }

            if (Math.Abs(TileX - _migrationTargetX) < 5 && Math.Abs(TileY - _migrationTargetY) < 5)
            {
                CurrentState = AIState.Idle;
                _migrationCooldown = _rng.Next(50, 150);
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

            if (_rng.NextDouble() < 0.05)
            {
                CurrentState = AIState.Migrating;
                PickNewMigrationTarget();
            }
        }

        private void PickNewMigrationTarget()
        {
            _migrationTargetX = TileX + _rng.Next(-100, 101);
            _migrationTargetY = TileY + _rng.Next(-100, 101);

            // Clamp to map bounds
            if (World.world != null)
            {
                _migrationTargetX = Math.Max(0, Math.Min(MapBox.width - 1, _migrationTargetX));
                _migrationTargetY = Math.Max(0, Math.Min(MapBox.height - 1, _migrationTargetY));
            }
        }
    }
}
