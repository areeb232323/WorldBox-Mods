using System.Collections.Generic;
using UnityEngine;

namespace OceanBox.UI
{
    /// <summary>
    /// Renders trade route lines on the world map as a toggleable overlay.
    /// Shows active routes as colored lines between coastal cities.
    /// </summary>
    public class TradeRouteOverlay : MonoBehaviour
    {
        private bool _visible;
        private Material _lineMaterial;
        private List<(int x1, int y1, int x2, int y2)> _routeLines = new List<(int, int, int, int)>();

        public bool Visible
        {
            get => _visible;
            set => _visible = value;
        }

        public void UpdateRoutes(List<(int x1, int y1, int x2, int y2)> lines)
        {
            _routeLines = lines ?? new List<(int, int, int, int)>();
        }

        private void Awake()
        {
            // Create a simple unlit line material
            var shader = Shader.Find("Hidden/Internal-Colored");
            if (shader != null)
            {
                _lineMaterial = new Material(shader);
                _lineMaterial.hideFlags = HideFlags.HideAndDontSave;
            }
        }

        private void OnRenderObject()
        {
            if (!_visible || _lineMaterial == null || _routeLines.Count == 0) return;

            _lineMaterial.SetPass(0);
            GL.PushMatrix();
            GL.Begin(GL.LINES);

            // Gold color for trade routes
            GL.Color(new Color(1f, 0.84f, 0f, 0.7f));

            foreach (var (x1, y1, x2, y2) in _routeLines)
            {
                // TODO: Convert tile coords to world space using MapBox camera
                GL.Vertex3(x1, y1, 0);
                GL.Vertex3(x2, y2, 0);
            }

            GL.End();
            GL.PopMatrix();
        }

        private void OnDestroy()
        {
            if (_lineMaterial != null)
                DestroyImmediate(_lineMaterial);
        }
    }
}
