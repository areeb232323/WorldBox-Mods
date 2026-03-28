using System.Reflection;
using HarmonyLib;
using OceanBox.Core;

namespace OceanBox.Patches
{
    /// <summary>
    /// Hooks city UI and boat production so OceanBox maritime state appears in real city views.
    /// </summary>
    public static class CityBehaviorPatches
    {
        private static readonly MethodInfo ShowStatRowMethod = AccessTools.Method(
            typeof(StatsWindow),
            "showStatRow",
            new[]
            {
                typeof(string),
                typeof(object),
                typeof(string),
                typeof(MetaType),
                typeof(long),
                typeof(bool),
                typeof(string),
                typeof(string),
                typeof(TooltipDataGetter),
                typeof(bool)
            });

        /// <summary>
        /// After a city's dock builds a boat, register it with OceanBox systems.
        /// Docks.buildBoatFromHere() is called when a city produces a boat.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Docks), nameof(Docks.buildBoatFromHere))]
        public static void OnBoatBuilt_Postfix(City pCity, Actor __result)
        {
            if (__result == null)
                return;

            OceanManager.Instance?.OnBoatBuilt(pCity, __result);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(CityWindow), "showStatsRows")]
        public static void OnCityWindowStatsRows_Postfix(CityWindow __instance)
        {
            var city = SelectedMetas.selected_city;
            var manager = OceanManager.Instance;
            if (city == null || manager == null || ShowStatRowMethod == null)
                return;

            if (!manager.TryGetPortForCity(city.data.id, out var port))
            {
                AddStatRow(__instance, "Maritime", "Inland city", "#8AA0B2");
                return;
            }

            string health = manager.GetMaritimeHealthLabel(port);
            string healthColor = health == "Collapsing" ? "#FB2C21" : health == "Stressed" ? "#F2C94C" : "#43FF43";
            AddStatRow(__instance, "Port health", health, healthColor);
            AddStatRow(__instance, "Sea lanes", $"tier {port.Tier}, docks {port.DockSlots}, throughput {port.Throughput:F0}", "#8CD8F6");
            AddStatRow(__instance, "Route demand", $"{port.RouteDemand:F1} | policy {port.Policy}", "#D4E2F0");

            var hazard = manager.GetSeaHazardProfile(port.TileX, port.TileY);
            AddStatRow(__instance,
                "Maritime risk",
                $"piracy {hazard.Piracy:P0}, storms {hazard.Storms:P0}, blockade {hazard.Blockade:P0}",
                hazard.Total >= 0.45f ? "#FB2C21" : hazard.Total >= 0.2f ? "#F2C94C" : "#43FF43");

            var cell = manager.EcosystemGrid?.GetCellAtTile(port.TileX, port.TileY);
            if (cell.HasValue && cell.Value.IsOcean)
            {
                string oxygenColor = cell.Value.Oxygen < 3f ? "#FB2C21" : cell.Value.Oxygen < 4.2f ? "#F2C94C" : "#43FF43";
                AddStatRow(__instance,
                    "Coastal oxygen",
                    $"{cell.Value.Oxygen:F1} | fish {cell.Value.FishBiomass:F1} | dead zone {(cell.Value.IsDeadZone ? "yes" : "no")}",
                    oxygenColor);
            }
        }

        private static void AddStatRow(CityWindow window, string label, object value, string color)
        {
            ShowStatRowMethod.Invoke(window, new object[]
            {
                label,
                value,
                color,
                MetaType.None,
                -1L,
                true,
                "iconBoat",
                null,
                null,
                false
            });
        }
    }
}
