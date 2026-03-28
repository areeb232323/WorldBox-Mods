using System;
using System.Collections.Generic;
using OceanBox.Config;
using OceanBox.Core;
using OceanBox.Entities.Ships;
using OceanBox.Utils;
using UnityEngine;

namespace OceanBox.Systems
{
    /// <summary>
    /// Manages maritime trade routes between coastal cities.
    /// Auto-detects trade-worthy city pairs, creates trade ships,
    /// and tracks economic impact of trade on participating cities.
    /// </summary>
    public class TradeSystem
    {
        public enum RouteStatus
        {
            Active,
            Suspended,
            Recompute
        }

        private static int _nextRouteId;

        public class TradeRoute
        {
            public int RouteId;
            public int OriginX, OriginY;
            public int DestinationX, DestinationY;
            public string KingdomId;
            public string OriginCityName;
            public string DestinationCityName;
            public string CargoType = "goods";
            public float ThroughputPerTrip = 10f;
            public float TotalGoldTraded;
            public float RouteValue;
            public float PiracyRisk;
            public float StormExposure;
            public float BlockadePressure;
            public float CargoDemand;
            public float EstimatedProfit;
            public float RecentDisruption;
            public int ShipsAssigned;
            public int EvaluationAge;
            public bool Active;
            public RouteStatus Status = RouteStatus.Active;
            public List<(int x, int y)> PathWaypoints;
        }

        private readonly OceanBoxConfig _config;
        private readonly TradeRouteManager _routeManager;
        private readonly List<TradeRoute> _routes = new List<TradeRoute>();
        private readonly List<TradeShip> _tradeShips = new List<TradeShip>();
        private int _tickCounter;

        public IReadOnlyList<TradeRoute> Routes => _routes;
        public IReadOnlyList<TradeShip> TradeShips => _tradeShips;

        public TradeSystem(OceanBoxConfig config)
        {
            _config = config;
            _routeManager = new TradeRouteManager(config);
        }

        public void Update()
        {
            _tickCounter++;

            foreach (var ship in _tradeShips)
            {
                try { ship.Update(); }
                catch (Exception ex) { Debug.LogError($"[OceanBox] TradeShip update error: {ex.Message}"); }
            }

            if (_tickCounter % 50 == 0)
                RefreshLiveRouteMetrics();

            if (_tickCounter % 100 == 0)
                ValidateRouteWaypoints();

            if (_tickCounter % 200 == 0)
                EvaluateTradeRoutes();

            _tradeShips.RemoveAll(s => s.CurrentState == ShipBase.ShipState.Sinking);
        }

        public void EvaluateNow()
        {
            EvaluateTradeRoutes();
        }

        /// <summary>
        /// Establishes a trade route between two coastal cities.
        /// Spawns a visible trade ship actor on the map.
        /// </summary>
        public TradeRoute CreateRoute(int originX, int originY, int destX, int destY, string kingdomId)
        {
            var route = FindRoute(originX, originY, destX, destY);
            if (route == null)
            {
                route = new TradeRoute
                {
                    RouteId = _nextRouteId++,
                    OriginX = originX,
                    OriginY = originY,
                    DestinationX = destX,
                    DestinationY = destY,
                    KingdomId = kingdomId,
                    Active = true,
                    Status = RouteStatus.Active
                };
                CacheRouteWaypoints(route);
                _routes.Add(route);
            }

            SpawnTradeShip(originX, originY, destX, destY, kingdomId, route);
            return route;
        }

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

        /// <summary>
        /// Scores a potential trade route by city population and distance.
        /// Higher population and moderate distance = more profitable.
        /// </summary>
        private float ScoreRoute(City a, City b, float distance)
        {
            int popA = a.zones.Count * 10;
            int popB = b.zones.Count * 10;
            float popScore = (popA + popB) * 0.5f;
            float distScore = distance > 30f ? Math.Min(2f, distance / 50f) : 0.5f;

            var manager = OceanManager.Instance;
            if (manager == null || World.world == null)
                return popScore * distScore;

            var path = _routeManager.FindTradeRoute(
                (x, y) =>
                {
                    var tile = World.world.GetTile(x, y);
                    return tile != null && tile.Type.ocean;
                },
                MapBox.width, MapBox.height,
                a.getTile().x, a.getTile().y, b.getTile().x, b.getTile().y);

            if (path == null || path.Count == 0)
                return 0f;

            float piracyRisk = manager.CalculateRoutePiracyRisk(path);
            float routeValue = _routeManager.CalculateRouteValue(path, manager.IsDangerousSeaLaneTile);
            float portBonus = 1f + manager.GetPortTierAt(a.getTile().x, a.getTile().y) * 0.15f +
                              manager.GetPortTierAt(b.getTile().x, b.getTile().y) * 0.15f;
            float riskAdjusted = popScore * distScore + routeValue * (1f - piracyRisk * 0.5f);
            return riskAdjusted * portBonus;
        }

        private void EvaluateTradeRoutes()
        {
            if (World.world == null) return;

            var cities = World.world.cities;
            if (cities == null) return;

            // Deactivate unprofitable routes (low gold after sufficient trips)
            foreach (var route in _routes)
            {
                if (!route.Active) continue;
                // Check profitability after at least 3 evaluation cycles (600 ticks)
                if (route.EvaluationAge >= 3 && route.TotalGoldTraded < 20f)
                {
                    route.Active = false;
                    Debug.Log($"[OceanBox] Deactivated unprofitable route ({route.OriginX},{route.OriginY})->({route.DestinationX},{route.DestinationY}): {route.TotalGoldTraded:F0}g");
                }
                route.EvaluationAge++;
            }

            var coastalCities = new List<City>();
            foreach (City city in cities.list)
            {
                if (city.kingdom == null) continue;
                var tile = city.getTile();
                if (tile == null) continue;

                bool isCoastal = false;
                foreach (var zone in city.zones)
                {
                    if (zone.centerTile == null) continue;
                    foreach (var neighbor in zone.centerTile.neighboursAll)
                    {
                        if (neighbor != null && neighbor.Type.ocean)
                        {
                            isCoastal = true;
                            break;
                        }
                    }
                    if (isCoastal) break;
                }

                if (isCoastal)
                    coastalCities.Add(city);
            }

            // Score and sort potential new routes by profitability
            var candidates = new List<(City a, City b, float score, float dist)>();
            for (int i = 0; i < coastalCities.Count; i++)
            {
                for (int j = i + 1; j < coastalCities.Count; j++)
                {
                    var a = coastalCities[i];
                    var b = coastalCities[j];

                    if (a.kingdom != b.kingdom)
                    {
                        if (!a.kingdom.hasAlliance() || a.kingdom.getAlliance() != b.kingdom.getAlliance())
                            continue;
                    }

                    var tileA = a.getTile();
                    var tileB = b.getTile();
                    if (tileA == null || tileB == null) continue;

                    float dist = WorldBoxMods.Shared.MathUtils.Distance(tileA.x, tileA.y, tileB.x, tileB.y);
                    if (dist < 15f || dist > 150f) continue;

                    bool exists = false;
                    foreach (var route in _routes)
                    {
                        if ((route.OriginX == tileA.x && route.OriginY == tileA.y &&
                             route.DestinationX == tileB.x && route.DestinationY == tileB.y) ||
                            (route.OriginX == tileB.x && route.OriginY == tileB.y &&
                             route.DestinationX == tileA.x && route.DestinationY == tileA.y))
                        {
                            exists = true;
                            break;
                        }
                    }
                    if (exists) continue;

                    float score = ScoreRoute(a, b, dist);
                    if (score <= 0f) continue;
                    candidates.Add((a, b, score, dist));
                }
            }

            // Sort by profitability descending, create top routes
            candidates.Sort((x, y) => y.score.CompareTo(x.score));
            int maxNewRoutes = 3;
            for (int i = 0; i < Math.Min(maxNewRoutes, candidates.Count); i++)
            {
                var (a, b, score, dist) = candidates[i];
                var tileA = a.getTile();
                var tileB = b.getTile();
                var route = CreateRoute(tileA.x, tileA.y, tileB.x, tileB.y, a.kingdom.data.id.ToString());
                route.OriginCityName = a.data.name;
                route.DestinationCityName = b.data.name;
                route.RouteValue = score;
                RefreshRouteMetrics(route);
            }

            _routes.RemoveAll(r => !r.Active);
        }

        public TradeRoute RestoreRoute(int originX, int originY, int destX, int destY, string kingdomId,
            float totalGoldTraded, int evaluationAge, bool active)
        {
            var route = FindRoute(originX, originY, destX, destY);
            if (route == null)
            {
                route = new TradeRoute
                {
                    OriginX = originX,
                    OriginY = originY,
                    DestinationX = destX,
                    DestinationY = destY,
                    KingdomId = kingdomId
                };
                _routes.Add(route);
            }

            route.TotalGoldTraded = totalGoldTraded;
            route.EvaluationAge = evaluationAge;
            route.Active = active;
            RefreshRouteMetrics(route);
            return route;
        }

        public TradeRoute FindRoute(int originX, int originY, int destX, int destY)
        {
            foreach (var route in _routes)
            {
                if ((route.OriginX == originX && route.OriginY == originY &&
                     route.DestinationX == destX && route.DestinationY == destY) ||
                    (route.OriginX == destX && route.OriginY == destY &&
                     route.DestinationX == originX && route.DestinationY == originY))
                {
                    return route;
                }
            }

            return null;
        }

        public TradeShip SpawnTradeShip(int originX, int originY, int destX, int destY, string kingdomId,
            TradeRoute route = null, Actor existingActor = null)
        {
            var ship = new TradeShip(originX, originY, destX, destY, kingdomId);
            ship.AssignedRoute = route;
            _tradeShips.Add(ship);

            if (route != null)
                route.ShipsAssigned++;

            if (existingActor != null)
            {
                ship.BindToActor(existingActor);
                return ship;
            }

            if (World.world != null)
            {
                var tile = World.world.GetTile(originX, originY);
                if (tile != null)
                {
                    var actor = World.world.units.spawnNewUnit("oceanbox_trade_ship", tile);
                    ship.BindToActor(actor);
                }
            }

            return ship;
        }

        public City FindBestTradePartner(City sourceCity)
        {
            if (sourceCity?.kingdom == null || World.world?.cities == null) return null;

            City best = null;
            float bestScore = 0f;
            var sourceTile = sourceCity.getTile();
            if (sourceTile == null) return null;

            foreach (City city in World.world.cities.list)
            {
                if (city == sourceCity || city.kingdom == null) continue;
                var tile = city.getTile();
                if (tile == null) continue;

                if (sourceCity.kingdom != city.kingdom)
                {
                    if (!sourceCity.kingdom.hasAlliance() || sourceCity.kingdom.getAlliance() != city.kingdom.getAlliance())
                        continue;
                }

                float dist = WorldBoxMods.Shared.MathUtils.Distance(sourceTile.x, sourceTile.y, tile.x, tile.y);
                if (dist < 15f || dist > 150f) continue;

                float score = ScoreRoute(sourceCity, city, dist);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = city;
                }
            }

            return best;
        }

        /// <summary>
        /// Caches the A* water path for a route so ships can follow waypoints.
        /// </summary>
        private void CacheRouteWaypoints(TradeRoute route)
        {
            if (World.world == null) return;

            var path = _routeManager.FindTradeRoute(
                (x, y) =>
                {
                    var tile = World.world.GetTile(x, y);
                    return tile != null && tile.Type.ocean;
                },
                MapBox.width, MapBox.height,
                route.OriginX, route.OriginY, route.DestinationX, route.DestinationY);

            route.PathWaypoints = path;
        }

        /// <summary>
        /// Checks if any waypoint in a route is now blocked (land appeared where water was).
        /// Marks blocked routes for recomputation.
        /// </summary>
        public void ValidateRouteWaypoints()
        {
            if (World.world == null) return;

            foreach (var route in _routes)
            {
                if (!route.Active || route.PathWaypoints == null) continue;

                bool blocked = false;
                foreach (var (wx, wy) in route.PathWaypoints)
                {
                    var tile = World.world.GetTile(wx, wy);
                    if (tile == null || !tile.Type.ocean)
                    {
                        blocked = true;
                        break;
                    }
                }

                if (blocked)
                {
                    route.Status = RouteStatus.Recompute;
                    CacheRouteWaypoints(route);
                    if (route.PathWaypoints == null || route.PathWaypoints.Count == 0)
                    {
                        route.Status = RouteStatus.Suspended;
                        Debug.Log($"[OceanBox] Route {route.RouteId} suspended: no valid path");
                    }
                    else
                    {
                        route.Status = RouteStatus.Active;
                    }
                }

                // Suspend unprofitable routes
                if (route.Status == RouteStatus.Active && route.EstimatedProfit < 0f && route.EvaluationAge >= 2)
                {
                    route.Status = RouteStatus.Suspended;
                    route.Active = false;
                    Debug.Log($"[OceanBox] Route {route.RouteId} suspended: unprofitable");
                }
            }
        }

        public void ClearState()
        {
            foreach (var ship in _tradeShips)
            {
                if (ship.WrappedActor != null && ship.WrappedActor.isAlive())
                    ship.WrappedActor.setAlive(false);
            }

            _tradeShips.Clear();
            _routes.Clear();
            _tickCounter = 0;
        }

        private void RefreshLiveRouteMetrics()
        {
            for (int i = 0; i < _routes.Count; i++)
                RefreshRouteMetrics(_routes[i]);
        }

        private void RefreshRouteMetrics(TradeRoute route)
        {
            if (route == null)
                return;

            var manager = OceanManager.Instance;
            if (manager == null)
                return;

            var hazard = manager.CalculateDirectHazardProfile(route.OriginX, route.OriginY, route.DestinationX, route.DestinationY);
            route.PiracyRisk = hazard.Piracy;
            route.StormExposure = hazard.Storms;
            route.BlockadePressure = hazard.Blockade;
            route.CargoDemand = EstimateCargoDemand(manager, route.OriginX, route.OriginY) +
                                EstimateCargoDemand(manager, route.DestinationX, route.DestinationY);
            route.RecentDisruption = Mathf.Clamp01(route.StormExposure + route.BlockadePressure * 0.75f);
            route.EstimatedProfit = Mathf.Max(0f,
                route.RouteValue * (1f - route.PiracyRisk * 0.55f - route.RecentDisruption * 0.45f) +
                route.CargoDemand * 6f -
                route.ShipsAssigned * 1.2f);
        }

        private static float EstimateCargoDemand(OceanManager manager, int x, int y)
        {
            float bestDistance = 14f * 14f;
            float demand = 0.35f;
            foreach (var port in manager.Ports)
            {
                float distance = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, port.TileX, port.TileY);
                if (distance > bestDistance)
                    continue;

                bestDistance = distance;
                demand = port.RouteDemand + port.Throughput * 0.01f;
            }

            return demand;
        }
    }
}
