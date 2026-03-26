using OceanBox.Config;

namespace OceanBox.Core
{
    /// <summary>
    /// Central coordinator for all ocean systems.
    /// Manages the lifecycle of sea creatures, ships, trade routes, and ocean biomes.
    /// Runs per-tick updates and coordinates between subsystems.
    /// </summary>
    public class OceanManager
    {
        private static OceanManager _instance;
        private OceanBoxConfig _config;
        private bool _initialized;

        public static OceanManager Instance => _instance;

        public static void Initialize()
        {
            _instance = new OceanManager();
            _instance._config = new OceanBoxConfig();
            _instance._initialized = true;

            // TODO: Initialize subsystems
            // - Scan for ocean tiles
            // - Spawn initial sea creatures
            // - Register tick update callback
        }

        /// <summary>
        /// Called every game tick to update ocean entities and systems.
        /// </summary>
        public void Update()
        {
            if (!_initialized) return;

            // TODO: Update creature AI
            // TODO: Update ship movement and pathfinding
            // TODO: Process trade routes
            // TODO: Check pirate spawn conditions
        }
    }
}
