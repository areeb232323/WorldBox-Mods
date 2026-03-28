using System;
using System.Collections.Generic;
using OceanBox.Config;
using OceanBox.Core;
using OceanBox.Entities.SeaCreatures;
using OceanBox.Entities.Ships;
using OceanBox.Powers;

namespace OceanBox.Events
{
    /// <summary>
    /// Unified runtime hazard layer for storms, tsunamis, whirlpools, and legendary spawns.
    /// God powers feed into this same system instead of bypassing simulation state.
    /// </summary>
    public class OceanEventSystem
    {
        private readonly List<TsunamiPower> _activeTsunamis = new List<TsunamiPower>();
        private readonly List<WhirlpoolPower> _activeWhirlpools = new List<WhirlpoolPower>();
        private readonly System.Random _rng;
        private readonly OceanBoxConfig _config;
        private int _legendarySpawnCooldown;

        public OceanEventSystem(int seed, OceanBoxConfig config)
        {
            _config = config ?? new OceanBoxConfig();
            _rng = new System.Random(seed * 17 + 31);
            Storms = new StormSystem(seed);
        }

        public StormSystem Storms { get; }
        public IReadOnlyList<TsunamiPower> ActiveTsunamis => _activeTsunamis;
        public IReadOnlyList<WhirlpoolPower> ActiveWhirlpools => _activeWhirlpools;

        private int _whirlpoolSpawnCooldown;
        private const int MaxConcurrentWhirlpools = 3;

        public void Update()
        {
            Storms.Update();
            UpdateTsunamis();
            UpdateWhirlpools();
            TrySpawnWhirlpool();
            TrySpawnLegendary();
        }

        public void SpawnStormAt(int x, int y, float intensity = 1.5f)
        {
            Storms.SpawnStormAt(x, y, intensity);
        }

        public void TriggerTsunami(int x, int y, float energy = 50f, float maxDistance = 40f)
        {
            var tsunami = new TsunamiPower(energy, maxDistance);
            tsunami.Trigger(x, y);
            _activeTsunamis.Add(tsunami);
        }

        public void TriggerWhirlpool(int x, int y, int radius = 12, float pullStrength = 1.5f,
            float damagePerTick = 3f, int duration = 200)
        {
            var whirlpool = new WhirlpoolPower(radius, pullStrength, damagePerTick, duration);
            whirlpool.Trigger(x, y);
            _activeWhirlpools.Add(whirlpool);
        }

        public void RestoreStorm(int x, int y, float intensity, int dirX, int dirY, int duration, int age, int radius)
        {
            Storms.RestoreStorm(x, y, intensity, dirX, dirY, duration, age, radius);
        }

        public void RestoreTsunami(int originX, int originY, float energy, float maxDistance, int processedLayers)
        {
            var tsunami = new TsunamiPower(energy, maxDistance);
            tsunami.Restore(originX, originY, processedLayers);
            if (tsunami.Active)
                _activeTsunamis.Add(tsunami);
        }

        public void RestoreWhirlpool(int x, int y, int radius, float pullStrength, float damagePerTick, int duration, int ticksRemaining)
        {
            var whirlpool = new WhirlpoolPower(radius, pullStrength, damagePerTick, duration);
            whirlpool.Restore(x, y, ticksRemaining);
            if (whirlpool.Active)
                _activeWhirlpools.Add(whirlpool);
        }

        public void ClearState()
        {
            _activeTsunamis.Clear();
            _activeWhirlpools.Clear();
            Storms.ClearState();
            _legendarySpawnCooldown = 0;
        }

        private void UpdateTsunamis()
        {
            for (int i = _activeTsunamis.Count - 1; i >= 0; i--)
            {
                var tsunami = _activeTsunamis[i];
                tsunami.Update(ApplyTsunamiImpact);
                if (!tsunami.Active)
                    _activeTsunamis.RemoveAt(i);
            }
        }

        private void UpdateWhirlpools()
        {
            var manager = OceanManager.Instance;
            if (manager == null)
                return;

            for (int i = _activeWhirlpools.Count - 1; i >= 0; i--)
            {
                var whirlpool = _activeWhirlpools[i];
                whirlpool.Update((tileX, tileY, _, __, damage) =>
                {
                    if (manager.EcosystemGrid == null || damage <= 0f)
                        return;

                    var (cx, cy) = manager.EcosystemGrid.TileToCell(tileX, tileY);
                    if (cx < 0 || cy < 0 || cx >= manager.EcosystemGrid.Width || cy >= manager.EcosystemGrid.Height)
                        return;

                    var cell = manager.EcosystemGrid.Cells[cx, cy];
                    if (!cell.IsOcean)
                        return;

                    cell.HasWhirlpoolInfluence = true;
                    manager.EcosystemGrid.Cells[cx, cy] = cell;
                });
                ApplyWhirlpoolImpact(whirlpool, manager);
                if (!whirlpool.Active)
                    _activeWhirlpools.RemoveAt(i);
            }
        }

        private void ApplyTsunamiImpact(int tileX, int tileY, float energy)
        {
            var tile = World.world?.GetTile(tileX, tileY);
            if (tile == null)
                return;

            if (!tile.Type.ocean && energy > 15f)
            {
                tile.setTileType("shallow_waters");
                OceanManager.Instance?.OnOceanTileCreated(tile);
            }

            if (tile.hasUnits())
            {
                tile.doUnits(actor =>
                {
                    actor.getHit(energy, true, AttackType.Other, null, true, false, false);
                });
            }

            var manager = OceanManager.Instance;
            if (manager?.EcosystemGrid == null)
                return;

            var (cx, cy) = manager.EcosystemGrid.TileToCell(tileX, tileY);
            if (cx < 0 || cy < 0 || cx >= manager.EcosystemGrid.Width || cy >= manager.EcosystemGrid.Height)
                return;

            var cell = manager.EcosystemGrid.Cells[cx, cy];
            if (!cell.IsOcean)
                return;

            cell.HasTsunamiInfluence = true;
            cell.Oxygen = Math.Min(10f, cell.Oxygen + energy * 0.02f);
            cell.Detritus += energy * 0.01f;
            cell.Stratification = Math.Max(0.02f, cell.Stratification - energy * 0.002f);
            manager.EcosystemGrid.Cells[cx, cy] = cell;
        }

        private static void ApplyWhirlpoolImpact(WhirlpoolPower whirlpool, OceanManager manager)
        {
            foreach (var ship in manager.GetAllShips())
                AffectShip(whirlpool, ship);

            foreach (var shark in manager.Sharks)
                AffectCreature(whirlpool, shark);
            foreach (var whale in manager.Whales)
                AffectCreature(whirlpool, whale);
            foreach (var kraken in manager.Krakens)
                AffectCreature(whirlpool, kraken);

            if (manager.EcosystemGrid == null)
                return;

            var (ccx, ccy) = manager.EcosystemGrid.TileToCell(whirlpool.CenterX, whirlpool.CenterY);
            int cellRadius = Math.Max(1, whirlpool.Radius / manager.EcosystemGrid.CellSize + 1);
            for (int dx = -cellRadius; dx <= cellRadius; dx++)
            {
                for (int dy = -cellRadius; dy <= cellRadius; dy++)
                {
                    int cx = ccx + dx;
                    int cy = ccy + dy;
                    if (cx < 0 || cy < 0 || cx >= manager.EcosystemGrid.Width || cy >= manager.EcosystemGrid.Height)
                        continue;

                    var cell = manager.EcosystemGrid.Cells[cx, cy];
                    if (!cell.IsOcean)
                        continue;

                    cell.HasWhirlpoolInfluence = true;
                    cell.TrendFishBiomass -= 0.02f;
                    manager.EcosystemGrid.Cells[cx, cy] = cell;
                }
            }
        }

        private static void AffectShip(WhirlpoolPower whirlpool, ShipBase ship)
        {
            if (ship == null || ship.CurrentState == ShipBase.ShipState.Sinking)
                return;

            var (dx, dy, damage) = whirlpool.GetPullEffect(ship.TileX, ship.TileY);
            if (damage <= 0f)
                return;

            ship.TakeDamage(damage * 2f);
            NudgeUnit(ship, dx, dy);
        }

        private static void AffectCreature(WhirlpoolPower whirlpool, SeaCreatureBase creature)
        {
            if (creature == null || creature.Health <= 0f)
                return;

            var (dx, dy, damage) = whirlpool.GetPullEffect(creature.TileX, creature.TileY);
            if (damage <= 0f)
                return;

            creature.TakeDamage(damage);
            int newX = creature.TileX + dx;
            int newY = creature.TileY + dy;
            var tile = World.world?.GetTile(newX, newY);
            if (tile == null || !tile.Type.ocean)
                return;

            creature.TileX = newX;
            creature.TileY = newY;
            if (creature.WrappedActor != null && creature.WrappedActor.isAlive())
                creature.WrappedActor.setCurrentTile(tile);
        }

        private static void NudgeUnit(ShipBase ship, int dx, int dy)
        {
            int newX = ship.TileX + dx;
            int newY = ship.TileY + dy;
            var tile = World.world?.GetTile(newX, newY);
            if (tile == null || !tile.Type.ocean)
                return;

            ship.TileX = newX;
            ship.TileY = newY;
            if (ship.WrappedActor != null && ship.WrappedActor.isAlive())
                ship.WrappedActor.setCurrentTile(tile);
        }

        /// <summary>
        /// Attempts to spawn a whirlpool autonomously at trench tiles or
        /// storm-remnant high-vorticity regions.
        /// </summary>
        private void TrySpawnWhirlpool()
        {
            _whirlpoolSpawnCooldown++;
            if (_whirlpoolSpawnCooldown < 200) return;
            _whirlpoolSpawnCooldown = 0;

            if (_activeWhirlpools.Count >= MaxConcurrentWhirlpools) return;
            if (_rng.NextDouble() > _config.HazardFrequency * 0.3) return;

            var manager = OceanManager.Instance;
            if (manager?.EcosystemGrid == null) return;

            // Collect candidate cells: trench tiles or cells with recent storm influence
            var candidates = new List<(int cx, int cy, float score)>();
            for (int cx = 0; cx < manager.EcosystemGrid.Width; cx++)
            {
                for (int cy = 0; cy < manager.EcosystemGrid.Height; cy++)
                {
                    var cell = manager.EcosystemGrid.Cells[cx, cy];
                    if (!cell.IsOcean) continue;

                    float score = 0f;

                    // Trench tiles are natural whirlpool sites
                    if (cell.DepthClass == Ecosystem.OceanGrid.DepthBand.Abyssal)
                        score += 0.6f;

                    // Storm-affected regions have high vorticity
                    if (cell.HasStormInfluence)
                        score += 0.5f;

                    // Deep water bonus
                    score += cell.MeanDepth * 0.3f;

                    if (score > 0.4f)
                        candidates.Add((cx, cy, score));
                }
            }

            if (candidates.Count == 0) return;

            // Pick a random candidate weighted by score
            candidates.Sort((a, b) => b.score.CompareTo(a.score));
            int pick = _rng.Next(Math.Min(5, candidates.Count)); // From top 5
            var (pcx, pcy, _) = candidates[pick];

            int tileX = pcx * manager.EcosystemGrid.CellSize + manager.EcosystemGrid.CellSize / 2;
            int tileY = pcy * manager.EcosystemGrid.CellSize + manager.EcosystemGrid.CellSize / 2;

            int radius = 8 + _rng.Next(6);
            int duration = 120 + _rng.Next(120);
            TriggerWhirlpool(tileX, tileY, radius, 1.2f, 2.5f, duration);
            UnityEngine.Debug.Log($"[OceanBox] Autonomous whirlpool spawned at ({tileX},{tileY})");
        }

        private void TrySpawnLegendary()
        {
            _legendarySpawnCooldown++;
            if (_legendarySpawnCooldown < 900)
                return;

            _legendarySpawnCooldown = 0;
            var manager = OceanManager.Instance;
            if (manager == null || manager.Krakens.Count > 0)
                return;
            if (_rng.NextDouble() > 0.05 + _config.HazardFrequency * 0.08f)
                return;

            int bestX = -1;
            int bestY = -1;
            float bestScore = 0f;
            if (manager.EcosystemGrid == null)
                return;

            for (int cx = 0; cx < manager.EcosystemGrid.Width; cx++)
            {
                for (int cy = 0; cy < manager.EcosystemGrid.Height; cy++)
                {
                    var cell = manager.EcosystemGrid.Cells[cx, cy];
                    if (!cell.IsOcean || cell.DepthClass == Ecosystem.OceanGrid.DepthBand.Shelf)
                        continue;

                    float score = cell.PredatorBiomass + cell.MeanDepth + cell.Stratification
                                  + cell.FishBiomass * 0.3f; // Food availability proxy
                    if (cell.HasStormInfluence) score += 0.2f;
                    if (score <= bestScore) continue;

                    bestScore = score;
                    bestX = cx * manager.EcosystemGrid.CellSize + manager.EcosystemGrid.CellSize / 2;
                    bestY = cy * manager.EcosystemGrid.CellSize + manager.EcosystemGrid.CellSize / 2;
                }
            }

            if (bestX >= 0)
                manager.SpawnKraken(bestX, bestY, _rng.Next());
        }
    }
}
