namespace WorldBoxMods.Shared.Extensions
{
    /// <summary>
    /// Extension methods for WorldBox tile objects.
    /// Note: These use the publicized Assembly-CSharp API.
    /// </summary>
    public static class TileExtensions
    {
        /// <summary>
        /// Returns true if this ocean tile is adjacent to at least one land tile.
        /// </summary>
        public static bool IsCoastalTile(this WorldTile tile)
        {
            if (tile == null || !tile.Type.ocean) return false;
            foreach (var neighbor in tile.neighboursAll)
            {
                if (neighbor != null && !neighbor.Type.ocean)
                    return true;
            }
            return false;
        }
    }
}
