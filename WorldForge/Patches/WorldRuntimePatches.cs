using HarmonyLib;
using UnityEngine;
using WorldForge.History;

namespace WorldForge.Patches
{
    /// <summary>
    /// Hooks shared runtime behavior such as history restore and continuation ticks.
    /// </summary>
    public static class WorldRuntimePatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapBox), nameof(MapBox.finishMakingWorld))]
        public static void OnWorldFinished_Postfix()
        {
            WorldHistoryRuntime.OnWorldReady();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapBox), "LateUpdate")]
        public static void OnLateUpdate_Postfix()
        {
            if (!global::Config.game_loaded)
                return;

            WorldHistoryRuntime.Update(Time.deltaTime);
        }
    }
}
