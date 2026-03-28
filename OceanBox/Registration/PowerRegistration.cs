using System;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using OceanBox.Core;
using OceanBox.Entities.Ships;
using OceanBox.Powers;
using UnityEngine;

namespace OceanBox.Registration
{
    public static class PowerRegistration
    {
        private static PowersTab _oceanTab;

        public static void RegisterAll()
        {
            try
            {
                CreateOceanTab();
                RegisterTsunami();
                RegisterWhirlpool();
                RegisterSeaFloorRaise();
                RegisterSeaFloorLower();
                RegisterSummonKraken();
                RegisterSpawnCreatures();
                RegisterSpawnShips();
                RegisterSpawnStorm();
                RegisterTradeRouteToggle();
                RegisterOceanOverlayToggle();
                Debug.Log("[OceanBox] All powers registered");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OceanBox] Failed to register powers: {ex}");
            }
        }

        private static void CreateOceanTab()
        {
            try
            {
                var tabIcon = SpriteTextureLoader.getSprite("ui/Icons/iconTileDeepOcean");
                _oceanTab = TabManager.CreateTab("oceanbox", "OceanBox", "Ocean Powers", tabIcon);
                Debug.Log("[OceanBox] Custom tab created");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OceanBox] Could not create custom tab, using 'other': {ex.Message}");
            }
        }

        private static void RegisterTsunami()
        {
            var power = new GodPower();
            power.id = "oceanbox_tsunami";
            power.name = "Tsunami";

            power.rank = PowerRank.Rank0_free;
            power.path_icon = "iconTileShallowWater";
            power.click_power_action = (WorldTile pTile, GodPower pPower) =>
            {
                try
                {
                    if (pTile == null) return false;
                    OceanManager.Instance.OceanEvents?.TriggerTsunami(pTile.x, pTile.y);
                    return true;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[OceanBox] Tsunami error: {ex.Message}");
                    return false;
                }
            };
            AssetManager.powers.add(power);
            AddButton(power);
        }

        private static void RegisterWhirlpool()
        {
            var power = new GodPower();
            power.id = "oceanbox_whirlpool";
            power.name = "Whirlpool";

            power.rank = PowerRank.Rank0_free;
            power.path_icon = "iconTileCloseOcean";
            power.click_power_action = (WorldTile pTile, GodPower pPower) =>
            {
                try
                {
                    if (pTile == null || !pTile.Type.ocean) return false;
                    OceanManager.Instance.OceanEvents?.TriggerWhirlpool(pTile.x, pTile.y);
                    return true;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[OceanBox] Whirlpool error: {ex.Message}");
                    return false;
                }
            };
            AssetManager.powers.add(power);
            AddButton(power);
        }

        private static void RegisterSeaFloorRaise()
        {
            var power = new GodPower();
            power.id = "oceanbox_seafloor_raise";
            power.name = "Raise Sea Floor";

            power.rank = PowerRank.Rank0_free;
            power.path_icon = "iconShovelPlus";
            power.hold_action = true;
            power.click_power_action = (WorldTile pTile, GodPower pPower) =>
            {
                try
                {
                    if (pTile == null) return false;

                    var sfp = new SeaFloorPower();
                    sfp.Apply(pTile.x, pTile.y, SeaFloorPower.Mode.Raise, (tx, ty, change) =>
                    {
                        var t = World.world?.GetTile(tx, ty);
                        if (t == null) return;

                        int newHeight = (int)(t.Height + change * 50);
                        t.Height = Math.Max(0, Math.Min(255, newHeight));

                        if (t.Height > 100 && t.Type.ocean)
                            t.setTileType("sand");
                    });
                    return true;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[OceanBox] Raise error: {ex.Message}");
                    return false;
                }
            };
            AssetManager.powers.add(power);
            AddButton(power);
        }

        private static void RegisterSeaFloorLower()
        {
            var power = new GodPower();
            power.id = "oceanbox_seafloor_lower";
            power.name = "Lower Sea Floor";

            power.rank = PowerRank.Rank0_free;
            power.path_icon = "iconShovelMinus";
            power.hold_action = true;
            power.click_power_action = (WorldTile pTile, GodPower pPower) =>
            {
                try
                {
                    if (pTile == null) return false;

                    var sfp = new SeaFloorPower();
                    sfp.Apply(pTile.x, pTile.y, SeaFloorPower.Mode.Lower, (tx, ty, change) =>
                    {
                        var t = World.world?.GetTile(tx, ty);
                        if (t == null) return;

                        int newHeight = (int)(t.Height - change * 50);
                        t.Height = Math.Max(0, Math.Min(255, newHeight));

                        if (t.Height < 80 && !t.Type.ocean)
                            t.setTileType("shallow_waters");
                    });
                    return true;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[OceanBox] Lower error: {ex.Message}");
                    return false;
                }
            };
            AssetManager.powers.add(power);
            AddButton(power);
        }

        private static void RegisterSummonKraken()
        {
            var power = new GodPower();
            power.id = "oceanbox_summon_kraken";
            power.name = "Summon Kraken";

            power.rank = PowerRank.Rank0_free;
            power.path_icon = "iconSkulls";
            power.click_power_action = (WorldTile pTile, GodPower pPower) =>
            {
                try
                {
                    if (pTile == null || !pTile.Type.ocean) return false;
                    OceanManager.Instance.SpawnKraken(pTile.x, pTile.y, Environment.TickCount);
                    return true;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[OceanBox] Kraken spawn error: {ex.Message}");
                    return false;
                }
            };
            AssetManager.powers.add(power);
            AddButton(power);
        }

        private static void RegisterSpawnCreatures()
        {
            RegisterSpawnPower("oceanbox_spawn_fish", "Spawn Fish", "iconTileShallowWater", "oceanbox_fish");
            RegisterSpawnPower("oceanbox_spawn_shark", "Spawn Shark", "iconTileCloseOcean", "oceanbox_shark");
            RegisterSpawnPower("oceanbox_spawn_whale", "Spawn Whale", "iconTileDeepOcean", "oceanbox_whale");
        }

        private static void RegisterSpawnShips()
        {
            RegisterSpawnPower("oceanbox_spawn_fishing_boat", "Spawn Fishing Boat", "iconBoat", "oceanbox_fishing_boat");
            RegisterSpawnPower("oceanbox_spawn_trade_ship", "Spawn Trade Ship", "iconBoat", "oceanbox_trade_ship");
            RegisterSpawnPower("oceanbox_spawn_warship", "Spawn Warship", "iconBoat", "oceanbox_warship");
            RegisterSpawnPower("oceanbox_spawn_pirate", "Spawn Pirate Ship", "iconBoat", "oceanbox_pirate_ship");
        }

        private static void RegisterSpawnPower(string id, string name, string icon, string actorId)
        {
            var power = new GodPower();
            power.id = id;
            power.name = name;
            power.rank = PowerRank.Rank0_free;
            power.path_icon = icon;
            power.click_power_action = (WorldTile pTile, GodPower pPower) =>
            {
                try
                {
                    if (pTile == null || !pTile.Type.ocean) return false;
                    switch (actorId)
                    {
                        case "oceanbox_fish":
                            OceanManager.Instance.Fishing?.SpawnFishSchool(pTile.x, pTile.y, Environment.TickCount);
                            break;
                        case "oceanbox_shark":
                            OceanManager.Instance.SpawnShark(pTile.x, pTile.y, Environment.TickCount);
                            break;
                        case "oceanbox_whale":
                            OceanManager.Instance.SpawnWhale(pTile.x, pTile.y, Environment.TickCount);
                            break;
                        case "oceanbox_fishing_boat":
                            OceanManager.Instance.Fishing?.SpawnFishingBoat(pTile.x, pTile.y, "god");
                            break;
                        case "oceanbox_trade_ship":
                        {
                            var destination = FindTradeDestination(pTile.x, pTile.y);
                            OceanManager.Instance.Trade?.SpawnTradeShip(
                                pTile.x, pTile.y,
                                destination.x, destination.y,
                                "god",
                                null);
                            break;
                        }
                        case "oceanbox_warship":
                            OceanManager.Instance.SpawnWarship(pTile.x, pTile.y, "god", Environment.TickCount);
                            break;
                        case "oceanbox_pirate_ship":
                            OceanManager.Instance.Pirates?.SpawnPirateShip(pTile.x, pTile.y, Environment.TickCount);
                            break;
                        default:
                            World.world.units.spawnNewUnit(actorId, pTile);
                            break;
                    }
                    return true;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[OceanBox] Spawn {actorId} error: {ex.Message}");
                    return false;
                }
            };
            AssetManager.powers.add(power);
            AddButton(power);
        }

        private static void RegisterSpawnStorm()
        {
            var power = new GodPower();
            power.id = "oceanbox_spawn_storm";
            power.name = "Spawn Storm";
            power.rank = PowerRank.Rank0_free;
            power.path_icon = "iconTileCloseOcean";
            power.click_power_action = (WorldTile pTile, GodPower pPower) =>
            {
                try
                {
                    if (pTile == null || !pTile.Type.ocean) return false;
                    OceanManager.Instance.OceanEvents?.SpawnStormAt(pTile.x, pTile.y, 1.5f);
                    return true;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[OceanBox] Storm spawn error: {ex.Message}");
                    return false;
                }
            };
            AssetManager.powers.add(power);
            AddButton(power);
        }

        private static void RegisterTradeRouteToggle()
        {
            var power = new GodPower();
            power.id = "oceanbox_trade_routes_toggle";
            power.name = "Trade Routes";

            power.rank = PowerRank.Rank0_free;
            power.path_icon = "iconBoat";
            power.click_power_action = (WorldTile pTile, GodPower pPower) =>
            {
                OceanManager.Instance.ToggleTradeRouteOverlay();
                return true;
            };
            power.select_button_action = (string pPowerId) =>
            {
                OceanManager.Instance.ToggleTradeRouteOverlay();
                return false;
            };
            AssetManager.powers.add(power);
            AddButton(power);
        }

        private static void RegisterOceanOverlayToggle()
        {
            var power = new GodPower();
            power.id = "oceanbox_overlay_toggle";
            power.name = "Ocean Overlay";

            power.rank = PowerRank.Rank0_free;
            power.path_icon = "iconTileDeepOcean";
            power.click_power_action = (WorldTile pTile, GodPower pPower) =>
            {
                OceanManager.Instance.ToggleOceanOverlay();
                return true;
            };
            power.select_button_action = (string pPowerId) =>
            {
                OceanManager.Instance.ToggleOceanOverlay();
                return false;
            };
            AssetManager.powers.add(power);
            AddButton(power);
        }

        private static void AddButton(GodPower power)
        {
            try
            {
                Transform parent;
                if (_oceanTab != null)
                {
                    parent = ((Component)_oceanTab).transform;
                }
                else
                {
                    var fallbackTab = PowerButtonCreator.GetTab("other");
                    if (fallbackTab == null) return;
                    parent = fallbackTab.transform;
                }

                var sprite = SpriteTextureLoader.getSprite("ui/Icons/" + power.path_icon);
                PowerButtonCreator.CreateGodPowerButton(power.id, sprite, parent);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[OceanBox] Could not add button {power.id}: {ex.Message}");
            }
        }

        private static (int x, int y) FindTradeDestination(int originX, int originY)
        {
            if (World.world?.cities == null)
                return (originX, originY);

            float bestDist = 30f * 30f;
            int bestX = originX;
            int bestY = originY;

            foreach (City city in World.world.cities.list)
            {
                var tile = city.getTile();
                if (tile == null) continue;
                float dist = WorldBoxMods.Shared.MathUtils.DistanceSquared(originX, originY, tile.x, tile.y);
                if (dist > bestDist)
                {
                    bestDist = dist;
                    bestX = tile.x;
                    bestY = tile.y;
                }
            }

            return (bestX, bestY);
        }
    }
}
