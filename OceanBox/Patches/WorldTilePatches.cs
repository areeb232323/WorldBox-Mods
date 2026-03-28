using HarmonyLib;

namespace OceanBox.Patches
{
    /// <summary>
    /// Modifies ocean tile behavior based on OceanBox biome zones.
    /// Hooks into tile type lookups to adjust walk speed on ocean tiles
    /// depending on zone (kelp forest = slow, deep ocean = normal, etc).
    /// </summary>
    public static class WorldTilePatches
    {
        /// <summary>
        /// After MapAction.setOcean is called on a tile, register it with the biome system.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapAction), nameof(MapAction.setOcean))]
        public static void OnSetOcean_Postfix(WorldTile pTile)
        {
            Core.OceanManager.Instance?.OnOceanTileCreated(pTile);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapAction), "terraformMain")]
        public static void OnTerraformMain_Postfix(WorldTile pTile)
        {
            Core.OceanManager.Instance?.OnOceanTileCreated(pTile);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapAction), "increaseTile")]
        public static void OnIncreaseTile_Postfix(WorldTile pTile)
        {
            Core.OceanManager.Instance?.OnOceanTileCreated(pTile);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapAction), "decreaseTile")]
        public static void OnDecreaseTile_Postfix(WorldTile pTile)
        {
            Core.OceanManager.Instance?.OnOceanTileCreated(pTile);
        }
    }
}
