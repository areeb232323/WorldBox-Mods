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
                    // Krakens don't flee, they submerge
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
            switch (attackType)
            {
                case KrakenAttack.TentacleGrab:
                    // Grabs and damages a single ship, holding it in place
                    // TODO: Find nearest ship at target, apply grab effect
                    _attackCooldown = 15;
                    break;
                case KrakenAttack.InkCloud:
                    // Creates an area-of-effect cloud that slows and damages ships
                    // TODO: Create ink cloud tiles in radius around target
                    _attackCooldown = 30;
                    break;
                case KrakenAttack.BodySlam:
                    // Damages all entities in a large area
                    // TODO: Apply area damage around current position
                    _attackCooldown = 25;
                    break;
                case KrakenAttack.Submerge:
                    Submerge();
                    break;
            }
        }

        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            RageLevel = (int)((1f - Health / MaxHealth) * 10);

            // Kraken gets more aggressive as it takes damage
            if (Health < MaxHealth * 0.3f && _submergeCooldown <= 0)
            {
                Submerge();
                _submergeCooldown = 100;
            }
        }

        protected override void OnDeath()
        {
            // TODO: Drop rare loot, create wreckage, achievement trigger
            // Spawn treasure items on nearby tiles
            base.OnDeath();
        }

        private void Wander()
        {
            if (_rng.NextDouble() < 0.7) return; // Slow mover

            int dx = _rng.Next(-1, 2);
            int dy = _rng.Next(-1, 2);
            if (CanMoveTo(TileX + dx, TileY + dy))
            {
                TileX += dx;
                TileY += dy;
            }
        }

        private void Hunt()
        {
            if (!_hasTarget)
            {
                CurrentState = AIState.Wandering;
                return;
            }

            int dx = Math.Sign(_targetX - TileX);
            int dy = Math.Sign(_targetY - TileY);
            if (CanMoveTo(TileX + dx, TileY + dy))
            {
                TileX += dx;
                TileY += dy;
            }

            int dist = Math.Abs(TileX - _targetX) + Math.Abs(TileY - _targetY);
            if (dist <= AttackRange && _attackCooldown <= 0)
            {
                // Choose attack based on rage level
                KrakenAttack attack = RageLevel > 5 ? KrakenAttack.BodySlam : KrakenAttack.TentacleGrab;
                Attack(_targetX, _targetY, attack);
            }
        }

        private void ScanForTargets()
        {
            // TODO: Use OceanManager to find ships or coastal buildings within range
            // Prioritize warships > trade ships > fishing boats > coastal buildings
        }

        private void Submerge()
        {
            IsSubmerged = true;
            // TODO: Make Kraken invisible/invulnerable for a duration
            // Resurface after cooldown at a different location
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
