using System;
using OceanBox.Entities.SeaCreatures;
using UnityEngine;

namespace OceanBox.Entities.Ships
{
    /// <summary>
    /// Fishing boats spawn from coastal cities with docks.
    /// They travel to fish school locations, harvest fish, and return
    /// to boost the city's food production.
    /// State machine: Docked -> Sailing (to fish) -> Fishing -> Sailing (home) -> Docked
    /// </summary>
    public class FishingBoat : ShipBase
    {
        public int HomeCityX { get; set; }
        public int HomeCityY { get; set; }
        public int DockX { get; set; }
        public int DockY { get; set; }
        public int FishCaught { get; set; }
        public int FishCapacity { get; set; }

        private int _targetFishX;
        private int _targetFishY;
        private int _fishingTimer;
        private bool _returningHome;
        private int _pathRecalcTimer;

        public FishingBoat(int dockX, int dockY, string kingdomId)
        {
            Id = "oceanbox_fishing_boat";
            DisplayName = "Fishing Boat";
            TileX = dockX;
            TileY = dockY;
            DockX = dockX;
            DockY = dockY;
            HomeCityX = dockX;
            HomeCityY = dockY;
            MaxHealth = 30f;
            Health = MaxHealth;
            Speed = 2f;
            CargoCapacity = 20;
            FishCapacity = 20;
            KingdomId = kingdomId;
            CurrentState = ShipState.Docked;
        }

        public override void Update()
        {
            switch (CurrentState)
            {
                case ShipState.Docked:
                    break;
                case ShipState.Sailing:
                    if (_returningHome)
                        SailHome();
                    else
                        SailToFish();
                    break;
                case ShipState.Fishing:
                    Fish();
                    break;
                case ShipState.Fleeing:
                    _returningHome = true;
                    SailHome();
                    break;
                case ShipState.Sinking:
                    break;
            }
        }

        /// <summary>
        /// Assigns a fish school target for this boat.
        /// Called by FishingSystem when a fish school is available.
        /// </summary>
        public void AssignFishingTarget(int fishX, int fishY)
        {
            _targetFishX = fishX;
            _targetFishY = fishY;
            _returningHome = false;
            FishCaught = 0;
            CurrentState = ShipState.Sailing;
            SetPathTo(fishX, fishY);
            _pathRecalcTimer = 0;
        }

        private void SailToFish()
        {
            _pathRecalcTimer++;

            if (!FollowPath())
            {
                // Path exhausted or empty — recalculate or use fallback
                if (_pathRecalcTimer > 30 || IsPathComplete())
                {
                    SetPathTo(_targetFishX, _targetFishY);
                    _pathRecalcTimer = 0;
                }
                if (IsPathComplete())
                    MoveToward(_targetFishX, _targetFishY);
            }

            if (Math.Abs(TileX - _targetFishX) <= 1 && Math.Abs(TileY - _targetFishY) <= 1)
            {
                CurrentState = ShipState.Fishing;
                _fishingTimer = 0;
            }
        }

        private void Fish()
        {
            _fishingTimer++;

            if (_fishingTimer % 5 == 0)
            {
                // Try to find the actual FishSchool nearby and harvest from it
                var manager = OceanBox.Core.OceanManager.Instance;
                if (manager?.Fishing != null)
                {
                    var school = manager.Fishing.FindNearestFishSchool(TileX, TileY, 5f);
                    int harvested;
                    if (school != null)
                        harvested = school.Harvest(3);
                    else
                        harvested = 1; // Ambient fishing if no school nearby

                    FishCaught += harvested;

                    // Feed harvest into NPZD ecosystem — reduces FishBiomass in the grid cell
                    if (harvested > 0 && manager.Ecosystem != null)
                        manager.Ecosystem.ApplyHarvest(TileX, TileY, harvested * 0.1f);
                }
                else
                {
                    FishCaught += 3;
                }
            }

            if (FishCaught >= FishCapacity || _fishingTimer > 30)
            {
                _returningHome = true;
                CurrentState = ShipState.Sailing;
                SetPathTo(DockX, DockY);
                _pathRecalcTimer = 0;
            }
        }

        private void SailHome()
        {
            _pathRecalcTimer++;

            if (!FollowPath())
            {
                if (_pathRecalcTimer > 30 || IsPathComplete())
                {
                    SetPathTo(DockX, DockY);
                    _pathRecalcTimer = 0;
                }
                if (IsPathComplete())
                    MoveToward(DockX, DockY);
            }

            if (Math.Abs(TileX - DockX) <= 1 && Math.Abs(TileY - DockY) <= 1)
            {
                TileX = DockX;
                TileY = DockY;
                SyncActorPosition();
                CurrentState = ShipState.Docked;
                DeliverFish();
            }
        }

        private void DeliverFish()
        {
            if (World.world != null && FishCaught > 0)
            {
                foreach (City city in World.world.cities.list)
                {
                    var tile = city.getTile();
                    if (tile == null) continue;
                    float dist = (tile.x - HomeCityX) * (tile.x - HomeCityX) +
                                 (tile.y - HomeCityY) * (tile.y - HomeCityY);
                    if (dist < 20f * 20f)
                    {
                        int foodBonus = FishCaught * 2;
                        city.addResourcesToRandomStockpile("food_wheat", foodBonus);
                        Debug.Log($"[OceanBox] Fishing boat delivered {foodBonus} food to {city.data.name}");
                        break;
                    }
                }
            }

            FishCaught = 0;
            _returningHome = false;
        }
    }
}
