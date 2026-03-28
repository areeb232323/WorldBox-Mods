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
        public float LastDeliveredPlunder { get; private set; }
        public int CoveX { get; set; }
        public int CoveY { get; set; }
        public PirateAction Action { get; set; }

        private int _targetX, _targetY;
        private int _raidTimer;
        private int _attackCooldown;
        private int _pathRecalcTimer;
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
            SetPathTo(x, y);
            _pathRecalcTimer = 0;
        }

        /// <summary>
        /// Orders the pirate to raid a coastal city.
        /// </summary>
        public void RaidCity(int cityX, int cityY)
        {
            _targetX = cityX;
            _targetY = cityY;
            Action = PirateAction.Raiding;
            SetPathTo(cityX, cityY);
            _pathRecalcTimer = 0;
        }

        private void Lurk()
        {
            // Wander near cove, checking water tiles
            int dx = _rng.Next(-1, 2);
            int dy = _rng.Next(-1, 2);
            int newX = TileX + dx;
            int newY = TileY + dy;
            float dist = WorldBoxMods.Shared.MathUtils.Distance(newX, newY, CoveX, CoveY);
            if (dist < 25)
            {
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
        }

        private void Hunt()
        {
            _pathRecalcTimer++;

            // Recalculate path periodically (moving target)
            if (_pathRecalcTimer > 15 || IsPathComplete())
            {
                SetPathTo(_targetX, _targetY);
                _pathRecalcTimer = 0;
            }

            if (!FollowPath())
                MoveToward(_targetX, _targetY);

            int dist = Math.Abs(TileX - _targetX) + Math.Abs(TileY - _targetY);
            if (dist <= 2 && _attackCooldown <= 0)
            {
                // Attack nearby target ship
                var manager = Core.OceanManager.Instance;
                if (manager != null)
                {
                    var target = FindNearestTargetShip(manager);
                    if (target != null)
                    {
                        target.TakeDamage(AttackDamage);
                        Plunder += 5f;
                    }
                }
                _attackCooldown = 6;
            }

            if (Plunder >= CargoCapacity)
            {
                Action = PirateAction.Retreating;
                SetPathTo(CoveX, CoveY);
                _pathRecalcTimer = 0;
            }
        }

        private ShipBase FindNearestTargetShip(Core.OceanManager manager)
        {
            ShipBase best = null;
            float bestDist = 5f * 5f;

            if (manager.Trade != null)
            {
                foreach (var ship in manager.Trade.TradeShips)
                {
                    if (ship.CurrentState == ShipState.Sinking) continue;
                    float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(TileX, TileY, ship.TileX, ship.TileY);
                    if (d < bestDist) { bestDist = d; best = ship; }
                }
            }
            if (manager.Fishing != null)
            {
                foreach (var boat in manager.Fishing.FishingBoats)
                {
                    if (boat.CurrentState == ShipState.Sinking || boat.CurrentState == ShipState.Docked) continue;
                    float d = WorldBoxMods.Shared.MathUtils.DistanceSquared(TileX, TileY, boat.TileX, boat.TileY);
                    if (d < bestDist) { bestDist = d; best = boat; }
                }
            }
            return best;
        }

        private void Raid()
        {
            _pathRecalcTimer++;

            if (!FollowPath())
            {
                if (_pathRecalcTimer > 30 || IsPathComplete())
                {
                    SetPathTo(_targetX, _targetY);
                    _pathRecalcTimer = 0;
                }
                if (IsPathComplete())
                    MoveToward(_targetX, _targetY);
            }

            if (Math.Abs(TileX - _targetX) <= 3 && Math.Abs(TileY - _targetY) <= 3)
            {
                Action = PirateAction.Plundering;
                _raidTimer = 20;

                // Steal resources from the nearest city
                if (World.world != null)
                {
                    foreach (City city in World.world.cities.list)
                    {
                        var tile = city.getTile();
                        if (tile == null) continue;
                        float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                            TileX, TileY, tile.x, tile.y);
                        if (dist < 10f * 10f)
                        {
                            city.takeResource("gold", 20);
                            Plunder += 20f;
                            break;
                        }
                    }
                }
            }
        }

        private void Retreat()
        {
            _pathRecalcTimer++;

            if (!FollowPath())
            {
                if (_pathRecalcTimer > 30 || IsPathComplete())
                {
                    SetPathTo(CoveX, CoveY);
                    _pathRecalcTimer = 0;
                }
                if (IsPathComplete())
                    MoveToward(CoveX, CoveY);
            }

            if (Math.Abs(TileX - CoveX) <= 2 && Math.Abs(TileY - CoveY) <= 2)
            {
                LastDeliveredPlunder = Plunder;
                Plunder = 0;
                Health = Math.Min(MaxHealth, Health + MaxHealth * 0.3f);
                Action = PirateAction.Lurking;
            }
        }

        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            if (Health > 0 && Health < MaxHealth * 0.3f)
            {
                Action = PirateAction.Retreating;
                SetPathTo(CoveX, CoveY);
                _pathRecalcTimer = 0;
            }
        }

        public float ConsumeDeliveredPlunder()
        {
            float delivered = LastDeliveredPlunder;
            LastDeliveredPlunder = 0f;
            return delivered;
        }
    }
}
