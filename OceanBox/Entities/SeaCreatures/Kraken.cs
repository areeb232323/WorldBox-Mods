using System;
using System.Collections.Generic;

namespace OceanBox.Entities.SeaCreatures
{
    /// <summary>
    /// Boss-tier sea creature. The Kraken is a massive multi-tile entity that
    /// attacks ships and coastal cities. It has unique attack patterns including
    /// tentacle grabs and ink clouds. Can be summoned via god power or spawns
    /// as a rare random event in deep ocean.
    /// </summary>
    public class Kraken : SeaCreatureBase
    {
        public enum KrakenAttack
        {
            TentacleGrab,
            InkCloud,
            BodySlam,
            Submerge
        }

        public float AttackDamage { get; set; }
        public int AttackRange { get; set; }
        public int SpriteSize { get; set; }
        public bool IsSubmerged { get; private set; }
        public int RageLevel { get; private set; }

        private KrakenAttack _currentAttack;
        private int _attackCooldown;
        private int _submergeCooldown;
        private int _submergeTimer;
        private int _targetX, _targetY;
        private bool _hasTarget;
        private Random _rng;

        /// <summary>Tiles occupied by the Kraken (multi-tile entity).</summary>
        public List<(int x, int y)> OccupiedTiles { get; private set; }

        public Kraken(int startX, int startY, int seed)
        {
            Id = "oceanbox_kraken";
            DisplayName = "Kraken";
            TileX = startX;
            TileY = startY;
            MaxHealth = 2000f;
            Health = MaxHealth;
            Speed = 0.5f;
            AttackDamage = 100f;
            AttackRange = 8;
            SpriteSize = 3; // 3x3 tiles
            RageLevel = 0;
            _rng = new Random(seed);
            OccupiedTiles = new List<(int, int)>();
            UpdateOccupiedTiles();
        }

        public override void Update()
        {
            if (_attackCooldown > 0) _attackCooldown--;
            if (_submergeCooldown > 0) _submergeCooldown--;

            if (IsSubmerged)
            {
                _submergeTimer--;
                if (_submergeTimer <= 0)
                    Resurface();
                return;
            }

            switch (CurrentState)
            {
                case AIState.Idle:
                    ScanForTargets();
                    if (_rng.NextDouble() < 0.01)
                        CurrentState = AIState.Wandering;
                    break;
                case AIState.Wandering:
                    Wander();
                    ScanForTargets();
                    break;
                case AIState.Hunting:
                    Hunt();
                    break;
                case AIState.Fleeing:
                    Submerge();
                    break;
            }

            UpdateOccupiedTiles();
        }

        /// <summary>
        /// Initiates a specific attack pattern at the target location.
        /// </summary>
        public void Attack(int targetX, int targetY, KrakenAttack attackType)
        {
            if (_attackCooldown > 0) return;

            _currentAttack = attackType;
            var manager = Core.OceanManager.Instance;

            switch (attackType)
            {
                case KrakenAttack.TentacleGrab:
                    // Grab and damage the nearest ship
                    if (manager != null)
                    {
                        var target = FindNearestShip(targetX, targetY, 5f);
                        if (target != null)
                            target.TakeDamage(AttackDamage);
                    }
                    _attackCooldown = 15;
                    break;

                case KrakenAttack.InkCloud:
                    // AoE damage to all ships in range
                    if (manager != null)
                        DamageShipsInRadius(targetX, targetY, 6, AttackDamage * 0.3f);
                    _attackCooldown = 30;
                    break;

                case KrakenAttack.BodySlam:
                    // Heavy area damage around self
                    if (manager != null)
                        DamageShipsInRadius(TileX, TileY, 4, AttackDamage * 1.5f);
                    _attackCooldown = 25;
                    break;

                case KrakenAttack.Submerge:
                    Submerge();
                    break;
            }
        }

        public override void TakeDamage(float amount)
        {
            if (IsSubmerged) return; // Invulnerable while submerged
            base.TakeDamage(amount);
            RageLevel = (int)((1f - Health / MaxHealth) * 10);

            if (Health > 0 && Health < MaxHealth * 0.3f && _submergeCooldown <= 0)
            {
                Submerge();
                _submergeCooldown = 100;
            }
        }

        protected override void OnDeath()
        {
            // Kraken death handled by base OnDeath (setAlive(false))
            base.OnDeath();
        }

        private void Wander()
        {
            if (_rng.NextDouble() < 0.7) return; // Slow mover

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

        private void Hunt()
        {
            if (!_hasTarget)
            {
                CurrentState = AIState.Wandering;
                return;
            }

            MoveToward(_targetX, _targetY);

            int dist = Math.Abs(TileX - _targetX) + Math.Abs(TileY - _targetY);
            if (dist <= AttackRange && _attackCooldown <= 0)
            {
                KrakenAttack attack = RageLevel > 5 ? KrakenAttack.BodySlam : KrakenAttack.TentacleGrab;
                Attack(_targetX, _targetY, attack);
            }
        }

        private void ScanForTargets()
        {
            var manager = Core.OceanManager.Instance;
            if (manager == null) return;

            float bestDist = 30f * 30f;
            int bestX = -1, bestY = -1;

            // Prioritize warships > trade ships > fishing boats
            foreach (var warship in manager.Warships)
            {
                if (warship.CurrentState == Ships.ShipBase.ShipState.Sinking) continue;
                float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                    TileX, TileY, warship.TileX, warship.TileY);
                if (d < bestDist) { bestDist = d; bestX = warship.TileX; bestY = warship.TileY; }
            }
            if (manager.Trade != null)
            {
                foreach (var ship in manager.Trade.TradeShips)
                {
                    if (ship.CurrentState == Ships.ShipBase.ShipState.Sinking) continue;
                    float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                        TileX, TileY, ship.TileX, ship.TileY);
                    if (d < bestDist) { bestDist = d; bestX = ship.TileX; bestY = ship.TileY; }
                }
            }
            if (manager.Fishing != null)
            {
                foreach (var boat in manager.Fishing.FishingBoats)
                {
                    if (boat.CurrentState == Ships.ShipBase.ShipState.Sinking) continue;
                    float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                        TileX, TileY, boat.TileX, boat.TileY);
                    if (d < bestDist) { bestDist = d; bestX = boat.TileX; bestY = boat.TileY; }
                }
            }

            if (bestX >= 0)
            {
                _targetX = bestX;
                _targetY = bestY;
                _hasTarget = true;
                CurrentState = AIState.Hunting;
            }
        }

        private void Submerge()
        {
            IsSubmerged = true;
            _submergeTimer = 50 + _rng.Next(50);
            // Hide the actor while submerged
            if (WrappedActor != null && WrappedActor.isAlive())
                WrappedActor.setAlive(false);
        }

        private void Resurface()
        {
            IsSubmerged = false;
            // Move to a random nearby deep ocean tile
            for (int attempt = 0; attempt < 20; attempt++)
            {
                int nx = TileX + _rng.Next(-20, 21);
                int ny = TileY + _rng.Next(-20, 21);
                if (CanMoveTo(nx, ny))
                {
                    TileX = nx;
                    TileY = ny;
                    break;
                }
            }
            // Re-activate the actor (it was set to !alive during submerge)
            if (WrappedActor != null)
                WrappedActor.setAlive(true);
            SyncActorPosition();
            _hasTarget = false;
            CurrentState = AIState.Wandering;
        }

        private Ships.ShipBase FindNearestShip(int x, int y, float range)
        {
            var manager = Core.OceanManager.Instance;
            if (manager == null) return null;

            Ships.ShipBase best = null;
            float bestDist = range * range;

            foreach (var warship in manager.Warships)
            {
                if (warship.CurrentState == Ships.ShipBase.ShipState.Sinking) continue;
                float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, warship.TileX, warship.TileY);
                if (d < bestDist) { bestDist = d; best = warship; }
            }
            if (manager.Trade != null)
            {
                foreach (var ship in manager.Trade.TradeShips)
                {
                    if (ship.CurrentState == Ships.ShipBase.ShipState.Sinking) continue;
                    float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, ship.TileX, ship.TileY);
                    if (d < bestDist) { bestDist = d; best = ship; }
                }
            }
            if (manager.Fishing != null)
            {
                foreach (var boat in manager.Fishing.FishingBoats)
                {
                    if (boat.CurrentState == Ships.ShipBase.ShipState.Sinking) continue;
                    float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, boat.TileX, boat.TileY);
                    if (d < bestDist) { bestDist = d; best = boat; }
                }
            }
            return best;
        }

        private void DamageShipsInRadius(int centerX, int centerY, int radius, float damage)
        {
            var manager = Core.OceanManager.Instance;
            if (manager == null) return;
            float radiusSq = radius * radius;

            if (manager.Trade != null)
            {
                foreach (var ship in manager.Trade.TradeShips)
                {
                    if (ship.CurrentState == Ships.ShipBase.ShipState.Sinking) continue;
                    float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(centerX, centerY, ship.TileX, ship.TileY);
                    if (d <= radiusSq) ship.TakeDamage(damage);
                }
            }
            if (manager.Fishing != null)
            {
                foreach (var boat in manager.Fishing.FishingBoats)
                {
                    if (boat.CurrentState == Ships.ShipBase.ShipState.Sinking) continue;
                    float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(centerX, centerY, boat.TileX, boat.TileY);
                    if (d <= radiusSq) boat.TakeDamage(damage);
                }
            }
            if (manager.Pirates != null)
            {
                foreach (var pirate in manager.Pirates.Pirates)
                {
                    if (pirate.CurrentState == Ships.ShipBase.ShipState.Sinking) continue;
                    float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(centerX, centerY, pirate.TileX, pirate.TileY);
                    if (d <= radiusSq) pirate.TakeDamage(damage);
                }
            }
            foreach (var warship in manager.Warships)
            {
                if (warship.CurrentState == Ships.ShipBase.ShipState.Sinking) continue;
                float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(centerX, centerY, warship.TileX, warship.TileY);
                if (d <= radiusSq) warship.TakeDamage(damage);
            }
        }

        private void UpdateOccupiedTiles()
        {
            OccupiedTiles.Clear();
            int half = SpriteSize / 2;
            for (int dx = -half; dx <= half; dx++)
                for (int dy = -half; dy <= half; dy++)
                    OccupiedTiles.Add((TileX + dx, TileY + dy));
        }
    }
}
