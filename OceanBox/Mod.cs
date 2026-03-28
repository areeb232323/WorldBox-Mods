using System;
using System.IO;
using HarmonyLib;
using NeoModLoader.api;
using NeoModLoader.General;
using OceanBox.Config;
using OceanBox.Core;
using OceanBox.Registration;
using OceanBox.UI;
using UnityEngine;

namespace OceanBox
{
    public class Mod : BasicMod<Mod>
    {
        internal static OceanBoxConfig Config { get; private set; }
        internal static Harmony HarmonyInstance { get; private set; }
        internal static string ConfigPath { get; private set; }

        protected override void OnModLoad()
        {
            ConfigPath = Path.Combine(Application.persistentDataPath, "oceanbox_config.json");
            Config = OceanBoxConfig.Load(ConfigPath);

            HarmonyInstance = new Harmony("Aymaan.OceanBox");
            HarmonyInstance.PatchAll();

            // Register custom actors (must happen before powers that reference them)
            CreatureRegistration.RegisterAll();
            ShipRegistration.RegisterAll();

            // Register god powers and UI buttons
            PowerRegistration.RegisterAll();

            // Create the config window (persistent across scenes)
            var configObj = new GameObject("OceanBox_ConfigWindow");
            UnityEngine.Object.DontDestroyOnLoad(configObj);
            var configWindow = configObj.AddComponent<ConfigWindow>();

            // Register config button as a god power
            try
            {
                var configPower = new GodPower();
                configPower.id = "oceanbox_config";
                configPower.name = "OceanBox Hub";

                configPower.rank = PowerRank.Rank0_free;
                configPower.path_icon = "iconOptions";
                configPower.click_power_action = (WorldTile pTile, GodPower pPower) =>
                {
                    configWindow.Toggle();
                    return false;
                };
                AssetManager.powers.add(configPower);

                var tab = PowerButtonCreator.GetTab("oceanbox") ?? PowerButtonCreator.GetTab("other");
                if (tab != null)
                {
                    var sprite = SpriteTextureLoader.getSprite("ui/Icons/iconOptions");
                    PowerButtonCreator.CreateGodPowerButton("oceanbox_config", sprite, tab.transform);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OceanBox] Could not create config button: {ex.Message}");
            }

            // Initialize the ocean manager
            OceanManager.Instance.Initialize();

            LogInfo("OceanBox v1.0.0 loaded successfully!");
        }
    }
}
