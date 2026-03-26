using System.Collections.Generic;
using OceanBox.Config;
using OceanBox.Entities.SeaCreatures;
using OceanBox.Entities.Ships;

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

        /// <summary>
        /// Called every game tick to update fishing operations.
        /// </summary>
        public void Update()
        {
            _tickCounter++;

            // Update all fish schools
            foreach (var school in _fishSchools)
                school.Update();

            // Update all fishing boats
            foreach (var boat in _fishingBoats)
                boat.Update();

            // Assign idle boats to available fish schools
            if (_tickCounter % 20 == 0)
                AssignIdleBoats();

            // Spawn new fish schools if below max
            if (_tickCounter % 100 == 0)
                ReplenishFishSchools();

            // Remove dead entities
            _fishSchools.RemoveAll(f => f.Health <= 0);
            _fishingBoats.RemoveAll(b => b.CurrentState == ShipBase.ShipState.Sinking);
        }

        /// <summary>
        /// Spawns a new fishing boat at a coastal city's dock.
        /// </summary>
        public FishingBoat SpawnFishingBoat(int dockX, int dockY, string kingdomId)
        {
            var boat = new FishingBoat(dockX, dockY, kingdomId);
            _fishingBoats.Add(boat);
            return boat;
        }

        /// <summary>
        /// Registers a fish school in the ocean.
        /// </summary>
        public void SpawnFishSchool(int x, int y, int seed)
        {
            if (_fishSchools.Count >= _config.MaxFishSchools) return;
            _fishSchools.Add(new FishSchool(x, y, seed));
        }

        /// <summary>
        /// Finds the nearest viable fish school to a given position.
        /// </summary>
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
            // TODO: Spawn new fish schools in ocean tiles far from existing ones
        }
    }
}
