using System;
using OceanBox.Entities.SeaCreatures;

namespace OceanBox.Entities.Ships
{
    /// <summary>
    /// Fishing boats spawn from coastal cities with docks.
    /// They travel to fish school locations, harvest fish, and return
    /// to boost the city's food production.
    /// State machine: Docked → Sailing (to fish) → Fishing → Sailing (home) → Docked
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
                    // Wait for OceanManager to assign a fishing target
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
            // TODO: Calculate path using OceanPathfinding.FindPath()
        }

        private void SailToFish()
        {
            // Move toward fishing target
            int dx = Math.Sign(_targetFishX - TileX);
            int dy = Math.Sign(_targetFishY - TileY);
            TileX += dx;
            TileY += dy;

            if (Math.Abs(TileX - _targetFishX) <= 1 && Math.Abs(TileY - _targetFishY) <= 1)
            {
                CurrentState = ShipState.Fishing;
                _fishingTimer = 0;
            }
        }

        private void Fish()
        {
            _fishingTimer++;

            // Catch fish every few ticks
            if (_fishingTimer % 5 == 0)
            {
                // TODO: Find the actual FishSchool entity and call Harvest()
                FishCaught += 3;
            }

            // Return when full or fishing time exceeded
            if (FishCaught >= FishCapacity || _fishingTimer > 30)
            {
                _returningHome = true;
                CurrentState = ShipState.Sailing;
            }
        }

        private void SailHome()
        {
            int dx = Math.Sign(DockX - TileX);
            int dy = Math.Sign(DockY - TileY);
            TileX += dx;
            TileY += dy;

            if (Math.Abs(TileX - DockX) <= 1 && Math.Abs(TileY - DockY) <= 1)
            {
                TileX = DockX;
                TileY = DockY;
                CurrentState = ShipState.Docked;
                DeliverFish();
            }
        }

        private void DeliverFish()
        {
            // TODO: Add FishCaught * FoodBonus to the home city's food supply
            // via WorldBox's city resource API
            FishCaught = 0;
            _returningHome = false;
        }
    }
}
