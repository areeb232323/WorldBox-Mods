using System;
using System.Collections.Generic;

namespace OceanBox.Powers
{
    /// <summary>
    /// God power that unleashes a tsunami wave from the target point.
    /// Uses BFS wavefront expansion: the wave travels through ocean tiles,
    /// wraps around landmasses, and attenuates with distance.
    /// When hitting land, converts shallow tiles to water if energy is high enough.
    /// </summary>
    public class TsunamiPower
    {
        public int OriginX { get; private set; }
        public int OriginY { get; private set; }
        public float InitialEnergy { get; }
        public float MaxDistance { get; }
        public bool Active { get; private set; }
        public int ProcessedLayers { get; private set; }

        private Queue<(int x, int y, int dist)> _frontier;
        private HashSet<long> _visited;

        public TsunamiPower(float energy = 50f, float maxDistance = 40f)
        {
            InitialEnergy = energy;
            MaxDistance = maxDistance;
        }

        /// <summary>
        /// Triggers the tsunami at the given tile position.
        /// Initializes BFS from the origin.
        /// </summary>
        public void Trigger(int x, int y)
        {
            OriginX = x;
            OriginY = y;
            Active = true;
            _frontier = new Queue<(int, int, int)>();
            _visited = new HashSet<long>();
            _frontier.Enqueue((x, y, 0));
            _visited.Add(PackCoord(x, y));
            ProcessedLayers = 0;
        }

        public void Restore(int x, int y, int processedLayers)
        {
            Trigger(x, y);
            for (int i = 0; i < processedLayers && Active; i++)
                Update((_, __, ___) => { });
        }

        /// <summary>
        /// Expands the BFS wavefront by one layer each call.
        /// The callback receives (tileX, tileY, damage) for each tile hit.
        /// </summary>
        public void Update(Action<int, int, float> onTileHit)
        {
            if (!Active || _frontier.Count == 0)
            {
                Active = false;
                return;
            }

            // Process one BFS layer per update call
            int layerSize = _frontier.Count;
            for (int i = 0; i < layerSize; i++)
            {
                var (cx, cy, dist) = _frontier.Dequeue();

                // Energy attenuates with distance and depth
                // Deep water preserves more energy; shallow water causes more attenuation
                // but also higher wave amplitude (shoaling effect)
                float baseEnergy = InitialEnergy / (1f + dist * 0.5f);
                float depthFactor = GetDepthAttenuation(cx, cy);
                float energy = baseEnergy * depthFactor;
                if (energy < 1f) continue;

                onTileHit(cx, cy, energy);

                if (dist >= (int)MaxDistance) continue;

                // Expand to 8 neighbors
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = cx + dx;
                        int ny = cy + dy;
                        long key = PackCoord(nx, ny);
                        if (_visited.Contains(key)) continue;
                        _visited.Add(key);
                        _frontier.Enqueue((nx, ny, dist + 1));
                    }
                }
            }

            if (_frontier.Count == 0)
                Active = false;
            else
                ProcessedLayers++;
        }

        /// <summary>
        /// Returns a depth-dependent attenuation factor.
        /// Deep water (abyssal) preserves energy (0.98), pelagic moderately (0.95),
        /// shelf/coastal causes more attenuation (0.88) but higher wave amplitude.
        /// </summary>
        private static float GetDepthAttenuation(int tileX, int tileY)
        {
            var manager = Core.OceanManager.Instance;
            if (manager?.EcosystemGrid == null) return 0.95f;

            var cell = manager.EcosystemGrid.GetCellAtTile(tileX, tileY);
            if (!cell.HasValue || !cell.Value.IsOcean) return 0.85f;

            switch (cell.Value.DepthClass)
            {
                case Ecosystem.OceanGrid.DepthBand.Abyssal: return 0.98f;
                case Ecosystem.OceanGrid.DepthBand.Pelagic: return 0.95f;
                case Ecosystem.OceanGrid.DepthBand.Shelf: return 0.88f;
                default: return 0.90f;
            }
        }

        private static long PackCoord(int x, int y)
        {
            return ((long)x << 32) | (uint)y;
        }
    }
}
