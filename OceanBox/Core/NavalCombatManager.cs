using System;
using System.Collections.Generic;
using OceanBox.Entities.Ships;

namespace OceanBox.Core
{
    /// <summary>
    /// Manages ship-to-ship combat resolution, damage calculation,
    /// and fleet engagements between warships, pirates, and trade vessels.
    /// </summary>
    public class NavalCombatManager
    {
        public struct CombatResult
        {
            public bool AttackerWon;
            public float AttackerDamageTaken;
            public float DefenderDamageTaken;
            public float LootCaptured;
        }

        private static readonly Random _defaultRng = new Random();

        /// <summary>
        /// Resolves a single attack between two ships (convenience overload).
        /// </summary>
        public CombatResult ResolveAttack(ShipBase attacker, ShipBase defender, float damageOverride = -1f)
        {
            return ResolveAttack(attacker, defender, _defaultRng, damageOverride);
        }

        /// <summary>
        /// Resolves a single attack between two ships.
        /// </summary>
        public CombatResult ResolveAttack(ShipBase attacker, ShipBase defender, Random rng, float damageOverride = -1f)
        {
            var result = new CombatResult();

            float attackDamage = GetAttackDamage(attacker);
            float defenseDamage = GetAttackDamage(defender) * 0.5f; // Defender fights back at half

            // Apply random variance ±20%
            attackDamage *= 0.8f + (float)rng.NextDouble() * 0.4f;
            defenseDamage *= 0.8f + (float)rng.NextDouble() * 0.4f;

            defender.TakeDamage(attackDamage);
            attacker.TakeDamage(defenseDamage);

            result.AttackerDamageTaken = defenseDamage;
            result.DefenderDamageTaken = attackDamage;
            result.AttackerWon = defender.Health <= 0;

            if (result.AttackerWon && attacker is PirateShip pirate)
            {
                result.LootCaptured = Math.Min(defender.CargoCapacity * 0.5f,
                                                pirate.CargoCapacity - pirate.Plunder);
                pirate.Plunder += result.LootCaptured;
            }

            return result;
        }

        /// <summary>
        /// Checks if two ships are in combat range.
        /// </summary>
        public bool InRange(ShipBase a, ShipBase b, int range = 3)
        {
            return Math.Abs(a.TileX - b.TileX) <= range &&
                   Math.Abs(a.TileY - b.TileY) <= range;
        }

        /// <summary>
        /// Finds the nearest enemy ship within detection range.
        /// </summary>
        public ShipBase FindNearestEnemy(ShipBase ship, IReadOnlyList<ShipBase> candidates, int detectionRange = 15)
        {
            ShipBase nearest = null;
            float nearestDist = detectionRange * detectionRange;

            foreach (var candidate in candidates)
            {
                if (candidate.KingdomId == ship.KingdomId) continue;
                if (candidate.CurrentState == ShipBase.ShipState.Sinking) continue;

                float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(
                    ship.TileX, ship.TileY, candidate.TileX, candidate.TileY);

                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = candidate;
                }
            }

            return nearest;
        }

        private float GetAttackDamage(ShipBase ship)
        {
            if (ship is Warship warship) return warship.AttackDamage;
            if (ship is PirateShip pirate) return pirate.AttackDamage;
            return 5f; // Trade ships and fishing boats fight poorly
        }
    }
}
