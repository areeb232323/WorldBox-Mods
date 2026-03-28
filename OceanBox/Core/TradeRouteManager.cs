using System;
using System.Collections.Generic;
using OceanBox.Config;

namespace OceanBox.Core
{
    /// <summary>
    /// Coordinates trade route pathfinding and economic calculations.
    /// Bridges TradeSystem with OceanPathfinding to create efficient sea lanes.
    /// </summary>
    public class TradeRouteManager
    {
        private readonly OceanBoxConfig _config;

        public TradeRouteManager(OceanBoxConfig config)
        {
            _config = config;
        }

        /// <summary>
        /// Finds the optimal sea route between two coastal points.
        /// </summary>
        public List<(int X, int Y)> FindTradeRoute(Func<int, int, bool> isWater,
            int width, int height, int startX, int startY, int endX, int endY)
        {
            var manager = OceanManager.Instance;
            return Utils.OceanPathfinding.FindPath(
                isWater,
                width,
                height,
                startX,
                startY,
                endX,
                endY,
                manager != null ? new Func<int, int, float>(manager.GetNavigationCostAt) : null);
        }

        /// <summary>
        /// Calculates the gold value of a trade route based on distance and danger.
        /// </summary>
        public float CalculateRouteValue(List<(int X, int Y)> path, Func<int, int, bool> isDangerous)
        {
            if (path == null || path.Count == 0) return 0f;

            float baseValue = path.Count * _config.TradeGoldPerTile;
            int dangerTiles = 0;

            foreach (var (x, y) in path)
            {
                if (isDangerous(x, y))
                    dangerTiles++;
            }

            // Dangerous routes are worth more (risk premium)
            float dangerBonus = dangerTiles * _config.TradeGoldPerTile * 0.5f;
            return baseValue + dangerBonus;
        }

        /// <summary>
        /// Evaluates whether two cities should establish a trade route.
        /// </summary>
        public bool ShouldCreateRoute(int city1X, int city1Y, int city2X, int city2Y,
                                       float city1Population, float city2Population)
        {
            float dist = WorldBoxMods.Shared.MathUtils.Distance(city1X, city1Y, city2X, city2Y);

            // Too close — overland trade is cheaper
            if (dist < 20) return false;

            // Too far — not economically viable
            if (dist > 200) return false;

            // Both cities need minimum population
            return city1Population >= 5 && city2Population >= 5;
        }
    }
}
