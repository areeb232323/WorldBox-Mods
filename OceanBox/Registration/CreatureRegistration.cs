using System;
using UnityEngine;

namespace OceanBox.Registration
{
    public static class CreatureRegistration
    {
        public static void RegisterAll()
        {
            try
            {
                RegisterFish();
                RegisterShark();
                RegisterWhale();
                RegisterKraken();
                Debug.Log("[OceanBox] Sea creatures registered");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OceanBox] Failed to register creatures: {ex}");
            }
        }

        private static void RegisterFish()
        {
            var t = AssetManager.actor_library.clone("oceanbox_fish", "piranha");
            t.force_ocean_creature = true;
            t.base_stats["health"] = 10f;
            t.base_stats["speed"] = 15f;
            t.base_stats["damage"] = 1f;
            t.base_stats["scale"] = 0.1f;
        }

        private static void RegisterShark()
        {
            var t = AssetManager.actor_library.clone("oceanbox_shark", "piranha");
            t.force_ocean_creature = true;
            t.base_stats["health"] = 100f;
            t.base_stats["speed"] = 25f;
            t.base_stats["damage"] = 30f;
            t.base_stats["scale"] = 0.25f;
        }

        private static void RegisterWhale()
        {
            var t = AssetManager.actor_library.clone("oceanbox_whale", "crab");
            t.force_ocean_creature = true;
            t.base_stats["health"] = 500f;
            t.base_stats["speed"] = 10f;
            t.base_stats["damage"] = 5f;
            t.base_stats["scale"] = 0.5f;
        }

        private static void RegisterKraken()
        {
            var t = AssetManager.actor_library.clone("oceanbox_kraken", "crab");
            t.force_ocean_creature = true;
            t.base_stats["health"] = 2000f;
            t.base_stats["speed"] = 8f;
            t.base_stats["damage"] = 100f;
            t.base_stats["attack_speed"] = 30f;
            t.base_stats["scale"] = 1.0f;
        }
    }
}
