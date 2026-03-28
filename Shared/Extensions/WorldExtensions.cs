using System.Collections.Generic;

namespace WorldBoxMods.Shared.Extensions
{
    /// <summary>
    /// Extension methods for WorldBox world-level objects.
    /// </summary>
    public static class WorldExtensions
    {
        /// <summary>
        /// Counts the total number of ocean tiles on the current map.
        /// </summary>
        public static int GetOceanTileCount()
        {
            if (World.world == null) return 0;
            int count = 0;
            int width = MapBox.width;
            int height = MapBox.height;
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    var tile = World.world.GetTile(x, y);
                    if (tile != null && tile.Type.ocean)
                        count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Returns all cities that have at least one zone tile adjacent to ocean.
        /// </summary>
        public static List<City> GetCoastalCities()
        {
            var coastal = new List<City>();
            if (World.world?.cities == null) return coastal;

            foreach (City city in World.world.cities.list)
            {
                bool found = false;
                foreach (var zone in city.zones)
                {
                    if (zone.centerTile == null) continue;
                    foreach (var neighbor in zone.centerTile.neighboursAll)
                    {
                        if (neighbor != null && neighbor.Type.ocean)
                        {
                            found = true;
                            break;
                        }
                    }
                    if (found) break;
                }
                if (found) coastal.Add(city);
            }
            return coastal;
        }
    }
}
