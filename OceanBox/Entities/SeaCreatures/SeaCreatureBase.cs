using UnityEngine;

namespace OceanBox.Entities.SeaCreatures
{
    /// <summary>
    /// Base class for all ocean creatures (fish, whales, sharks, kraken).
    /// Wraps a WorldBox Actor for map visibility and enforces water-only movement.
    /// </summary>
    public abstract class SeaCreatureBase
    {
        public enum AIState
        {
            Idle,
            Wandering,
            Hunting,
            Fleeing,
            Migrating
        }

        public string Id { get; protected set; }
        public string DisplayName { get; protected set; }
        public int TileX { get; set; }
        public int TileY { get; set; }
        public float Health { get; set; }
        public float MaxHealth { get; set; }
        public float Speed { get; set; }
        public AIState CurrentState { get; set; } = AIState.Wandering;

        /// <summary>The WorldBox Actor backing this creature on the map.</summary>
        public Actor WrappedActor { get; private set; }

        public abstract void Update();

        /// <summary>
        /// Binds this creature to a WorldBox Actor so it appears on the map.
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
        /// </summary>
        protected void SyncActorPosition()
        {
            if (WrappedActor == null || !WrappedActor.isAlive()) return;
            var tile = World.world.GetTile(TileX, TileY);
            if (tile != null)
                WrappedActor.setCurrentTile(tile);
        }

        public virtual void TakeDamage(float amount)
        {
            Health -= amount;
            if (Health <= 0)
            {
                Health = 0;
                OnDeath();
            }
        }

        protected virtual void OnDeath()
        {
            if (WrappedActor != null && WrappedActor.isAlive())
                WrappedActor.setAlive(false);
            WrappedActor = null;
        }

        /// <summary>
        /// Checks if a tile is navigable ocean water.
        /// </summary>
        protected virtual bool CanMoveTo(int x, int y)
        {
            if (World.world == null) return false;
            var tile = World.world.GetTile(x, y);
            return tile != null && tile.Type.ocean;
        }

        /// <summary>
        /// Moves toward target and syncs actor. Returns false if blocked.
        /// </summary>
        protected bool MoveToward(int targetX, int targetY)
        {
            int dx = System.Math.Sign(targetX - TileX);
            int dy = System.Math.Sign(targetY - TileY);
            int newX = TileX + dx;
            int newY = TileY + dy;
            if (!CanMoveTo(newX, newY)) return false;
            TileX = newX;
            TileY = newY;
            SyncActorPosition();
            return true;
        }
    }
}
