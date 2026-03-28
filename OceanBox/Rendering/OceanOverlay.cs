using OceanBox.Core;
using OceanBox.Ecosystem;
using UnityEngine;

namespace OceanBox.Rendering
{
    /// <summary>
    /// GL-based heatmap overlay for NPZD ecosystem data.
    /// Renders colored quads over ocean cells to visualize ecosystem state.
    /// Modes: FishDensity, Nutrients, Oxygen, DeadZones, PlanktonBloom
    /// </summary>
    public class OceanOverlay : MonoBehaviour
    {
        public enum OverlayMode
        {
            None,
            FishDensity,
            Nutrients,
            Oxygen,
            DeadZones,
            PlanktonBloom,
            Stratification,
            DepthBands,
            PiracyRisk
        }

        private OceanGrid _grid;
        private Material _quadMaterial;
        private OverlayMode _mode = OverlayMode.None;
        private int _updateCounter;

        // Cached quad data
        private Color[] _cellColors;
        private int _gridW;
        private int _gridH;
        private int _cellSize;
        private GUIStyle _iconStyle;
        private GUIStyle _warningStyle;
        private GUIStyle _tooltipStyle;
        private GUIStyle _tooltipTitleStyle;

        public OverlayMode CurrentMode => _mode;
        public bool IsVisible => _mode != OverlayMode.None;

        public void SetGrid(OceanGrid grid)
        {
            _grid = grid;
        }

        public void SetMode(OverlayMode mode)
        {
            _mode = mode;
            Debug.Log($"[OceanBox] Ocean overlay: {mode}");
        }

        public void CycleMode()
        {
            int next = ((int)_mode + 1) % 9;
            SetMode((OverlayMode)next);
        }

        private void Awake()
        {
            var shader = Shader.Find("Hidden/Internal-Colored");
            if (shader != null)
            {
                _quadMaterial = new Material(shader);
                _quadMaterial.hideFlags = HideFlags.HideAndDontSave;
                _quadMaterial.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            }

            _iconStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };
            _warningStyle = new GUIStyle(_iconStyle)
            {
                fontSize = 12,
                normal = { textColor = new Color(1f, 0.85f, 0.2f, 0.95f) }
            };
            _tooltipStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 11,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true,
                padding = new RectOffset(10, 10, 8, 8),
                normal = { textColor = Color.white }
            };
            _tooltipTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.95f, 0.97f, 1f, 1f) }
            };
        }

        private void Update()
        {
            if (_mode == OverlayMode.None || _grid?.Cells == null)
                return;

            _updateCounter++;
            if (_updateCounter % 15 != 0)
                return;

            _gridW = _grid.Width;
            _gridH = _grid.Height;
            _cellSize = _grid.CellSize;

            if (_cellColors == null || _cellColors.Length != _gridW * _gridH)
                _cellColors = new Color[_gridW * _gridH];

            for (int cx = 0; cx < _gridW; cx++)
            {
                for (int cy = 0; cy < _gridH; cy++)
                {
                    var cell = _grid.Cells[cx, cy];
                    _cellColors[cx + cy * _gridW] = cell.IsOcean ? GetCellColor(cell) : Color.clear;
                }
            }
        }

        private void OnRenderObject()
        {
            if (_mode == OverlayMode.None || _quadMaterial == null || _cellColors == null)
                return;

            var cam = Camera.main;
            if (cam == null)
                return;

            _quadMaterial.SetPass(0);
            GL.PushMatrix();
            GL.LoadOrtho();
            GL.Begin(GL.QUADS);

            for (int cx = 0; cx < _gridW; cx++)
            {
                for (int cy = 0; cy < _gridH; cy++)
                {
                    var color = _cellColors[cx + cy * _gridW];
                    if (color.a < 0.01f)
                        continue;

                    float wx = cx * _cellSize + 0.5f;
                    float wy = cy * _cellSize + 0.5f;
                    float ws = _cellSize;

                    var bl = cam.WorldToViewportPoint(new Vector3(wx, wy, 0f));
                    var tr = cam.WorldToViewportPoint(new Vector3(wx + ws, wy + ws, 0f));
                    if (tr.x < 0 || bl.x > 1 || tr.y < 0 || bl.y > 1)
                        continue;

                    GL.Color(color);
                    GL.Vertex3(bl.x, bl.y, 0f);
                    GL.Vertex3(tr.x, bl.y, 0f);
                    GL.Vertex3(tr.x, tr.y, 0f);
                    GL.Vertex3(bl.x, tr.y, 0f);
                }
            }

            GL.End();
            GL.PopMatrix();
        }

        private void OnGUI()
        {
            if (_mode == OverlayMode.None || _grid?.Cells == null)
                return;

            var cam = Camera.main;
            if (cam == null)
                return;

            var manager = OceanManager.Instance;
            for (int cx = 0; cx < _gridW; cx++)
            {
                for (int cy = 0; cy < _gridH; cy++)
                {
                    var cell = _grid.Cells[cx, cy];
                    if (!cell.IsOcean)
                        continue;

                    float wx = cx * _cellSize + _cellSize * 0.5f;
                    float wy = cy * _cellSize + _cellSize * 0.5f;
                    Vector3 screenPoint = cam.WorldToScreenPoint(new Vector3(wx, wy, 0f));
                    if (screenPoint.z < 0f)
                        continue;

                    float guiX = screenPoint.x - 12f;
                    float guiY = Screen.height - screenPoint.y - 12f;
                    if (cell.IsDeadZone)
                        GUI.Label(new Rect(guiX - 6f, guiY, 36f, 24f), "DZ", _iconStyle);
                    else if (cell.Oxygen < 3.2f && cell.IsCoastal)
                        GUI.Label(new Rect(guiX - 8f, guiY, 42f, 24f), "LOW O2", _warningStyle);
                }
            }

            if (manager?.Ports != null)
            {
                foreach (var port in manager.Ports)
                {
                    if (manager.GetMaritimeHealthLabel(port) == "Good")
                        continue;

                    Vector3 screenPoint = cam.WorldToScreenPoint(new Vector3(port.TileX + 0.5f, port.TileY + 0.5f, 0f));
                    if (screenPoint.z < 0f)
                        continue;

                    float guiY = Screen.height - screenPoint.y - 28f;
                    GUI.Label(new Rect(screenPoint.x - 44f, guiY, 88f, 22f), manager.GetMaritimeHealthLabel(port), _warningStyle);
                }
            }

            if (manager != null && manager.TryGetHoveredCellInfo(out var hovered))
                DrawHoverTooltip(hovered);
        }

        private void DrawHoverTooltip(OceanManager.HoverCellInfo hovered)
        {
            Rect rect = new Rect(Input.mousePosition.x + 18f, Screen.height - Input.mousePosition.y + 18f, 232f, 112f);
            GUI.Box(rect, string.Empty, _tooltipStyle);
            GUILayout.BeginArea(new Rect(rect.x + 8f, rect.y + 8f, rect.width - 16f, rect.height - 16f));
            GUILayout.Label($"Ocean Cell {hovered.TileX}, {hovered.TileY}", _tooltipTitleStyle);
            GUILayout.Label($"{hovered.DepthClass} | O2 {hovered.Oxygen:F1} | Fish {hovered.FishBiomass:F1} | Predators {hovered.PredatorBiomass:F1}");
            GUILayout.Label($"Nutrients {hovered.Nutrients:F1} | Stratification {hovered.Stratification:F2}");
            GUILayout.Label($"Flags: dead zone {(hovered.IsDeadZone ? "yes" : "no")}, bloom {(hovered.HasBloom ? "yes" : "no")}");
            GUILayout.Label($"Hazards: storm {(hovered.HasStormInfluence ? "yes" : "no")}, tsunami {(hovered.HasTsunamiInfluence ? "yes" : "no")}, whirlpool {(hovered.HasWhirlpoolInfluence ? "yes" : "no")}");
            GUILayout.EndArea();
        }

        private Color GetCellColor(OceanGrid.Cell cell)
        {
            switch (_mode)
            {
                case OverlayMode.FishDensity:
                    float fishNorm = Mathf.Clamp01(cell.FishBiomass / 5f);
                    return Color.Lerp(new Color(0f, 0f, 0.5f, 0.3f), new Color(0f, 0.8f, 0.2f, 0.4f), fishNorm);

                case OverlayMode.Nutrients:
                    float nutNorm = Mathf.Clamp01(cell.Nutrients / 5f);
                    return Color.Lerp(new Color(0f, 0f, 0.4f, 0.25f), new Color(0f, 0.9f, 0.1f, 0.4f), nutNorm);

                case OverlayMode.Oxygen:
                    float o2Norm = Mathf.Clamp01(cell.Oxygen / 8f);
                    if (o2Norm > 0.5f)
                        return Color.Lerp(new Color(1f, 1f, 0f, 0.3f), new Color(0f, 0.8f, 0f, 0.3f), (o2Norm - 0.5f) * 2f);

                    return Color.Lerp(new Color(0.9f, 0f, 0f, 0.45f), new Color(1f, 1f, 0f, 0.3f), o2Norm * 2f);

                case OverlayMode.DeadZones:
                    if (cell.IsDeadZone)
                        return new Color(0.6f, 0f, 0f, 0.5f);

                    return new Color(0f, 0.3f, 0.6f, 0.15f);

                case OverlayMode.PlanktonBloom:
                    float phytoNorm = Mathf.Clamp01(cell.Phytoplankton / 8f);
                    if (cell.HasBloom)
                        return new Color(0.2f, 1f, 0.2f, 0.5f);

                    return Color.Lerp(new Color(0f, 0f, 0.3f, 0.2f), new Color(0f, 0.7f, 0f, 0.35f), phytoNorm);

                case OverlayMode.Stratification:
                    float stratificationNorm = Mathf.Clamp01(cell.Stratification);
                    return Color.Lerp(new Color(0.1f, 0.7f, 0.85f, 0.2f), new Color(1f, 0.45f, 0.1f, 0.45f), stratificationNorm);

                case OverlayMode.DepthBands:
                    switch (cell.DepthClass)
                    {
                        case OceanGrid.DepthBand.Shelf:
                            return new Color(0.18f, 0.72f, 0.84f, 0.26f);
                        case OceanGrid.DepthBand.Pelagic:
                            return new Color(0.08f, 0.34f, 0.82f, 0.3f);
                        case OceanGrid.DepthBand.Abyssal:
                            return new Color(0.03f, 0.08f, 0.35f, 0.42f);
                    }
                    return Color.clear;

                case OverlayMode.PiracyRisk:
                    var pirateSystem = OceanManager.Instance?.Pirates;
                    if (pirateSystem == null) return new Color(0f, 0.5f, 0f, 0.15f);
                    int tileX = (int)cell.CenterWorldX(_cellSize);
                    int tileY = (int)cell.CenterWorldY(_cellSize);
                    float risk = pirateSystem.GetPiracyPressureAt(tileX, tileY, 20f);
                    // Green = safe, Yellow = moderate, Red = dangerous
                    if (risk < 0.3f)
                        return Color.Lerp(new Color(0f, 0.7f, 0f, 0.2f), new Color(1f, 1f, 0f, 0.3f), risk / 0.3f);
                    return Color.Lerp(new Color(1f, 1f, 0f, 0.3f), new Color(0.9f, 0f, 0f, 0.5f), Mathf.Clamp01((risk - 0.3f) / 0.7f));

                default:
                    return Color.clear;
            }
        }

        private void OnDestroy()
        {
            if (_quadMaterial != null)
                DestroyImmediate(_quadMaterial);
        }
    }
}
