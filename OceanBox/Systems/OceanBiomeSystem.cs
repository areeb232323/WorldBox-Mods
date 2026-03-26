using System;
using System.Collections.Generic;

namespace OceanBox.Systems
{
    /// <summary>
    /// Manages differentiated ocean zones: shallow coastal waters, deep ocean,
    /// coral reefs, kelp forests, and volcanic vents. Each zone has different
    /// properties affecting creature spawning, fish density, and ship speed.
    /// </summary>
    public class OceanBiomeSystem
    {
        public enum OceanZone
        {
            ShallowCoastal,
            OpenOcean,
            DeepOcean,
            CoralReef,
            KelpForest,
            VolcanicVent,
            IceSheet
        }

        /// <summary>
        /// Properties of an ocean zone affecting gameplay.
        /// </summary>
        public struct ZoneProperties
        {
            public float FishDensity;
            public float ShipSpeedModifier;
            public float CreatureSpawnRate;
            public bool DangerousForSmallShips;
        }

        private OceanZone[,] _zoneMap;
        private int _width, _height;

        private static readonly Dictionary<OceanZone, ZoneProperties> ZoneData = new Dictionary<OceanZone, ZoneProperties>
        {
            { OceanZone.ShallowCoastal, new ZoneProperties { FishDensity = 0.8f, ShipSpeedModifier = 0.9f, CreatureSpawnRate = 0.5f, DangerousForSmallShips = false } },
            { OceanZone.OpenOcean, new ZoneProperties { FishDensity = 0.3f, ShipSpeedModifier = 1.0f, CreatureSpawnRate = 0.3f, DangerousForSmallShips = false } },
            { OceanZone.DeepOcean, new ZoneProperties { FishDensity = 0.1f, ShipSpeedModifier = 1.0f, CreatureSpawnRate = 0.2f, DangerousForSmallShips = true } },
            { OceanZone.CoralReef, new ZoneProperties { FishDensity = 1.0f, ShipSpeedModifier = 0.7f, CreatureSpawnRate = 0.8f, DangerousForSmallShips = false } },
            { OceanZone.KelpForest, new ZoneProperties { FishDensity = 0.7f, ShipSpeedModifier = 0.6f, CreatureSpawnRate = 0.6f, DangerousForSmallShips = false } },
            { OceanZone.VolcanicVent, new ZoneProperties { FishDensity = 0.2f, ShipSpeedModifier = 0.8f, CreatureSpawnRate = 0.1f, DangerousForSmallShips = true } },
            { OceanZone.IceSheet, new ZoneProperties { FishDensity = 0.1f, ShipSpeedModifier = 0.3f, CreatureSpawnRate = 0.05f, DangerousForSmallShips = true } }
        };

        /// <summary>
        /// Classifies all ocean tiles into zones based on depth and proximity to features.
        /// </summary>
        /// <param name="isOcean">Function returning true if a tile is water</param>
        /// <param name="getDepth">Function returning ocean depth at a tile (0-1, 1=deepest)</param>
        /// <param name="width">World width</param>
        /// <param name="height">World height</param>
        /// <param name="seed">Random seed</param>
        public void ClassifyOceanZones(Func<int, int, bool> isOcean, Func<int, int, float> getDepth,
                                        int width, int height, int seed)
        {
            _width = width;
            _height = height;
            _zoneMap = new OceanZone[width, height];
            var rng = new Random(seed);

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (!isOcean(x, y)) continue;

                    float depth = getDepth(x, y);
                    bool nearLand = IsNearLand(isOcean, x, y, 5);

                    if (depth > 0.8f)
                        _zoneMap[x, y] = OceanZone.DeepOcean;
                    else if (nearLand && depth < 0.3f)
                        _zoneMap[x, y] = OceanZone.ShallowCoastal;
                    else
                        _zoneMap[x, y] = OceanZone.OpenOcean;

                    // Randomly place special zones
                    if (nearLand && depth < 0.4f && rng.NextDouble() < 0.05)
                        _zoneMap[x, y] = OceanZone.CoralReef;
                    if (nearLand && depth < 0.5f && rng.NextDouble() < 0.03)
                        _zoneMap[x, y] = OceanZone.KelpForest;
                    if (depth > 0.7f && rng.NextDouble() < 0.01)
                        _zoneMap[x, y] = OceanZone.VolcanicVent;
                }
            }
        }

        /// <summary>
        /// Gets the ocean zone at a tile position.
        /// </summary>
        public OceanZone GetZone(int x, int y)
        {
            if (_zoneMap == null || x < 0 || x >= _width || y < 0 || y >= _height)
                return OceanZone.OpenOcean;
            return _zoneMap[x, y];
        }

        /// <summary>
        /// Gets the gameplay properties for a zone.
        /// </summary>
        public static ZoneProperties GetProperties(OceanZone zone)
        {
            return ZoneData.TryGetValue(zone, out var props) ? props : ZoneData[OceanZone.OpenOcean];
        }

        private bool IsNearLand(Func<int, int, bool> isOcean, int cx, int cy, int radius)
        {
            for (int dx = -radius; dx <= radius; dx++)
                for (int dy = -radius; dy <= radius; dy++)
                    if (!isOcean(cx + dx, cy + dy))
                        return true;
            return false;
        }
    }
}
