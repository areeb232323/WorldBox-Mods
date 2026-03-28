using HarmonyLib;

namespace OceanBox.Patches
{
    /// <summary>
    /// Hooks into WorldBox terrain generation to classify ocean tiles
    /// into biome zones and spawn initial sea life after map creation.
    /// </summary>
    public static class MapGenerationPatches
    {
        /// <summary>
        /// After a new map finishes generating, initialize ocean systems.
        /// MapBox.finishMakingWorld() is called at the end of the generation pipeline.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapBox), nameof(MapBox.finishMakingWorld))]
        public static void OnWorldFinished_Postfix()
        {
            Core.OceanManager.Instance?.OnWorldGenerated();
        }
    }
}
