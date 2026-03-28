using System;
using UnityEngine;
using WorldForge.Config;
using WorldForge.Core;
using WorldForge.History;
using WorldForge.Presets;

namespace WorldForge.UI
{
    /// <summary>
    /// Scenario-builder style UI for world generation, presets, share codes, and history settings.
    /// Designed to keep the PDF's grouped "high-level knobs" readable instead of dumping raw sliders.
    /// </summary>
    public class GeneratorWindow : MonoBehaviour
    {
        private bool _visible;
        private GeneratorConfig _config;
        private readonly GeneratorConfig _defaults = new GeneratorConfig();
        private PreviewRenderer _preview;
        private string _seedText = "42";
        private string _shareCode = string.Empty;
        private int _selectedPresetIndex;
        private bool _generating;
        private Vector2 _scrollPosition;
        private string _hoverText = string.Empty;
        private float _scheduledPreviewAt = -1f;
        private PreviewRenderer.PreviewMode _previewMode = PreviewRenderer.PreviewMode.Biomes;
        private WorldGenerator.WorldData _lastPreviewData;
        private WorldGenerator.WorldData _extractedFieldData;
        private string _previewSourceLabel = "Generated preview";
        private string _transformStatus = "Use Recompute Fields to inspect the current world before applying a biome transform.";

        private GUIStyle _titleStyle;
        private GUIStyle _subtitleStyle;
        private GUIStyle _sectionStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _buttonAltStyle;
        private GUIStyle _chipStyle;
        private GUIStyle _presetStyle;
        private GUIStyle _presetActiveStyle;
        private GUIStyle _tooltipStyle;
        private GUIStyle _textFieldStyle;

        private static readonly PresetBase[] Presets =
        {
            new EarthLikePreset(),
            new ArchipelagoPreset(),
            new PangaeaPreset(),
            new RingWorldPreset(),
            new FjordsPreset(),
            new DesertPlanetPreset()
        };

        private static readonly string[] WorldSizeNames = { "Small", "Medium", "Large", "Huge" };
        private static readonly int[] WorldSizes = { 128, 256, 384, 512 };
        private static readonly string[] PreviewModeNames = { "Biomes", "Temp", "Moisture", "Elevation" };
        private int _worldSizeIndex = 1;

        public void Show()
        {
            _visible = true;
            ApplySelectedPreset(forceReload: _config == null);
        }

        public void Hide()
        {
            _visible = false;
        }

        public void Toggle()
        {
            if (_visible) Hide(); else Show();
        }

        private void OnGUI()
        {
            if (!_visible)
                return;

            EnsureStyles();
            if (_config == null)
                Show();

            _hoverText = string.Empty;

            float width = Mathf.Min(1180f, Screen.width - 48f);
            float height = Mathf.Min(720f, Screen.height - 48f);
            float x = (Screen.width - width) * 0.5f;
            float y = (Screen.height - height) * 0.5f;

            DrawPanel(new Rect(x, y, width, height), new Color(0.09f, 0.1f, 0.12f, 0.97f));
            DrawPanel(new Rect(x, y, width, 92f), new Color(0.19f, 0.18f, 0.12f, 0.96f));
            DrawPanel(new Rect(x + 20f, y + 110f, 460f, height - 132f), new Color(0.13f, 0.14f, 0.17f, 0.95f));
            DrawPanel(new Rect(x + 498f, y + 110f, width - 518f, height - 132f), new Color(0.12f, 0.14f, 0.18f, 0.95f));

            DrawHeader(x, y, width);
            DrawControls(x, y, height);
            DrawPreviewPane(x, y, width, height);
            MaybeRunPreviewDebounced();
        }

        private void DrawHeader(float x, float y, float width)
        {
            GUILayout.BeginArea(new Rect(x + 24f, y + 16f, width - 48f, 64f));
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            GUILayout.Label("WorldForge", _titleStyle);
            GUILayout.Label("Scenario builder for terrain, history, hazards, and OceanBox seeding", _subtitleStyle);
            GUILayout.EndVertical();
            GUILayout.FlexibleSpace();
            DrawChip($"Preset {Presets[_selectedPresetIndex].Name}");
            DrawChip($"Seed {_seedText}");
            if (GUILayout.Button("Preview", _buttonAltStyle, GUILayout.Width(96f), GUILayout.Height(34f)))
                GeneratePreview();
            if (GUILayout.Button(_generating ? "Generating..." : "Generate", _buttonStyle, GUILayout.Width(110f), GUILayout.Height(34f)))
                GenerateWorld();
            if (GUILayout.Button("OceanBox", _buttonAltStyle, GUILayout.Width(96f), GUILayout.Height(34f)))
                ToggleExternalWindow("OceanBox_ConfigWindow");
            if (GUILayout.Button("Legends", _buttonAltStyle, GUILayout.Width(96f), GUILayout.Height(34f)))
                FindObjectOfType<LegendsWindow>()?.Toggle();
            if (GUILayout.Button("Close", _buttonAltStyle, GUILayout.Width(82f), GUILayout.Height(34f)))
                Hide();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawControls(float x, float y, float height)
        {
            GUILayout.BeginArea(new Rect(x + 34f, y + 124f, 432f, height - 160f));
            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);

            DrawPresetCards();
            DrawSeedAndShare();

            GUILayout.Space(12f);
            GUILayout.Label("World Shape", _sectionStyle);
            RegisterHover("Controls the broad land-water silhouette, plate count feel, and river intensity.");
            int previousWorldSize = _worldSizeIndex;
            _worldSizeIndex = GUILayout.SelectionGrid(_worldSizeIndex, WorldSizeNames, 4, _presetStyle);
            if (_worldSizeIndex != previousWorldSize)
                SchedulePreview();
            _config.Width = WorldSizes[_worldSizeIndex];
            _config.Height = WorldSizes[_worldSizeIndex];
            _config.OceanPercentage = FloatControl("Ocean Ratio", _config.OceanPercentage, 0.1f, 0.9f, _defaults.OceanPercentage,
                "Raises or lowers total water coverage. Higher values create more archipelagos and sea lanes.");
            _config.SeaLevel = WorldBoxMods.Shared.MathUtils.Lerp(0.2f, 0.6f, _config.OceanPercentage);
            _config.ContinentCount = IntControl("Continents", _config.ContinentCount, 1, 15, _defaults.ContinentCount,
                "Higher values break landmasses apart into more continental plates and island clusters.");
            _config.MountainDensity = FloatControl("Mountain Density", _config.MountainDensity, 0f, 1f, _defaults.MountainDensity,
                "Controls how often strong uplift and mountain chains appear in the transformed world.");
            _config.RiverDensity = FloatControl("River Density", _config.RiverDensity, 0f, 1f, _defaults.RiverDensity,
                "Higher values lower the threshold for rivers so runoff reaches the sea more often.");

            GUILayout.Space(12f);
            GUILayout.Label("Climate", _sectionStyle);
            _config.TemperatureBias = FloatControl("Temperature Bias", _config.TemperatureBias, -0.5f, 0.5f, _defaults.TemperatureBias,
                "Shifts the whole world warmer or colder. Higher values widen tropical belts and shrink cold zones.");
            _config.MoistureBias = FloatControl("Moisture Bias", _config.MoistureBias, -0.5f, 0.5f, _defaults.MoistureBias,
                "Pushes the world toward wetter forests or drier deserts after wind and rain-shadow heuristics are applied.");

            GUILayout.Space(12f);
            GUILayout.Label("Civilizations", _sectionStyle);
            _config.PlaceCivilizations = ToggleControl(_config.PlaceCivilizations, "Enable civilization placement",
                "Lets WorldForge seed starting kingdoms before history generation begins.");
            if (_config.PlaceCivilizations)
            {
                _config.CivilizationCount = IntControl("Kingdoms", _config.CivilizationCount, 1, 16, _defaults.CivilizationCount,
                    "Directly sets how many starting kingdoms are placed when explicit civ placement is enabled.");
            }
            _config.CivilizationDensity = FloatControl("Civilization Density", _config.CivilizationDensity, 0f, 1f, _defaults.CivilizationDensity,
                "Biases how many plausible civ origins and expansion opportunities the history sim receives.");
            _config.ResourceScarcity = FloatControl("Resource Scarcity", _config.ResourceScarcity, 0f, 1f, _defaults.ResourceScarcity,
                "Higher scarcity drives pressure, trade reliance, and conflict over fertile or strategic terrain.");
            _config.NavalImportance = FloatControl("Naval Importance", _config.NavalImportance, 0f, 1f, _defaults.NavalImportance,
                "Raises the value of ports, routes, and maritime cultures in both history and OceanBox follow-on systems.");

            GUILayout.Space(12f);
            GUILayout.Label("OceanBox Integration", _sectionStyle);
            _config.OceanHealth = FloatControl("Ocean Health", _config.OceanHealth, 0f, 1f, _defaults.OceanHealth,
                "Seeds healthier oxygen and productivity baselines for the live ocean simulation.");
            _config.SeedOceanNutrients = ToggleControl(_config.SeedOceanNutrients, "Seed ocean nutrients",
                "Publishes nutrient runoff and starting nutrient fields for OceanBox instead of using flat defaults.");
            _config.GenerateCoralReefs = ToggleControl(_config.GenerateCoralReefs, "Generate coral reefs",
                "Marks warm shallow marine tiles as reef candidates so OceanBox can treat them as richer shelf ecosystems.");
            _config.GenerateTrenches = ToggleControl(_config.GenerateTrenches, "Generate trenches",
                "Marks deep tectonic or abyssal tiles so OceanBox gets real trench/depth-band input.");
            _config.SpawnInitialFishBiomass = ToggleControl(_config.SpawnInitialFishBiomass, "Spawn initial fish biomass",
                "Seeds fish biomass from generation fields so productive coasts start richer than empty deep ocean.");

            GUILayout.Space(12f);
            GUILayout.Label("Hazards And History", _sectionStyle);
            DrawHistoryLengthButtons();
            _config.HazardFrequency = FloatControl("Hazard Frequency", _config.HazardFrequency, 0f, 1f, _defaults.HazardFrequency,
                "Controls how often storms and rare disaster events pressure coasts and sea lanes.");
            _config.ChaosLevel = FloatControl("Chaos Level", _config.ChaosLevel, 0f, 1f, _defaults.ChaosLevel,
                "Raises war pressure, collapse risk, and the overall volatility of generated history.");
            _config.HistoryYears = IntControl("History Years", _config.HistoryYears, 0, 1200, _defaults.HistoryYears,
                "Length of the prelude sim. Longer histories create denser ruins, wars, and artifact chains.");
            _config.RuinsDensity = FloatControl("Ruins Density", _config.RuinsDensity, 0f, 1f, _defaults.RuinsDensity,
                "How aggressively collapses and conflicts leave behind visible ruin or wreck markers.");
            _config.ArtifactCount = IntControl("Artifacts", _config.ArtifactCount, 0, 50, _defaults.ArtifactCount,
                "Target number of relics to distribute across ruins, ports, temples, and shipwreck stories.");
            _config.HistoryContinues = ToggleControl(_config.HistoryContinues, "History continues after worldgen",
                "Keeps the history timeline advancing at a very low cadence after the world starts.");

            GUILayout.Space(12f);
            GUILayout.Label("Scenario Notes", _sectionStyle);
            DrawTooltipFooter();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawPresetCards()
        {
            GUILayout.Label("Presets", _sectionStyle);
            GUILayout.Label("Preset cards apply a whole scenario profile and then you can still tune individual knobs.", _bodyStyle);
            for (int i = 0; i < Presets.Length; i += 2)
            {
                GUILayout.BeginHorizontal();
                DrawPresetCard(i);
                if (i + 1 < Presets.Length)
                {
                    GUILayout.Space(8f);
                    DrawPresetCard(i + 1);
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(8f);
            }
        }

        private void DrawPresetCard(int index)
        {
            bool active = index == _selectedPresetIndex;
            GUIStyle style = active ? _presetActiveStyle : _presetStyle;
            if (GUILayout.Button($"{Presets[index].Name}\n{Presets[index].Description}", style, GUILayout.Width(204f), GUILayout.Height(68f)))
            {
                _selectedPresetIndex = index;
                ApplySelectedPreset(forceReload: true);
                SchedulePreview();
            }
            RegisterHover(Presets[index].Description);
        }

        private void DrawSeedAndShare()
        {
            GUILayout.Space(12f);
            GUILayout.Label("Seed And Share", _sectionStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Seed", GUILayout.Width(52f));
            _seedText = GUILayout.TextField(_seedText, _textFieldStyle, GUILayout.Width(140f));
            RegisterHover("Use an exact seed to reproduce the same scenario configuration and generated fields.");
            if (GUILayout.Button("Randomize", _buttonAltStyle, GUILayout.Width(110f), GUILayout.Height(28f)))
            {
                _seedText = UnityEngine.Random.Range(0, 999999).ToString();
                SchedulePreview();
            }
            GUILayout.EndHorizontal();

            if (int.TryParse(_seedText, out int parsedSeed))
                _config.Seed = parsedSeed;

            GUILayout.BeginHorizontal();
            GUILayout.Label("Share", GUILayout.Width(52f));
            _shareCode = GUILayout.TextField(_shareCode, _textFieldStyle, GUILayout.Width(220f));
            RegisterHover("Share codes encode the scenario settings in a versioned compressed format so others can load the exact same setup.");
            if (GUILayout.Button("Copy", _buttonAltStyle, GUILayout.Width(70f), GUILayout.Height(28f)))
            {
                _shareCode = ShareCodeEncoder.Encode(_config, _selectedPresetIndex);
                GUIUtility.systemCopyBuffer = _shareCode;
            }
            if (GUILayout.Button("Paste", _buttonAltStyle, GUILayout.Width(70f), GUILayout.Height(28f)))
                PasteShareCode();
            GUILayout.EndHorizontal();
        }

        private void DrawHistoryLengthButtons()
        {
            GUILayout.Label("History Length", _smallStyle);
            GUILayout.BeginHorizontal();
            DrawHistoryChip("None", 0);
            DrawHistoryChip("Short", 150);
            DrawHistoryChip("Medium", 400);
            DrawHistoryChip("Long", 900);
            GUILayout.EndHorizontal();
        }

        private void DrawHistoryChip(string label, int years)
        {
            GUIStyle style = _config.HistoryYears == years ? _buttonStyle : _buttonAltStyle;
            if (GUILayout.Button(label, style, GUILayout.Height(28f)))
                _config.HistoryYears = years;
            RegisterHover($"Quick history preset: {label}. Sets the world-prelude simulation to {years} years.");
        }

        private void DrawPreviewPane(float x, float y, float width, float height)
        {
            GUILayout.BeginArea(new Rect(x + 516f, y + 126f, width - 552f, height - 164f));
            GUILayout.Label("Preview And Readout", _sectionStyle);
            GUILayout.Label("Preview stays lightweight while Generate also writes richer ocean export fields, history, artifacts, and sidecar-backed legends data.", _bodyStyle);
            GUILayout.Space(8f);

            GUILayout.Label("Preview Mode", _sectionStyle);
            int previousPreviewMode = (int)_previewMode;
            int nextPreviewMode = GUILayout.SelectionGrid(previousPreviewMode, PreviewModeNames, 4, _buttonAltStyle);
            if (nextPreviewMode != previousPreviewMode)
            {
                _previewMode = (PreviewRenderer.PreviewMode)nextPreviewMode;
                RenderPreview(_lastPreviewData);
            }

            GUILayout.Space(10f);

            float previewHeight = Mathf.Min(360f, height - 280f);
            Rect previewRect = GUILayoutUtility.GetRect(width - 590f, previewHeight, GUILayout.ExpandWidth(true));
            DrawPanel(previewRect, new Color(0.08f, 0.09f, 0.11f, 0.96f));
            if (_preview != null && _preview.PreviewTexture != null)
            {
                GUI.DrawTexture(previewRect, _preview.PreviewTexture, ScaleMode.ScaleToFit);
            }
            else
            {
                GUI.Label(previewRect, "Preview will appear here after you press Preview.", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter });
            }

            GUILayout.Space(12f);
            GUILayout.Label("Workflow Actions", _sectionStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Recompute Fields", _buttonAltStyle, GUILayout.Height(32f)))
                ExtractFieldsFromCurrentWorld();
            if (GUILayout.Button("Apply Transform", _buttonStyle, GUILayout.Height(32f)))
                ApplyTransformToCurrentWorld();
            bool previousEnabled = GUI.enabled;
            GUI.enabled = WorldTransformRuntime.HasUndo;
            if (GUILayout.Button("Undo", _buttonAltStyle, GUILayout.Height(32f)))
                UndoLastTransform();
            GUI.enabled = previousEnabled;
            GUILayout.EndHorizontal();
            GUILayout.Label(_transformStatus, _smallStyle);

            GUILayout.Space(12f);
            GUILayout.Label("Current Scenario", _sectionStyle);
            GUILayout.Label($"Preview source: {_previewSourceLabel} | mode {_previewMode}", _bodyStyle);
            GUILayout.Label($"Preset {Presets[_selectedPresetIndex].Name} | ocean ratio {_config.OceanPercentage:F2} | continents {_config.ContinentCount}", _bodyStyle);
            GUILayout.Label($"History {_config.HistoryYears} years | hazards {_config.HazardFrequency:F2} | civ density {_config.CivilizationDensity:F2}", _bodyStyle);
            GUILayout.Label($"Ocean health {_config.OceanHealth:F2} | resource scarcity {_config.ResourceScarcity:F2} | naval importance {_config.NavalImportance:F2}", _bodyStyle);
            GUILayout.Label("Apply uses the current WorldBox map dimensions, while preview still reflects the selected scenario size sliders.", _smallStyle);

            var timeline = WorldHistoryRuntime.CurrentTimeline;
            if (timeline != null)
            {
                GUILayout.Space(10f);
                GUILayout.Label("Latest Legends Snapshot", _sectionStyle);
                GUILayout.Label($"Timeline years {timeline.CurrentYear}, civilizations {timeline.Civilizations.Count}, sites {timeline.Sites.Count}, artifacts {timeline.Artifacts.Count}.", _bodyStyle);
            }

            if (!string.IsNullOrEmpty(_shareCode))
            {
                GUILayout.Space(10f);
                GUILayout.Label("Share Code", _sectionStyle);
                GUILayout.TextField(_shareCode, _textFieldStyle, GUILayout.Height(28f));
            }

            GUILayout.Space(12f);
            GUILayout.Label("Tooltip", _sectionStyle);
            GUILayout.Box(string.IsNullOrWhiteSpace(_hoverText)
                ? "Hover a slider, toggle, or preset card to see its gameplay effect summary."
                : _hoverText, _tooltipStyle, GUILayout.ExpandWidth(true), GUILayout.MinHeight(82f));

            GUILayout.EndArea();
        }

        private float FloatControl(string label, float value, float min, float max, float defaultValue, string tooltip)
        {
            float original = value;
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}: {value:F2}", _bodyStyle, GUILayout.Width(250f));
            RegisterHover(tooltip);
            if (GUILayout.Button("Reset", _buttonAltStyle, GUILayout.Width(64f), GUILayout.Height(24f)))
                value = defaultValue;
            RegisterHover($"Reset {label} to its baseline value.");
            if (GUILayout.Button("?", _buttonAltStyle, GUILayout.Width(28f), GUILayout.Height(24f)))
                _hoverText = tooltip;
            GUILayout.EndHorizontal();
            value = GUILayout.HorizontalSlider(value, min, max);
            RegisterHover(tooltip);
            GUILayout.EndVertical();
            if (!Mathf.Approximately(original, value))
                SchedulePreview();
            return value;
        }

        private int IntControl(string label, int value, int min, int max, int defaultValue, string tooltip)
        {
            float result = FloatControl(label, value, min, max, defaultValue, tooltip);
            return Mathf.RoundToInt(result);
        }

        private bool ToggleControl(bool value, string label, string tooltip)
        {
            bool original = value;
            GUILayout.BeginHorizontal(GUI.skin.box);
            value = GUILayout.Toggle(value, $" {label}", _bodyStyle);
            RegisterHover(tooltip);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("?", _buttonAltStyle, GUILayout.Width(28f), GUILayout.Height(24f)))
                _hoverText = tooltip;
            GUILayout.EndHorizontal();
            if (original != value)
                SchedulePreview();
            return value;
        }

        private void DrawTooltipFooter()
        {
            GUILayout.Box(string.IsNullOrWhiteSpace(_hoverText)
                ? "Each control has a gameplay summary. Hover or tap the ? button to inspect what that knob actually changes."
                : _hoverText, _tooltipStyle, GUILayout.ExpandWidth(true), GUILayout.MinHeight(76f));
        }

        private void PasteShareCode()
        {
            string clipboard = GUIUtility.systemCopyBuffer;
            if (string.IsNullOrEmpty(clipboard))
                return;

            _shareCode = clipboard;
            var decoded = ShareCodeEncoder.Decode(clipboard, out int presetId);
            if (decoded == null)
                return;

            _config = decoded;
            _seedText = _config.Seed.ToString();
            if (presetId >= 0 && presetId < Presets.Length)
                _selectedPresetIndex = presetId;
            SyncWorldSizeIndex();
            SchedulePreview();
        }

        private void GeneratePreview()
        {
            if (_preview == null)
                _preview = new PreviewRenderer();

            var generator = new WorldGenerator(_config);
            var worldData = generator.GeneratePreview();
            _previewSourceLabel = "Generated preview";
            RenderPreview(worldData);
        }

        private void GenerateWorld()
        {
            if (_generating)
                return;

            _generating = true;

            try
            {
                _config.Width = MapBox.width;
                _config.Height = MapBox.height;

                var generator = new WorldGenerator(_config);
                var worldData = generator.Generate();

                WorldGenerator.LastGeneratedWorld = worldData;
                WorldGenerator.IsWorldForgeActive = true;
                WorldGenerator.ApplyToWorld();

                Debug.Log($"[WorldForge] World generated: {_config.Width}x{_config.Height}, seed={_config.Seed}, preset={Presets[_selectedPresetIndex].Name}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[WorldForge] Generation failed: {ex.Message}");
            }
            finally
            {
                _generating = false;
            }
        }

        private void ApplySelectedPreset(bool forceReload)
        {
            int seed = int.TryParse(_seedText, out int parsedSeed) ? parsedSeed : 42;
            if (forceReload || _config == null)
                _config = Presets[_selectedPresetIndex].CreateConfig(seed);
            else
                _config.Seed = seed;

            SyncWorldSizeIndex();
        }

        private void SchedulePreview()
        {
            _scheduledPreviewAt = Time.realtimeSinceStartup + 0.35f;
        }

        private void MaybeRunPreviewDebounced()
        {
            if (_scheduledPreviewAt < 0f || _generating)
                return;

            if (Time.realtimeSinceStartup < _scheduledPreviewAt)
                return;

            _scheduledPreviewAt = -1f;
            GeneratePreview();
        }

        private void RenderPreview(WorldGenerator.WorldData worldData)
        {
            if (worldData == null)
                return;

            if (_preview == null)
                _preview = new PreviewRenderer();

            _lastPreviewData = worldData;
            _preview.RenderPreview(worldData, 220, _previewMode);
        }

        private void ExtractFieldsFromCurrentWorld()
        {
            try
            {
                _extractedFieldData = CurrentWorldFieldExtractor.Extract(_config);
                if (_extractedFieldData == null)
                {
                    _transformStatus = "No active world is loaded, so fields could not be extracted yet.";
                    return;
                }

                _previewSourceLabel = "Current world fields";
                _transformStatus = $"Extracted {_extractedFieldData.Config.Width}x{_extractedFieldData.Config.Height} temperature, moisture, and elevation proxies from the live world.";
                RenderPreview(_extractedFieldData);
            }
            catch (Exception ex)
            {
                _transformStatus = $"Field extraction failed: {ex.Message}";
                Debug.LogError($"[WorldForge] Field extraction failed: {ex}");
            }
        }

        private void ApplyTransformToCurrentWorld()
        {
            try
            {
                if (_extractedFieldData == null ||
                    _extractedFieldData.Config == null ||
                    _extractedFieldData.Config.Width != MapBox.width ||
                    _extractedFieldData.Config.Height != MapBox.height)
                {
                    _extractedFieldData = CurrentWorldFieldExtractor.Extract(_config);
                }

                if (_extractedFieldData == null)
                {
                    _transformStatus = "Could not apply transform because field extraction did not produce usable data.";
                    return;
                }

                if (WorldTransformRuntime.ApplyTransform(_extractedFieldData))
                {
                    _transformStatus = $"Applied post-process biome transform. Undo is available for {WorldTransformRuntime.ChangedTileCount} changed tiles.";
                    _previewSourceLabel = "Current world fields";
                    RenderPreview(_extractedFieldData);
                }
                else
                {
                    _transformStatus = "Transform completed with no tile changes.";
                }
            }
            catch (Exception ex)
            {
                _transformStatus = $"Transform failed: {ex.Message}";
                Debug.LogError($"[WorldForge] Transform failed: {ex}");
            }
        }

        private void UndoLastTransform()
        {
            try
            {
                if (WorldTransformRuntime.UndoLastTransform())
                    _transformStatus = "Restored the previous transform snapshot.";
                else
                    _transformStatus = "There is no transform snapshot to undo.";
            }
            catch (Exception ex)
            {
                _transformStatus = $"Undo failed: {ex.Message}";
                Debug.LogError($"[WorldForge] Undo failed: {ex}");
            }
        }

        private void SyncWorldSizeIndex()
        {
            for (int i = 0; i < WorldSizes.Length; i++)
            {
                if (_config.Width == WorldSizes[i])
                {
                    _worldSizeIndex = i;
                    return;
                }
            }
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null)
                return;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.97f, 0.95f, 0.88f) }
            };
            _subtitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal = { textColor = new Color(0.9f, 0.86f, 0.72f) }
            };
            _sectionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.94f, 0.95f, 0.96f) }
            };
            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                wordWrap = true,
                normal = { textColor = new Color(0.81f, 0.84f, 0.88f) }
            };
            _smallStyle = new GUIStyle(_bodyStyle) { fontSize = 11 };
            _buttonStyle = BuildStyle(new Color(0.62f, 0.22f, 0.11f, 0.96f), Color.white);
            _buttonAltStyle = BuildStyle(new Color(0.23f, 0.26f, 0.31f, 0.96f), new Color(0.94f, 0.95f, 0.96f));
            _chipStyle = BuildStyle(new Color(0.29f, 0.23f, 0.12f, 0.96f), new Color(0.96f, 0.91f, 0.77f));
            _presetStyle = BuildStyle(new Color(0.18f, 0.2f, 0.24f, 0.96f), new Color(0.84f, 0.88f, 0.92f));
            _presetActiveStyle = BuildStyle(new Color(0.39f, 0.29f, 0.14f, 0.96f), Color.white);
            _tooltipStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 12,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft,
                padding = new RectOffset(12, 12, 10, 10),
                normal = { textColor = new Color(0.92f, 0.95f, 0.97f) }
            };
            _textFieldStyle = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 12,
                normal = { textColor = Color.white }
            };
        }

        private void DrawChip(string label)
        {
            GUILayout.Button(label, _chipStyle, GUILayout.Width(110f), GUILayout.Height(34f));
            GUILayout.Space(8f);
        }

        private GUIStyle BuildStyle(Color backgroundColor, Color textColor)
        {
            return new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                normal = { background = MakeTexture(backgroundColor), textColor = textColor },
                hover = { background = MakeTexture(Color.Lerp(backgroundColor, Color.white, 0.08f)), textColor = textColor },
                active = { background = MakeTexture(Color.Lerp(backgroundColor, Color.black, 0.12f)), textColor = textColor },
                padding = new RectOffset(12, 12, 8, 8)
            };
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

        private void RegisterHover(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            if (GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition))
                _hoverText = text;
        }
    }
}
