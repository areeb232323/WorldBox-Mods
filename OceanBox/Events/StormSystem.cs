using System;
using System.Collections.Generic;
using OceanBox.Core;
using OceanBox.Entities.Ships;
using UnityEngine;

namespace OceanBox.Events
{
    /// <summary>
    /// Manages autonomous ocean storms. Storms spawn naturally on deep ocean,
    /// move along prevailing directions, damage ships in their radius,
    /// and interact with the NPZD ecosystem (boosting O2 mixing, reducing phytoplankton).
    /// </summary>
    public class StormSystem
    {
        private readonly List<StormEvent> _activeStorms = new List<StormEvent>();
        private readonly System.Random _rng;
        private int _spawnCooldown;

        public IReadOnlyList<StormEvent> ActiveStorms => _activeStorms;

        public StormSystem(int seed)
        {
            _rng = new System.Random(seed);
        }

        public void Update()
        {
            _spawnCooldown++;

            // Try to spawn a new storm every 100 ticks
            if (_spawnCooldown >= 100)
            {
                _spawnCooldown = 0;
                TrySpawnStorm();
            }

            // Update active storms
            for (int i = _activeStorms.Count - 1; i >= 0; i--)
            {
                var storm = _activeStorms[i];
                UpdateStorm(storm);
                storm.TicksRemaining--;
                storm.Age++;

                // Intensity fades over time
                storm.Intensity *= 0.998f;
                storm.Radius = Math.Max(3, (int)(storm.Intensity * 10));

                if (storm.IsExpired)
                    _activeStorms.RemoveAt(i);
            }
        }

        /// <summary>
        /// Manually spawns a storm at the given position (used by god power).
        /// </summary>
        public void SpawnStormAt(int x, int y, float intensity = 1.5f)
        {
            int dirX = _rng.Next(-1, 2);
            int dirY = _rng.Next(-1, 2);
            if (dirX == 0 && dirY == 0) dirX = 1;

            int duration = 50 + _rng.Next(150);
            var storm = new StormEvent(x, y, intensity, dirX, dirY, duration);
            _activeStorms.Add(storm);
            Debug.Log($"[OceanBox] Storm spawned at ({x},{y}), intensity={intensity:F1}, duration={duration}");
        }

        public void RestoreStorm(int x, int y, float intensity, int dirX, int dirY, int duration, int age, int radius)
        {
            var storm = new StormEvent(x, y, intensity, dirX, dirY, duration)
            {
                Age = age,
                Radius = radius
            };
            _activeStorms.Add(storm);
        }

        public void ClearState()
        {
            _activeStorms.Clear();
            _spawnCooldown = 0;
        }

        private void TrySpawnStorm()
        {
            if (_activeStorms.Count >= 3) return;
            if (_rng.NextDouble() > 0.15) return; // 15% chance per check

            if (World.world == null) return;
            int width = MapBox.width;
            int height = MapBox.height;

            // Find a deep ocean tile
            for (int attempt = 0; attempt < 20; attempt++)
            {
                int x = _rng.Next(width);
                int y = _rng.Next(height);
                var tile = World.world.GetTile(x, y);
                if (tile == null || !tile.Type.ocean) continue;

                // Prefer deep ocean (check surrounding tiles are also ocean)
                bool deepEnough = true;
                for (int dx = -5; dx <= 5 && deepEnough; dx += 5)
                {
                    for (int dy = -5; dy <= 5 && deepEnough; dy += 5)
                    {
                        var neighbor = World.world.GetTile(x + dx, y + dy);
                        if (neighbor == null || !neighbor.Type.ocean) deepEnough = false;
                    }
                }
                if (!deepEnough) continue;

                // Intensity based on NPZD temperature if available
                float intensity = 0.8f + (float)_rng.NextDouble() * 1.2f;
                var manager = OceanManager.Instance;
                if (manager?.EcosystemGrid != null)
                {
                    var cell = manager.EcosystemGrid.GetCellAtTile(x, y);
                    if (cell.HasValue && cell.Value.Temperature > 22f)
                        intensity += (cell.Value.Temperature - 22f) * 0.1f;
                }

                SpawnStormAt(x, y, intensity);
                return;
            }
        }

        private void UpdateStorm(StormEvent storm)
        {
            // Move storm
            if (storm.Age % 3 == 0)
            {
                int newX = storm.CenterX + storm.DirectionX;
                int newY = storm.CenterY + storm.DirectionY;
                var tile = World.world?.GetTile(newX, newY);
                if (tile != null && tile.Type.ocean)
                {
                    storm.CenterX = newX;
                    storm.CenterY = newY;
                }
                else
                {
                    // Bounce off land
                    storm.DirectionX = -storm.DirectionX;
                    storm.DirectionY = -storm.DirectionY;
                    storm.TicksRemaining -= 10; // Land kills storms faster
                }
            }

            // Damage ships in radius
            var manager = OceanManager.Instance;
            if (manager == null) return;

            // Gaussian falloff: damage = intensity * exp(-(d^2)/(2*sigma^2))
            float sigma = storm.Radius / 2.5f;
            float twoSigmaSq = 2f * sigma * sigma;
            float radiusSq = storm.Radius * storm.Radius;
            foreach (var ship in manager.GetAllShips())
            {
                if (ship.CurrentState == ShipBase.ShipState.Sinking) continue;
                float distSq = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                    storm.CenterX, storm.CenterY, ship.TileX, ship.TileY);
                if (distSq < radiusSq)
                {
                    float stormLocal = storm.Intensity * (float)Math.Exp(-distSq / twoSigmaSq);
                    float damage = stormLocal * 2f;
                    ship.TakeDamage(damage);
                    // Slow ships in the storm
                    // (Speed is restored next tick since we only damage here)
                }
            }

            // NPZD interaction: boost mixing, reduce phytoplankton
            if (manager.EcosystemGrid != null && storm.Age % 5 == 0)
            {
                int cellRadius = storm.Radius / manager.EcosystemGrid.CellSize + 1;
                var (ccx, ccy) = manager.EcosystemGrid.TileToCell(storm.CenterX, storm.CenterY);

                for (int dx = -cellRadius; dx <= cellRadius; dx++)
                {
                    for (int dy = -cellRadius; dy <= cellRadius; dy++)
                    {
                        int cx = ccx + dx;
                        int cy = ccy + dy;
                        if (cx < 0 || cx >= manager.EcosystemGrid.Width ||
                            cy < 0 || cy >= manager.EcosystemGrid.Height) continue;

                        var cell = manager.EcosystemGrid.Cells[cx, cy];
                        if (!cell.IsOcean) continue;

                        // Gaussian falloff for NPZD impact too
                        float cellCenterX = cx * manager.EcosystemGrid.CellSize + manager.EcosystemGrid.CellSize / 2;
                        float cellCenterY = cy * manager.EcosystemGrid.CellSize + manager.EcosystemGrid.CellSize / 2;
                        float cellDistSq = (cellCenterX - storm.CenterX) * (cellCenterX - storm.CenterX) +
                                            (cellCenterY - storm.CenterY) * (cellCenterY - storm.CenterY);
                        float localIntensity = storm.Intensity * (float)Math.Exp(-cellDistSq / twoSigmaSq);

                        cell.HasStormInfluence = true;
                        // Storm stirs up nutrients from the deep (scaled by local intensity)
                        cell.Nutrients += localIntensity * 0.3f;
                        // Storm mixing boosts oxygen
                        cell.Oxygen = Math.Min(10f, cell.Oxygen + localIntensity * 0.2f);
                        // Wave action reduces phytoplankton
                        cell.Phytoplankton *= (1f - localIntensity * 0.02f);
                        // Mixing weakens stratification
                        cell.Stratification = Math.Max(0.05f, cell.Stratification - localIntensity * 0.03f);

                        manager.EcosystemGrid.Cells[cx, cy] = cell;
                    }
                }
            }
        }
    }
}
