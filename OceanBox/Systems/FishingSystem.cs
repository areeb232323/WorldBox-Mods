using System;
using System.Collections.Generic;
using OceanBox.Config;
using OceanBox.Entities.SeaCreatures;
using OceanBox.Entities.Ships;
using UnityEngine;

namespace OceanBox.Systems
{
    /// <summary>
    /// Manages the fishing economy: spawns fishing boats from coastal cities,
    /// assigns them to fish schools, tracks food production bonuses,
    /// and handles fish population regeneration and overfishing mechanics.
    /// </summary>
    public class FishingSystem
    {
        private readonly OceanBoxConfig _config;
        private readonly List<FishSchool> _fishSchools = new List<FishSchool>();
        private readonly List<FishingBoat> _fishingBoats = new List<FishingBoat>();
        private int _tickCounter;

        public IReadOnlyList<FishSchool> FishSchools => _fishSchools;
        public IReadOnlyList<FishingBoat> FishingBoats => _fishingBoats;

        public FishingSystem(OceanBoxConfig config)
        {
            _config = config;
        }

        public void Update()
        {
            _tickCounter++;

            foreach (var school in _fishSchools)
            {
                try { school.Update(); }
                catch (System.Exception ex) { UnityEngine.Debug.LogError($"[OceanBox] FishSchool update error: {ex.Message}"); }
            }

            foreach (var boat in _fishingBoats)
            {
                try { boat.Update(); }
                catch (System.Exception ex) { UnityEngine.Debug.LogError($"[OceanBox] FishingBoat update error: {ex.Message}"); }
            }

            if (_tickCounter % 20 == 0)
                AssignIdleBoats();

            if (_tickCounter % 100 == 0)
                ReplenishFishSchools();

            // Remove dead/sunk entities and clean up actors
            _fishSchools.RemoveAll(f => f.Health <= 0);
            _fishingBoats.RemoveAll(b => b.CurrentState == ShipBase.ShipState.Sinking);
        }

        /// <summary>
        /// Spawns a fishing boat as a visible WorldBox actor at a coastal dock.
        /// </summary>
        public FishingBoat SpawnFishingBoat(int dockX, int dockY, string kingdomId, Actor existingActor = null)
        {
            var boat = new FishingBoat(dockX, dockY, kingdomId);
            _fishingBoats.Add(boat);

            if (existingActor != null)
            {
                boat.BindToActor(existingActor);
                return boat;
            }

            // Spawn a real WorldBox actor so the boat is visible on the map
            if (World.world != null)
            {
                var tile = World.world.GetTile(dockX, dockY);
                if (tile != null)
                {
                    var actor = World.world.units.spawnNewUnit("oceanbox_fishing_boat", tile);
                    boat.BindToActor(actor);
                }
            }

            return boat;
        }

        /// <summary>
        /// Spawns a fish school as a visible WorldBox actor in the ocean.
        /// </summary>
        public FishSchool SpawnFishSchool(int x, int y, int seed, Actor existingActor = null)
        {
            if (_fishSchools.Count >= _config.MaxFishSchools) return null;

            var school = new FishSchool(x, y, seed);
            _fishSchools.Add(school);

            if (existingActor != null)
            {
                school.BindToActor(existingActor);
                return school;
            }

            // Spawn a real WorldBox actor so the fish are visible
            if (World.world != null)
            {
                var tile = World.world.GetTile(x, y);
                if (tile != null)
                {
                    var actor = World.world.units.spawnNewUnit("oceanbox_fish", tile);
                    school.BindToActor(actor);
                }
            }

            return school;
        }

        public FishSchool FindNearestFishSchool(int x, int y, float maxRange = 50f)
        {
            FishSchool nearest = null;
            float nearestDist = maxRange * maxRange;

            foreach (var school in _fishSchools)
            {
                if (!school.IsViable) continue;
                float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, school.TileX, school.TileY);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = school;
                }
            }

            return nearest;
        }

        private void AssignIdleBoats()
        {
            foreach (var boat in _fishingBoats)
            {
                if (boat.CurrentState != ShipBase.ShipState.Docked) continue;

                var school = FindNearestFishSchool(boat.TileX, boat.TileY);
                if (school != null)
                    boat.AssignFishingTarget(school.TileX, school.TileY);
            }
        }

        private void ReplenishFishSchools()
        {
            if (_fishSchools.Count >= _config.MaxFishSchools) return;
            if (World.world == null) return;

            int width = MapBox.width;
            int height = MapBox.height;
            var rng = new System.Random(Environment.TickCount);

            int spawned = 0;
            for (int attempt = 0; attempt < 50 && spawned < 3; attempt++)
            {
                int x = rng.Next(width);
                int y = rng.Next(height);
                var tile = World.world.GetTile(x, y);
                if (tile == null || !tile.Type.ocean) continue;

                bool tooClose = false;
                foreach (var school in _fishSchools)
                {
                    if (WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, school.TileX, school.TileY) < 400)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                SpawnFishSchool(x, y, rng.Next());
                spawned++;
            }
        }

        public void ClearState()
        {
            foreach (var school in _fishSchools)
            {
                if (school.WrappedActor != null && school.WrappedActor.isAlive())
                    school.WrappedActor.setAlive(false);
            }

            foreach (var boat in _fishingBoats)
            {
                if (boat.WrappedActor != null && boat.WrappedActor.isAlive())
                    boat.WrappedActor.setAlive(false);
            }

            _fishSchools.Clear();
            _fishingBoats.Clear();
            _tickCounter = 0;
        }
    }
}
