using System;
using OceanBox.Config;
using OceanBox.Core;
using OceanBox.Rendering;
using UnityEngine;

namespace OceanBox.UI
{
    /// <summary>
    /// Styled OceanBox dashboard inspired by modern mod hub layouts.
    /// Provides live status, quick actions, and grouped tuning controls.
    /// </summary>
    public class ConfigWindow : MonoBehaviour
    {
        private enum DashboardSection
        {
            Overview,
            Fleet,
            Economy,
            Ecosystem,
            Hazards,
            Settings,
            Debug
        }

        private struct DashboardStats
        {
            public int FishSchools;
            public int Sharks;
            public int Whales;
            public int Krakens;
            public int Ships;
            public int Warships;
            public int TradeRoutes;
            public int Ports;
            public int Storms;
            public int Tsunamis;
            public int Whirlpools;
            public int DeadZones;
            public int Blooms;
            public float AverageOxygen;
            public float AverageStratification;
            public float AveragePiracyRisk;
        }

        private bool _visible;
        private OceanBoxConfig _config;
        private Vector2 _scrollPosition;
        private DashboardSection _section;
        private DashboardStats _stats;
        private OceanManager.HoverCellInfo? _hoveredCell;
        private int _statRefreshCounter;

        private GUIStyle _titleStyle;
        private GUIStyle _subtitleStyle;
        private GUIStyle _navStyle;
        private GUIStyle _navActiveStyle;
        private GUIStyle _sectionStyle;
        private GUIStyle _cardValueStyle;
        private GUIStyle _cardLabelStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _buttonAltStyle;
        private GUIStyle _sliderLabelStyle;
        private GUIStyle _textFieldStyle;

        private static readonly string[] OverlayLabels =
        {
            "None",
            "Fish",
            "Nutrients",
            "Oxygen",
            "Dead Zones",
            "Bloom",
            "Stratification",
            "Depth"
        };

        public void Show()
        {
            _visible = true;
            _config = Mod.Config ?? new OceanBoxConfig();
            RefreshStats(force: true);
        }

        public void Hide()
        {
            _visible = false;
            if (Mod.ConfigPath != null && _config != null)
                _config.Save(Mod.ConfigPath);
        }

        public void Toggle()
        {
            if (_visible) Hide(); else Show();
        }

        private void OnGUI()
        {
            if (!_visible || _config == null) return;

            EnsureStyles();
            RefreshStats();

            float width = Mathf.Min(980f, Screen.width - 80f);
            float height = Mathf.Min(620f, Screen.height - 70f);
            float x = (Screen.width - width) * 0.5f;
            float y = (Screen.height - height) * 0.5f;

            DrawPanel(new Rect(x, y, width, height), new Color(0.08f, 0.11f, 0.14f, 0.97f));
            DrawPanel(new Rect(x, y, width, 88f), new Color(0.07f, 0.23f, 0.31f, 0.95f));
            DrawPanel(new Rect(x + 22f, y + 102f, 184f, height - 124f), new Color(0.11f, 0.14f, 0.18f, 0.92f));
            DrawPanel(new Rect(x + 220f, y + 102f, width - 242f, height - 124f), new Color(0.12f, 0.15f, 0.19f, 0.92f));

            GUILayout.BeginArea(new Rect(x + 24f, y + 16f, width - 48f, 64f));
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            GUILayout.Label("OceanBox", _titleStyle);
            GUILayout.Label("Maritime systems dashboard", _subtitleStyle);
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            DrawHeaderChip($"Ports {_stats.Ports}", new Color(0.08f, 0.41f, 0.51f, 0.95f));
            DrawHeaderChip($"Routes {_stats.TradeRoutes}", new Color(0.18f, 0.44f, 0.22f, 0.95f));
            DrawHeaderChip($"Storms {_stats.Storms}", new Color(0.53f, 0.31f, 0.08f, 0.95f));
            if (GUILayout.Button("WorldForge", _buttonAltStyle, GUILayout.Width(96f), GUILayout.Height(34f)))
                ToggleExternalWindow("WorldForgeWindow");
            if (GUILayout.Button("Close", _buttonAltStyle, GUILayout.Width(84f), GUILayout.Height(34f)))
                Hide();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            DrawNavigation(new Rect(x + 34f, y + 124f, 164f, height - 166f));

            GUILayout.BeginArea(new Rect(x + 240f, y + 120f, width - 282f, height - 158f));
            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);
            switch (_section)
            {
                case DashboardSection.Overview:
                    DrawOverview();
                    break;
                case DashboardSection.Fleet:
                    DrawFleet();
                    break;
                case DashboardSection.Economy:
                    DrawEconomy();
                    break;
                case DashboardSection.Ecosystem:
                    DrawEcosystem();
                    break;
                case DashboardSection.Hazards:
                    DrawHazards();
                    break;
                case DashboardSection.Settings:
                    DrawSettings();
                    break;
                case DashboardSection.Debug:
                    DrawDebug();
                    break;
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawNavigation(Rect area)
        {
            GUILayout.BeginArea(area);
            DrawNavButton(DashboardSection.Overview, "Overview");
            DrawNavButton(DashboardSection.Fleet, "Fleet");
            DrawNavButton(DashboardSection.Economy, "Economy");
            DrawNavButton(DashboardSection.Ecosystem, "Ecosystem");
            DrawNavButton(DashboardSection.Hazards, "Hazards");
            DrawNavButton(DashboardSection.Settings, "Settings");
            DrawNavButton(DashboardSection.Debug, "Debug");
            GUILayout.FlexibleSpace();
            GUILayout.Label("Ocean overlays and route toggles live on every page so the panel feels more like a command deck than a settings dump.", _smallStyle);
            GUILayout.EndArea();
        }

        private void DrawOverview()
        {
            GUILayout.Label("Snapshot", _sectionStyle);
            DrawCardRow(
                ("Ships", _stats.Ships.ToString()),
                ("Warships", _stats.Warships.ToString()),
                ("Fish Schools", _stats.FishSchools.ToString()));
            DrawCardRow(
                ("Sharks", _stats.Sharks.ToString()),
                ("Whales", _stats.Whales.ToString()),
                ("Krakens", _stats.Krakens.ToString()));
            DrawCardRow(
                ("Ports", _stats.Ports.ToString()),
                ("Trade Routes", _stats.TradeRoutes.ToString()),
                ("Storm Cells", _stats.Storms.ToString()));

            GUILayout.Space(16f);
            GUILayout.Label("Quick Actions", _sectionStyle);
            DrawActionRow();

            GUILayout.Space(16f);
            GUILayout.Label("Status Notes", _sectionStyle);
            GUILayout.Label($"Average piracy pressure is {_stats.AveragePiracyRisk:P0}. Oxygen averages {_stats.AverageOxygen:F1} and stratification averages {_stats.AverageStratification:F2}.", _bodyStyle);
            GUILayout.Label($"Current ocean overlay: {OceanManager.Instance.CurrentOverlayMode}. Dead zones {_stats.DeadZones}, blooms {_stats.Blooms}.", _bodyStyle);
            DrawHoveredCellSection();
            DrawPortHealthSection();
        }

        private void DrawFleet()
        {
            GUILayout.Label("Fleet Control", _sectionStyle);
            DrawCardRow(
                ("Ports", _stats.Ports.ToString()),
                ("Warships", _stats.Warships.ToString()),
                ("Trade Routes", _stats.TradeRoutes.ToString()));
            DrawCardRow(
                ("Storm Threats", _stats.Storms.ToString()),
                ("Piracy Risk", $"{_stats.AveragePiracyRisk:P0}"),
                ("Trade Overlay", OceanManager.Instance.IsTradeOverlayVisible ? "Visible" : "Hidden"));

            GUILayout.Space(14f);
            GUILayout.Label("Use this section when you want the high-level naval picture. Route pressure is computed from pirate coves, active pirate ships, frontline ports, and storms moving across the sea lanes.", _bodyStyle);
            DrawActionRow();
        }

        private void DrawEconomy()
        {
            GUILayout.Label("Economy Tuning", _sectionStyle);
            _config.FishingFoodBonus = FloatSlider("Fishing Food Bonus", _config.FishingFoodBonus, 1f, 20f);
            _config.TradeGoldBonus = FloatSlider("Trade Gold Bonus", _config.TradeGoldBonus, 1f, 50f);
            _config.TradeGoldPerTile = FloatSlider("Trade Gold Per Tile", _config.TradeGoldPerTile, 0.05f, 1.0f);
            _config.OverfishingEnabled = GUILayout.Toggle(_config.OverfishingEnabled, " Enable overfishing pressure", _bodyStyle);

            GUILayout.Space(14f);
            GUILayout.Label("The trade layer now weights route danger, port strength, and sea-lane pressure rather than treating all coastal city pairs the same.", _bodyStyle);
            DrawActionRow();
        }

        private void DrawEcosystem()
        {
            GUILayout.Label("Ecosystem Monitor", _sectionStyle);
            DrawCardRow(
                ("Avg Oxygen", _stats.AverageOxygen.ToString("F1")),
                ("Avg Stratification", _stats.AverageStratification.ToString("F2")),
                ("Dead Zones", _stats.DeadZones.ToString()));
            DrawCardRow(
                ("Blooms", _stats.Blooms.ToString()),
                ("Storm Cells", _stats.Storms.ToString()),
                ("Overlay", OceanManager.Instance.CurrentOverlayMode.ToString()));

            GUILayout.Space(14f);
            GUILayout.Label("Depth bands and stratification are now part of the live grid model, so deep basins, shelves, and storm-mixed water behave differently instead of sharing the same flat NPZD profile.", _bodyStyle);

            GUILayout.Space(10f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Cycle Overlay", _buttonStyle, GUILayout.Height(34f)))
                OceanManager.Instance.ToggleOceanOverlay();
            if (GUILayout.Button("Trade Routes", _buttonAltStyle, GUILayout.Height(34f)))
                OceanManager.Instance.ToggleTradeRouteOverlay();
            GUILayout.EndHorizontal();

            DrawHoveredCellSection();
            DrawPortHealthSection();
        }

        private void DrawHazards()
        {
            GUILayout.Label("Hazard Runtime", _sectionStyle);
            DrawCardRow(
                ("Storms", _stats.Storms.ToString()),
                ("Tsunamis", _stats.Tsunamis.ToString()),
                ("Whirlpools", _stats.Whirlpools.ToString()));
            DrawCardRow(
                ("Dead Zones", _stats.DeadZones.ToString()),
                ("Piracy Risk", $"{_stats.AveragePiracyRisk:P0}"),
                ("Overlay", OceanManager.Instance.CurrentOverlayMode.ToString()));

            GUILayout.Space(14f);
            GUILayout.Label("Storms, tsunamis, and whirlpools now run through a unified hazard layer, so player-triggered events and natural events share persistence and route disruption logic.", _bodyStyle);
            DrawHoveredCellSection();
        }

        private void DrawSettings()
        {
            GUILayout.Label("Simulation Limits", _sectionStyle);
            _config.MaxFishSchools = IntSlider("Max Fish Schools", _config.MaxFishSchools, 5, 100);
            _config.MaxSharks = IntSlider("Max Sharks", _config.MaxSharks, 0, 30);
            _config.MaxWhales = IntSlider("Max Whales", _config.MaxWhales, 0, 20);
            _config.EnablePirates = GUILayout.Toggle(_config.EnablePirates, " Enable pirates", _bodyStyle);
            if (_config.EnablePirates)
                _config.MaxPirateShips = IntSlider("Max Pirate Ships", _config.MaxPirateShips, 1, 20);
            _config.PirateSpawnRate = FloatSlider("Pirate Spawn Rate", _config.PirateSpawnRate, 0.001f, 0.05f);
            _config.OceanHealth = FloatSlider("Ocean Health", _config.OceanHealth, 0f, 1f);
            _config.NavalImportance = FloatSlider("Naval Importance", _config.NavalImportance, 0f, 1f);
            _config.HazardFrequency = FloatSlider("Hazard Frequency", _config.HazardFrequency, 0f, 1f);
            _config.MaxSimultaneousEntities = IntSlider("Max Simultaneous Entities", _config.MaxSimultaneousEntities, 20, 300);

            GUILayout.Space(14f);
            GUILayout.Label("Changes here are written back to the OceanBox config file when you close the panel.", _bodyStyle);
        }

        private void DrawDebug()
        {
            GUILayout.Label("Debug Telemetry", _sectionStyle);
            GUILayout.Label($"Trade overlay visible: {OceanManager.Instance.IsTradeOverlayVisible}", _bodyStyle);
            GUILayout.Label($"Overlay mode: {OceanManager.Instance.CurrentOverlayMode}", _bodyStyle);
            GUILayout.Label($"Tracked ships {_stats.Ships}, warships {_stats.Warships}, storms {_stats.Storms}, tsunamis {_stats.Tsunamis}, whirlpools {_stats.Whirlpools}.", _bodyStyle);
            DrawHoveredCellSection();
        }

        private void DrawActionRow()
        {
            var manager = OceanManager.Instance;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Toggle Trade Routes", _buttonStyle, GUILayout.Height(34f)))
                manager.ToggleTradeRouteOverlay();
            if (GUILayout.Button("Cycle Ocean Overlay", _buttonAltStyle, GUILayout.Height(34f)))
                manager.ToggleOceanOverlay();
            GUILayout.EndHorizontal();

            GUILayout.Space(10f);
            GUILayout.Label("Overlay Mode", _sectionStyle);
            int selectedOverlay = (int)manager.CurrentOverlayMode;
            int nextOverlay = GUILayout.SelectionGrid(selectedOverlay, OverlayLabels, 4, _buttonAltStyle);
            if (nextOverlay != selectedOverlay)
                manager.SetOceanOverlay((OceanOverlay.OverlayMode)nextOverlay);

            GUILayout.Space(10f);
            GUILayout.Label("Hazard Controls", _sectionStyle);
            bool canSpawnAtCursor = _hoveredCell.HasValue;
            if (!canSpawnAtCursor)
                GUILayout.Label("Move the cursor over the sea to spawn test hazards from the dashboard.", _smallStyle);

            bool previousEnabled = GUI.enabled;
            GUI.enabled = canSpawnAtCursor;
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Spawn Storm", _buttonStyle, GUILayout.Height(34f)))
                manager.OceanEvents?.SpawnStormAt(_hoveredCell.Value.TileX, _hoveredCell.Value.TileY, 1.6f);
            if (GUILayout.Button("Trigger Tsunami", _buttonAltStyle, GUILayout.Height(34f)))
                manager.OceanEvents?.TriggerTsunami(_hoveredCell.Value.TileX, _hoveredCell.Value.TileY, 50f, 42f);
            if (GUILayout.Button("Spawn Whirlpool", _buttonAltStyle, GUILayout.Height(34f)))
                manager.OceanEvents?.TriggerWhirlpool(_hoveredCell.Value.TileX, _hoveredCell.Value.TileY, 12, 1.5f, 3f, 220);
            GUILayout.EndHorizontal();
            GUI.enabled = previousEnabled;
        }

        private void DrawCardRow((string label, string value) a, (string label, string value) b, (string label, string value) c)
        {
            GUILayout.BeginHorizontal();
            DrawStatCard(a.label, a.value);
            GUILayout.Space(10f);
            DrawStatCard(b.label, b.value);
            GUILayout.Space(10f);
            DrawStatCard(c.label, c.value);
            GUILayout.EndHorizontal();
            GUILayout.Space(10f);
        }

        private void DrawStatCard(string label, string value)
        {
            Rect rect = GUILayoutUtility.GetRect(1f, 88f, GUILayout.ExpandWidth(true));
            DrawPanel(rect, new Color(0.16f, 0.19f, 0.24f, 0.96f));

            GUILayout.BeginArea(new Rect(rect.x + 14f, rect.y + 12f, rect.width - 28f, rect.height - 24f));
            GUILayout.Label(value, _cardValueStyle);
            GUILayout.Label(label, _cardLabelStyle);
            GUILayout.EndArea();
        }

        private void DrawHeaderChip(string text, Color color)
        {
            Color previous = GUI.backgroundColor;
            GUI.backgroundColor = color;
            GUILayout.Button(text, _buttonStyle, GUILayout.Width(96f), GUILayout.Height(34f));
            GUI.backgroundColor = previous;
            GUILayout.Space(8f);
        }

        private void DrawNavButton(DashboardSection section, string label)
        {
            GUIStyle style = _section == section ? _navActiveStyle : _navStyle;
            if (GUILayout.Button(label, style, GUILayout.Height(42f), GUILayout.ExpandWidth(true)))
                _section = section;
            GUILayout.Space(8f);
        }

        private int IntSlider(string label, int value, int min, int max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}: {value}", _sliderLabelStyle, GUILayout.Width(260f));
            int result = (int)GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndHorizontal();
            return result;
        }

        private float FloatSlider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}: {value:F2}", _sliderLabelStyle, GUILayout.Width(260f));
            float result = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndHorizontal();
            return result;
        }

        private void RefreshStats(bool force = false)
        {
            _statRefreshCounter++;
            if (!force && _statRefreshCounter % 10 != 0) return;

            var manager = OceanManager.Instance;
            if (manager == null) return;

            if (manager.TryGetHoveredCellInfo(out var hovered))
                _hoveredCell = hovered;
            else
                _hoveredCell = null;

            _stats = new DashboardStats
            {
                FishSchools = manager.Fishing?.FishSchools.Count ?? 0,
                Sharks = manager.Sharks.Count,
                Whales = manager.Whales.Count,
                Krakens = manager.Krakens.Count,
                Ships = manager.GetAllShips().Count,
                Warships = manager.Warships.Count,
                TradeRoutes = manager.Trade?.Routes.Count ?? 0,
                Ports = manager.Ports.Count,
                Storms = manager.Storms?.ActiveStorms.Count ?? 0,
                Tsunamis = manager.OceanEvents?.ActiveTsunamis.Count ?? 0,
                Whirlpools = manager.OceanEvents?.ActiveWhirlpools.Count ?? 0
            };

            float totalRisk = 0f;
            int riskCount = 0;
            foreach (var route in manager.Trade?.Routes ?? Array.Empty<OceanBox.Systems.TradeSystem.TradeRoute>())
            {
                totalRisk += route.PiracyRisk;
                riskCount++;
            }
            _stats.AveragePiracyRisk = riskCount > 0 ? totalRisk / riskCount : 0f;

            if (manager.EcosystemGrid?.Cells == null) return;

            float oxygen = 0f;
            float strat = 0f;
            int oceanCells = 0;
            int deadZones = 0;
            int blooms = 0;

            for (int x = 0; x < manager.EcosystemGrid.Width; x++)
            {
                for (int y = 0; y < manager.EcosystemGrid.Height; y++)
                {
                    var cell = manager.EcosystemGrid.Cells[x, y];
                    if (!cell.IsOcean) continue;

                    oceanCells++;
                    oxygen += cell.Oxygen;
                    strat += cell.Stratification;
                    if (cell.IsDeadZone) deadZones++;
                    if (cell.HasBloom) blooms++;
                }
            }

            if (oceanCells > 0)
            {
                _stats.AverageOxygen = oxygen / oceanCells;
                _stats.AverageStratification = strat / oceanCells;
            }
            _stats.DeadZones = deadZones;
            _stats.Blooms = blooms;
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.96f, 0.98f, 0.98f) }
            };
            _subtitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal = { textColor = new Color(0.78f, 0.88f, 0.92f) }
            };
            _navStyle = BuildBoxStyle(new Color(0.16f, 0.19f, 0.23f, 0.96f), 13, FontStyle.Bold, new Color(0.8f, 0.84f, 0.88f));
            _navActiveStyle = BuildBoxStyle(new Color(0.14f, 0.39f, 0.5f, 0.96f), 13, FontStyle.Bold, Color.white);
            _sectionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.92f, 0.95f, 0.97f) }
            };
            _cardValueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            _cardLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                normal = { textColor = new Color(0.74f, 0.8f, 0.85f) }
            };
            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                wordWrap = true,
                normal = { textColor = new Color(0.8f, 0.84f, 0.88f) }
            };
            _smallStyle = new GUIStyle(_bodyStyle) { fontSize = 11 };
            _buttonStyle = BuildBoxStyle(new Color(0.14f, 0.39f, 0.5f, 0.96f), 12, FontStyle.Bold, Color.white);
            _buttonAltStyle = BuildBoxStyle(new Color(0.23f, 0.27f, 0.31f, 0.96f), 12, FontStyle.Bold, new Color(0.92f, 0.95f, 0.97f));
            _sliderLabelStyle = new GUIStyle(_bodyStyle) { fontSize = 12 };
            _textFieldStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 12,
                normal = { textColor = Color.white }
            };
        }

        private GUIStyle BuildBoxStyle(Color color, int fontSize, FontStyle fontStyle, Color textColor)
        {
            var style = new GUIStyle(GUI.skin.button)
            {
                fontSize = fontSize,
                fontStyle = fontStyle,
                alignment = TextAnchor.MiddleCenter,
                normal =
                {
                    background = MakeTexture(color),
                    textColor = textColor
                },
                hover =
                {
                    background = MakeTexture(Color.Lerp(color, Color.white, 0.08f)),
                    textColor = textColor
                },
                active =
                {
                    background = MakeTexture(Color.Lerp(color, Color.black, 0.12f)),
                    textColor = textColor
                },
                padding = new RectOffset(12, 12, 10, 10)
            };
            return style;
        }

        private void DrawPanel(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private Texture2D MakeTexture(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private static void ToggleExternalWindow(string objectName)
        {
            var windowObject = GameObject.Find(objectName);
            if (windowObject != null)
                windowObject.SendMessage("Toggle", SendMessageOptions.DontRequireReceiver);
        }

        private void DrawHoveredCellSection()
        {
            GUILayout.Space(14f);
            GUILayout.Label("Hovered Ocean State", _sectionStyle);
            if (!_hoveredCell.HasValue)
            {
                GUILayout.Label("Move the cursor over an ocean tile to inspect depth class, oxygen, fish biomass, predators, and live hazard flags.", _bodyStyle);
                return;
            }

            var cell = _hoveredCell.Value;
            GUILayout.Label($"Tile {cell.TileX}, {cell.TileY} | {cell.DepthClass} | O2 {cell.Oxygen:F1} {TrendMarker(cell.TrendOxygen)} | Fish {cell.FishBiomass:F1} {TrendMarker(cell.TrendFishBiomass)} | Nutrients {cell.Nutrients:F1} {TrendMarker(cell.TrendNutrients)}", _bodyStyle);
            GUILayout.Label($"Predators {cell.PredatorBiomass:F1}, stratification {cell.Stratification:F2}, dead zone {(cell.IsDeadZone ? "yes" : "no")}, bloom {(cell.HasBloom ? "yes" : "no")}", _bodyStyle);
            GUILayout.Label($"Hazards: storm {(cell.HasStormInfluence ? "yes" : "no")}, tsunami {(cell.HasTsunamiInfluence ? "yes" : "no")}, whirlpool {(cell.HasWhirlpoolInfluence ? "yes" : "no")}", _bodyStyle);
        }

        private void DrawPortHealthSection()
        {
            GUILayout.Space(14f);
            GUILayout.Label("Coastal Maritime Summary", _sectionStyle);
            var manager = OceanManager.Instance;
            int shown = 0;
            foreach (var port in manager.Ports)
            {
                GUILayout.Label($"{port.CityName}: {manager.GetMaritimeHealthLabel(port)} | tier {port.Tier} | docks {port.DockSlots} | throughput {port.Throughput:F0} | demand {port.RouteDemand:F1} | policy {port.Policy}", _bodyStyle);
                shown++;
                if (shown >= 4)
                    break;
            }

            if (shown == 0)
                GUILayout.Label("No coastal ports detected yet.", _bodyStyle);
        }

        private static string TrendMarker(float delta)
        {
            if (delta > 0.02f) return "+";
            if (delta < -0.02f) return "-";
            return "=";
        }

        private static string TrendArrow(float delta)
        {
            if (delta > 0.02f) return "↑";
            if (delta < -0.02f) return "↓";
            return "→";
        }
    }
}
