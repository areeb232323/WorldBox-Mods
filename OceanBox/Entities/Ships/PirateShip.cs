using System;

namespace OceanBox.Entities.Ships
{
    /// <summary>
    /// Pirate ships are hostile antagonist vessels that spawn from hidden coves.
    /// They attack trade ships and fishing boats, raid coastal cities, and
    /// accumulate plunder that grows their fleet. They belong to no kingdom.
    /// </summary>
    public class PirateShip : ShipBase
    {
        public enum PirateAction
        {
            Lurking,
            Hunting,
            Raiding,
            Plundering,
            Retreating
        }

        public float AttackDamage { get; set; }
        public float Plunder { get; set; }
        public int CoveX { get; set; }
        public int CoveY { get; set; }
        public PirateAction Action { get; set; }

        private int _targetX, _targetY;
        private int _raidTimer;
        private int _attackCooldown;
        private Random _rng;

        public PirateShip(int coveX, int coveY, int seed)
        {
            Id = "oceanbox_pirate_ship";
            DisplayName = "Pirate Ship";
            TileX = coveX;
            TileY = coveY;
            CoveX = coveX;
            CoveY = coveY;
            MaxHealth = 80f;
            Health = MaxHealth;
            Speed = 2.5f;
            AttackDamage = 20f;
            CargoCapacity = 40;
            KingdomId = "pirates";
            _rng = new Random(seed);
            Action = PirateAction.Lurking;
            CurrentState = ShipState.Sailing;
        }

        public override void Update()
        {
            if (_attackCooldown > 0) _attackCooldown--;

            switch (Action)
            {
                case PirateAction.Lurking:
                    Lurk();
                    break;
                case PirateAction.Hunting:
                    Hunt();
                    break;
                case PirateAction.Raiding:
                    Raid();
                    break;
                case PirateAction.Plundering:
                    _raidTimer--;
                    if (_raidTimer <= 0)
                        Action = PirateAction.Retreating;
                    break;
                case PirateAction.Retreating:
                    Retreat();
                    break;
            }
        }

        /// <summary>
        /// Sets a target for the pirate to hunt (trade ship or fishing boat).
        /// </summary>
        public void SetHuntTarget(int x, int y)
        {
            _targetX = x;
            _targetY = y;
            Action = PirateAction.Hunting;
        }

        /// <summary>
        /// Orders the pirate to raid a coastal city.
        /// </summary>
        public void RaidCity(int cityX, int cityY)
        {
            _targetX = cityX;
            _targetY = cityY;
            Action = PirateAction.Raiding;
        }

        private void Lurk()
        {
            // Wander near cove, scanning for targets
            int dx = _rng.Next(-1, 2);
            int dy = _rng.Next(-1, 2);
            float dist = WorldBoxMods.Shared.MathUtils.Distance(TileX + dx, TileY + dy, CoveX, CoveY);
            if (dist < 25)
            {
                TileX += dx;
                TileY += dy;
            }

            // TODO: Scan for nearby trade ships or fishing boats via OceanManager
            // If found, call SetHuntTarget()
        }

        private void Hunt()
        {
            int dx = Math.Sign(_targetX - TileX);
            int dy = Math.Sign(_targetY - TileY);
            TileX += dx;
            TileY += dy;

            int dist = Math.Abs(TileX - _targetX) + Math.Abs(TileY - _targetY);
            if (dist <= 2 && _attackCooldown <= 0)
            {
                // TODO: Attack target ship, steal cargo
                _attackCooldown = 6;
                Plunder += 5f;
            }

            // If cargo full or target destroyed, retreat
            if (Plunder >= CargoCapacity)
                Action = PirateAction.Retreating;
        }

        private void Raid()
        {
            int dx = Math.Sign(_targetX - TileX);
            int dy = Math.Sign(_targetY - TileY);
            TileX += dx;
            TileY += dy;

            if (Math.Abs(TileX - _targetX) <= 3 && Math.Abs(TileY - _targetY) <= 3)
            {
                Action = PirateAction.Plundering;
                _raidTimer = 20;
                // TODO: Damage coastal buildings, steal city resources
            }
        }

        private void Retreat()
        {
            int dx = Math.Sign(CoveX - TileX);
            int dy = Math.Sign(CoveY - TileY);
            TileX += dx;
            TileY += dy;

            if (Math.Abs(TileX - CoveX) <= 2 && Math.Abs(TileY - CoveY) <= 2)
            {
                // Arrived at cove, deposit plunder
                Plunder = 0;
                Health = Math.Min(MaxHealth, Health + MaxHealth * 0.3f);
                Action = PirateAction.Lurking;
            }
        }

        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            if (Health < MaxHealth * 0.3f)
                Action = PirateAction.Retreating;
        }
    }
}
