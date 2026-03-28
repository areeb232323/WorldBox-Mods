using System;
using OceanBox.Systems;
using UnityEngine;

namespace OceanBox.Entities.Ships
{
    /// <summary>
    /// Trade ships connect coastal cities of the same or allied kingdoms,
    /// carrying resources between them for mutual economic benefit.
    /// They follow defined trade routes and can be attacked by pirates or enemies.
    /// </summary>
    public class TradeShip : ShipBase
    {
        public int OriginCityX { get; set; }
        public int OriginCityY { get; set; }
        public int DestinationCityX { get; set; }
        public int DestinationCityY { get; set; }
        public float GoldCarried { get; set; }
        public float ResourcesCarried { get; set; }
        public int TripsCompleted { get; set; }
        public float LastTradeValue { get; set; }
        public TradeSystem.TradeRoute AssignedRoute { get; set; }
        private bool _outbound;
        private int _pathRecalcTimer;
        private int _loadUnloadTimer;
        private const int LoadTicksPerUnit = 2;  // Ticks per cargo unit loaded/unloaded
        private Core.OceanManager.PortRecord _currentPort;

        public TradeShip(int originX, int originY, int destX, int destY, string kingdomId)
        {
            Id = "oceanbox_trade_ship";
            DisplayName = "Trade Ship";
            TileX = originX;
            TileY = originY;
            OriginCityX = originX;
            OriginCityY = originY;
            DestinationCityX = destX;
            DestinationCityY = destY;
            MaxHealth = 50f;
            Health = MaxHealth;
            Speed = 1.5f;
            CargoCapacity = 50;
            KingdomId = kingdomId;
            _outbound = true;
            CurrentState = ShipState.Trading;
            LoadCargo();
            SetPathTo(destX, destY);
        }

        public override void Update()
        {
            switch (CurrentState)
            {
                case ShipState.Trading:
                    SailRoute();
                    break;
                case ShipState.Docking:
                    TryDock();
                    break;
                case ShipState.Unloading:
                    TickUnload();
                    break;
                case ShipState.Loading:
                    TickLoad();
                    break;
                case ShipState.Docked:
                    // Legacy fallback — transition to docking flow
                    ExchangeGoods();
                    break;
                case ShipState.InCombat:
                    break;
                case ShipState.Fleeing:
                    FleeToNearestPort();
                    break;
                case ShipState.Sinking:
                    break;
            }
        }

        private void SailRoute()
        {
            _pathRecalcTimer++;
            int targetX = _outbound ? DestinationCityX : OriginCityX;
            int targetY = _outbound ? DestinationCityY : OriginCityY;

            if (!FollowPath())
            {
                if (_pathRecalcTimer > 30 || IsPathComplete())
                {
                    SetPathTo(targetX, targetY);
                    _pathRecalcTimer = 0;
                }
                if (IsPathComplete())
                    MoveToward(targetX, targetY);
            }

            if (Math.Abs(TileX - targetX) <= 2 && Math.Abs(TileY - targetY) <= 2)
            {
                CurrentState = ShipState.Docking;
                _currentPort = FindPortNear(targetX, targetY);
            }
        }

        private void TryDock()
        {
            if (_currentPort == null)
            {
                // No port record found — fall back to instant exchange
                ExchangeGoods();
                return;
            }

            if (_currentPort.HasFreeDock)
            {
                _currentPort.OccupyDock();
                CurrentState = ShipState.Unloading;
                _loadUnloadTimer = 0;
            }
            else
            {
                // Queue up and wait
                if (!_currentPort.ShipQueue.Contains(GetHashCode()))
                    _currentPort.ShipQueue.Enqueue(GetHashCode());
            }
        }

        private void TickUnload()
        {
            _loadUnloadTimer++;
            int unloadTicks = Math.Max(1, CurrentCargo / 5) * LoadTicksPerUnit;

            if (_loadUnloadTimer >= unloadTicks)
            {
                DeliverCargo();
                CurrentState = ShipState.Loading;
                _loadUnloadTimer = 0;
            }
        }

        private void TickLoad()
        {
            _loadUnloadTimer++;
            int loadTicks = Math.Max(1, CargoCapacity / 5) * LoadTicksPerUnit;

            if (_loadUnloadTimer >= loadTicks)
            {
                if (_outbound)
                {
                    _outbound = false;
                }
                else
                {
                    _outbound = true;
                    TripsCompleted++;
                }

                LoadCargo();

                if (AssignedRoute != null)
                    AssignedRoute.TotalGoldTraded += LastTradeValue;

                // Release dock and dequeue next ship
                if (_currentPort != null)
                {
                    _currentPort.ReleaseDock();
                    _currentPort = null;
                }

                int targetX = _outbound ? DestinationCityX : OriginCityX;
                int targetY = _outbound ? DestinationCityY : OriginCityY;
                SetPathTo(targetX, targetY);
                _pathRecalcTimer = 0;
                CurrentState = ShipState.Trading;
            }
        }

        private void ExchangeGoods()
        {
            if (_outbound)
            {
                DeliverCargo();
                _outbound = false;
                LoadCargo();
            }
            else
            {
                DeliverCargo();
                _outbound = true;
                LoadCargo();
                TripsCompleted++;
            }

            if (AssignedRoute != null)
                AssignedRoute.TotalGoldTraded += LastTradeValue;

            int targetX = _outbound ? DestinationCityX : OriginCityX;
            int targetY = _outbound ? DestinationCityY : OriginCityY;
            SetPathTo(targetX, targetY);
            _pathRecalcTimer = 0;
            CurrentState = ShipState.Trading;
        }

        private Core.OceanManager.PortRecord FindPortNear(int x, int y)
        {
            var manager = Core.OceanManager.Instance;
            if (manager == null) return null;

            Core.OceanManager.PortRecord best = null;
            float bestDist = 20f * 20f;
            foreach (var port in manager.Ports)
            {
                float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, port.TileX, port.TileY);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = port;
                }
            }
            return best;
        }

        private void LoadCargo()
        {
            var sourceCity = FindCityNear(_outbound ? OriginCityX : DestinationCityX,
                                          _outbound ? OriginCityY : DestinationCityY);
            var destCity = FindCityNear(_outbound ? DestinationCityX : OriginCityX,
                                        _outbound ? DestinationCityY : OriginCityY);

            // Gold value scales with source city population
            int sourcePop = sourceCity != null ? sourceCity.zones.Count * 10 : 10;
            GoldCarried = Math.Max(5f, sourcePop * 0.5f);
            ResourcesCarried = CargoCapacity * 0.5f;
            CurrentCargo = (int)ResourcesCarried;

            if (sourceCity != null)
                sourceCity.takeResource("gold", (int)GoldCarried);
        }

        private void DeliverCargo()
        {
            var destCity = FindCityNear(_outbound ? DestinationCityX : OriginCityX,
                                        _outbound ? DestinationCityY : OriginCityY);

            // Profit scales with destination city population and distance
            float dist = WorldBoxMods.Shared.MathUtils.Distance(OriginCityX, OriginCityY, DestinationCityX, DestinationCityY);
            int destPop = destCity != null ? destCity.zones.Count * 10 : 10;
            float distanceBonus = Math.Min(2f, dist / 50f);
            float tradeValue = GoldCarried * (1f + distanceBonus) * (1f + destPop * 0.02f);

            if (destCity != null)
            {
                destCity.addResourcesToRandomStockpile("gold", (int)tradeValue);
                destCity.addResourcesToRandomStockpile("food_wheat", (int)(ResourcesCarried * 0.3f));
                Debug.Log($"[OceanBox] Trade ship delivered {(int)tradeValue}g to {destCity.data.name}");
            }

            // Report gold traded back to the route
            LastTradeValue = tradeValue;

            GoldCarried = 0;
            ResourcesCarried = 0;
            CurrentCargo = 0;
        }

        private City FindCityNear(int x, int y)
        {
            if (World.world == null) return null;
            City nearest = null;
            float nearestDist = 20f * 20f;
            foreach (City city in World.world.cities.list)
            {
                var tile = city.getTile();
                if (tile == null) continue;
                float dist = (tile.x - x) * (tile.x - x) + (tile.y - y) * (tile.y - y);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = city;
                }
            }
            return nearest;
        }

        private void FleeToNearestPort()
        {
            if (!FollowPath())
            {
                if (IsPathComplete())
                {
                    SetPathTo(OriginCityX, OriginCityY);
                }
                if (IsPathComplete())
                    MoveToward(OriginCityX, OriginCityY);
            }

            if (Math.Abs(TileX - OriginCityX) <= 2 && Math.Abs(TileY - OriginCityY) <= 2)
                CurrentState = ShipState.Docked;
        }

        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            if (Health > 0 && Health < MaxHealth * 0.4f)
            {
                CurrentState = ShipState.Fleeing;
                SetPathTo(OriginCityX, OriginCityY);
            }
        }
    }
}
