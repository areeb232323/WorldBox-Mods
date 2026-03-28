using UnityEngine;
using WorldForge.History;

namespace WorldForge.UI
{
    /// <summary>
    /// Fallback in-world marker renderer for ruin sites and artifact locations.
    /// Uses clickable GUI markers when direct building/decal placement is unavailable.
    /// </summary>
    public class HistorySiteRenderer : MonoBehaviour
    {
        private GUIStyle _ruinStyle;
        private GUIStyle _artifactStyle;

        private void Awake()
        {
            _ruinStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(1f, 0.72f, 0.22f, 0.96f) }
            };
            _artifactStyle = new GUIStyle(_ruinStyle)
            {
                normal = { textColor = new Color(0.62f, 0.95f, 1f, 0.96f) }
            };
        }

        private void OnGUI()
        {
            var timeline = WorldHistoryRuntime.CurrentTimeline;
            if (timeline == null)
                return;

            var cam = Camera.main;
            if (cam == null)
                return;

            var legends = FindObjectOfType<LegendsWindow>();

            foreach (var site in timeline.Sites)
            {
                bool showSite = site.Type == SiteType.RuinCity || site.Type == SiteType.RuinPort || site.Type == SiteType.ShipwreckField;
                if (!showSite)
                    continue;

                string label = site.Type == SiteType.ShipwreckField ? "Wreck" : "Ruin";
                if (DrawMarker(cam, site.WorldX, site.WorldY, label, _ruinStyle) && legends != null)
                    legends.ShowSite(site.SiteId);
            }

            foreach (var artifact in timeline.Artifacts)
            {
                var site = timeline.Sites.Find(s => s.SiteId == artifact.SiteId);
                if (site == null)
                    continue;

                if (DrawMarker(cam, site.WorldX, site.WorldY + 1, "Relic", _artifactStyle) && legends != null)
                    legends.ShowSite(site.SiteId);
            }
        }

        private static bool DrawMarker(Camera cam, int worldX, int worldY, string label, GUIStyle style)
        {
            Vector3 screen = cam.WorldToScreenPoint(new Vector3(worldX + 0.5f, worldY + 0.5f, 0f));
            if (screen.z < 0f)
                return false;

            Rect rect = new Rect(screen.x - 38f, Screen.height - screen.y - 18f, 76f, 22f);
            return GUI.Button(rect, label, style);
        }
    }
}
