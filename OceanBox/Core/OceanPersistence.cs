using System;
using System.IO;
using HarmonyLib;
using Newtonsoft.Json;
using OceanBox.Entities.Ships;
using OceanBox.Entities.SeaCreatures;
using UnityEngine;
using WorldBoxMods.Shared.Persistence;

namespace OceanBox.Core
{
    /// <summary>
    /// Sidecar save/load for OceanBox state.
    /// Patches SaveManager to persist ocean data alongside normal saves.
    /// State is stored as JSON in {save_dir}/oceanbox_state.json.
    /// </summary>
    public static class OceanPersistence
    {
        private static string _pendingRestorePath;

        private static string GetSavePath(string saveFolder = null)
        {
            string folder = saveFolder;
            if (string.IsNullOrWhiteSpace(folder))
                folder = SaveManager.currentSavePath;

            if (!string.IsNullOrWhiteSpace(folder))
                return Path.Combine(SaveManager.folderPath(folder), "oceanbox_state.json");

            string saveDir = Application.persistentDataPath;
            string worldId = MapBox.current_world_seed_id.ToString();
            return Path.Combine(saveDir, $"oceanbox_{worldId}.json");
        }

        private static string[] GetLegacyPaths(string saveFolder = null)
        {
            return new[]
            {
                GetSavePath(saveFolder),
                GetSavePath(null)
            };
        }

        private static OceanSaveData LoadLegacyJson(string path)
        {
            string json = File.ReadAllText(path);
            return JsonConvert.DeserializeObject<OceanSaveData>(json);
        }

        public static void Save(string saveFolder = null)
        {
            try
            {
                var manager = OceanManager.Instance;
                if (manager == null) return;

                var data = new OceanSaveData
                {
                    SaveTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                };

                // Save trade routes
                if (manager.Trade != null)
                {
                    foreach (var route in manager.Trade.Routes)
                    {
                        data.TradeRoutes.Add(new OceanSaveData.TradeRouteSave
                        {
                            OriginX = route.OriginX,
                            OriginY = route.OriginY,
                            DestX = route.DestinationX,
                            DestY = route.DestinationY,
                            KingdomId = route.KingdomId,
                            TotalGoldTraded = route.TotalGoldTraded,
                            EvaluationAge = route.EvaluationAge,
                            Active = route.Active
                        });
                    }
                }

                // Save fish schools
                if (manager.Fishing != null)
                {
                    foreach (var school in manager.Fishing.FishSchools)
                    {
                        data.FishSchools.Add(new OceanSaveData.FishSchoolSave
                        {
                            X = school.TileX,
                            Y = school.TileY,
                            FishCount = school.FishCount,
                            MaxFish = school.MaxFish
                        });
                    }
                }

                // Save pirate coves
                if (manager.Pirates != null)
                {
                    foreach (var cove in manager.Pirates.Coves)
                    {
                        data.PirateCoves.Add(new OceanSaveData.PirateCoveSave
                        {
                            X = cove.X,
                            Y = cove.Y,
                            Plunder = cove.Plunder
                        });
                    }
                }

                // Save individual ships
                foreach (var ship in manager.GetAllShips())
                {
                    if (ship.CurrentState == ShipBase.ShipState.Sinking) continue;
                    var shipData = new OceanSaveData.ShipSaveData
                    {
                        ShipType = ship.Id,
                        TileX = ship.TileX,
                        TileY = ship.TileY,
                        Health = ship.Health,
                        CurrentCargo = ship.CurrentCargo,
                        KingdomId = ship.KingdomId,
                        State = ship.CurrentState.ToString()
                    };

                    if (ship is TradeShip ts)
                    {
                        shipData.OriginX = ts.OriginCityX;
                        shipData.OriginY = ts.OriginCityY;
                        shipData.DestX = ts.DestinationCityX;
                        shipData.DestY = ts.DestinationCityY;
                        shipData.TripsCompleted = ts.TripsCompleted;
                    }
                    else if (ship is FishingBoat fb)
                    {
                        shipData.OriginX = fb.DockX;
                        shipData.OriginY = fb.DockY;
                    }
                    else if (ship is PirateShip ps)
                    {
                        shipData.CoveX = ps.CoveX;
                        shipData.CoveY = ps.CoveY;
                        shipData.Plunder = ps.Plunder;
                    }
                    else if (ship is Warship ws)
                    {
                        shipData.OriginX = ws.TileX;
                        shipData.OriginY = ws.TileY;
                    }

                    data.Ships.Add(shipData);
                }

                foreach (var shark in manager.Sharks)
                {
                    data.Sharks.Add(new OceanSaveData.SeaCreatureSave
                    {
                        X = shark.TileX,
                        Y = shark.TileY,
                        Health = shark.Health
                    });
                }

                foreach (var whale in manager.Whales)
                {
                    data.Whales.Add(new OceanSaveData.SeaCreatureSave
                    {
                        X = whale.TileX,
                        Y = whale.TileY,
                        Health = whale.Health
                    });
                }

                foreach (var kraken in manager.Krakens)
                {
                    data.Krakens.Add(new OceanSaveData.KrakenSaveData
                    {
                        TileX = kraken.TileX,
                        TileY = kraken.TileY,
                        Health = kraken.Health,
                        IsSubmerged = kraken.IsSubmerged,
                        RageLevel = kraken.RageLevel
                    });
                }

                foreach (var storm in manager.Storms?.ActiveStorms ?? Array.Empty<Events.StormEvent>())
                {
                    data.Storms.Add(new OceanSaveData.StormSave
                    {
                        CenterX = storm.CenterX,
                        CenterY = storm.CenterY,
                        Radius = storm.Radius,
                        Intensity = storm.Intensity,
                        DirectionX = storm.DirectionX,
                        DirectionY = storm.DirectionY,
                        TicksRemaining = storm.TicksRemaining,
                        Age = storm.Age
                    });
                }

                foreach (var tsunami in manager.OceanEvents?.ActiveTsunamis ?? Array.Empty<Powers.TsunamiPower>())
                {
                    data.Tsunamis.Add(new OceanSaveData.TsunamiSave
                    {
                        OriginX = tsunami.OriginX,
                        OriginY = tsunami.OriginY,
                        InitialEnergy = tsunami.InitialEnergy,
                        MaxDistance = tsunami.MaxDistance,
                        ProcessedLayers = tsunami.ProcessedLayers
                    });
                }

                foreach (var whirlpool in manager.OceanEvents?.ActiveWhirlpools ?? Array.Empty<Powers.WhirlpoolPower>())
                {
                    data.Whirlpools.Add(new OceanSaveData.WhirlpoolSave
                    {
                        CenterX = whirlpool.CenterX,
                        CenterY = whirlpool.CenterY,
                        Radius = whirlpool.Radius,
                        PullStrength = whirlpool.PullStrength,
                        DamagePerTick = whirlpool.DamagePerTick,
                        Duration = whirlpool.Duration,
                        TicksRemaining = whirlpool.TicksRemaining
                    });
                }

                // Save NPZD grid state
                if (manager.EcosystemGrid?.Cells != null)
                {
                    var grid = manager.EcosystemGrid;
                    var gridSave = new OceanSaveData.NPZDGridSave
                    {
                        Width = grid.Width,
                        Height = grid.Height,
                        CellSize = grid.CellSize
                    };

                    var baseline = manager.BaselineGridSnapshot;
                    for (int cx = 0; cx < grid.Width; cx++)
                    {
                        for (int cy = 0; cy < grid.Height; cy++)
                        {
                            var cell = grid.Cells[cx, cy];
                            var baselineCell = baseline != null &&
                                               cx < baseline.GetLength(0) &&
                                               cy < baseline.GetLength(1)
                                ? baseline[cx, cy]
                                : default;

                            if (!ShouldPersistCell(cell, baselineCell, baseline == null))
                                continue;

                            gridSave.Cells.Add(new OceanSaveData.SparseCellSave
                            {
                                X = cx,
                                Y = cy,
                                Nutrients = cell.Nutrients,
                                Phytoplankton = cell.Phytoplankton,
                                Zooplankton = cell.Zooplankton,
                                Detritus = cell.Detritus,
                                Oxygen = cell.Oxygen,
                                FishBiomass = cell.FishBiomass,
                                PredatorBiomass = cell.PredatorBiomass,
                                Temperature = cell.Temperature,
                                NutrientRunoff = cell.NutrientRunoff,
                                MeanDepth = cell.MeanDepth,
                                Stratification = cell.Stratification,
                                TrendNutrients = cell.TrendNutrients,
                                TrendOxygen = cell.TrendOxygen,
                                TrendFishBiomass = cell.TrendFishBiomass,
                                IsOcean = cell.IsOcean,
                                IsCoastal = cell.IsCoastal,
                                IsDeadZone = cell.IsDeadZone,
                                HasBloom = cell.HasBloom,
                                HasStormInfluence = cell.HasStormInfluence,
                                HasTsunamiInfluence = cell.HasTsunamiInfluence,
                                HasWhirlpoolInfluence = cell.HasWhirlpoolInfluence,
                                DepthClass = (int)cell.DepthClass
                            });
                        }
                    }

                    data.NPZDGrid = gridSave;
                }

                SidecarStore.Save("oceanbox", "state", data, data.Version, saveFolder);
                Debug.Log($"[OceanBox] Saved state: {data.TradeRoutes.Count} routes, {data.Ships.Count} ships, storms={data.Storms.Count}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OceanBox] Failed to save: {ex}");
            }
        }

        public static OceanSaveData Load(string saveFolder = null)
        {
            try
            {
                var result = SidecarStore.Load<OceanSaveData>(
                    "oceanbox",
                    "state",
                    saveFolder,
                    LoadLegacyJson,
                    GetLegacyPaths(saveFolder));

                var data = result?.Payload;
                if (data == null) return null;

                if (data.Version <= 0)
                    data.Version = 1;

                Debug.Log($"[OceanBox] Loaded state: {data.TradeRoutes.Count} routes, {data.FishSchools.Count} fish schools");
                return data;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OceanBox] Failed to load: {ex}");
                return null;
            }
        }

        public static void MarkPendingRestore(string saveFolder)
        {
            _pendingRestorePath = saveFolder;
        }

        public static string ConsumePendingRestorePath()
        {
            string path = _pendingRestorePath;
            _pendingRestorePath = null;
            return path;
        }

        private static bool ShouldPersistCell(OceanBox.Ecosystem.OceanGrid.Cell cell, OceanBox.Ecosystem.OceanGrid.Cell baseline, bool baselineMissing)
        {
            if (baselineMissing)
                return cell.IsOcean;

            if (cell.IsOcean != baseline.IsOcean ||
                cell.IsCoastal != baseline.IsCoastal ||
                cell.IsDeadZone != baseline.IsDeadZone ||
                cell.HasBloom != baseline.HasBloom ||
                cell.HasStormInfluence != baseline.HasStormInfluence ||
                cell.HasTsunamiInfluence != baseline.HasTsunamiInfluence ||
                cell.HasWhirlpoolInfluence != baseline.HasWhirlpoolInfluence ||
                cell.DepthClass != baseline.DepthClass)
            {
                return true;
            }

            return Differs(cell.Nutrients, baseline.Nutrients) ||
                   Differs(cell.Phytoplankton, baseline.Phytoplankton) ||
                   Differs(cell.Zooplankton, baseline.Zooplankton) ||
                   Differs(cell.Detritus, baseline.Detritus) ||
                   Differs(cell.Oxygen, baseline.Oxygen) ||
                   Differs(cell.FishBiomass, baseline.FishBiomass) ||
                   Differs(cell.PredatorBiomass, baseline.PredatorBiomass) ||
                   Differs(cell.Temperature, baseline.Temperature) ||
                   Differs(cell.NutrientRunoff, baseline.NutrientRunoff) ||
                   Differs(cell.MeanDepth, baseline.MeanDepth) ||
                   Differs(cell.Stratification, baseline.Stratification) ||
                   Differs(cell.TrendNutrients, baseline.TrendNutrients) ||
                   Differs(cell.TrendOxygen, baseline.TrendOxygen) ||
                   Differs(cell.TrendFishBiomass, baseline.TrendFishBiomass);
        }

        private static bool Differs(float a, float b)
        {
            return Math.Abs(a - b) > 0.001f;
        }
    }

    /// <summary>
    /// Harmony patch to save OceanBox state when the game saves.
    /// </summary>
    [HarmonyPatch(typeof(SaveManager))]
    public static class SaveManagerPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(SaveManager), nameof(SaveManager.saveWorldToDirectory), new[] { typeof(string), typeof(bool), typeof(bool) })]
        public static void OnSaveWorld_Postfix(string pFolder)
        {
            OceanPersistence.Save(pFolder);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SaveManager), "loadWorld", new[] { typeof(string), typeof(bool) })]
        public static void OnLoadWorld_Prefix(string pPath)
        {
            OceanPersistence.MarkPendingRestore(pPath);
        }
    }
}
