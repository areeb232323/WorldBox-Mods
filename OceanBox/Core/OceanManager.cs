using System;
using System.Collections.Generic;
using OceanBox.Config;
using OceanBox.Ecosystem;
using OceanBox.Entities.SeaCreatures;
using OceanBox.Entities.Ships;
using OceanBox.Events;
using OceanBox.Rendering;
using OceanBox.Systems;
using UnityEngine;
using WorldBoxMods.Shared.Diagnostics;
using WorldBoxMods.Shared.Logging;
using WorldBoxMods.Shared.Simulation;

namespace OceanBox.Core
{
    /// <summary>
    /// Central coordinator for all ocean systems.
    /// Manages the lifecycle of sea creatures, ships, storms, port infrastructure,
    /// and the NPZD ecosystem simulation.
    /// </summary>
    public class OceanManager
    {
        public enum PortPolicy
        {
            Auto,
            ExportFocus,
            ImportFocus,
            Blockade
        }

        public class PortRecord
        {
            public long CityId;
            public string CityName;
            public string KingdomId;
            public int TileX;
            public int TileY;
            public int Population;
            public int Tier;
            public int DockSlots;
            public float DefenseRating;
            public float Throughput;
            public float RouteDemand;
            public float PiracyRisk;
            public bool IsFrontline;
            public PortPolicy Policy;

            /// <summary>Cargo inventory stored at this port, keyed by cargo type.</summary>
            public Dictionary<string, float> StoredCargo = new Dictionary<string, float>();
            /// <summary>Queue of ship IDs waiting to dock when all slots are occupied.</summary>
            public Queue<int> ShipQueue = new Queue<int>();
            /// <summary>Number of dock slots currently in use.</summary>
            public int OccupiedSlots;

            public bool HasFreeDock => OccupiedSlots < DockSlots;

            public void OccupyDock() { if (OccupiedSlots < DockSlots) OccupiedSlots++; }
            public void ReleaseDock() { if (OccupiedSlots > 0) OccupiedSlots--; }

            public void AddCargo(string cargoType, float amount)
            {
                if (StoredCargo.ContainsKey(cargoType))
                    StoredCargo[cargoType] += amount;
                else
                    StoredCargo[cargoType] = amount;
            }

            public float TakeCargo(string cargoType, float maxAmount)
            {
                if (!StoredCargo.ContainsKey(cargoType)) return 0f;
                float available = StoredCargo[cargoType];
                float taken = Math.Min(available, maxAmount);
                StoredCargo[cargoType] = available - taken;
                if (StoredCargo[cargoType] <= 0.001f) StoredCargo.Remove(cargoType);
                return taken;
            }
        }

        public struct HoverCellInfo
        {
            public int TileX;
            public int TileY;
            public OceanGrid.DepthBand DepthClass;
            public float Nutrients;
            public float Oxygen;
            public float FishBiomass;
            public float PredatorBiomass;
            public float Stratification;
            public float TrendNutrients;
            public float TrendOxygen;
            public float TrendFishBiomass;
            public bool IsDeadZone;
            public bool HasBloom;
            public bool HasStormInfluence;
            public bool HasTsunamiInfluence;
            public bool HasWhirlpoolInfluence;
        }

        public struct SeaHazardProfile
        {
            public float Piracy;
            public float Storms;
            public float Blockade;
            public float Total;
        }

        private static OceanManager _instance;

        private readonly List<Warship> _warships = new List<Warship>();
        private readonly List<Shark> _sharks = new List<Shark>();
        private readonly List<Whale> _whales = new List<Whale>();
        private readonly List<Kraken> _krakens = new List<Kraken>();
        private readonly List<PortRecord> _ports = new List<PortRecord>();
        private readonly TickProfiler _profiler = new TickProfiler("OceanBox", 1200);
        private readonly ModLogger _log = new ModLogger("OceanBox");

        private OceanBoxConfig _config;
        private bool _initialized;
        private int _tickCounter;

        public FishingSystem Fishing { get; private set; }
        public TradeSystem Trade { get; private set; }
        public PirateSystem Pirates { get; private set; }
        public OceanBiomeSystem BiomeSystem { get; private set; }
        public NavalCombatManager Combat { get; private set; }
        public OceanEventSystem OceanEvents { get; private set; }
        public StormSystem Storms => OceanEvents?.Storms;

        public OceanGrid EcosystemGrid { get; private set; }
        public NPZDSimulator Ecosystem { get; private set; }
        private NPZDParams _npzdParams;

        private TradeRouteRenderer _tradeRouteRenderer;
        private OceanOverlay _oceanOverlay;
        private TickScheduler _scheduler;
        private OceanGrid.Cell[,] _baselineGridSnapshot;

        public static OceanManager Instance
        {
            get
            {
                if (_instance == null) _instance = new OceanManager();
                return _instance;
            }
        }

        public IReadOnlyList<Warship> Warships => _warships;
        public IReadOnlyList<Shark> Sharks => _sharks;
        public IReadOnlyList<Whale> Whales => _whales;
        public IReadOnlyList<Kraken> Krakens => _krakens;
        public IReadOnlyList<PortRecord> Ports => _ports;

        public void Initialize()
        {
            _config = Mod.Config ?? new OceanBoxConfig();
            _npzdParams = new NPZDParams();

            Fishing = new FishingSystem(_config);
            Trade = new TradeSystem(_config);
            Pirates = new PirateSystem(_config, MapBox.current_world_seed_id);
            BiomeSystem = new OceanBiomeSystem();
            Combat = new NavalCombatManager();
            OceanEvents = new OceanEventSystem(MapBox.current_world_seed_id, _config);

            Pirates.SetSystemReferences(Trade, Fishing);

            var rendererGO = new GameObject("OceanBox_Renderers");
            UnityEngine.Object.DontDestroyOnLoad(rendererGO);
            _tradeRouteRenderer = rendererGO.AddComponent<TradeRouteRenderer>();
            _tradeRouteRenderer.SetTradeSystem(Trade);
            _oceanOverlay = rendererGO.AddComponent<OceanOverlay>();
            ConfigureScheduler();

            _initialized = true;
            _log.Info("OceanManager initialized");
        }

        /// <summary>
        /// Called from Harmony patch after world generation or save loading completes.
        /// Rebuilds all runtime-only systems from the current map and optionally
        /// restores OceanBox-specific state from a sidecar save file.
        /// </summary>
        public void OnWorldGenerated()
        {
            if (!_initialized || World.world == null) return;

            ResetRuntimeState();
            _tickCounter = 0;
            _scheduler?.Reset();

            int width = MapBox.width;
            int height = MapBox.height;
            int seed = MapBox.current_world_seed_id;
            var rng = new System.Random(seed);

            BiomeSystem.ClassifyOceanZones(
                (x, y) => World.world.GetTile(x, y)?.Type.ocean ?? false,
                (x, y) =>
                {
                    var tile = World.world.GetTile(x, y);
                    return tile != null ? tile.Height / 255f : 0f;
                },
                width, height, seed);

            EcosystemGrid = new OceanGrid(_npzdParams.CellSize);
            EcosystemGrid.Initialize(
                width, height,
                (x, y) => World.world.GetTile(x, y)?.Type.ocean ?? false,
                (x, y) =>
                {
                    var tile = World.world.GetTile(x, y);
                    return tile != null ? tile.Height / 255f : 0f;
                });
            Ecosystem = new NPZDSimulator(EcosystemGrid, _npzdParams);

            if (WorldBoxMods.Shared.CrossMod.OceanFieldData.HasData)
                ApplyWorldForgeData();

            CaptureBaselineGrid();
            _oceanOverlay.SetGrid(EcosystemGrid);
            RefreshPorts();

            bool restored = TryRestoreSavedState(OceanPersistence.ConsumePendingRestorePath());
            if (!restored)
            {
                SpawnInitialEcosystem(rng, width, height);
                Pirates.InitializeCoves(
                    (x, y) =>
                    {
                        var tile = World.world.GetTile(x, y);
                        if (tile == null || !tile.Type.ocean) return false;
                        return !tile.IsOceanAround();
                    },
                    width, height);

                Trade.EvaluateNow();
                EnsureBaselineWarships(rng);
                UpdateFleetAssignments();
            }

            RefreshPorts();
            _log.Info($"World generated: restored={restored}, ports={_ports.Count}, ships={GetAllShips().Count}, storms={Storms?.ActiveStorms.Count ?? 0}");
        }

        public void OnOceanTileCreated(WorldTile tile)
        {
            if (!_initialized || tile == null || EcosystemGrid == null || World.world == null)
                return;

            EcosystemGrid.RefreshRegionAroundTile(
                tile.x,
                tile.y,
                MapBox.width,
                MapBox.height,
                (x, y) => World.world.GetTile(x, y)?.Type.ocean ?? false,
                (x, y) =>
                {
                    var worldTile = World.world.GetTile(x, y);
                    return worldTile != null ? worldTile.Height / 255f : 0f;
                });
        }

        /// <summary>
        /// Registers a newly built vanilla boat into the OceanBox runtime model.
        /// Ports under threat bias toward warships, allied coastal cities bias toward trade,
        /// and the remaining capacity falls back to fishing boats.
        /// </summary>
        public void OnBoatBuilt(City city, Actor boat)
        {
            if (!_initialized || city?.kingdom == null || boat == null) return;
            if (!TryFindLaunchTile(city, out int launchX, out int launchY)) return;

            string kingdomId = city.kingdom.data.id.ToString();
            RefreshPorts();

            if (ShouldBuildWarship(city, kingdomId))
            {
                SpawnWarship(launchX, launchY, kingdomId, MapBox.current_world_seed_id + _tickCounter, boat);
                _log.Info($"Registered warship for {city.data.name} at ({launchX},{launchY})");
                return;
            }

            City tradePartner = Trade.FindBestTradePartner(city);
            if (tradePartner != null && ShouldBuildTradeShip(kingdomId))
            {
                var cityTile = city.getTile();
                var targetTile = tradePartner.getTile();
                if (cityTile != null && targetTile != null)
                {
                    var route = Trade.FindRoute(cityTile.x, cityTile.y, targetTile.x, targetTile.y) ??
                                Trade.RestoreRoute(cityTile.x, cityTile.y, targetTile.x, targetTile.y, kingdomId, 0f, 0, true);

                    route.OriginCityName = city.data.name;
                    route.DestinationCityName = tradePartner.data.name;
                    route.RouteValue = Math.Max(route.RouteValue, city.zones.Count * 12f);
                    route.PiracyRisk = CalculateDirectPiracyRisk(cityTile.x, cityTile.y, targetTile.x, targetTile.y);

                    Trade.SpawnTradeShip(cityTile.x, cityTile.y, targetTile.x, targetTile.y, kingdomId, route, boat);
                    _log.Info($"Registered trade ship for {city.data.name} -> {tradePartner.data.name}");
                    return;
                }
            }

            Fishing.SpawnFishingBoat(launchX, launchY, kingdomId, boat);
            _log.Info($"Registered fishing boat for {city.data.name} at ({launchX},{launchY})");
        }

        /// <summary>
        /// Called every frame from Harmony LateUpdate patch.
        /// Uses tiered tick scheduling and shared profiling for performance.
        /// </summary>
        public void Update()
        {
            if (!_initialized || World.world == null) return;

            _tickCounter++;

            try
            {
                _scheduler?.Advance(Time.deltaTime);
            }
            catch (Exception ex)
            {
                _log.Error("Update error", ex);
            }
            finally
            {
                _profiler.Tick();
            }
        }

        public Warship SpawnWarship(int x, int y, string kingdomId, int seed, Actor existingActor = null)
        {
            var warship = new Warship(x, y, kingdomId, seed);
            _warships.Add(warship);

            if (existingActor != null)
            {
                warship.BindToActor(existingActor);
                return warship;
            }

            var tile = World.world?.GetTile(x, y);
            if (tile != null)
            {
                var actor = World.world.units.spawnNewUnit("oceanbox_warship", tile);
                warship.BindToActor(actor);
            }

            return warship;
        }

        public Shark SpawnShark(int x, int y, int seed, Actor existingActor = null)
        {
            var shark = new Shark(x, y, seed);
            _sharks.Add(shark);

            if (existingActor != null)
            {
                shark.BindToActor(existingActor);
                return shark;
            }

            var tile = World.world?.GetTile(x, y);
            if (tile != null)
            {
                var actor = World.world.units.spawnNewUnit("oceanbox_shark", tile);
                shark.BindToActor(actor);
            }

            return shark;
        }

        public Whale SpawnWhale(int x, int y, int seed, Actor existingActor = null)
        {
            var whale = new Whale(x, y, seed);
            _whales.Add(whale);

            if (existingActor != null)
            {
                whale.BindToActor(existingActor);
                return whale;
            }

            var tile = World.world?.GetTile(x, y);
            if (tile != null)
            {
                var actor = World.world.units.spawnNewUnit("oceanbox_whale", tile);
                whale.BindToActor(actor);
            }

            return whale;
        }

        public Kraken SpawnKraken(int x, int y, int seed, Actor existingActor = null)
        {
            var kraken = new Kraken(x, y, seed);
            _krakens.Add(kraken);

            if (existingActor != null)
            {
                kraken.BindToActor(existingActor);
                return kraken;
            }

            var tile = World.world?.GetTile(x, y);
            if (tile != null)
            {
                var actor = World.world.units.spawnNewUnit("oceanbox_kraken", tile);
                kraken.BindToActor(actor);
            }

            return kraken;
        }

        public float CalculateRoutePiracyRisk(List<(int X, int Y)> path)
        {
            if (path == null || path.Count == 0) return 0f;

            float total = 0f;
            int samples = 0;
            int stride = Math.Max(1, path.Count / 12);
            for (int i = 0; i < path.Count; i += stride)
            {
                total += GetSeaHazardProfile(path[i].X, path[i].Y).Total;
                samples++;
            }

            return samples == 0 ? 0f : Math.Min(1f, total / samples);
        }

        public float CalculateDirectPiracyRisk(int x1, int y1, int x2, int y2)
        {
            return CalculateDirectHazardProfile(x1, y1, x2, y2).Total;
        }

        public SeaHazardProfile CalculateDirectHazardProfile(int x1, int y1, int x2, int y2)
        {
            int steps = Math.Max(Math.Abs(x2 - x1), Math.Abs(y2 - y1));
            if (steps == 0)
                return GetSeaHazardProfile(x1, y1);

            SeaHazardProfile total = default;
            int samples = 0;
            int stride = Math.Max(1, steps / 10);
            for (int i = 0; i <= steps; i += stride)
            {
                float t = (float)i / steps;
                int x = x1 + (int)((x2 - x1) * t);
                int y = y1 + (int)((y2 - y1) * t);
                var profile = GetSeaHazardProfile(x, y);
                total.Piracy += profile.Piracy;
                total.Storms += profile.Storms;
                total.Blockade += profile.Blockade;
                samples++;
            }

            if (samples == 0)
                return default;

            total.Piracy /= samples;
            total.Storms /= samples;
            total.Blockade /= samples;
            total.Total = Clamp01(total.Piracy + total.Storms + total.Blockade);
            return total;
        }

        public bool IsDangerousSeaLaneTile(int x, int y)
        {
            return GetSeaHazardProfile(x, y).Total >= 0.35f;
        }

        public int GetPortTierAt(int x, int y)
        {
            PortRecord best = null;
            float bestDist = 18f * 18f;
            foreach (var port in _ports)
            {
                float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, port.TileX, port.TileY);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = port;
                }
            }
            return best?.Tier ?? 1;
        }

        /// <summary>
        /// Feeds city population data into the NPZD nutrient runoff model.
        /// </summary>
        private void UpdateCityRunoff()
        {
            if (Ecosystem == null || World.world?.cities == null) return;

            foreach (City city in World.world.cities.list)
            {
                if (!TryFindLaunchTile(city, out int x, out int y)) continue;
                Ecosystem.UpdateCityRunoff(x, y, city.zones.Count * 10);
            }
        }

        /// <summary>
        /// Syncs NPZD FishBiomass with actual FishSchool entities.
        /// Spawns or removes fish schools based on ecosystem state.
        /// </summary>
        private void SyncEcosystemToEntities()
        {
            if (EcosystemGrid == null) return;

            var rng = new System.Random(Environment.TickCount);

            for (int cx = 0; cx < EcosystemGrid.Width; cx++)
            {
                for (int cy = 0; cy < EcosystemGrid.Height; cy++)
                {
                    var cell = EcosystemGrid.Cells[cx, cy];
                    if (!cell.IsOcean) continue;

                    if (cell.FishBiomass < 0.1f)
                    {
                        foreach (var school in Fishing.FishSchools)
                        {
                            var (scx, scy) = EcosystemGrid.TileToCell(school.TileX, school.TileY);
                            if (scx == cx && scy == cy)
                                school.TakeDamage(school.Health);
                        }
                    }
                    else if (cell.FishBiomass > 3.0f)
                    {
                        bool hasSchoolInCell = false;
                        foreach (var school in Fishing.FishSchools)
                        {
                            var (scx, scy) = EcosystemGrid.TileToCell(school.TileX, school.TileY);
                            if (scx == cx && scy == cy)
                            {
                                hasSchoolInCell = true;
                                break;
                            }
                        }

                        if (!hasSchoolInCell)
                        {
                            int tx = cx * EcosystemGrid.CellSize + rng.Next(EcosystemGrid.CellSize);
                            int ty = cy * EcosystemGrid.CellSize + rng.Next(EcosystemGrid.CellSize);
                            var tile = World.world?.GetTile(tx, ty);
                            if (tile != null && tile.Type.ocean)
                                Fishing.SpawnFishSchool(tx, ty, rng.Next());
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Uses WorldForge's exported ocean depth and nutrient data
        /// to initialize NPZD grid with more accurate starting conditions.
        /// </summary>
        private void ApplyWorldForgeData()
        {
            if (EcosystemGrid == null) return;

            var depth = WorldBoxMods.Shared.CrossMod.OceanFieldData.OceanDepth;
            var runoff = WorldBoxMods.Shared.CrossMod.OceanFieldData.NutrientRunoff;
            var temperature = WorldBoxMods.Shared.CrossMod.OceanFieldData.Temperature;
            var moisture = WorldBoxMods.Shared.CrossMod.OceanFieldData.Moisture;
            var coralMask = WorldBoxMods.Shared.CrossMod.OceanFieldData.CoralMask;
            var trenchMask = WorldBoxMods.Shared.CrossMod.OceanFieldData.TrenchMask;
            var fishBias = WorldBoxMods.Shared.CrossMod.OceanFieldData.InitialFishBias;
            var depthClass = WorldBoxMods.Shared.CrossMod.OceanFieldData.DepthClass;
            int ofdW = WorldBoxMods.Shared.CrossMod.OceanFieldData.Width;
            int ofdH = WorldBoxMods.Shared.CrossMod.OceanFieldData.Height;

            for (int cx = 0; cx < EcosystemGrid.Width; cx++)
            {
                for (int cy = 0; cy < EcosystemGrid.Height; cy++)
                {
                    var cell = EcosystemGrid.Cells[cx, cy];
                    if (!cell.IsOcean) continue;

                    int tx = cx * EcosystemGrid.CellSize + EcosystemGrid.CellSize / 2;
                    int ty = cy * EcosystemGrid.CellSize + EcosystemGrid.CellSize / 2;
                    if (tx >= ofdW || ty >= ofdH) continue;

                    if (depth != null)
                    {
                        float d = depth[tx, ty];
                        cell.Nutrients += d * 2.0f;
                        cell.FishBiomass = d > 0.7f ? 0.3f : cell.FishBiomass;
                        cell.PredatorBiomass += d * 0.4f;
                        cell.MeanDepth = d;
                        cell.DepthClass = ClassifyDepth(d);
                        cell.Stratification = Clamp01(cell.Stratification * 0.5f + d * 0.5f);
                    }

                    if (runoff != null)
                    {
                        float r = runoff[tx, ty];
                        cell.NutrientRunoff += r * 0.1f;
                        cell.Nutrients += r * 1.5f;
                    }

                    if (temperature != null)
                        cell.Temperature = 8f + temperature[tx, ty] * 18f;
                    if (moisture != null && runoff != null)
                        cell.NutrientRunoff += moisture[tx, ty] * 0.01f;
                    if (fishBias != null)
                        cell.FishBiomass += fishBias[tx, ty] * 2.5f;
                    if (coralMask != null && coralMask[tx, ty])
                    {
                        cell.Nutrients += 0.4f;
                        cell.FishBiomass += 0.8f;
                    }
                    if (trenchMask != null && trenchMask[tx, ty])
                    {
                        cell.MeanDepth = Math.Max(cell.MeanDepth, 0.85f);
                        cell.PredatorBiomass += 0.45f;
                    }
                    if (depthClass != null)
                    {
                        switch (depthClass[tx, ty])
                        {
                            case WorldBoxMods.Shared.CrossMod.OceanDepthClass.Shelf:
                                cell.DepthClass = OceanGrid.DepthBand.Shelf;
                                break;
                            case WorldBoxMods.Shared.CrossMod.OceanDepthClass.Pelagic:
                                cell.DepthClass = OceanGrid.DepthBand.Pelagic;
                                break;
                            case WorldBoxMods.Shared.CrossMod.OceanDepthClass.Abyssal:
                                cell.DepthClass = OceanGrid.DepthBand.Abyssal;
                                break;
                        }
                    }

                    EcosystemGrid.Cells[cx, cy] = cell;
                }
            }

            WorldBoxMods.Shared.CrossMod.OceanFieldData.Clear();
            _log.Info("Applied WorldForge ocean field data to NPZD grid");
        }

        public List<ShipBase> GetAllShips()
        {
            var ships = new List<ShipBase>();
            if (Trade != null)
                foreach (var s in Trade.TradeShips) ships.Add(s);
            if (Fishing != null)
                foreach (var s in Fishing.FishingBoats) ships.Add(s);
            if (Pirates != null)
                foreach (var s in Pirates.Pirates) ships.Add(s);
            foreach (var warship in _warships)
                ships.Add(warship);
            return ships;
        }

        public void ToggleTradeRouteOverlay()
        {
            if (_tradeRouteRenderer != null)
                _tradeRouteRenderer.ToggleVisibility();
        }

        public void ToggleOceanOverlay()
        {
            if (_oceanOverlay != null)
                _oceanOverlay.CycleMode();
        }

        public void SetOceanOverlay(OceanOverlay.OverlayMode mode)
        {
            if (_oceanOverlay != null)
                _oceanOverlay.SetMode(mode);
        }

        public bool IsTradeOverlayVisible => _tradeRouteRenderer != null && _tradeRouteRenderer.IsVisible;
        public OceanOverlay.OverlayMode CurrentOverlayMode => _oceanOverlay?.CurrentMode ?? OceanOverlay.OverlayMode.None;
        internal OceanGrid.Cell[,] BaselineGridSnapshot => _baselineGridSnapshot;

        public bool TryGetHoveredCellInfo(out HoverCellInfo info)
        {
            info = default;
            if (EcosystemGrid?.Cells == null || Camera.main == null)
                return false;

            Vector3 worldPoint = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            int tileX = Mathf.RoundToInt(worldPoint.x);
            int tileY = Mathf.RoundToInt(worldPoint.y);
            if (tileX < 0 || tileX >= MapBox.width || tileY < 0 || tileY >= MapBox.height)
                return false;

            var cellValue = EcosystemGrid.GetCellAtTile(tileX, tileY);
            if (!cellValue.HasValue || !cellValue.Value.IsOcean)
                return false;

            var cell = cellValue.Value;
            info = new HoverCellInfo
            {
                TileX = tileX,
                TileY = tileY,
                DepthClass = cell.DepthClass,
                Nutrients = cell.Nutrients,
                Oxygen = cell.Oxygen,
                FishBiomass = cell.FishBiomass,
                PredatorBiomass = cell.PredatorBiomass,
                Stratification = cell.Stratification,
                TrendNutrients = cell.TrendNutrients,
                TrendOxygen = cell.TrendOxygen,
                TrendFishBiomass = cell.TrendFishBiomass,
                IsDeadZone = cell.IsDeadZone,
                HasBloom = cell.HasBloom,
                HasStormInfluence = cell.HasStormInfluence,
                HasTsunamiInfluence = cell.HasTsunamiInfluence,
                HasWhirlpoolInfluence = cell.HasWhirlpoolInfluence
            };
            return true;
        }

        public bool TryGetPortForCity(long cityId, out PortRecord port)
        {
            foreach (var candidate in _ports)
            {
                if (candidate.CityId == cityId)
                {
                    port = candidate;
                    return true;
                }
            }

            port = null;
            return false;
        }

        public string GetMaritimeHealthLabel(PortRecord port)
        {
            if (port == null || EcosystemGrid == null)
                return "Unknown";

            var cell = EcosystemGrid.GetCellAtTile(port.TileX, port.TileY);
            if (!cell.HasValue || !cell.Value.IsOcean)
                return "Unknown";

            float stress = 0f;
            if (cell.Value.Oxygen < 3f) stress += 0.45f;
            if (cell.Value.FishBiomass < 0.75f) stress += 0.25f;
            if (port.PiracyRisk > 0.35f) stress += 0.2f;
            if (port.IsFrontline) stress += 0.15f;

            if (stress >= 0.6f) return "Collapsing";
            if (stress >= 0.3f) return "Stressed";
            return "Good";
        }

        private void ResetRuntimeState()
        {
            Fishing?.ClearState();
            Trade?.ClearState();
            Pirates?.ClearState();
            ClearShips(_warships);
            ClearCreatures(_sharks);
            ClearCreatures(_whales);
            ClearCreatures(_krakens);
            _ports.Clear();
            OceanEvents = new OceanEventSystem(MapBox.current_world_seed_id, _config);
        }

        private void ConfigureScheduler()
        {
            _scheduler = new TickScheduler("OceanBox", _profiler, _log);
            const float frame = 1f / 60f;

            _scheduler.Register("Fishing", 3f * frame, _ => Fishing?.Update());
            _scheduler.Register("Trade", 5f * frame, _ => Trade?.Update());
            _scheduler.Register("Pirates", 5f * frame, _ => Pirates?.Update(), 2f * frame);
            _scheduler.Register("Warships", 4f * frame, _ => UpdateWarships());
            _scheduler.Register("Creatures", 4f * frame, _ => UpdateSeaCreatures(), 1f * frame);
            _scheduler.Register("Hazards", 3f * frame, _ => OceanEvents?.Update(), 1f * frame);
            _scheduler.Register("Ports", 45f * frame, _ => RefreshPorts());
            _scheduler.Register("FleetOrders", 90f * frame, _ => UpdateFleetAssignments(), 15f * frame);
            _scheduler.Register("NPZD", _npzdParams.NPZDTickInterval * frame, _ =>
            {
                if (Ecosystem == null)
                    return;

                UpdateCityRunoff();
                Ecosystem.Step();
                SyncEcosystemToEntities();
            });
        }

        private void SpawnInitialEcosystem(System.Random rng, int width, int height)
        {
            int fishSpawned = 0;
            for (int attempt = 0; attempt < 500 && fishSpawned < _config.MaxFishSchools; attempt++)
            {
                int x = rng.Next(width);
                int y = rng.Next(height);
                var tile = World.world.GetTile(x, y);
                if (tile == null || !tile.Type.ocean) continue;

                var zone = BiomeSystem.GetZone(x, y);
                var props = OceanBiomeSystem.GetProperties(zone);
                if (rng.NextDouble() < props.FishDensity)
                {
                    var school = Fishing.SpawnFishSchool(x, y, rng.Next());
                    if (school != null) fishSpawned++;
                }
            }

            int sharksSpawned = 0;
            for (int attempt = 0; attempt < 400 && sharksSpawned < _config.MaxSharks; attempt++)
            {
                int x = rng.Next(width);
                int y = rng.Next(height);
                var tile = World.world.GetTile(x, y);
                if (tile == null || !tile.Type.ocean) continue;

                var zone = BiomeSystem.GetZone(x, y);
                if (zone == OceanBiomeSystem.OceanZone.OpenOcean || zone == OceanBiomeSystem.OceanZone.DeepOcean)
                {
                    SpawnShark(x, y, rng.Next());
                    sharksSpawned++;
                }
            }

            int whalesSpawned = 0;
            for (int attempt = 0; attempt < 300 && whalesSpawned < _config.MaxWhales; attempt++)
            {
                int x = rng.Next(width);
                int y = rng.Next(height);
                var tile = World.world.GetTile(x, y);
                if (tile == null || !tile.Type.ocean) continue;

                var zone = BiomeSystem.GetZone(x, y);
                if (zone != OceanBiomeSystem.OceanZone.ShallowCoastal)
                {
                    SpawnWhale(x, y, rng.Next());
                    whalesSpawned++;
                }
            }
        }

        private void RefreshPorts()
        {
            _ports.Clear();
            if (World.world?.cities == null) return;

            foreach (City city in World.world.cities.list)
            {
                if (city?.kingdom == null) continue;
                if (!TryFindLaunchTile(city, out int portX, out int portY)) continue;

                int population = city.zones.Count * 10;
                int tier = Math.Min(5, Math.Max(1, population / 45 + 1));
                float throughput = 0f;
                float routeDemand = 0.25f + population / 120f;
                if (Trade != null)
                {
                    foreach (var route in Trade.Routes)
                    {
                        bool touchesPort =
                            (route.OriginX == portX && route.OriginY == portY) ||
                            (route.DestinationX == portX && route.DestinationY == portY);
                        if (!touchesPort)
                            continue;

                        throughput += Math.Max(1f, route.RouteValue) + route.ShipsAssigned * 4f;
                        routeDemand += Math.Max(0.1f, route.RouteValue * 0.02f);
                    }
                }

                int nearbyWarships = 0;
                foreach (var warship in _warships)
                {
                    if (warship.KingdomId != city.kingdom.data.id.ToString()) continue;
                    if (WorldBoxMods.Shared.MathUtils.DistanceSquared(portX, portY, warship.TileX, warship.TileY) <= 20f * 20f)
                        nearbyWarships++;
                }

                float piracyRisk = Pirates?.GetPiracyPressureAt(portX, portY) ?? 0f;
                bool frontline = city.kingdom.hasEnemies();
                PortPolicy policy = frontline
                    ? PortPolicy.Blockade
                    : throughput > routeDemand * 10f
                        ? PortPolicy.ExportFocus
                        : piracyRisk > 0.35f ? PortPolicy.ImportFocus : PortPolicy.Auto;

                _ports.Add(new PortRecord
                {
                    CityId = city.data.id,
                    CityName = city.data.name,
                    KingdomId = city.kingdom.data.id.ToString(),
                    TileX = portX,
                    TileY = portY,
                    Population = population,
                    Tier = tier,
                    DockSlots = 2 + tier * 2,
                    DefenseRating = Math.Min(2.5f, tier * 0.35f + nearbyWarships * 0.25f + (frontline ? 0.2f : 0f)),
                    Throughput = throughput,
                    RouteDemand = routeDemand,
                    PiracyRisk = piracyRisk,
                    IsFrontline = frontline,
                    Policy = policy
                });
            }
        }

        private void UpdateWarships()
        {
            for (int i = _warships.Count - 1; i >= 0; i--)
            {
                var warship = _warships[i];

                if (warship.CurrentState == ShipBase.ShipState.Sinking || warship.Health <= 0f)
                {
                    _warships.RemoveAt(i);
                    continue;
                }

                try
                {
                    if (warship.Health < warship.MaxHealth * 0.35f && IsNearFriendlyPort(warship.TileX, warship.TileY, warship.KingdomId))
                        warship.CurrentState = ShipBase.ShipState.Docked;

                    warship.Update();
                }
                catch (Exception ex)
                {
                    _log.Error("Warship update error", ex);
                }
            }
        }

        private void UpdateSeaCreatures()
        {
            UpdateCreatures(_sharks, "Shark");
            UpdateCreatures(_whales, "Whale");
            UpdateCreatures(_krakens, "Kraken");
        }

        private void UpdateFleetAssignments()
        {
            foreach (var route in Trade.Routes)
            {
                if (!route.Active || route.PiracyRisk < 0.25f) continue;

                var escort = FindAvailableWarship(route.KingdomId, route.OriginX, route.OriginY, 120f);
                if (escort == null) continue;

                foreach (var ship in Trade.TradeShips)
                {
                    if (ship.AssignedRoute == route && ship.CurrentState != ShipBase.ShipState.Sinking)
                    {
                        escort.AssignEscort(ship);
                        break;
                    }
                }
            }

            foreach (var port in _ports)
            {
                if (!port.IsFrontline) continue;
                var enemyPort = FindNearestEnemyPort(port);
                if (enemyPort == null) continue;

                var guard = FindAvailableWarship(port.KingdomId, port.TileX, port.TileY, 140f);
                if (guard != null)
                    guard.Blockade(enemyPort.TileX, enemyPort.TileY);
            }
        }

        private bool TryRestoreSavedState(string restorePath)
        {
            if (string.IsNullOrWhiteSpace(restorePath)) return false;

            var data = OceanPersistence.Load(restorePath);
            if (data == null) return false;

            var actorIndex = BuildLoadedActorIndex();

            if (data.NPZDGrid != null)
                RestoreGridState(data.NPZDGrid);

            foreach (var cove in data.PirateCoves)
            {
                Pirates.AddCove(cove.X, cove.Y);
                var runtimeCove = Pirates.FindNearestCove(cove.X, cove.Y, 2f);
                if (runtimeCove != null)
                    runtimeCove.Plunder = cove.Plunder;
            }

            foreach (var route in data.TradeRoutes)
                Trade.RestoreRoute(route.OriginX, route.OriginY, route.DestX, route.DestY, route.KingdomId, route.TotalGoldTraded, route.EvaluationAge, route.Active);

            foreach (var school in data.FishSchools)
            {
                var actor = ConsumeLoadedActor(actorIndex, "oceanbox_fish", school.X, school.Y);
                var fish = Fishing.SpawnFishSchool(school.X, school.Y, MapBox.current_world_seed_id + school.X + school.Y, actor);
                if (fish == null) continue;
                fish.FishCount = school.FishCount;
                fish.MaxFish = school.MaxFish;
            }

            foreach (var sharkSave in data.Sharks)
            {
                var actor = ConsumeLoadedActor(actorIndex, "oceanbox_shark", sharkSave.X, sharkSave.Y);
                var shark = SpawnShark(sharkSave.X, sharkSave.Y, MapBox.current_world_seed_id + sharkSave.X, actor);
                shark.Health = sharkSave.Health;
                SyncCreatureActor(shark);
            }

            foreach (var whaleSave in data.Whales)
            {
                var actor = ConsumeLoadedActor(actorIndex, "oceanbox_whale", whaleSave.X, whaleSave.Y);
                var whale = SpawnWhale(whaleSave.X, whaleSave.Y, MapBox.current_world_seed_id + whaleSave.Y, actor);
                whale.Health = whaleSave.Health;
                SyncCreatureActor(whale);
            }

            foreach (var krakenSave in data.Krakens)
            {
                var actor = ConsumeLoadedActor(actorIndex, "oceanbox_kraken", krakenSave.TileX, krakenSave.TileY, 64f);
                var kraken = SpawnKraken(krakenSave.TileX, krakenSave.TileY, MapBox.current_world_seed_id, actor);
                kraken.Health = krakenSave.Health;
                SyncCreatureActor(kraken);
            }

            foreach (var shipData in data.Ships)
                RestoreShip(actorIndex, shipData);

            foreach (var storm in data.Storms)
                OceanEvents?.RestoreStorm(storm.CenterX, storm.CenterY, storm.Intensity, storm.DirectionX, storm.DirectionY, storm.TicksRemaining, storm.Age, storm.Radius);
            foreach (var tsunami in data.Tsunamis)
                OceanEvents?.RestoreTsunami(tsunami.OriginX, tsunami.OriginY, tsunami.InitialEnergy, tsunami.MaxDistance, tsunami.ProcessedLayers);
            foreach (var whirlpool in data.Whirlpools)
                OceanEvents?.RestoreWhirlpool(whirlpool.CenterX, whirlpool.CenterY, whirlpool.Radius, whirlpool.PullStrength, whirlpool.DamagePerTick, whirlpool.Duration, whirlpool.TicksRemaining);

            RefreshPorts();
            UpdateFleetAssignments();
            return true;
        }

        private void RestoreShip(Dictionary<string, List<Actor>> actorIndex, OceanSaveData.ShipSaveData shipData)
        {
            switch (shipData.ShipType)
            {
                case "oceanbox_trade_ship":
                {
                    var route = Trade.FindRoute(shipData.OriginX, shipData.OriginY, shipData.DestX, shipData.DestY) ??
                                Trade.RestoreRoute(shipData.OriginX, shipData.OriginY, shipData.DestX, shipData.DestY, shipData.KingdomId, 0f, 0, true);
                    var actor = ConsumeLoadedActor(actorIndex, "oceanbox_trade_ship", shipData.TileX, shipData.TileY);
                    var ship = Trade.SpawnTradeShip(shipData.OriginX, shipData.OriginY, shipData.DestX, shipData.DestY, shipData.KingdomId, route, actor);
                    ship.TileX = shipData.TileX;
                    ship.TileY = shipData.TileY;
                    ship.Health = shipData.Health;
                    ship.CurrentCargo = shipData.CurrentCargo;
                    ship.TripsCompleted = shipData.TripsCompleted;
                    if (Enum.TryParse(shipData.State, out ShipBase.ShipState tradeState))
                        ship.CurrentState = tradeState;
                    SyncShipActor(ship);
                    break;
                }

                case "oceanbox_fishing_boat":
                {
                    int dockX = shipData.OriginX != 0 ? shipData.OriginX : shipData.TileX;
                    int dockY = shipData.OriginY != 0 ? shipData.OriginY : shipData.TileY;
                    var actor = ConsumeLoadedActor(actorIndex, "oceanbox_fishing_boat", shipData.TileX, shipData.TileY);
                    var boat = Fishing.SpawnFishingBoat(dockX, dockY, shipData.KingdomId, actor);
                    boat.TileX = shipData.TileX;
                    boat.TileY = shipData.TileY;
                    boat.DockX = dockX;
                    boat.DockY = dockY;
                    boat.HomeCityX = dockX;
                    boat.HomeCityY = dockY;
                    boat.Health = shipData.Health;
                    boat.CurrentCargo = shipData.CurrentCargo;
                    if (Enum.TryParse(shipData.State, out ShipBase.ShipState fishingState))
                        boat.CurrentState = fishingState;
                    SyncShipActor(boat);
                    break;
                }

                case "oceanbox_pirate_ship":
                {
                    var actor = ConsumeLoadedActor(actorIndex, "oceanbox_pirate_ship", shipData.TileX, shipData.TileY);
                    var pirate = Pirates.SpawnPirateShip(shipData.CoveX, shipData.CoveY, MapBox.current_world_seed_id + shipData.TileX, actor, shipData.Plunder);
                    pirate.TileX = shipData.TileX;
                    pirate.TileY = shipData.TileY;
                    pirate.Health = shipData.Health;
                    pirate.CurrentCargo = shipData.CurrentCargo;
                    if (Enum.TryParse(shipData.State, out ShipBase.ShipState pirateState))
                        pirate.CurrentState = pirateState;
                    SyncShipActor(pirate);
                    break;
                }

                case "oceanbox_warship":
                {
                    var actor = ConsumeLoadedActor(actorIndex, "oceanbox_warship", shipData.TileX, shipData.TileY);
                    var warship = SpawnWarship(shipData.TileX, shipData.TileY, shipData.KingdomId, MapBox.current_world_seed_id + shipData.TileY, actor);
                    warship.Health = shipData.Health;
                    warship.CurrentCargo = shipData.CurrentCargo;
                    if (Enum.TryParse(shipData.State, out ShipBase.ShipState warState))
                        warship.CurrentState = warState;
                    SyncShipActor(warship);
                    break;
                }
            }
        }

        private void RestoreGridState(OceanSaveData.NPZDGridSave gridSave)
        {
            if (EcosystemGrid == null || gridSave == null) return;
            if (gridSave.Width != EcosystemGrid.Width || gridSave.Height != EcosystemGrid.Height) return;

            if (gridSave.Cells != null && gridSave.Cells.Count > 0)
            {
                foreach (var savedCell in gridSave.Cells)
                {
                    if (savedCell.X < 0 || savedCell.X >= EcosystemGrid.Width ||
                        savedCell.Y < 0 || savedCell.Y >= EcosystemGrid.Height)
                    {
                        continue;
                    }

                    var cell = EcosystemGrid.Cells[savedCell.X, savedCell.Y];
                    cell.Nutrients = savedCell.Nutrients;
                    cell.Phytoplankton = savedCell.Phytoplankton;
                    cell.Zooplankton = savedCell.Zooplankton;
                    cell.Detritus = savedCell.Detritus;
                    cell.Oxygen = savedCell.Oxygen;
                    cell.FishBiomass = savedCell.FishBiomass;
                    cell.PredatorBiomass = savedCell.PredatorBiomass;
                    cell.Temperature = savedCell.Temperature;
                    cell.NutrientRunoff = savedCell.NutrientRunoff;
                    cell.MeanDepth = savedCell.MeanDepth;
                    cell.Stratification = savedCell.Stratification;
                    cell.TrendNutrients = savedCell.TrendNutrients;
                    cell.TrendOxygen = savedCell.TrendOxygen;
                    cell.TrendFishBiomass = savedCell.TrendFishBiomass;
                    cell.IsOcean = savedCell.IsOcean;
                    cell.IsCoastal = savedCell.IsCoastal;
                    cell.IsDeadZone = savedCell.IsDeadZone;
                    cell.HasBloom = savedCell.HasBloom;
                    cell.HasStormInfluence = savedCell.HasStormInfluence;
                    cell.HasTsunamiInfluence = savedCell.HasTsunamiInfluence;
                    cell.HasWhirlpoolInfluence = savedCell.HasWhirlpoolInfluence;
                    cell.DepthClass = (OceanGrid.DepthBand)savedCell.DepthClass;
                    EcosystemGrid.Cells[savedCell.X, savedCell.Y] = cell;
                }

                return;
            }

            int h = gridSave.Height;
            for (int cx = 0; cx < gridSave.Width; cx++)
            {
                for (int cy = 0; cy < gridSave.Height; cy++)
                {
                    int idx = cx * h + cy;
                    var cell = EcosystemGrid.Cells[cx, cy];
                    cell.Nutrients = gridSave.Nutrients[idx];
                    cell.Phytoplankton = gridSave.Phytoplankton[idx];
                    cell.Zooplankton = gridSave.Zooplankton[idx];
                    cell.Detritus = gridSave.Detritus[idx];
                    cell.Oxygen = gridSave.Oxygen[idx];
                    cell.FishBiomass = gridSave.FishBiomass[idx];
                    cell.PredatorBiomass = gridSave.PredatorBiomass != null && idx < gridSave.PredatorBiomass.Length ? gridSave.PredatorBiomass[idx] : cell.PredatorBiomass;
                    cell.Temperature = gridSave.Temperature[idx];
                    cell.NutrientRunoff = gridSave.NutrientRunoff[idx];
                    cell.MeanDepth = gridSave.MeanDepth != null && idx < gridSave.MeanDepth.Length ? gridSave.MeanDepth[idx] : cell.MeanDepth;
                    cell.Stratification = gridSave.Stratification != null && idx < gridSave.Stratification.Length ? gridSave.Stratification[idx] : cell.Stratification;
                    cell.TrendNutrients = gridSave.TrendNutrients != null && idx < gridSave.TrendNutrients.Length ? gridSave.TrendNutrients[idx] : 0f;
                    cell.TrendOxygen = gridSave.TrendOxygen != null && idx < gridSave.TrendOxygen.Length ? gridSave.TrendOxygen[idx] : 0f;
                    cell.TrendFishBiomass = gridSave.TrendFishBiomass != null && idx < gridSave.TrendFishBiomass.Length ? gridSave.TrendFishBiomass[idx] : 0f;
                    cell.IsOcean = gridSave.IsOcean[idx];
                    cell.IsCoastal = gridSave.IsCoastal != null && idx < gridSave.IsCoastal.Length ? gridSave.IsCoastal[idx] : cell.IsCoastal;
                    cell.IsDeadZone = gridSave.IsDeadZone[idx];
                    cell.HasBloom = gridSave.HasBloom != null && idx < gridSave.HasBloom.Length && gridSave.HasBloom[idx];
                    cell.HasStormInfluence = gridSave.HasStormInfluence != null && idx < gridSave.HasStormInfluence.Length && gridSave.HasStormInfluence[idx];
                    cell.HasTsunamiInfluence = gridSave.HasTsunamiInfluence != null && idx < gridSave.HasTsunamiInfluence.Length && gridSave.HasTsunamiInfluence[idx];
                    cell.HasWhirlpoolInfluence = gridSave.HasWhirlpoolInfluence != null && idx < gridSave.HasWhirlpoolInfluence.Length && gridSave.HasWhirlpoolInfluence[idx];
                    if (gridSave.DepthClass != null && idx < gridSave.DepthClass.Length)
                        cell.DepthClass = (OceanGrid.DepthBand)gridSave.DepthClass[idx];
                    EcosystemGrid.Cells[cx, cy] = cell;
                }
            }
        }

        private Dictionary<string, List<Actor>> BuildLoadedActorIndex()
        {
            var result = new Dictionary<string, List<Actor>>();
            if (World.world?.units == null) return result;

            foreach (Actor actor in World.world.units)
            {
                if (actor?.asset == null || !actor.isAlive()) continue;

                if (!result.TryGetValue(actor.asset.id, out var list))
                {
                    list = new List<Actor>();
                    result[actor.asset.id] = list;
                }

                list.Add(actor);
            }

            return result;
        }

        private Actor ConsumeLoadedActor(Dictionary<string, List<Actor>> actorIndex, string actorId, int x, int y, float maxDistanceSq = 49f)
        {
            if (!actorIndex.TryGetValue(actorId, out var actors) || actors.Count == 0)
                return null;

            int bestIndex = -1;
            float bestDist = maxDistanceSq;
            for (int i = 0; i < actors.Count; i++)
            {
                var tile = actors[i].current_tile;
                if (tile == null) continue;

                float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, tile.x, tile.y);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestIndex = i;
                }
            }

            if (bestIndex < 0)
                return null;

            var actor = actors[bestIndex];
            actors.RemoveAt(bestIndex);
            return actor;
        }

        private void EnsureBaselineWarships(System.Random rng)
        {
            foreach (var port in _ports)
            {
                int desired = DesiredWarshipCount(port.KingdomId);
                if (CountWarshipsForKingdom(port.KingdomId) >= desired) continue;
                SpawnWarship(port.TileX, port.TileY, port.KingdomId, rng.Next());
            }
        }

        private int DesiredWarshipCount(string kingdomId)
        {
            int coastalCities = CountCoastalCitiesForKingdom(kingdomId);
            bool threatened = false;
            foreach (var port in _ports)
            {
                if (port.KingdomId == kingdomId && (port.PiracyRisk > 0.2f || port.IsFrontline))
                {
                    threatened = true;
                    break;
                }
            }

            int desired = Math.Max(0, coastalCities / 2);
            if (threatened) desired++;
            return desired;
        }

        private int CountCoastalCitiesForKingdom(string kingdomId)
        {
            int count = 0;
            foreach (var port in _ports)
            {
                if (port.KingdomId == kingdomId)
                    count++;
            }
            return count;
        }

        private int CountWarshipsForKingdom(string kingdomId)
        {
            int count = 0;
            foreach (var warship in _warships)
            {
                if (warship.KingdomId == kingdomId && warship.CurrentState != ShipBase.ShipState.Sinking)
                    count++;
            }
            return count;
        }

        private bool ShouldBuildWarship(City city, string kingdomId)
        {
            int currentWarships = CountWarshipsForKingdom(kingdomId);
            int desired = DesiredWarshipCount(kingdomId);
            float localRisk = CalculatePointPiracyRisk(city.getTile());
            return currentWarships < desired || city.kingdom.hasEnemies() || localRisk > 0.35f;
        }

        private bool ShouldBuildTradeShip(string kingdomId)
        {
            int tradeShips = 0;
            foreach (var ship in Trade.TradeShips)
            {
                if (ship.KingdomId == kingdomId && ship.CurrentState != ShipBase.ShipState.Sinking)
                    tradeShips++;
            }

            return tradeShips < Math.Max(1, CountCoastalCitiesForKingdom(kingdomId));
        }

        private Warship FindAvailableWarship(string kingdomId, int x, int y, float maxRange)
        {
            Warship best = null;
            float bestDist = maxRange * maxRange;
            foreach (var warship in _warships)
            {
                if (warship.KingdomId != kingdomId) continue;
                if (warship.CurrentState == ShipBase.ShipState.Sinking) continue;
                if (warship.MilitaryState == Warship.PatrolState.Escorting) continue;

                float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, warship.TileX, warship.TileY);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = warship;
                }
            }

            return best;
        }

        private PortRecord FindNearestEnemyPort(PortRecord sourcePort)
        {
            Kingdom kingdom = FindKingdomById(sourcePort.KingdomId);
            if (kingdom == null) return null;

            PortRecord best = null;
            float bestDist = float.MaxValue;
            foreach (var port in _ports)
            {
                if (port.KingdomId == sourcePort.KingdomId) continue;

                var otherKingdom = FindKingdomById(port.KingdomId);
                if (otherKingdom == null || !kingdom.isEnemy(otherKingdom)) continue;

                float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(sourcePort.TileX, sourcePort.TileY, port.TileX, port.TileY);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = port;
                }
            }

            return best;
        }

        private Kingdom FindKingdomById(string kingdomId)
        {
            if (string.IsNullOrWhiteSpace(kingdomId) || World.world?.kingdoms == null) return null;

            foreach (Kingdom kingdom in World.world.kingdoms)
            {
                if (kingdom?.data?.id.ToString() == kingdomId)
                    return kingdom;
            }

            return null;
        }

        private bool IsNearFriendlyPort(int x, int y, string kingdomId)
        {
            foreach (var port in _ports)
            {
                if (port.KingdomId != kingdomId) continue;
                if (WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, port.TileX, port.TileY) <= 16f)
                    return true;
            }

            return false;
        }

        public SeaHazardProfile GetSeaHazardProfile(int x, int y)
        {
            SeaHazardProfile profile = default;
            profile.Piracy = Pirates?.GetPiracyPressureAt(x, y) ?? 0f;

            if (Storms != null)
            {
                foreach (var storm in Storms.ActiveStorms)
                {
                    float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, storm.CenterX, storm.CenterY);
                    if (dist <= storm.Radius * storm.Radius)
                        profile.Storms += 0.25f + storm.Intensity * 0.08f;
                }
            }

            foreach (var port in _ports)
            {
                if (!port.IsFrontline) continue;
                float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(x, y, port.TileX, port.TileY);
                if (dist <= 18f * 18f)
                    profile.Blockade += 0.1f;
            }

            profile.Piracy = Clamp01(profile.Piracy);
            profile.Storms = Clamp01(profile.Storms);
            profile.Blockade = Clamp01(profile.Blockade);
            profile.Total = Clamp01(profile.Piracy + profile.Storms + profile.Blockade);
            return profile;
        }

        public float GetNavigationCostAt(int x, int y)
        {
            if (OceanEvents?.ActiveWhirlpools == null)
                return 0f;

            float penalty = 0f;
            foreach (var whirlpool in OceanEvents.ActiveWhirlpools)
                penalty = Math.Max(penalty, whirlpool.GetAvoidancePenalty(x, y));

            return penalty;
        }

        private float CalculatePointPiracyRisk(WorldTile tile)
        {
            if (tile == null) return 0f;
            return GetSeaHazardProfile(tile.x, tile.y).Total;
        }

        private bool TryFindLaunchTile(City city, out int launchX, out int launchY)
        {
            launchX = 0;
            launchY = 0;
            var tile = city?.getTile();
            if (tile == null) return false;

            launchX = tile.x;
            launchY = tile.y;

            foreach (var neighbor in tile.neighboursAll)
            {
                if (neighbor != null && neighbor.Type.ocean)
                {
                    launchX = neighbor.x;
                    launchY = neighbor.y;
                    return true;
                }
            }

            return false;
        }

        private void RunPeriodic(string systemName, int interval, int phase, Action action)
        {
            if (_tickCounter % interval != phase) return;
            _profiler.BeginMeasure();
            action();
            _profiler.EndMeasure(systemName);
        }

        private void UpdateCreatures<T>(List<T> creatures, string systemName) where T : SeaCreatureBase
        {
            for (int i = creatures.Count - 1; i >= 0; i--)
            {
                if (creatures[i].Health <= 0f)
                {
                    creatures.RemoveAt(i);
                    continue;
                }

                try
                {
                    creatures[i].Update();
                }
                catch (Exception ex)
                {
                    _log.Error($"{systemName} update error", ex);
                }
            }
        }

        private static void ClearShips(List<Warship> ships)
        {
            foreach (var ship in ships)
            {
                if (ship.WrappedActor != null && ship.WrappedActor.isAlive())
                    ship.WrappedActor.setAlive(false);
            }
            ships.Clear();
        }

        private static void ClearCreatures<T>(List<T> creatures) where T : SeaCreatureBase
        {
            foreach (var creature in creatures)
            {
                if (creature.WrappedActor != null && creature.WrappedActor.isAlive())
                    creature.WrappedActor.setAlive(false);
            }
            creatures.Clear();
        }

        private static void SyncShipActor(ShipBase ship)
        {
            if (ship?.WrappedActor == null || !ship.WrappedActor.isAlive()) return;
            var tile = World.world?.GetTile(ship.TileX, ship.TileY);
            if (tile != null)
                ship.WrappedActor.setCurrentTile(tile);
        }

        private static void SyncCreatureActor(SeaCreatureBase creature)
        {
            if (creature?.WrappedActor == null || !creature.WrappedActor.isAlive()) return;
            var tile = World.world?.GetTile(creature.TileX, creature.TileY);
            if (tile != null)
                creature.WrappedActor.setCurrentTile(tile);
        }

        private static OceanGrid.DepthBand ClassifyDepth(float depth)
        {
            if (depth >= 0.66f) return OceanGrid.DepthBand.Abyssal;
            if (depth >= 0.33f) return OceanGrid.DepthBand.Pelagic;
            return OceanGrid.DepthBand.Shelf;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        private void CaptureBaselineGrid()
        {
            if (EcosystemGrid?.Cells == null)
            {
                _baselineGridSnapshot = null;
                return;
            }

            int width = EcosystemGrid.Width;
            int height = EcosystemGrid.Height;
            _baselineGridSnapshot = new OceanGrid.Cell[width, height];
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                    _baselineGridSnapshot[x, y] = EcosystemGrid.Cells[x, y];
            }
        }
    }
}
