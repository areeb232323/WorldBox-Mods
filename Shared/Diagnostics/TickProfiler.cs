using System.Collections.Generic;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace WorldBoxMods.Shared.Diagnostics
{
    /// <summary>
    /// Measures milliseconds per system per tick.
    /// Logs averages every N ticks for performance tuning.
    /// </summary>
    public class TickProfiler
    {
        private readonly string _modName;
        private readonly int _logInterval;
        private readonly Dictionary<string, long> _totalMs = new Dictionary<string, long>();
        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
        private readonly Stopwatch _sw = new Stopwatch();
        private int _tickCount;

        public TickProfiler(string modName, int logInterval = 1000)
        {
            _modName = modName;
            _logInterval = logInterval;
        }

        public void BeginMeasure()
        {
            _sw.Restart();
        }

        public void EndMeasure(string systemName)
        {
            _sw.Stop();
            long ms = _sw.ElapsedMilliseconds;

            if (!_totalMs.ContainsKey(systemName))
            {
                _totalMs[systemName] = 0;
                _counts[systemName] = 0;
            }
            _totalMs[systemName] += ms;
            _counts[systemName]++;
        }

        public void Tick()
        {
            _tickCount++;
            if (_tickCount % _logInterval == 0)
            {
                var sb = new System.Text.StringBuilder();
                sb.Append($"[{_modName}] Perf ({_logInterval} ticks):");
                foreach (var kvp in _totalMs)
                {
                    int count = _counts[kvp.Key];
                    float avg = count > 0 ? (float)kvp.Value / count : 0;
                    sb.Append($" {kvp.Key}={avg:F2}ms");
                }
                Debug.Log(sb.ToString());

                _totalMs.Clear();
                _counts.Clear();
            }
        }
    }
}
