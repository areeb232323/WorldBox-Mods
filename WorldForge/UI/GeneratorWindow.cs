using System;
using System.Collections.Generic;
using UnityEngine;
using WorldForge.Config;
using WorldForge.Core;
using WorldForge.Presets;

namespace WorldForge.UI
{
    /// <summary>
    /// Main generator UI window with parameter sliders, preset selector,
    /// seed input, preview, and generate button.
    /// Hooks into WorldBox's IMGUI system via OnGUI.
    /// </summary>
    public class GeneratorWindow : MonoBehaviour
    {
        private bool _visible;
        private GeneratorConfig _config;
        private PreviewRenderer _preview;
        private string _seedText = "42";
        private int _selectedPresetIndex;
        private bool _generating;
        private float _generationProgress;
        private Vector2 _scrollPosition;

        private static readonly PresetBase[] Presets =
        {
            new EarthLikePreset(),
            new ArchipelagoPreset(),
            new PangaeaPreset(),
            new RingWorldPreset(),
            new FjordsPreset(),
            new DesertPlanetPreset()
        };

        private static readonly string[] PresetNames;
        private static readonly string[] WorldSizeNames = { "Small (128)", "Medium (256)", "Large (384)", "Huge (512)" };
        private static readonly int[] WorldSizes = { 128, 256, 384, 512 };
        private int _worldSizeIndex = 1;

        static GeneratorWindow()
        {
            PresetNames = new string[Presets.Length];
            for (int i = 0; i < Presets.Length; i++)
                PresetNames[i] = Presets[i].Name;
        }

        public void Show()
        {
            _visible = true;
            _config = Presets[_selectedPresetIndex].CreateConfig(int.TryParse(_seedText, out int s) ? s : 42);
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
            if (!_visible) return;

            float windowWidth = 380f;
            float windowHeight = 600f;
            float x = (Screen.width - windowWidth) / 2f;
            float y = (Screen.height - windowHeight) / 2f;

            GUI.Box(new Rect(x, y, windowWidth, windowHeight), "");
            GUILayout.BeginArea(new Rect(x + 10, y + 10, windowWidth - 20, windowHeight - 20));
            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);

            GUILayout.Label("<b><size=18>WorldForge</size></b>", new GUIStyle(GUI.skin.label) { richText = true });
            GUILayout.Label("Procedural Map Generator");
            GUILayout.Space(10);

            // --- Preset selector ---
            GUILayout.Label("<b>Preset</b>", new GUIStyle(GUI.skin.label) { richText = true });
            int newPreset = GUILayout.SelectionGrid(_selectedPresetIndex, PresetNames, 3);
            if (newPreset != _selectedPresetIndex)
            {
                _selectedPresetIndex = newPreset;
                _config = Presets[newPreset].CreateConfig(_config.Seed);
            }
            GUILayout.Label($"<i>{Presets[_selectedPresetIndex].Description}</i>",
                new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true });
            GUILayout.Space(10);

            // --- Seed ---
            GUILayout.BeginHorizontal();
            GUILayout.Label("Seed:", GUILayout.Width(60));
            _seedText = GUILayout.TextField(_seedText, GUILayout.Width(150));
            if (GUILayout.Button("Random", GUILayout.Width(80)))
                _seedText = UnityEngine.Random.Range(0, 999999).ToString();
            GUILayout.EndHorizontal();

            if (int.TryParse(_seedText, out int seed))
                _config.Seed = seed;
            GUILayout.Space(5);

            // --- World size ---
            GUILayout.Label("<b>World Size</b>", new GUIStyle(GUI.skin.label) { richText = true });
            _worldSizeIndex = GUILayout.SelectionGrid(_worldSizeIndex, WorldSizeNames, 4);
            _config.Width = WorldSizes[_worldSizeIndex];
            _config.Height = WorldSizes[_worldSizeIndex];
            GUILayout.Space(10);

            // --- Sliders ---
            GUILayout.Label("<b>Parameters</b>", new GUIStyle(GUI.skin.label) { richText = true });

            _config.OceanPercentage = LabeledSlider("Ocean %", _config.OceanPercentage, 0.1f, 0.9f);
            _config.SeaLevel = WorldBoxMods.Shared.MathUtils.Lerp(0.2f, 0.6f, _config.OceanPercentage);

            _config.ContinentCount = (int)LabeledSlider("Continents", _config.ContinentCount, 1, 15);
            _config.MountainDensity = LabeledSlider("Mountains", _config.MountainDensity, 0f, 1f);
            _config.RiverDensity = LabeledSlider("Rivers", _config.RiverDensity, 0f, 1f);
            _config.TemperatureBias = LabeledSlider("Temperature", _config.TemperatureBias, -0.5f, 0.5f);
            _config.MoistureBias = LabeledSlider("Moisture", _config.MoistureBias, -0.5f, 0.5f);
            GUILayout.Space(10);

            // --- Civilization placement ---
            _config.PlaceCivilizations = GUILayout.Toggle(_config.PlaceCivilizations, " Place Civilizations");
            if (_config.PlaceCivilizations)
                _config.CivilizationCount = (int)LabeledSlider("Kingdoms", _config.CivilizationCount, 1, 12);
            GUILayout.Space(15);

            // --- Preview button ---
            if (GUILayout.Button("Preview", GUILayout.Height(30)))
            {
                GeneratePreview();
            }

            // Preview display area
            if (_preview != null && _preview.PreviewTexture != null)
            {
                GUILayout.Space(5);
                float previewSize = windowWidth - 40;
                Rect previewRect = GUILayoutUtility.GetRect(previewSize, previewSize);
                GUI.DrawTexture(previewRect, _preview.PreviewTexture, ScaleMode.ScaleToFit);
            }

            GUILayout.Space(10);

            // --- Generate button ---
            GUI.enabled = !_generating;
            if (GUILayout.Button(_generating ? $"Generating... {_generationProgress:P0}" : "Generate World",
                GUILayout.Height(40)))
            {
                GenerateWorld();
            }
            GUI.enabled = true;

            // --- Close ---
            GUILayout.Space(5);
            if (GUILayout.Button("Close"))
                Hide();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private float LabeledSlider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}: {value:F2}", GUILayout.Width(140));
            float result = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndHorizontal();
            return result;
        }

        private void GeneratePreview()
        {
            if (_preview == null)
                _preview = new PreviewRenderer();

            var generator = new WorldGenerator(_config);
            var worldData = generator.Generate();
            _preview.RenderPreview(worldData, 200);
        }

        private void GenerateWorld()
        {
            _generating = true;
            _generationProgress = 0f;

            try
            {
                var generator = new WorldGenerator(_config);
                var worldData = generator.Generate();
                _generationProgress = 0.8f;

                // TODO: Apply worldData to WorldBox via TileMapper
                // This requires the actual WorldBox API (MapBox.instance, WorldTile, etc.)
                // ApplyToWorldBox(worldData);

                _generationProgress = 1f;
                Debug.Log($"[WorldForge] World generated: {_config.Width}x{_config.Height}, " +
                          $"seed={_config.Seed}, preset={Presets[_selectedPresetIndex].Name}");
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
    }
}
