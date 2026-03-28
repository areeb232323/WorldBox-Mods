using System;
using OceanBox.Core;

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
        private int _pathRecalcTimer;
        private int _escortRecalcTimer;
        private Random _rng;
        private TradeShip _escortTarget;
        private PatrolState _previousState;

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
            SetPathTo(x, y);
            _pathRecalcTimer = 0;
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

        /// <summary>
        /// Assigns a trade ship to escort. The warship will follow
        /// the trade ship and engage enemies that come within range.
        /// </summary>
        public void AssignEscort(TradeShip target)
        {
            _escortTarget = target;
            _previousState = MilitaryState;
            MilitaryState = PatrolState.Escorting;
            _escortRecalcTimer = 0;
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
                    Patrol();
                    ScanForBlockadeTargets();
                    break;
                case PatrolState.Escorting:
                    EscortTradeShip();
                    break;
            }
        }

        private void EscortTradeShip()
        {
            // If escort target is dead or sunk, return to previous behavior
            if (_escortTarget == null || _escortTarget.CurrentState == ShipState.Sinking)
            {
                _escortTarget = null;
                MilitaryState = _previousState == PatrolState.Escorting
                    ? PatrolState.Patrolling : _previousState;
                return;
            }

            _escortRecalcTimer++;

            // Follow the trade ship — stay within 5 tiles
            float dist = WorldBoxMods.Shared.MathUtils.Distance(
                TileX, TileY, _escortTarget.TileX, _escortTarget.TileY);

            if (dist > 5f)
            {
                if (_escortRecalcTimer > 20 || IsPathComplete())
                {
                    SetPathTo(_escortTarget.TileX, _escortTarget.TileY);
                    _escortRecalcTimer = 0;
                }
                if (!FollowPath())
                    MoveToward(_escortTarget.TileX, _escortTarget.TileY);
            }

            // Scan for enemies near the escort target (15 tile radius)
            ScanForEnemiesNear(_escortTarget.TileX, _escortTarget.TileY, 15f);
        }

        private void Patrol()
        {
            int dx = _rng.Next(-1, 2);
            int dy = _rng.Next(-1, 2);
            int newX = TileX + dx;
            int newY = TileY + dy;

            float dist = WorldBoxMods.Shared.MathUtils.Distance(newX, newY, _patrolCenterX, _patrolCenterY);
            if (dist <= _patrolRadius)
            {
                // Check water before moving
                if (World.world != null)
                {
                    var tile = World.world.GetTile(newX, newY);
                    if (tile != null && tile.Type.ocean)
                    {
                        TileX = newX;
                        TileY = newY;
                        SyncActorPosition();
                    }
                }
            }
            else
            {
                MoveToward(_patrolCenterX, _patrolCenterY);
            }
        }

        private void EngageEnemy()
        {
            _pathRecalcTimer++;
            int dist = Math.Abs(TileX - _targetShipX) + Math.Abs(TileY - _targetShipY);

            if (dist > (int)AttackRange)
            {
                // Close distance using pathfinding
                if (_pathRecalcTimer > 15 || IsPathComplete())
                {
                    SetPathTo(_targetShipX, _targetShipY);
                    _pathRecalcTimer = 0;
                }
                if (!FollowPath())
                    MoveToward(_targetShipX, _targetShipY);

                // Give up if too far from patrol center (don't chase forever)
                float fromHome = WorldBoxMods.Shared.MathUtils.Distance(
                    TileX, TileY, _patrolCenterX, _patrolCenterY);
                if (fromHome > _patrolRadius * 2)
                    ReturnToPreviousState();
            }
            else if (_attackCooldown <= 0)
            {
                // Attack target via combat manager
                var manager = OceanManager.Instance;
                if (manager?.Combat != null)
                {
                    var target = FindTargetShipAt(_targetShipX, _targetShipY);
                    if (target != null)
                        manager.Combat.ResolveAttack(this, target, AttackDamage);
                    else
                    {
                        // Target gone — return to previous behavior
                        ReturnToPreviousState();
                        return;
                    }
                }
                _attackCooldown = 8;
                CrewCount = Math.Max(0, CrewCount - _rng.Next(0, 2));
            }
        }

        private void ReturnToPreviousState()
        {
            MilitaryState = _previousState;
            CurrentState = ShipState.Sailing;
        }

        private ShipBase FindTargetShipAt(int x, int y)
        {
            var manager = OceanManager.Instance;
            if (manager == null) return null;

            float rangeSq = AttackRange * AttackRange;
            float bestDist = rangeSq;
            ShipBase best = null;

            foreach (var ship in manager.GetAllShips())
            {
                if (ship == this) continue;
                if (ship.CurrentState == ShipState.Sinking) continue;
                if (ship.KingdomId == KingdomId) continue;
                float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, ship.TileX, ship.TileY);
                if (d < bestDist) { bestDist = d; best = ship; }
            }
            return best;
        }

        private void ScanForBlockadeTargets()
        {
            var manager = OceanManager.Instance;
            if (manager == null) return;

            float bestDist = 25f * 25f;
            int bestX = -1, bestY = -1;

            // Intercept trade ships heading to the blockaded location
            foreach (var tradeShip in manager.Trade.TradeShips)
            {
                if (tradeShip.CurrentState == ShipState.Sinking) continue;
                if (tradeShip.KingdomId == KingdomId) continue;

                // Check if the trade ship is heading to the blockaded area
                bool headingToBlockade =
                    WorldBoxMods.Shared.MathUtils.DistanceSquared(
                        tradeShip.DestinationCityX, tradeShip.DestinationCityY,
                        _patrolCenterX, _patrolCenterY) < 20f * 20f ||
                    WorldBoxMods.Shared.MathUtils.DistanceSquared(
                        tradeShip.OriginCityX, tradeShip.OriginCityY,
                        _patrolCenterX, _patrolCenterY) < 20f * 20f;

                if (!headingToBlockade) continue;

                float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                    TileX, TileY, tradeShip.TileX, tradeShip.TileY);
                if (d < bestDist) { bestDist = d; bestX = tradeShip.TileX; bestY = tradeShip.TileY; }
            }

            // Also scan for any enemy ships nearby
            if (bestX < 0)
                ScanForEnemiesNear(TileX, TileY, 20f);
            else
            {
                _previousState = PatrolState.Blockading;
                EngageTarget(bestX, bestY);
            }
        }

        private void ScanForEnemies()
        {
            ScanForEnemiesNear(TileX, TileY, 20f);
        }

        private void ScanForEnemiesNear(int centerX, int centerY, float detectRange)
        {
            var manager = OceanManager.Instance;
            if (manager == null) return;

            float bestDist = detectRange * detectRange;
            int bestX = -1, bestY = -1;

            // Scan for pirate ships
            foreach (var pirate in manager.Pirates.Pirates)
            {
                if (pirate.CurrentState == ShipState.Sinking) continue;
                float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                    centerX, centerY, pirate.TileX, pirate.TileY);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestX = pirate.TileX;
                    bestY = pirate.TileY;
                }
            }

            // Scan all ships for enemy kingdom ships (warships and trade ships)
            foreach (var ship in manager.GetAllShips())
            {
                if (ship == this) continue;
                if (ship.CurrentState == ShipState.Sinking) continue;
                if (ship.KingdomId == KingdomId || ship.KingdomId == "pirates") continue;
                float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                    centerX, centerY, ship.TileX, ship.TileY);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestX = ship.TileX;
                    bestY = ship.TileY;
                }
            }

            if (bestX >= 0)
            {
                _previousState = MilitaryState;
                EngageTarget(bestX, bestY);
            }
        }

        private void Repair()
        {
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
            if (Health > 0)
            {
                CrewCount = Math.Max(0, CrewCount - (int)(amount / 10));
                if (CrewCount <= 0)
                {
                    CurrentState = ShipState.Sinking;
                    OnSink();
                }
            }
        }
    }
}
