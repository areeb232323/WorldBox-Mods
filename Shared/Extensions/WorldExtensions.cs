namespace WorldBoxMods.Shared.Extensions
{
    /// <summary>
    /// Extension methods for WorldBox world-level objects.
    /// Methods are commented out until actual MapBox/World API is confirmed via dnSpy.
    /// </summary>
    public static class WorldExtensions
    {
        // TODO: Uncomment after verifying MapBox API via dnSpy

        // public static int GetOceanTileCount(this MapBox world)
        // {
        //     int count = 0;
        //     for (int x = 0; x < world.width; x++)
        //         for (int y = 0; y < world.height; y++)
        //             if (world.GetTile(x, y).Type.ocean)
        //                 count++;
        //     return count;
        // }

        // public static List<City> GetCoastalCities(this MapBox world)
        // {
        //     var coastal = new List<City>();
        //     foreach (var city in world.citiesList)
        //     {
        //         foreach (var tile in city.tiles)
        //         {
        //             if (tile.IsCoastal())
        //             {
        //                 coastal.Add(city);
        //                 break;
        //             }
        //         }
        //     }
        //     return coastal;
        // }
    }
}
