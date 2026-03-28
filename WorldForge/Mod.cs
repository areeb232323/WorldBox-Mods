using System;
using HarmonyLib;
using NeoModLoader.api;
using NeoModLoader.General;
using WorldForge.UI;
using UnityEngine;
using WorldForge.History;

namespace WorldForge
{
    public class Mod : BasicMod<Mod>
    {
        internal static Harmony HarmonyInstance { get; private set; }

        protected override void OnModLoad()
        {
            HarmonyInstance = new Harmony("Aymaan.WorldForge");
            HarmonyInstance.PatchAll();

            PresetSelector.Initialize();
            WorldHistoryRuntime.Initialize();

            // Create the generator window (persistent across scenes)
            var windowObj = new GameObject("WorldForgeWindow");
            UnityEngine.Object.DontDestroyOnLoad(windowObj);
            var window = windowObj.AddComponent<GeneratorWindow>();
            var legendsWindow = windowObj.AddComponent<LegendsWindow>();
            windowObj.AddComponent<HistorySiteRenderer>();

            // Register a god power button to open the generator
            try
            {
                var openPower = new GodPower();
                openPower.id = "worldforge_open";
                openPower.name = "WorldForge";
                openPower.rank = PowerRank.Rank0_free;
                openPower.path_icon = "iconTileSummit";
                openPower.click_power_action = (WorldTile pTile, GodPower pPower) =>
                {
                    window.Toggle();
                    return false;
                };
                AssetManager.powers.add(openPower);

                var tab = PowerButtonCreator.GetTab("other");
                if (tab != null)
                {
                    var sprite = SpriteTextureLoader.getSprite("ui/Icons/iconTileSummit");
                    PowerButtonCreator.CreateGodPowerButton("worldforge_open", sprite, tab.transform);
                }

                var legendsPower = new GodPower();
                legendsPower.id = "worldforge_legends";
                legendsPower.name = "Legends";
                legendsPower.rank = PowerRank.Rank0_free;
                legendsPower.path_icon = "iconBook";
                legendsPower.click_power_action = (WorldTile pTile, GodPower pPower) =>
                {
                    legendsWindow.Toggle();
                    return false;
                };
                AssetManager.powers.add(legendsPower);

                if (tab != null)
                {
                    var legendsSprite = SpriteTextureLoader.getSprite("ui/Icons/iconBook");
                    PowerButtonCreator.CreateGodPowerButton("worldforge_legends", legendsSprite, tab.transform);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WorldForge] Could not create power button: {ex.Message}");
            }

            LogInfo("WorldForge v1.0.0 loaded successfully!");
        }
    }
}
