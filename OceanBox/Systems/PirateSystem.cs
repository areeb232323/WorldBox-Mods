using System;
using System.Collections.Generic;
using OceanBox.Config;
using OceanBox.Entities.Ships;

namespace OceanBox.Systems
{
    /// <summary>
    /// Manages pirate spawning, raids, and fleet growth.
    /// Pirates emerge from hidden coves, attack trade ships and fishing boats,
    /// raid coastal cities, and accumulate plunder.
    /// </summary>
    public class PirateSystem
    {
        public class PirateCove
        {
            public int X, Y;
            public float Plunder;
            public int ShipsSpawned;
        }

        private readonly OceanBoxConfig _config;
        private readonly List<PirateCove> _coves = new List<PirateCove>();
        private readonly List<PirateShip> _pirates = new List<PirateShip>();
        private int _tickCounter;
        private Random _rng;

        private TradeSystem _tradeSystem;
        private FishingSystem _fishingSystem;

        public IReadOnlyList<PirateShip> Pirates => _pirates;
        public IReadOnlyList<PirateCove> Coves => _coves;

        public PirateSystem(OceanBoxConfig config, int seed)
        {
            _config = config;
            _rng = new Random(seed);
        }

        public void SetSystemReferences(TradeSystem trade, FishingSystem fishing)
        {
            _tradeSystem = trade;
            _fishingSystem = fishing;
        }

        public void Update()
        {
            if (!_config.EnablePirates) return;

            _tickCounter++;

            foreach (var pirate in _pirates)
            {
                try
                {
                    pirate.Update();

                    float delivered = pirate.ConsumeDeliveredPlunder();
                    if (delivered > 0f)
                    {
                        var cove = FindNearestCove(pirate.CoveX, pirate.CoveY, 4f);
                        if (cove != null)
                            cove.Plunder += delivered;
                    }
                }
                catch (Exception ex) { UnityEngine.Debug.LogError($"[OceanBox] PirateShip update error: {ex.Message}"); }
            }

            if (_tickCounter % 100 == 0)
                TrySpawnPirate();

            if (_tickCounter % 50 == 0)
                AssignTargets();

            _pirates.RemoveAll(p => p.CurrentState == ShipBase.ShipState.Sinking);
        }

        public void AddCove(int x, int y)
        {
            _coves.Add(new PirateCove { X = x, Y = y, Plunder = 0, ShipsSpawned = 0 });
        }

        public void InitializeCoves(Func<int, int, bool> isCoastalWater, int worldWidth, int worldHeight, int count = 3)
        {
            int attempts = 0;
            while (_coves.Count < count && attempts < 1000)
            {
                int x = _rng.Next(worldWidth);
                int y = _rng.Next(worldHeight);
                if (isCoastalWater(x, y))
                {
                    bool tooClose = false;
                    foreach (var cove in _coves)
                    {
                        if (WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, cove.X, cove.Y) < 2500)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (!tooClose) AddCove(x, y);
                }
                attempts++;
            }
        }

        private void TrySpawnPirate()
        {
            if (_pirates.Count >= _config.MaxPirateShips) return;

            foreach (var cove in _coves)
            {
                double spawnChance = _config.PirateSpawnRate;
                if (cove.Plunder > 40f)
                    spawnChance += 0.03;
                if (_rng.NextDouble() < spawnChance)
                {
                    SpawnPirateShip(cove.X, cove.Y, _rng.Next());
                    if (cove.Plunder > 30f)
                        cove.Plunder = Math.Max(0f, cove.Plunder - 30f);
                    cove.ShipsSpawned++;
                    break;
                }
            }
        }

        private void AssignTargets()
        {
            foreach (var pirate in _pirates)
            {
                if (pirate.Action != PirateShip.PirateAction.Lurking) continue;

                int bestX = -1, bestY = -1;
                float bestDist = 40f * 40f;

                if (_tradeSystem != null)
                {
                    foreach (var ship in _tradeSystem.TradeShips)
                    {
                        if (ship.CurrentState == ShipBase.ShipState.Sinking) continue;
                        float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                            pirate.TileX, pirate.TileY, ship.TileX, ship.TileY);
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            bestX = ship.TileX;
                            bestY = ship.TileY;
                        }
                    }
                }

                if (_fishingSystem != null)
                {
                    foreach (var boat in _fishingSystem.FishingBoats)
                    {
                        if (boat.CurrentState == ShipBase.ShipState.Sinking ||
                            boat.CurrentState == ShipBase.ShipState.Docked) continue;
                        float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                            pirate.TileX, pirate.TileY, boat.TileX, boat.TileY);
                        if (dist < bestDist)
                        {
                            bestDist = dist;
                            bestX = boat.TileX;
                            bestY = boat.TileY;
                        }
                    }
                }

                if (bestX >= 0)
                {
                    pirate.SetHuntTarget(bestX, bestY);
                    continue;
                }

                if (_tickCounter % 200 == 0)
                {
                    var raidCity = FindNearestRaidTarget(pirate.TileX, pirate.TileY, 35f);
                    if (raidCity != null)
                    {
                        var tile = raidCity.getTile();
                        if (tile != null)
                            pirate.RaidCity(tile.x, tile.y);
                    }
                }
            }
        }

        public PirateShip SpawnPirateShip(int coveX, int coveY, int seed, Actor existingActor = null, float startingPlunder = 0f)
        {
            var pirate = new PirateShip(coveX, coveY, seed) { Plunder = startingPlunder };
            _pirates.Add(pirate);

            if (existingActor != null)
            {
                pirate.BindToActor(existingActor);
                return pirate;
            }

            if (World.world != null)
            {
                var tile = World.world.GetTile(coveX, coveY);
                if (tile != null)
                {
                    var actor = World.world.units.spawnNewUnit("oceanbox_pirate_ship", tile);
                    pirate.BindToActor(actor);
                }
            }

            return pirate;
        }

        public PirateCove FindNearestCove(int x, int y, float maxRange = 25f)
        {
            PirateCove best = null;
            float bestDist = maxRange * maxRange;
            foreach (var cove in _coves)
            {
                float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, cove.X, cove.Y);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = cove;
                }
            }
            return best;
        }

        /// <summary>
        /// Computes piracy risk at a location using the full design formula:
        ///   risk = baseRisk + alpha * tradeTraffic - beta * patrolPresence + gamma * stormDisruption
        /// Plus proximity to pirate coves and active pirates.
        /// </summary>
        public float GetPiracyPressureAt(int x, int y, float radius = 24f)
        {
            float radiusSq = radius * radius;

            // Base risk from config
            float risk = _config.PiracyBaseRisk;

            // Cove proximity bonus
            foreach (var cove in _coves)
            {
                float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, cove.X, cove.Y);
                if (dist <= radiusSq)
                    risk += 0.2f + Math.Min(0.4f, cove.Plunder / 200f);
            }

            // Active pirate proximity
            foreach (var pirate in _pirates)
            {
                if (pirate.CurrentState == ShipBase.ShipState.Sinking) continue;
                float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, pirate.TileX, pirate.TileY);
                if (dist <= radiusSq)
                    risk += 0.35f;
            }

            // Trade traffic factor: more trade ships nearby = more attractive target
            float tradeTraffic = 0f;
            if (_tradeSystem != null)
            {
                foreach (var ship in _tradeSystem.TradeShips)
                {
                    if (ship.CurrentState == ShipBase.ShipState.Sinking) continue;
                    float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, ship.TileX, ship.TileY);
                    if (dist <= radiusSq)
                        tradeTraffic += 1f;
                }
            }
            risk += _config.PiracyTrafficAlpha * tradeTraffic;

            // Warship patrol suppression: nearby warships deter piracy
            float patrolPresence = 0f;
            var manager = Core.OceanManager.Instance;
            if (manager != null)
            {
                foreach (var warship in manager.Warships)
                {
                    if (warship.CurrentState == ShipBase.ShipState.Sinking) continue;
                    float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, warship.TileX, warship.TileY);
                    if (dist <= radiusSq)
                        patrolPresence += 1f;
                }
            }
            risk -= _config.PatrolSuppressionFactor * patrolPresence;

            // Storm disruption: active storms increase piracy risk (chaos)
            float stormDisruption = 0f;
            if (manager?.Storms != null)
            {
                foreach (var storm in manager.Storms.ActiveStorms)
                {
                    float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, storm.CenterX, storm.CenterY);
                    float stormRadiusSq = storm.Radius * storm.Radius;
                    if (dist <= stormRadiusSq)
                        stormDisruption += storm.Intensity * 0.5f;
                }
            }
            risk += _config.StormRiskFactor * stormDisruption;

            return Math.Min(1f, Math.Max(0f, risk));
        }

        public void ClearState()
        {
            foreach (var pirate in _pirates)
            {
                if (pirate.WrappedActor != null && pirate.WrappedActor.isAlive())
                    pirate.WrappedActor.setAlive(false);
            }

            _pirates.Clear();
            _coves.Clear();
            _tickCounter = 0;
        }

        private City FindNearestRaidTarget(int x, int y, float maxRange)
        {
            if (World.world?.cities == null) return null;

            City best = null;
            float bestDist = maxRange * maxRange;
            foreach (City city in World.world.cities.list)
            {
                var tile = city.getTile();
                if (tile == null) continue;

                bool coastal = false;
                foreach (var zone in city.zones)
                {
                    if (zone.centerTile == null) continue;
                    foreach (var neighbor in zone.centerTile.neighboursAll)
                    {
                        if (neighbor != null && neighbor.Type.ocean)
                        {
                            coastal = true;
                            break;
                        }
                    }
                    if (coastal) break;
                }

                if (!coastal) continue;

                float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, tile.x, tile.y);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = city;
                }
            }

            return best;
        }
    }
}
