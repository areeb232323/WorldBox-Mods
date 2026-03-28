using System;
using System.Collections.Generic;
using UnityEngine;
using WorldForge.Utils;

namespace WorldForge.Core
{
    /// <summary>
    /// Runtime helper for post-process biome transforms applied to the currently loaded world.
    /// Stores a one-level tile snapshot diff so the last transform can be undone safely.
    /// </summary>
    public static class WorldTransformRuntime
    {
        private sealed class TransformSnapshot
        {
            public readonly List<TileState> Tiles = new List<TileState>();
        }

        private struct TileState
        {
            public int X;
            public int Y;
            public string MainTypeId;
            public string TopTypeId;
            public int Height;
        }

        private static TransformSnapshot _lastSnapshot;

        public static bool HasUndo => _lastSnapshot != null && _lastSnapshot.Tiles.Count > 0;
        public static int ChangedTileCount => _lastSnapshot?.Tiles.Count ?? 0;

        public static bool ApplyTransform(WorldGenerator.WorldData fields)
        {
            if (fields?.Biomes == null || fields.Heightmap == null || World.world == null)
                return false;

            var snapshot = new TransformSnapshot();
            int width = Math.Min(MapBox.width, fields.Biomes.GetLength(0));
            int height = Math.Min(MapBox.height, fields.Biomes.GetLength(1));

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    var tile = World.world.GetTile(x, y);
                    if (tile == null || tile.Type.ocean)
                        continue;

                    var target = TileMapper.BiomeToTileInfo(fields.Biomes[x, y]);
                    string currentMain = tile.main_type?.id ?? tile.Type?.id;
                    string currentTop = tile.top_type?.id;

                    if (string.Equals(currentMain, target.mainType, StringComparison.Ordinal) &&
                        string.Equals(currentTop, target.topType, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    snapshot.Tiles.Add(new TileState
                    {
                        X = x,
                        Y = y,
                        MainTypeId = currentMain,
                        TopTypeId = currentTop,
                        Height = tile.Height
                    });

                    TileMapper.ApplyBiomeToTile(tile, fields.Biomes[x, y], hasRiver: false);
                }
            }

            _lastSnapshot = snapshot;
            TryRedrawTiles();
            WorldGenerator.PublishCrossModData(fields, includeHistory: false);
            return true;
        }

        public static bool UndoLastTransform()
        {
            if (!HasUndo || World.world == null)
                return false;

            foreach (var state in _lastSnapshot.Tiles)
            {
                var tile = World.world.GetTile(state.X, state.Y);
                if (tile == null)
                    continue;

                if (!string.IsNullOrWhiteSpace(state.MainTypeId))
                    tile.setTileType(state.MainTypeId);

                tile.Height = state.Height;
                TileMapper.ApplyTopTile(tile, state.TopTypeId);
            }

            _lastSnapshot = null;
            TryRedrawTiles();
            return true;
        }

        private static void TryRedrawTiles()
        {
            try
            {
                World.world?.redrawTiles();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[WorldForge] redrawTiles failed during transform update: {ex.Message}");
            }
        }
    }
}
