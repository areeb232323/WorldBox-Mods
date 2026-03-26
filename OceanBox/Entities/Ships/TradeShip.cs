using System;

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
        private bool _outbound;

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
        }

        public override void Update()
        {
            switch (CurrentState)
            {
                case ShipState.Trading:
                    SailRoute();
                    break;
                case ShipState.Docked:
                    ExchangeGoods();
                    break;
                case ShipState.InCombat:
                    // TODO: Attempt to flee combat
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
            int targetX = _outbound ? DestinationCityX : OriginCityX;
            int targetY = _outbound ? DestinationCityY : OriginCityY;

            int dx = Math.Sign(targetX - TileX);
            int dy = Math.Sign(targetY - TileY);
            TileX += dx;
            TileY += dy;

            if (Math.Abs(TileX - targetX) <= 2 && Math.Abs(TileY - targetY) <= 2)
            {
                CurrentState = ShipState.Docked;
            }
        }

        private void ExchangeGoods()
        {
            // TODO: Transfer resources to/from city via WorldBox API
            // Outbound: deliver goods to destination, collect return goods
            // Return: deliver return goods to origin

            if (_outbound)
            {
                // Deliver to destination
                DeliverCargo();
                _outbound = false;
                LoadCargo();
            }
            else
            {
                // Delivered back to origin
                DeliverCargo();
                _outbound = true;
                LoadCargo();
                TripsCompleted++;
            }

            CurrentState = ShipState.Trading;
        }

        private void LoadCargo()
        {
            // TODO: Load resources from current city
            GoldCarried = 10f;
            ResourcesCarried = CargoCapacity * 0.5f;
            CurrentCargo = (int)ResourcesCarried;
        }

        private void DeliverCargo()
        {
            // TODO: Add gold and resources to destination city
            GoldCarried = 0;
            ResourcesCarried = 0;
            CurrentCargo = 0;
        }

        private void FleeToNearestPort()
        {
            // Sail toward the nearest friendly coastal city
            int targetX = OriginCityX;
            int targetY = OriginCityY;
            int dx = Math.Sign(targetX - TileX);
            int dy = Math.Sign(targetY - TileY);
            TileX += dx;
            TileY += dy;

            if (Math.Abs(TileX - targetX) <= 2 && Math.Abs(TileY - targetY) <= 2)
                CurrentState = ShipState.Docked;
        }

        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            if (Health < MaxHealth * 0.4f)
                CurrentState = ShipState.Fleeing;
        }
    }
}
