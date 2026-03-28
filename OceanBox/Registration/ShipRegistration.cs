using System;
using UnityEngine;

namespace OceanBox.Registration
{
    public static class ShipRegistration
    {
        public static void RegisterAll()
        {
            try
            {
                RegisterFishingBoat();
                RegisterTradeShip();
                RegisterWarship();
                RegisterPirateShip();
                Debug.Log("[OceanBox] Ships registered");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OceanBox] Failed to register ships: {ex}");
            }
        }

        private static void RegisterFishingBoat()
        {
            var t = AssetManager.actor_library.clone("oceanbox_fishing_boat", "$boat$");
            t.base_stats["health"] = 80f;
            t.base_stats["speed"] = 20f;
        }

        private static void RegisterTradeShip()
        {
            var t = AssetManager.actor_library.clone("oceanbox_trade_ship", "$boat_trading$");
            t.base_stats["health"] = 200f;
            t.base_stats["speed"] = 15f;
        }

        private static void RegisterWarship()
        {
            var t = AssetManager.actor_library.clone("oceanbox_warship", "$boat_trading$");
            t.base_stats["health"] = 400f;
            t.base_stats["speed"] = 18f;
            t.base_stats["damage"] = 50f;
        }

        private static void RegisterPirateShip()
        {
            var t = AssetManager.actor_library.clone("oceanbox_pirate_ship", "$boat_trading$");
            t.base_stats["health"] = 150f;
            t.base_stats["speed"] = 25f;
            t.base_stats["damage"] = 30f;
        }
    }
}
