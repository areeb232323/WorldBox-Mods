using HarmonyLib;
using UnityEngine;

namespace OceanBox.Patches
{
    /// <summary>
    /// Drives OceanManager.Update() each game tick by hooking into
    /// the MapBox late update cycle.
    /// </summary>
    public static class ActorBehaviorPatches
    {
        /// <summary>
        /// Run ocean simulation after the world's main update completes.
        /// MapBox.LateUpdate is called every frame after all Update calls.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapBox), "LateUpdate")]
        public static void OnLateUpdate_Postfix()
        {
            if (!global::Config.game_loaded) return;
            Core.OceanManager.Instance?.Update();
        }
    }
}
