using System.Collections.Generic;
using WorldForge.Presets;

namespace WorldForge.UI
{
    /// <summary>
    /// Manages the collection of available presets and provides lookup/iteration.
    /// Used by GeneratorWindow for the preset selection grid.
    /// </summary>
    public static class PresetSelector
    {
        private static readonly List<PresetBase> _presets = new List<PresetBase>();
        private static bool _initialized;

        /// <summary>
        /// Registers all built-in presets. Called once during mod initialization.
        /// </summary>
        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            Register(new EarthLikePreset());
            Register(new ArchipelagoPreset());
            Register(new PangaeaPreset());
            Register(new RingWorldPreset());
            Register(new FjordsPreset());
            Register(new DesertPlanetPreset());
        }

        /// <summary>
        /// Registers a new preset. Can be called by other mods to add custom presets.
        /// </summary>
        public static void Register(PresetBase preset)
        {
            _presets.Add(preset);
        }

        public static IReadOnlyList<PresetBase> All => _presets;

        public static PresetBase Get(int index)
        {
            if (index < 0 || index >= _presets.Count) return _presets[0];
            return _presets[index];
        }

        public static PresetBase GetByName(string name)
        {
            foreach (var preset in _presets)
                if (preset.Name == name)
                    return preset;
            return _presets[0];
        }

        public static string[] GetNames()
        {
            var names = new string[_presets.Count];
            for (int i = 0; i < _presets.Count; i++)
                names[i] = _presets[i].Name;
            return names;
        }
    }
}
