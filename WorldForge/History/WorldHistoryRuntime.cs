using System;
using HarmonyLib;
using UnityEngine;
using WorldBoxMods.Shared.Logging;
using WorldBoxMods.Shared.Persistence;
using WorldBoxMods.Shared.Simulation;
using WorldForge.Config;

namespace WorldForge.History
{
    [Serializable]
    public class WorldForgeHistoryState
    {
        public int Version = 1;
        public GeneratorConfig Config;
        public HistoryTimeline Timeline;
    }

    /// <summary>
    /// Keeps generated history alive across world lifecycle events and optional continuation ticks.
    /// </summary>
    public static class WorldHistoryRuntime
    {
        private static readonly ModLogger Log = new ModLogger("WorldForge");
        private static readonly TickScheduler Scheduler = new TickScheduler("WorldForge", logger: new ModLogger("WorldForge"));

        private static string _pendingRestorePath;
        private static WorldForgeHistoryState _pendingGeneratedState;
        private static bool _initialized;

        public static HistoryTimeline CurrentTimeline { get; private set; }
        public static GeneratorConfig CurrentConfig { get; private set; }

        public static void Initialize()
        {
            if (_initialized)
                return;

            Scheduler.Register("HistoryContinue", 60f, _ => AdvanceHistory());
            _initialized = true;
        }

        public static void SetGeneratedHistory(GeneratorConfig config, HistoryTimeline timeline)
        {
            _pendingGeneratedState = new WorldForgeHistoryState
            {
                Config = config?.Clone(),
                Timeline = timeline
            };
        }

        public static void MarkPendingRestore(string saveFolder)
        {
            _pendingRestorePath = saveFolder;
        }

        public static void OnWorldReady()
        {
            Initialize();

            if (_pendingGeneratedState != null)
            {
                CurrentConfig = _pendingGeneratedState.Config?.Clone();
                CurrentTimeline = _pendingGeneratedState.Timeline;
                _pendingGeneratedState = null;
                return;
            }

            if (string.IsNullOrWhiteSpace(_pendingRestorePath))
                return;

            try
            {
                var result = SidecarStore.Load<WorldForgeHistoryState>("worldforge", "history", _pendingRestorePath);
                if (result?.Payload?.Timeline != null)
                {
                    CurrentTimeline = result.Payload.Timeline;
                    CurrentConfig = result.Payload.Config ?? new GeneratorConfig();
                }
            }
            catch (Exception ex)
            {
                Log.Warn($"Could not restore WorldForge history: {ex.Message}");
            }
            finally
            {
                _pendingRestorePath = null;
            }
        }

        public static void Save(string saveFolder = null)
        {
            if (CurrentTimeline == null)
                return;

            SidecarStore.Save("worldforge", "history", new WorldForgeHistoryState
            {
                Config = CurrentConfig?.Clone(),
                Timeline = CurrentTimeline
            }, 1, saveFolder);
        }

        public static void Update(float deltaTime)
        {
            if (CurrentTimeline == null || CurrentConfig == null || !CurrentConfig.HistoryContinues)
                return;

            Scheduler.Advance(deltaTime);
        }

        private static void AdvanceHistory()
        {
            if (CurrentTimeline == null || CurrentConfig == null || !CurrentConfig.HistoryContinues)
                return;

            HistoryGenerator.ContinueHistory(CurrentTimeline, CurrentConfig, 1);
        }
    }

    [HarmonyPatch(typeof(SaveManager))]
    public static class WorldHistoryPersistencePatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(SaveManager), nameof(SaveManager.saveWorldToDirectory), new[] { typeof(string), typeof(bool), typeof(bool) })]
        public static void OnSaveWorld_Postfix(string pFolder)
        {
            WorldHistoryRuntime.Save(pFolder);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SaveManager), "loadWorld", new[] { typeof(string), typeof(bool) })]
        public static void OnLoadWorld_Prefix(string pPath)
        {
            WorldHistoryRuntime.MarkPendingRestore(pPath);
        }
    }
}
