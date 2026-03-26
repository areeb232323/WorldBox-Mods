using System.Collections.Generic;

namespace OceanBox.Entities.Ships
{
    /// <summary>
    /// Base class for all ship entities (fishing boats, trade ships, warships, pirate vessels).
    /// Handles water-only pathfinding, kingdom ownership, cargo, and health.
    /// </summary>
    public abstract class ShipBase
    {
        public enum ShipState
        {
            Docked,
            Sailing,
            Fishing,
            Trading,
            InCombat,
            Fleeing,
            Sinking
        }

        public string Id { get; protected set; }
        public string DisplayName { get; protected set; }
        public int TileX { get; set; }
        public int TileY { get; set; }
        public float Health { get; set; }
        public float MaxHealth { get; set; }
        public float Speed { get; set; }
        public int CargoCapacity { get; set; }
        public int CurrentCargo { get; set; }
        public ShipState CurrentState { get; set; } = ShipState.Docked;

        // TODO: Kingdom reference once we verify WorldBox's Kingdom API
        public string KingdomId { get; set; }

        /// <summary>Current pathfinding route (list of tile coordinates).</summary>
        protected List<(int x, int y)> CurrentPath { get; set; }
        protected int PathIndex { get; set; }

        public abstract void Update();

        public virtual void TakeDamage(float amount)
        {
            Health -= amount;
            if (Health <= 0)
            {
                CurrentState = ShipState.Sinking;
                OnSink();
            }
        }

        protected virtual void OnSink()
        {
            // TODO: Play sinking animation, create wreckage, scatter cargo
        }

        /// <summary>
        /// Moves the ship one step along its current path.
        /// </summary>
        protected void FollowPath()
        {
            if (CurrentPath == null || PathIndex >= CurrentPath.Count)
            {
                CurrentState = ShipState.Docked;
                return;
            }

            var (nx, ny) = CurrentPath[PathIndex];
            TileX = nx;
            TileY = ny;
            PathIndex++;
        }
    }
}
