namespace WorldBoxMods.Shared.Extensions
{
    /// <summary>
    /// Extension methods for WorldBox tile objects.
    /// Methods are commented out until actual WorldTile type is confirmed via dnSpy.
    /// </summary>
    public static class TileExtensions
    {
        // TODO: Uncomment after verifying WorldTile API via dnSpy

        // public static bool IsOcean(this WorldTile tile)
        // {
        //     return tile.Type.ocean;
        // }

        // public static bool IsCoastal(this WorldTile tile)
        // {
        //     if (!tile.Type.ocean) return false;
        //     foreach (var neighbor in tile.neighbours)
        //     {
        //         if (!neighbor.Type.ocean) return true;
        //     }
        //     return false;
        // }

        // public static bool IsDeepOcean(this WorldTile tile)
        // {
        //     return tile.Type.ocean && tile.data.depth > 3;
        // }

        // public static float GetDepthNormalized(this WorldTile tile, float maxDepth = 10f)
        // {
        //     return MathUtils.Clamp01(tile.data.depth / maxDepth);
        // }
    }
}
