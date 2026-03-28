using System;
using System.Collections.Generic;
using WorldBoxMods.Shared.Diagnostics;
using WorldBoxMods.Shared.Logging;

namespace WorldBoxMods.Shared.Simulation
{
    /// <summary>
    /// Lightweight fixed-step scheduler for simulation subsystems.
    /// Jobs run on their own cadence with optional phase offsets and shared profiling.
    /// </summary>
    public class TickScheduler
    {
        public sealed class ScheduledJob
        {
            internal ScheduledJob(string key, float intervalSeconds, float phaseSeconds, Action<float> callback)
            {
                Key = key;
                IntervalSeconds = Math.Max(0.001f, intervalSeconds);
                PhaseSeconds = Math.Max(0f, Math.Min(phaseSeconds, IntervalSeconds));
                Callback = callback;
                ElapsedSeconds = 0f;
                FirstRun = true;
            }

            public string Key { get; }
            public float IntervalSeconds { get; internal set; }
            public float PhaseSeconds { get; internal set; }
            public bool Enabled { get; set; } = true;

            internal Action<float> Callback { get; set; }
            internal float ElapsedSeconds { get; set; }
            internal bool FirstRun { get; set; }
        }

        private readonly Dictionary<string, ScheduledJob> _jobs = new Dictionary<string, ScheduledJob>();
        private readonly List<ScheduledJob> _snapshot = new List<ScheduledJob>();
        private readonly TickProfiler _profiler;
        private readonly ModLogger _log;
        private readonly int _maxCatchUpRuns;

        public TickScheduler(string ownerName, TickProfiler profiler = null, ModLogger logger = null, int maxCatchUpRuns = 4)
        {
            _profiler = profiler;
            _log = logger ?? new ModLogger(ownerName);
            _maxCatchUpRuns = Math.Max(1, maxCatchUpRuns);
        }

        public IReadOnlyCollection<ScheduledJob> Jobs => _jobs.Values;

        public void Register(string key, float intervalSeconds, Action<float> callback, float phaseSeconds = 0f)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("Job key must not be empty.", nameof(key));
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));

            _jobs[key] = new ScheduledJob(key, intervalSeconds, phaseSeconds, callback);
        }

        public bool Unregister(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return false;

            return _jobs.Remove(key);
        }

        public bool Contains(string key)
        {
            return !string.IsNullOrWhiteSpace(key) && _jobs.ContainsKey(key);
        }

        public void Clear()
        {
            _jobs.Clear();
            _snapshot.Clear();
        }

        public void Reset()
        {
            foreach (var job in _jobs.Values)
            {
                job.ElapsedSeconds = 0f;
                job.FirstRun = true;
            }
        }

        public void Advance(float deltaTime)
        {
            if (_jobs.Count == 0)
                return;

            if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime))
                deltaTime = 1f / 60f;

            _snapshot.Clear();
            foreach (var job in _jobs.Values)
                _snapshot.Add(job);

            foreach (var job in _snapshot)
            {
                if (!job.Enabled || job.Callback == null)
                    continue;

                job.ElapsedSeconds += deltaTime;
                float threshold = job.FirstRun ? job.PhaseSeconds : job.IntervalSeconds;
                int runs = 0;

                while (job.ElapsedSeconds >= threshold && runs < _maxCatchUpRuns)
                {
                    job.ElapsedSeconds -= threshold;
                    float step = job.IntervalSeconds;

                    try
                    {
                        _profiler?.BeginMeasure();
                        job.Callback(step);
                        _profiler?.EndMeasure(job.Key);
                    }
                    catch (Exception ex)
                    {
                        _log.Error($"TickScheduler job '{job.Key}' failed", ex);
                    }

                    job.FirstRun = false;
                    threshold = job.IntervalSeconds;
                    runs++;
                }

                if (runs == _maxCatchUpRuns && job.ElapsedSeconds >= job.IntervalSeconds)
                    job.ElapsedSeconds = 0f;
            }
        }
    }
}
