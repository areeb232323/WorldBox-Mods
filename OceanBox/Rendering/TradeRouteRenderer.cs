using System.Collections.Generic;
using OceanBox.Core;
using OceanBox.Systems;
using UnityEngine;
using System;

namespace OceanBox.Rendering
{
    /// <summary>
    /// Renders trade route lines on the world map using GL drawing.
    /// Attached to a persistent GameObject by OceanManager.
    /// </summary>
    public class TradeRouteRenderer : MonoBehaviour
    {
        private TradeSystem _tradeSystem;
        private Material _lineMaterial;
        private bool _visible = true;
        private int _updateCounter;
        private TradeSystem.TradeRoute _selectedRoute;
        private GUIStyle _inspectorStyle;
        private GUIStyle _inspectorTitleStyle;
        private GUIStyle _portNodeStyle;

        private List<(TradeSystem.TradeRoute route, Vector3 from, Vector3 to)> _worldLines = new List<(TradeSystem.TradeRoute, Vector3, Vector3)>();

        public bool IsVisible => _visible;

        public void SetTradeSystem(TradeSystem trade)
        {
            _tradeSystem = trade;
        }

        public void ToggleVisibility()
        {
            _visible = !_visible;
            Debug.Log($"[OceanBox] Trade route overlay: {(_visible ? "ON" : "OFF")}");
        }

        private void Awake()
        {
            var shader = Shader.Find("Hidden/Internal-Colored");
            if (shader != null)
            {
                _lineMaterial = new Material(shader);
                _lineMaterial.hideFlags = HideFlags.HideAndDontSave;
                _lineMaterial.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
            }

            _inspectorStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 12,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true,
                normal = { textColor = Color.white }
            };
            _inspectorTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.92f, 0.5f, 1f) }
            };
            _portNodeStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.93f, 0.97f, 1f, 1f) }
            };
        }

        private void Update()
        {
            if (!_visible || _tradeSystem == null) return;

            // Refresh route positions every 30 frames
            _updateCounter++;
            if (_updateCounter % 30 != 0) return;

            _worldLines.Clear();
            foreach (var route in _tradeSystem.Routes)
            {
                if (!route.Active)
                    continue;

                var from = TileToWorldPos(route.OriginX, route.OriginY);
                var to = TileToWorldPos(route.DestinationX, route.DestinationY);
                _worldLines.Add((route, from, to));
            }

            if (Input.GetMouseButtonDown(0))
                _selectedRoute = FindRouteUnderCursor(Camera.main);
        }

        private void OnRenderObject()
        {
            if (!_visible || _lineMaterial == null || _worldLines.Count == 0) return;

            _lineMaterial.SetPass(0);
            GL.PushMatrix();
            GL.LoadOrtho();
            GL.Begin(GL.LINES);

            var cam = Camera.main;
            if (cam == null)
            {
                GL.End();
                GL.PopMatrix();
                return;
            }

            foreach (var (route, from, to) in _worldLines)
            {
                // Convert world positions to viewport (0-1) for LoadOrtho
                var vFrom = cam.WorldToViewportPoint(from);
                var vTo = cam.WorldToViewportPoint(to);

                // Skip if both endpoints off-screen
                if ((vFrom.x < -0.1f || vFrom.x > 1.1f) && (vTo.x < -0.1f || vTo.x > 1.1f)) continue;
                if ((vFrom.y < -0.1f || vFrom.y > 1.1f) && (vTo.y < -0.1f || vTo.y > 1.1f)) continue;

                Color routeColor = Color.Lerp(new Color(0.1f, 0.9f, 0.2f, 0.78f), new Color(0.95f, 0.15f, 0.08f, 0.9f), Mathf.Clamp01(route.PiracyRisk));
                GL.Color(routeColor);
                GL.Vertex3(vFrom.x, vFrom.y, 0);
                GL.Vertex3(vTo.x, vTo.y, 0);

                float extraThickness = Mathf.Clamp(route.ShipsAssigned + route.RouteValue / 35f, 0f, 3f);
                for (int i = 0; i < (int)extraThickness; i++)
                {
                    float offset = 0.0012f * (i + 1);
                    GL.Color(new Color(routeColor.r, routeColor.g * 0.9f, routeColor.b * 0.9f, 0.45f));
                    GL.Vertex3(vFrom.x + offset, vFrom.y + offset, 0);
                    GL.Vertex3(vTo.x + offset, vTo.y + offset, 0);
                }
            }

            GL.End();
            GL.PopMatrix();
        }

        private void OnGUI()
        {
            if (!_visible)
                return;

            DrawPortNodes(Camera.main);

            if (_selectedRoute == null)
                return;

            Rect rect = new Rect(Screen.width - 320f, 100f, 300f, 198f);
            GUI.Box(rect, string.Empty, _inspectorStyle);
            GUILayout.BeginArea(new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, rect.height - 16f));
            GUILayout.Label("Route Inspector", _inspectorTitleStyle);
            string endpoints = $"{DisplayEndpoint(_selectedRoute.OriginCityName, _selectedRoute.OriginX, _selectedRoute.OriginY)} -> {DisplayEndpoint(_selectedRoute.DestinationCityName, _selectedRoute.DestinationX, _selectedRoute.DestinationY)}";
            GUILayout.Label(endpoints);
            GUILayout.Label($"Throughput: {_selectedRoute.RouteValue:F1}");
            GUILayout.Label($"Estimated profit: {_selectedRoute.EstimatedProfit:F1}");
            GUILayout.Label($"Cargo demand: {_selectedRoute.CargoDemand:F1}");
            GUILayout.Label($"Ships assigned: {_selectedRoute.ShipsAssigned}");
            GUILayout.Label($"Hazards: piracy {_selectedRoute.PiracyRisk:P0}, storms {_selectedRoute.StormExposure:P0}, blockade {_selectedRoute.BlockadePressure:P0}");
            GUILayout.Label($"Recent disruption: {_selectedRoute.RecentDisruption:P0}");
            GUILayout.Label($"ETA: {EstimateEta(_selectedRoute):F1}s");
            GUILayout.EndArea();
        }

        private void DrawPortNodes(Camera cam)
        {
            if (cam == null)
                return;

            var manager = OceanManager.Instance;
            if (manager?.Ports == null)
                return;

            foreach (var port in manager.Ports)
            {
                Vector3 screenPoint = cam.WorldToScreenPoint(new Vector3(port.TileX + 0.5f, port.TileY + 0.5f, 0f));
                if (screenPoint.z < 0f)
                    continue;

                float size = Mathf.Clamp(22f + port.Throughput * 0.05f, 22f, 42f);
                Rect rect = new Rect(screenPoint.x - size * 0.5f, Screen.height - screenPoint.y - size * 0.5f, size, size);
                GUI.Box(rect, port.Tier.ToString(), _portNodeStyle);
            }
        }

        private TradeSystem.TradeRoute FindRouteUnderCursor(Camera cam)
        {
            if (cam == null)
                return null;

            Vector2 mouse = Input.mousePosition;
            float bestDistance = 18f;
            TradeSystem.TradeRoute best = null;

            foreach (var (route, from, to) in _worldLines)
            {
                Vector3 screenFrom = cam.WorldToScreenPoint(from);
                Vector3 screenTo = cam.WorldToScreenPoint(to);
                if (screenFrom.z < 0f || screenTo.z < 0f)
                    continue;

                float distance = DistanceToSegment(mouse, screenFrom, screenTo);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = route;
                }
            }

            return best;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float denom = ab.sqrMagnitude;
            if (denom <= Mathf.Epsilon)
                return Vector2.Distance(point, a);

            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / denom);
            Vector2 projection = a + ab * t;
            return Vector2.Distance(point, projection);
        }

        private static string DisplayEndpoint(string cityName, int x, int y)
        {
            return string.IsNullOrWhiteSpace(cityName) ? $"{x},{y}" : cityName;
        }

        private static float EstimateEta(TradeSystem.TradeRoute route)
        {
            float distance = WorldBoxMods.Shared.MathUtils.Distance(route.OriginX, route.OriginY, route.DestinationX, route.DestinationY);
            return Mathf.Max(1f, distance / 8f);
        }

        /// <summary>
        /// Converts tile coordinates to Unity world position.
        /// WorldBox tiles map 1:1 to world units with a small offset.
        /// </summary>
        private Vector3 TileToWorldPos(int tileX, int tileY)
        {
            // WorldBox tiles are positioned at their coordinate values
            // Each tile is 1 world unit, origin at bottom-left
            return new Vector3(tileX + 0.5f, tileY + 0.5f, 0f);
        }

        private void OnDestroy()
        {
            if (_lineMaterial != null)
                DestroyImmediate(_lineMaterial);
        }
    }
}
