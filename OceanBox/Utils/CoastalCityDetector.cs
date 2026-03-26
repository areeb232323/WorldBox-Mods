using System;
using System.Collections.Generic;

namespace OceanBox.Utils
{
    /// <summary>
    /// Identifies cities that border ocean tiles. Coastal cities are the foundation
    /// for all maritime gameplay: fishing, trade, shipbuilding, and naval defense.
    ///
    /// NOTE: The actual City class and tile access API must be verified via decompilation.
    /// This skeleton defines the detection algorithm independent of the game API.
    /// </summary>
    public static class CoastalCityDetector
    {
        /// <summary>
        /// Checks if a position has water tiles within a given radius.
        /// </summary>
        /// <param name="isWater">Function that returns true if a tile is water</param>
        /// <param name="centerX">City center X</param>
        /// <param name="centerY">City center Y</param>
        /// <param name="searchRadius">How far from city center to check (default 5)</param>
        public static bool IsCoastal(Func<int, int, bool> isWater, int centerX, int centerY,
                                      int searchRadius = 5)
        {
            for (int dx = -searchRadius; dx <= searchRadius; dx++)
            {
                for (int dy = -searchRadius; dy <= searchRadius; dy++)
                {
                    if (isWater(centerX + dx, centerY + dy))
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Finds the nearest water tile to a given position.
        /// Used for determining dock placement.
        /// </summary>
        public static (int x, int y)? FindNearestWater(Func<int, int, bool> isWater,
                                                         int centerX, int centerY,
                                                         int maxRadius = 10)
        {
            for (int r = 1; r <= maxRadius; r++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    for (int dy = -r; dy <= r; dy++)
                    {
                        if (Math.Abs(dx) != r && Math.Abs(dy) != r) continue;
                        if (isWater(centerX + dx, centerY + dy))
                            return (centerX + dx, centerY + dy);
                    }
                }
            }
            return null;
        }
    }
}
