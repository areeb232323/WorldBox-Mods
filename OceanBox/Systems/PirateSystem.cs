using System;
using System.Collections.Generic;
using OceanBox.Config;
using OceanBox.Entities.Ships;

namespace OceanBox.Systems
{
    /// <summary>
    /// Manages pirate spawning, raids, and fleet growth.
    /// Pirates emerge from hidden coves, attack trade ships and fishing boats,
    /// raid coastal cities, and accumulate plunder. Their threat scales with
    /// the overall maritime economy — more trade means more pirates.
    /// </summary>
    public class PirateSystem
    {
        /// <summary>
        /// A hidden pirate cove location along the coast.
        /// </summary>
        public struct PirateCove
        {
            public int X, Y;
            public float Plunder;
            public int ShipsSpawned;
        }

        private readonly OceanBoxConfig _config;
        private readonly List<PirateCove> _coves = new List<PirateCove>();
        private readonly List<PirateShip> _pirates = new List<PirateShip>();
        private int _tickCounter;
        private Random _rng;

        public IReadOnlyList<PirateShip> Pirates => _pirates;

        public PirateSystem(OceanBoxConfig config, int seed)
        {
            _config = config;
            _rng = new Random(seed);
        }

        public void Update()
        {
            if (!_config.EnablePirates) return;

            _tickCounter++;

            foreach (var pirate in _pirates)
                pirate.Update();

            // Spawn new pirates from coves
            if (_tickCounter % 100 == 0)
                TrySpawnPirate();

            // Assign targets to idle pirates
            if (_tickCounter % 50 == 0)
                AssignTargets();

            _pirates.RemoveAll(p => p.CurrentState == ShipBase.ShipState.Sinking);
        }

        /// <summary>
        /// Establishes a pirate cove at a random coastal location.
        /// Called during world initialization.
        /// </summary>
        public void AddCove(int x, int y)
        {
            _coves.Add(new PirateCove { X = x, Y = y, Plunder = 0, ShipsSpawned = 0 });
        }

        /// <summary>
        /// Finds suitable cove locations along the coast.
        /// </summary>
        public void InitializeCoves(Func<int, int, bool> isCoastalWater, int worldWidth, int worldHeight, int count = 3)
        {
            int attempts = 0;
            while (_coves.Count < count && attempts < 1000)
            {
                int x = _rng.Next(worldWidth);
                int y = _rng.Next(worldHeight);
                if (isCoastalWater(x, y))
                {
                    // Ensure coves aren't too close together
                    bool tooClose = false;
                    foreach (var cove in _coves)
                    {
                        if (WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, cove.X, cove.Y) < 2500)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (!tooClose) AddCove(x, y);
                }
                attempts++;
            }
        }

        private void TrySpawnPirate()
        {
            if (_pirates.Count >= _config.MaxPirateShips) return;

            foreach (var cove in _coves)
            {
                if (_rng.NextDouble() < _config.PirateSpawnRate)
                {
                    var pirate = new PirateShip(cove.X, cove.Y, _rng.Next());
                    _pirates.Add(pirate);
                    break;
                }
            }
        }

        private void AssignTargets()
        {
            // TODO: Query TradeSystem and FishingSystem for ship positions
            // Assign idle pirates to nearby targets
            foreach (var pirate in _pirates)
            {
                if (pirate.Action == PirateShip.PirateAction.Lurking)
                {
                    // TODO: Find nearest trade ship or fishing boat
                    // pirate.SetHuntTarget(targetX, targetY);
                }
            }
        }
    }
}
