using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace OceanBox.Config
{
    /// <summary>
    /// User-configurable settings for the OceanBox mod.
    /// Persists to JSON in the mod directory.
    /// </summary>
    public class OceanBoxConfig
    {
        // Sea creatures
        public int MaxFishSchools { get; set; } = 30;
        public int MaxWhales { get; set; } = 8;
        public int MaxSharks { get; set; } = 12;
        public float FishRespawnRate { get; set; } = 0.01f;

        // Ships
        public int MaxShipsPerKingdom { get; set; } = 10;
        public float TradeShipSpeed { get; set; } = 2f;
        public float WarshipSpeed { get; set; } = 1.5f;

        // Pirates
        public bool EnablePirates { get; set; } = true;
        public float PirateSpawnRate { get; set; } = 0.005f;
        public int MaxPirateShips { get; set; } = 8;

        // Economy
        public float FishingFoodBonus { get; set; } = 5f;
        public float TradeGoldBonus { get; set; } = 10f;
        public float TradeGoldPerTile { get; set; } = 0.1f;
        public bool OverfishingEnabled { get; set; } = true;
        public float OceanHealth { get; set; } = 0.7f;
        public float NavalImportance { get; set; } = 0.6f;
        public float HazardFrequency { get; set; } = 0.3f;

        // Piracy risk formula
        public float PiracyBaseRisk { get; set; } = 0.1f;
        public float PiracyTrafficAlpha { get; set; } = 0.15f;
        public float PatrolSuppressionFactor { get; set; } = 0.25f;
        public float StormRiskFactor { get; set; } = 0.1f;

        // Storm
        public float StormSigmaFactor { get; set; } = 2.5f;

        // Performance
        public int PathfindingUpdateInterval { get; set; } = 10;
        public int MaxSimultaneousEntities { get; set; } = 100;

        public void Save(string path)
        {
            try
            {
                string json = JsonConvert.SerializeObject(this, Formatting.Indented);
                File.WriteAllText(path, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OceanBox] Could not save config: {ex.Message}");
            }
        }

        public static OceanBoxConfig Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return new OceanBoxConfig();
                string json = File.ReadAllText(path);
                return JsonConvert.DeserializeObject<OceanBoxConfig>(json) ?? new OceanBoxConfig();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OceanBox] Could not load config: {ex.Message}");
                return new OceanBoxConfig();
            }
        }
    }
}
