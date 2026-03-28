using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using Newtonsoft.Json;
using WorldForge.Config;

namespace WorldForge.Presets
{
    /// <summary>
    /// Encodes/decodes a GeneratorConfig as a compact share code string.
    /// Users can copy/paste these codes to share exact world generation settings.
    /// Uses Base64URL encoding (URL-safe, no padding) for a ~19 char code.
    /// </summary>
    public static class ShareCodeEncoder
    {
        private const byte LegacyCodeVersion = 1;
        private const byte CanonicalCodeVersion = 2;

        private sealed class ShareEnvelope
        {
            public int Version { get; set; }
            public int PresetId { get; set; }
            public GeneratorConfig Settings { get; set; }
        }

        /// <summary>
        /// Encodes a GeneratorConfig into the canonical v2 share code format.
        /// Layout: base64url(gzip(json({version,presetId,settings}))).
        /// </summary>
        public static string Encode(GeneratorConfig config, int presetId = 0)
        {
            var envelope = new ShareEnvelope
            {
                Version = CanonicalCodeVersion,
                PresetId = presetId,
                Settings = config?.Clone() ?? new GeneratorConfig()
            };

            string json = JsonConvert.SerializeObject(envelope, Formatting.None);
            byte[] utf8 = Encoding.UTF8.GetBytes(json);
            byte[] zipped;

            using (var output = new MemoryStream())
            {
                using (var gzip = new GZipStream(output, System.IO.Compression.CompressionLevel.Optimal, leaveOpen: true))
                {
                    gzip.Write(utf8, 0, utf8.Length);
                }

                zipped = output.ToArray();
            }

            byte[] payload = new byte[zipped.Length + 1];
            payload[0] = CanonicalCodeVersion;
            Buffer.BlockCopy(zipped, 0, payload, 1, zipped.Length);
            return ToBase64Url(payload);
        }

        /// <summary>
        /// Decodes both canonical v2 share codes and older compact v1 codes.
        /// </summary>
        public static GeneratorConfig Decode(string code, out int presetId)
        {
            presetId = 0;
            if (string.IsNullOrEmpty(code)) return null;

            try
            {
                byte[] raw = FromBase64Url(code);
                if (TryDecodeLegacy(raw, out var legacyConfig, out presetId))
                    return legacyConfig;

                byte[] zipped = raw;
                if (raw.Length > 1 && raw[0] == CanonicalCodeVersion)
                {
                    zipped = new byte[raw.Length - 1];
                    Buffer.BlockCopy(raw, 1, zipped, 0, zipped.Length);
                }

                using (var input = new MemoryStream(zipped))
                using (var gzip = new GZipStream(input, CompressionMode.Decompress))
                using (var reader = new StreamReader(gzip, Encoding.UTF8))
                {
                    string json = reader.ReadToEnd();
                    var envelope = JsonConvert.DeserializeObject<ShareEnvelope>(json);
                    if (envelope?.Settings == null)
                        return null;

                    presetId = envelope.PresetId;
                    envelope.Settings.SeaLevel = WorldBoxMods.Shared.MathUtils.Lerp(0.2f, 0.6f, envelope.Settings.OceanPercentage);
                    return envelope.Settings;
                }
            }
            catch
            {
                return null;
            }
        }

        private static bool TryDecodeLegacy(byte[] bytes, out GeneratorConfig config, out int presetId)
        {
            config = null;
            presetId = 0;

            if (bytes == null || bytes.Length < 14 || bytes[0] != LegacyCodeVersion)
                return false;

            config = new GeneratorConfig
            {
                Seed = bytes[1] | (bytes[2] << 8) | (bytes[3] << 16) | (bytes[4] << 24),
                OceanPercentage = bytes[6] / 200f,
                ContinentCount = bytes[7],
                MountainDensity = bytes[8] / 200f,
                RiverDensity = bytes[9] / 200f,
                TemperatureBias = bytes[10] / 200f - 0.5f,
                MoistureBias = bytes[11] / 200f - 0.5f,
                PlaceCivilizations = bytes[12] != 0,
                CivilizationCount = bytes[13]
            };
            config.SeaLevel = WorldBoxMods.Shared.MathUtils.Lerp(0.2f, 0.6f, config.OceanPercentage);
            presetId = bytes[5];
            return true;
        }

        private static string ToBase64Url(byte[] bytes)
        {
            return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }

        private static byte[] FromBase64Url(string code)
        {
            string b64 = code.Replace('-', '+').Replace('_', '/');
            switch (b64.Length % 4)
            {
                case 2: b64 += "=="; break;
                case 3: b64 += "="; break;
            }

            return Convert.FromBase64String(b64);
        }
    }
}
