namespace OceanBox.Patches
{
    /// <summary>
    /// Harmony patches for modifying ocean tile properties based on
    /// biome zone classification (depth, temperature, danger level).
    /// </summary>
    /// <remarks>
    /// TODO: Verify actual method signatures via dnSpy decompilation.
    /// Target classes: WorldTile, TileType
    /// </remarks>
    public static class WorldTilePatches
    {
        // [HarmonyPostfix]
        // [HarmonyPatch(typeof(WorldTile), "getSpeed")]
        // public static void OnGetSpeed_Postfix(WorldTile __instance, ref float __result)
        // {
        //     // Modify ship movement speed based on ocean zone
        //     // Deep ocean = normal, kelp forest = slow, ice = very slow
        //     var zone = OceanBox.Core.OceanManager.Instance?.BiomeSystem.GetZone(
        //         __instance.x, __instance.y);
        //     if (zone.HasValue)
        //     {
        //         var props = Systems.OceanBiomeSystem.GetProperties(zone.Value);
        //         __result *= props.ShipSpeedModifier;
        //     }
        // }
    }
}
