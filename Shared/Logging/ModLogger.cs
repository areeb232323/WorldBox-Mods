using UnityEngine;

namespace WorldBoxMods.Shared.Logging
{
    /// <summary>
    /// Structured logger with per-mod prefix and configurable verbosity.
    /// Levels: Debug (0) < Info (1) < Warn (2) < Error (3)
    /// </summary>
    public class ModLogger
    {
        public enum LogLevel
        {
            Debug = 0,
            Info = 1,
            Warn = 2,
            Error = 3
        }

        private readonly string _prefix;
        public LogLevel MinLevel { get; set; }

        public ModLogger(string modName, LogLevel minLevel = LogLevel.Info)
        {
            _prefix = $"[{modName}]";
            MinLevel = minLevel;
        }

        public void Debug(string message)
        {
            if (MinLevel <= LogLevel.Debug)
                UnityEngine.Debug.Log($"{_prefix} [DBG] {message}");
        }

        public void Info(string message)
        {
            if (MinLevel <= LogLevel.Info)
                UnityEngine.Debug.Log($"{_prefix} {message}");
        }

        public void Warn(string message)
        {
            if (MinLevel <= LogLevel.Warn)
                UnityEngine.Debug.LogWarning($"{_prefix} {message}");
        }

        public void Error(string message)
        {
            if (MinLevel <= LogLevel.Error)
                UnityEngine.Debug.LogError($"{_prefix} {message}");
        }

        public void Error(string message, System.Exception ex)
        {
            if (MinLevel <= LogLevel.Error)
                UnityEngine.Debug.LogError($"{_prefix} {message}: {ex}");
        }
    }
}
