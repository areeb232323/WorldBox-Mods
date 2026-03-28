using System;
using System.Collections.Generic;
using UnityEngine;
using WorldForge.History;

namespace WorldForge.UI
{
    /// <summary>
    /// Timeline viewer for generated world history and artifacts.
    /// </summary>
    public class LegendsWindow : MonoBehaviour
    {
        private bool _visible;
        private Vector2 _civScroll;
        private Vector2 _eventScroll;
        private string _selectedKind = "All";
        private string _searchText = string.Empty;
        private int _selectedCivId = -1;
        private int _selectedEventId = -1;

        public void Show()
        {
            _visible = true;
        }

        public void Toggle()
        {
            _visible = !_visible;
        }

        public void ShowSite(int siteId)
        {
            _visible = true;
            _selectedCivId = -1;
            _selectedEventId = FindPreferredEventIdForSite(siteId);
        }

        private void OnGUI()
        {
            if (!_visible) return;

            float width = Mathf.Min(1080f, Screen.width - 60f);
            float height = Mathf.Min(640f, Screen.height - 60f);
            float x = (Screen.width - width) * 0.5f;
            float y = (Screen.height - height) * 0.5f;

            GUI.Box(new Rect(x, y, width, height), "");
            GUILayout.BeginArea(new Rect(x + 12f, y + 12f, width - 24f, height - 24f));

            var timeline = WorldHistoryRuntime.CurrentTimeline;
            GUILayout.BeginHorizontal();
            GUILayout.Label("<b><size=20>Legends</size></b>", new GUIStyle(GUI.skin.label) { richText = true });
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close", GUILayout.Width(90f)))
                _visible = false;
            GUILayout.EndHorizontal();

            if (timeline == null)
            {
                GUILayout.Label("No world history is available for the current world yet.");
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label($"Years simulated: {timeline.CurrentYear} | Civilizations: {timeline.Civilizations.Count} | Sites: {timeline.Sites.Count} | Artifacts: {timeline.Artifacts.Count}");
            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Search", GUILayout.Width(48f));
            _searchText = GUILayout.TextField(_searchText, GUILayout.Width(240f));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            DrawCivilizationColumn(timeline);
            DrawEventColumn(timeline);
            DrawDetailColumn(timeline);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawCivilizationColumn(HistoryTimeline timeline)
        {
            GUILayout.BeginVertical(GUILayout.Width(220f));
            GUILayout.Label("Civilizations");
            _civScroll = GUILayout.BeginScrollView(_civScroll, GUILayout.Width(220f), GUILayout.Height(520f));
            DrawFilterButton("All Civs", -1, ref _selectedCivId);
            foreach (var civ in timeline.Civilizations)
            {
                if (!MatchesSearch(civ.Name))
                    continue;
                DrawFilterButton(civ.Name, civ.CivId, ref _selectedCivId);
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawEventColumn(HistoryTimeline timeline)
        {
            GUILayout.BeginVertical(GUILayout.Width(420f));
            GUILayout.Label("Timeline");
            GUILayout.BeginHorizontal();
            foreach (string kind in new[] { "All", "Founding", "Trade", "War", "Tsunami", "Collapse" })
            {
                if (GUILayout.Button(kind, GUILayout.Height(26f)))
                    _selectedKind = kind;
            }
            GUILayout.EndHorizontal();

            _eventScroll = GUILayout.BeginScrollView(_eventScroll, GUILayout.Width(420f), GUILayout.Height(520f));
            foreach (var historyEvent in GetFilteredEvents(timeline))
            {
                if (GUILayout.Button($"{historyEvent.Year}: {historyEvent.Summary}", GUILayout.Height(44f)))
                    _selectedEventId = historyEvent.EventId;
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawDetailColumn(HistoryTimeline timeline)
        {
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            GUILayout.Label("Details");
            var selected = timeline.Events.Find(e => e.EventId == _selectedEventId) ?? (timeline.Events.Count > 0 ? timeline.Events[0] : null);
            if (selected == null)
            {
                GUILayout.Label("No events recorded.");
                GUILayout.EndVertical();
                return;
            }

            _selectedEventId = selected.EventId;
            GUILayout.Label($"{selected.Kind} - Year {selected.Year}");
            GUILayout.Label(selected.Summary, new GUIStyle(GUI.skin.label) { wordWrap = true });
            if (selected.Tags != HistoryEventTags.None)
                GUILayout.Label($"Tags: {selected.Tags}");

            var site = timeline.Sites.Find(s => s.SiteId == selected.SiteId);
            if (site != null)
            {
                GUILayout.Space(8f);
                GUILayout.Label($"Site: {site.Name} ({site.Type}) at {site.WorldX}, {site.WorldY}");
                if (GUILayout.Button("Jump To Site", GUILayout.Height(30f)))
                {
                    MapBox.instance?.locatePosition(new Vector3(site.WorldX, site.WorldY, 0f));
                }
            }

            GUILayout.Space(8f);
            GUILayout.Label("Artifacts");
            foreach (var artifact in timeline.Artifacts)
            {
                if (site != null && artifact.SiteId != site.SiteId)
                    continue;
                GUILayout.Label($"{artifact.Name}: {artifact.Description}", new GUIStyle(GUI.skin.label) { wordWrap = true });
            }

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Export Lore", GUILayout.Height(32f)))
                GUIUtility.systemCopyBuffer = BuildLoreSummary(timeline);

            GUILayout.EndVertical();
        }

        private void DrawFilterButton(string label, int value, ref int selectedValue)
        {
            if (GUILayout.Button(label, GUILayout.Height(30f)))
                selectedValue = value;
        }

        private IEnumerable<HistoryEvent> GetFilteredEvents(HistoryTimeline timeline)
        {
            for (int i = timeline.Events.Count - 1; i >= 0; i--)
            {
                var historyEvent = timeline.Events[i];
                if (_selectedCivId >= 0 && historyEvent.PrimaryCivId != _selectedCivId && historyEvent.SecondaryCivId != _selectedCivId)
                    continue;
                if (_selectedKind != "All" && !string.Equals(historyEvent.Kind.ToString(), _selectedKind, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!MatchesSearch(historyEvent.Summary))
                    continue;
                yield return historyEvent;
            }
        }

        private bool MatchesSearch(string value)
        {
            if (string.IsNullOrWhiteSpace(_searchText))
                return true;

            return !string.IsNullOrWhiteSpace(value) &&
                   value.IndexOf(_searchText, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string BuildLoreSummary(HistoryTimeline timeline)
        {
            var lines = new List<string>
            {
                $"World history summary ({timeline.CurrentYear} years)"
            };
            foreach (var historyEvent in timeline.Events)
            {
                if (historyEvent.Salience < 50)
                    continue;
                lines.Add($"{historyEvent.Year}: {historyEvent.Summary}");
            }

            return string.Join(Environment.NewLine, lines);
        }

        private static int FindPreferredEventIdForSite(int siteId)
        {
            var timeline = WorldHistoryRuntime.CurrentTimeline;
            if (timeline == null)
                return -1;

            HistoryEvent best = null;
            foreach (var historyEvent in timeline.Events)
            {
                if (historyEvent.SiteId != siteId)
                    continue;
                if (best == null || historyEvent.Salience > best.Salience || historyEvent.Year > best.Year)
                    best = historyEvent;
            }

            return best?.EventId ?? -1;
        }
    }
}
