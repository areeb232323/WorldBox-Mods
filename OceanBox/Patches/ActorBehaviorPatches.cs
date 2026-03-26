namespace OceanBox.Patches
{
    /// <summary>
    /// Harmony patches for AI behavior of sea creatures and ship crews.
    /// Hooks into the game's actor update loop to drive ocean entity logic.
    /// </summary>
    /// <remarks>
    /// TODO: Verify actual method signatures via dnSpy decompilation.
    /// Target classes: ActorBase, MapBox (update loop)
    /// </remarks>
    public static class ActorBehaviorPatches
    {
        // [HarmonyPostfix]
        // [HarmonyPatch(typeof(MapBox), "updateWorld")]
        // public static void OnWorldUpdate_Postfix()
        // {
        //     // Drive OceanManager.Update() each game tick
        //     OceanBox.Core.OceanManager.Instance?.Update();
        // }

        // [HarmonyPrefix]
        // [HarmonyPatch(typeof(ActorBase), "updateTarget")]
        // public static bool OnActorUpdateTarget_Prefix(ActorBase __instance)
        // {
        //     // If this actor is a sea creature managed by OceanBox,
        //     // skip default AI and use our custom behavior instead
        //     // return false to skip original method
        //     return true;
        // }
    }
}
