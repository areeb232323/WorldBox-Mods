using System;
using System.Collections.Generic;
using OceanBox.Core;
using OceanBox.Utils;
using UnityEngine;

namespace OceanBox.Entities.Ships
{
    /// <summary>
    /// Base class for all ship entities (fishing boats, trade ships, warships, pirate vessels).
    /// Wraps a WorldBox Actor for map visibility and uses A* ocean pathfinding.
    /// </summary>
    public abstract class ShipBase
    {
        public enum ShipState
        {
            Docked,
            Sailing,
            Fishing,
            Trading,
            Docking,    // Approaching dock point, checking queue
            Loading,    // Loading cargo at port over multiple ticks
            Unloading,  // Unloading cargo at port over multiple ticks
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
        public string KingdomId { get; set; }

        /// <summary>The WorldBox Actor backing this ship on the map.</summary>
        public Actor WrappedActor { get; private set; }

        /// <summary>Current pathfinding route (list of tile coordinates).</summary>
        protected List<(int x, int y)> CurrentPath { get; set; }
        protected int PathIndex { get; set; }

        public abstract void Update();

        /// <summary>
        /// Binds this ship to a WorldBox Actor so it appears on the map.
        /// Call immediately after spawning the actor via World.world.units.spawnNewUnit().
        /// </summary>
        public void BindToActor(Actor actor)
        {
            WrappedActor = actor;
            if (actor != null)
            {
                var tile = World.world.GetTile(TileX, TileY);
                if (tile != null)
                    actor.setCurrentTile(tile);
            }
        }

        /// <summary>
        /// Syncs the wrapped Actor's position to match TileX/TileY.
        /// Call after any position change.
        /// </summary>
        protected void SyncActorPosition()
        {
            if (WrappedActor == null || !WrappedActor.isAlive()) return;
            var tile = World.world.GetTile(TileX, TileY);
            if (tile != null)
                WrappedActor.setCurrentTile(tile);
        }

        /// <summary>
        /// Computes an A* path to the goal across ocean tiles and stores it.
        /// </summary>
        public void SetPathTo(int goalX, int goalY)
        {
            if (World.world == null) return;
            var manager = OceanManager.Instance;
            CurrentPath = OceanPathfinding.FindPath(
                (x, y) =>
                {
                    var t = World.world.GetTile(x, y);
                    return t != null && t.Type.ocean;
                },
                MapBox.width, MapBox.height,
                TileX, TileY, goalX, goalY,
                manager != null ? new Func<int, int, float>(manager.GetNavigationCostAt) : null);
            PathIndex = 0;
        }

        public virtual void TakeDamage(float amount)
        {
            Health -= amount;
            if (Health <= 0)
            {
                Health = 0;
                CurrentState = ShipState.Sinking;
                OnSink();
            }
        }

        protected virtual void OnSink()
        {
            if (WrappedActor != null && WrappedActor.isAlive())
                WrappedActor.setAlive(false);
            WrappedActor = null;
        }

        /// <summary>
        /// Moves the ship one step along its current path and syncs the actor.
        /// Returns true if still following the path, false if path is done or empty.
        /// </summary>
        protected bool FollowPath()
        {
            if (CurrentPath == null || PathIndex >= CurrentPath.Count)
                return false;

            var (nx, ny) = CurrentPath[PathIndex];
            TileX = nx;
            TileY = ny;
            PathIndex++;
            SyncActorPosition();
            return PathIndex < CurrentPath.Count;
        }

        /// <summary>
        /// Returns true if the current path has been fully traversed or is empty.
        /// </summary>
        protected bool IsPathComplete()
        {
            return CurrentPath == null || PathIndex >= CurrentPath.Count;
        }

        /// <summary>
        /// Fallback single-step movement toward a target (used when path is empty).
        /// Checks water tiles before moving.
        /// </summary>
        protected void MoveToward(int targetX, int targetY)
        {
            int dx = System.Math.Sign(targetX - TileX);
            int dy = System.Math.Sign(targetY - TileY);
            int newX = TileX + dx;
            int newY = TileY + dy;

            if (World.world != null)
            {
                var tile = World.world.GetTile(newX, newY);
                if (tile == null || !tile.Type.ocean) return;
            }

            TileX = newX;
            TileY = newY;
            SyncActorPosition();
        }
    }
}
