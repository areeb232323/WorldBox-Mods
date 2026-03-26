namespace OceanBox.Config
{
    /// <summary>
    /// User-configurable settings for the OceanBox mod.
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

        // Performance
        public int PathfindingUpdateInterval { get; set; } = 10;
        public int MaxSimultaneousEntities { get; set; } = 100;
    }
}
