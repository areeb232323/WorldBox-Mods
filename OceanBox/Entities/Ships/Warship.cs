using System;

namespace OceanBox.Entities.Ships
{
    /// <summary>
    /// Military naval unit spawned by kingdoms with sufficient coastal cities.
    /// Warships patrol waters, engage enemy ships, blockade enemy ports,
    /// and can transport ground troops across water.
    /// </summary>
    public class Warship : ShipBase
    {
        public enum PatrolState
        {
            Patrolling,
            Engaging,
            Blockading,
            Escorting,
            Transporting
        }

        public float AttackDamage { get; set; }
        public float AttackRange { get; set; }
        public int CrewCount { get; set; }
        public int MaxCrew { get; set; }
        public PatrolState MilitaryState { get; set; }

        private int _patrolCenterX;
        private int _patrolCenterY;
        private int _patrolRadius;
        private int _targetShipX;
        private int _targetShipY;
        private int _attackCooldown;
        private Random _rng;

        public Warship(int dockX, int dockY, string kingdomId, int seed)
        {
            Id = "oceanbox_warship";
            DisplayName = "Warship";
            TileX = dockX;
            TileY = dockY;
            MaxHealth = 150f;
            Health = MaxHealth;
            Speed = 1.5f;
            AttackDamage = 25f;
            AttackRange = 5f;
            MaxCrew = 30;
            CrewCount = MaxCrew;
            KingdomId = kingdomId;
            _patrolCenterX = dockX;
            _patrolCenterY = dockY;
            _patrolRadius = 30;
            _rng = new Random(seed);
            MilitaryState = PatrolState.Patrolling;
            CurrentState = ShipState.Sailing;
        }

        public override void Update()
        {
            if (_attackCooldown > 0) _attackCooldown--;

            switch (CurrentState)
            {
                case ShipState.Sailing:
                    UpdateMilitaryBehavior();
                    break;
                case ShipState.InCombat:
                    EngageEnemy();
                    break;
                case ShipState.Docked:
                    Repair();
                    break;
                case ShipState.Sinking:
                    break;
            }
        }

        /// <summary>
        /// Orders the warship to engage a target at the given position.
        /// </summary>
        public void EngageTarget(int x, int y)
        {
            _targetShipX = x;
            _targetShipY = y;
            MilitaryState = PatrolState.Engaging;
            CurrentState = ShipState.InCombat;
        }

        /// <summary>
        /// Orders the warship to blockade a position (enemy port).
        /// </summary>
        public void Blockade(int x, int y)
        {
            _patrolCenterX = x;
            _patrolCenterY = y;
            _patrolRadius = 10;
            MilitaryState = PatrolState.Blockading;
        }

        private void UpdateMilitaryBehavior()
        {
            switch (MilitaryState)
            {
                case PatrolState.Patrolling:
                    Patrol();
                    ScanForEnemies();
                    break;
                case PatrolState.Blockading:
                    Patrol(); // Patrol around blockade point
                    ScanForEnemies();
                    break;
                case PatrolState.Escorting:
                    // TODO: Follow assigned trade ship
                    break;
            }
        }

        private void Patrol()
        {
            // Random movement within patrol radius
            int dx = _rng.Next(-1, 2);
            int dy = _rng.Next(-1, 2);
            int newX = TileX + dx;
            int newY = TileY + dy;

            // Stay within patrol radius
            float dist = WorldBoxMods.Shared.MathUtils.Distance(newX, newY, _patrolCenterX, _patrolCenterY);
            if (dist <= _patrolRadius)
            {
                TileX = newX;
                TileY = newY;
            }
            else
            {
                // Move back toward center
                TileX += Math.Sign(_patrolCenterX - TileX);
                TileY += Math.Sign(_patrolCenterY - TileY);
            }
        }

        private void EngageEnemy()
        {
            int dist = Math.Abs(TileX - _targetShipX) + Math.Abs(TileY - _targetShipY);

            if (dist > (int)AttackRange)
            {
                // Close distance
                TileX += Math.Sign(_targetShipX - TileX);
                TileY += Math.Sign(_targetShipY - TileY);
            }
            else if (_attackCooldown <= 0)
            {
                // Fire!
                // TODO: Apply AttackDamage to target ship via OceanManager
                _attackCooldown = 8;
                CrewCount = Math.Max(0, CrewCount - _rng.Next(0, 2));
            }
        }

        private void ScanForEnemies()
        {
            // TODO: Query OceanManager for enemy ships within detection range
            // If found, engage the closest one
        }

        private void Repair()
        {
            // Slowly repair while docked
            if (Health < MaxHealth)
                Health = Math.Min(MaxHealth, Health + 0.5f);
            if (CrewCount < MaxCrew)
                CrewCount++;

            if (Health >= MaxHealth * 0.8f)
                CurrentState = ShipState.Sailing;
        }

        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            CrewCount = Math.Max(0, CrewCount - (int)(amount / 10));
            if (CrewCount <= 0)
                CurrentState = ShipState.Sinking;
        }
    }
}
