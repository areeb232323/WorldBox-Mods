using UnityEngine;

namespace WorldForge
{
    /// <summary>
    /// WorldForge mod entry point for NeoModLoader.
    /// Registers the procedural map generator UI and hooks into WorldBox's world creation flow.
    ///
    /// NOTE: The exact NML interfaces (IMod, IReloadable, ModDeclare) must be verified
    /// against the installed NeoModLoader version. This skeleton follows patterns from
    /// the official ButterBox and ModExample repositories.
    /// </summary>
    // [ModEntry] — uncomment when NML references are added
    public class Mod : MonoBehaviour
    {
        private static Mod _instance;
        private static GameObject _gameObject;

        public static Mod Instance => _instance;

        /// <summary>
        /// Called by NeoModLoader when the mod is loaded.
        /// Initializes all WorldForge systems and registers the generator UI.
        /// </summary>
        public void OnLoad()
        {
            _instance = this;
            _gameObject = gameObject;

            Debug.Log("[WorldForge] Loading WorldForge v0.1.0...");

            // TODO: Register generator UI button in god powers panel
            // TODO: Hook into world creation flow via Harmony patches
            // TODO: Initialize preset library

            Debug.Log("[WorldForge] WorldForge loaded successfully!");
        }

        /// <summary>
        /// Called when the mod configuration is reloaded.
        /// </summary>
        public void Reload()
        {
            Debug.Log("[WorldForge] Configuration reloaded.");
        }
    }
}
