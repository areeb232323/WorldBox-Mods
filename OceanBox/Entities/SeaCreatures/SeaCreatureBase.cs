namespace OceanBox.Entities.SeaCreatures
{
    /// <summary>
    /// Base class for all ocean creatures (fish, whales, sharks, kraken).
    /// Provides water-only movement, basic AI states, and sprite rendering.
    ///
    /// NOTE: This will extend WorldBox's ActorBase once we verify the actual
    /// entity system API via decompilation. For now, it's a standalone class
    /// that defines the creature behavior contract.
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

        /// <summary>
        /// Called each tick to update creature behavior.
        /// </summary>
        public abstract void Update();

        /// <summary>
        /// Called when this creature takes damage.
        /// </summary>
        public virtual void TakeDamage(float amount)
        {
            Health -= amount;
            if (Health <= 0)
                OnDeath();
        }

        /// <summary>
        /// Called when the creature's health reaches zero.
        /// </summary>
        protected virtual void OnDeath()
        {
            // TODO: Remove from world, play death animation, drop loot
        }

        /// <summary>
        /// Checks if a tile is valid water for this creature to move to.
        /// </summary>
        protected virtual bool CanMoveTo(int x, int y)
        {
            // TODO: Check WorldBox tile type via game API
            return true;
        }
    }
}
