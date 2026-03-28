using System;
using System.Collections.Generic;

namespace OceanBox.Utils
{
    /// <summary>
    /// Grid-based spatial hash for fast proximity queries on entities (ships, creatures).
    /// Replaces linear scans in PirateSystem.AssignTargets, NavalCombatManager, etc.
    /// </summary>
    public class SpatialHash<T> where T : class
    {
        private readonly int _cellSize;
        private readonly Dictionary<long, List<T>> _cells = new Dictionary<long, List<T>>();
        private readonly Dictionary<T, long> _entityCell = new Dictionary<T, long>();

        public SpatialHash(int cellSize = 16)
        {
            _cellSize = cellSize;
        }

        /// <summary>
        /// Inserts an entity at the given world position.
        /// </summary>
        public void Insert(T entity, int x, int y)
        {
            long key = CellKey(x, y);
            if (!_cells.TryGetValue(key, out var list))
            {
                list = new List<T>();
                _cells[key] = list;
            }
            list.Add(entity);
            _entityCell[entity] = key;
        }

        /// <summary>
        /// Removes an entity. Call before reinserting at a new position.
        /// </summary>
        public void Remove(T entity)
        {
            if (!_entityCell.TryGetValue(entity, out long key)) return;
            if (_cells.TryGetValue(key, out var list))
            {
                list.Remove(entity);
                if (list.Count == 0)
                    _cells.Remove(key);
            }
            _entityCell.Remove(entity);
        }

        /// <summary>
        /// Updates an entity's position. Efficiently skips if the cell hasn't changed.
        /// </summary>
        public void Update(T entity, int x, int y)
        {
            long newKey = CellKey(x, y);
            if (_entityCell.TryGetValue(entity, out long oldKey) && oldKey == newKey)
                return;
            Remove(entity);
            Insert(entity, x, y);
        }

        /// <summary>
        /// Queries all entities within a radius of the given position.
        /// </summary>
        public List<T> QueryRadius(int centerX, int centerY, float radius)
        {
            var result = new List<T>();
            float radiusSq = radius * radius;

            int minCX = (int)Math.Floor((centerX - radius) / _cellSize);
            int maxCX = (int)Math.Floor((centerX + radius) / _cellSize);
            int minCY = (int)Math.Floor((centerY - radius) / _cellSize);
            int maxCY = (int)Math.Floor((centerY + radius) / _cellSize);

            for (int cx = minCX; cx <= maxCX; cx++)
            {
                for (int cy = minCY; cy <= maxCY; cy++)
                {
                    long key = PackKey(cx, cy);
                    if (!_cells.TryGetValue(key, out var list)) continue;
                    result.AddRange(list);
                }
            }

            return result;
        }

        /// <summary>
        /// Returns all entities in the same cell as the given position.
        /// </summary>
        public List<T> QueryCell(int x, int y)
        {
            long key = CellKey(x, y);
            if (_cells.TryGetValue(key, out var list))
                return new List<T>(list);
            return new List<T>();
        }

        /// <summary>
        /// Clears all entries.
        /// </summary>
        public void Clear()
        {
            _cells.Clear();
            _entityCell.Clear();
        }

        public int Count => _entityCell.Count;

        private long CellKey(int x, int y)
        {
            int cx = x >= 0 ? x / _cellSize : (x - _cellSize + 1) / _cellSize;
            int cy = y >= 0 ? y / _cellSize : (y - _cellSize + 1) / _cellSize;
            return PackKey(cx, cy);
        }

        private static long PackKey(int cx, int cy)
        {
            return ((long)cx << 32) | (uint)cy;
        }
    }
}
