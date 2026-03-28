using HarmonyLib;

namespace WorldForge.Patches
{
    /// <summary>
    /// Hooks into WorldBox's map generation pipeline to inject
    /// WorldForge's procedural generation when the user selects it.
    /// </summary>
    public static class WorldCreationPatches
    {
        /// <summary>
        /// After MapGenerator.prepare() sets up the generation pipeline,
        /// we can add our own SmoothLoader steps to override terrain.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapGenerator), nameof(MapGenerator.prepare))]
        public static void OnPrepare_Postfix()
        {
            if (!Core.WorldGenerator.IsWorldForgeActive) return;

            // Inject our generation steps into the SmoothLoader pipeline
            SmoothLoader.add(delegate
            {
                Core.WorldGenerator.ApplyToWorld();
            }, "WorldForge Generate");
        }
    }
}
