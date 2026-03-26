using UnityEngine;

namespace OceanBox
{
    /// <summary>
    /// OceanBox mod entry point for NeoModLoader.
    /// Registers ocean content systems: sea creatures, ships, trade, warfare, and god powers.
    /// </summary>
    // [ModEntry] — uncomment when NML references are added
    public class Mod : MonoBehaviour
    {
        private static Mod _instance;

        public static Mod Instance => _instance;

        public void OnLoad()
        {
            _instance = this;

            Debug.Log("[OceanBox] Loading OceanBox v0.1.0...");

            // TODO: Initialize ocean systems
            // OceanManager.Initialize();
            // TradeRouteManager.Initialize();
            // PowerRegistrar.RegisterAllPowers();
            // OceanBoxTab.Initialize();

            Debug.Log("[OceanBox] OceanBox loaded successfully!");
        }

        public void Reload()
        {
            Debug.Log("[OceanBox] Configuration reloaded.");
        }
    }
}
