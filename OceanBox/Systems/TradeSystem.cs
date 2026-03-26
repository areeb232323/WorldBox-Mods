using System;
using System.Collections.Generic;
using OceanBox.Config;
using OceanBox.Entities.Ships;

namespace OceanBox.Systems
{
    /// <summary>
    /// Manages maritime trade routes between coastal cities.
    /// Auto-detects trade-worthy city pairs, creates trade ships,
    /// and tracks economic impact of trade on participating cities.
    /// </summary>
    public class TradeSystem
    {
        /// <summary>
        /// Represents an active trade route between two coastal cities.
        /// </summary>
        public class TradeRoute
        {
            public int OriginX, OriginY;
            public int DestinationX, DestinationY;
            public string KingdomId;
            public float TotalGoldTraded;
            public int ShipsAssigned;
            public bool Active;
        }

        private readonly OceanBoxConfig _config;
        private readonly List<TradeRoute> _routes = new List<TradeRoute>();
        private readonly List<TradeShip> _tradeShips = new List<TradeShip>();
        private int _tickCounter;

        public IReadOnlyList<TradeRoute> Routes => _routes;
        public IReadOnlyList<TradeShip> TradeShips => _tradeShips;

        public TradeSystem(OceanBoxConfig config)
        {
            _config = config;
        }

        public void Update()
        {
            _tickCounter++;

            foreach (var ship in _tradeShips)
                ship.Update();

            // Periodically evaluate and create new trade routes
            if (_tickCounter % 200 == 0)
                EvaluateTradeRoutes();

            _tradeShips.RemoveAll(s => s.CurrentState == ShipBase.ShipState.Sinking);
        }

        /// <summary>
        /// Establishes a trade route between two coastal cities.
        /// </summary>
        public TradeRoute CreateRoute(int originX, int originY, int destX, int destY, string kingdomId)
        {
            // Check for existing route
            foreach (var route in _routes)
            {
                if (route.OriginX == originX && route.OriginY == originY &&
                    route.DestinationX == destX && route.DestinationY == destY)
                    return route;
            }

            var newRoute = new TradeRoute
            {
                OriginX = originX, OriginY = originY,
                DestinationX = destX, DestinationY = destY,
                KingdomId = kingdomId,
                Active = true
            };
            _routes.Add(newRoute);

            // Spawn a trade ship for this route
            var ship = new TradeShip(originX, originY, destX, destY, kingdomId);
            _tradeShips.Add(ship);
            newRoute.ShipsAssigned = 1;

            return newRoute;
        }

        /// <summary>
        /// Returns all trade route endpoints for rendering the trade overlay.
        /// </summary>
        public List<(int x1, int y1, int x2, int y2)> GetRouteLines()
        {
            var lines = new List<(int, int, int, int)>();
            foreach (var route in _routes)
            {
                if (route.Active)
                    lines.Add((route.OriginX, route.OriginY, route.DestinationX, route.DestinationY));
            }
            return lines;
        }

        private void EvaluateTradeRoutes()
        {
            // TODO: Use WorldBox API to find coastal city pairs:
            // - Same kingdom or allied kingdoms
            // - Both have docks
            // - Sufficient distance apart (trade must be worthwhile)
            // - Not already connected by a trade route
            // Then call CreateRoute() for viable pairs
        }
    }
}
