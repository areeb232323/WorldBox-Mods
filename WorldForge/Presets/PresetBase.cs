using WorldForge.Config;

namespace WorldForge.Presets
{
    /// <summary>
    /// Base class for world generation presets.
    /// Each preset configures a <see cref="GeneratorConfig"/> with
    /// tuned parameters for a specific world style.
    /// </summary>
    public abstract class PresetBase
    {
        public abstract string Name { get; }
        public abstract string Description { get; }

        /// <summary>
        /// Creates a GeneratorConfig pre-filled with this preset's values.
        /// The caller can further modify the config before generating.
        /// </summary>
        public abstract GeneratorConfig CreateConfig(int seed);
    }
}
