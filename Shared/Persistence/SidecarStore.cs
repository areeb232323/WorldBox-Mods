using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Newtonsoft.Json;
using UnityEngine;

namespace WorldBoxMods.Shared.Persistence
{
    public sealed class WorldIdentity
    {
        public string SaveFolder;
        public string StorageDirectory;
        public string StableKey;
        public int Seed;
        public int Width;
        public int Height;
    }

    public sealed class SidecarLoadResult<T> where T : class
    {
        public T Payload;
        public int SchemaVersion;
        public bool UsedLegacyPath;
        public string SourcePath;
    }

    internal sealed class SidecarEnvelope<T>
    {
        public int SchemaVersion;
        public string ModId;
        public string Slot;
        public long SavedAtUnixSeconds;
        public WorldIdentity World;
        public T Payload;
    }

    /// <summary>
    /// Versioned JSON+gzip sidecar storage shared by multiple mods.
    /// </summary>
    public static class SidecarStore
    {
        public static WorldIdentity ResolveWorld(string saveFolder = null)
        {
            string slot = saveFolder;
            if (string.IsNullOrWhiteSpace(slot))
                slot = SaveManager.currentSavePath;

            int seed = MapBox.current_world_seed_id;
            int width = MapBox.width;
            int height = MapBox.height;
            string stableKey = !string.IsNullOrWhiteSpace(slot)
                ? slot
                : $"{seed}_{width}x{height}";

            string storageDirectory;
            if (!string.IsNullOrWhiteSpace(slot))
            {
                storageDirectory = SaveManager.folderPath(slot);
            }
            else
            {
                storageDirectory = Path.Combine(Application.persistentDataPath, "ModSidecars", stableKey);
            }

            return new WorldIdentity
            {
                SaveFolder = slot,
                StorageDirectory = storageDirectory,
                StableKey = SanitizeKey(stableKey),
                Seed = seed,
                Width = width,
                Height = height
            };
        }

        public static string GetPath(string modId, string slot, string saveFolder = null)
        {
            var world = ResolveWorld(saveFolder);
            string fileName = BuildFileName(world, modId, slot, legacyFormat: false);
            return Path.Combine(world.StorageDirectory, fileName);
        }

        public static void Save<T>(string modId, string slot, T payload, int schemaVersion, string saveFolder = null)
        {
            var world = ResolveWorld(saveFolder);
            Directory.CreateDirectory(world.StorageDirectory);

            var envelope = new SidecarEnvelope<T>
            {
                SchemaVersion = schemaVersion,
                ModId = modId,
                Slot = slot,
                SavedAtUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                World = world,
                Payload = payload
            };

            string json = JsonConvert.SerializeObject(envelope, Formatting.Indented);
            string path = GetPath(modId, slot, saveFolder);

            using (var stream = File.Create(path))
            using (var gzip = new GZipStream(stream, System.IO.Compression.CompressionLevel.Optimal))
            using (var writer = new StreamWriter(gzip))
            {
                writer.Write(json);
            }
        }

        public static SidecarLoadResult<T> Load<T>(string modId, string slot, string saveFolder = null,
            Func<string, T> legacyLoader = null, params string[] legacyPaths) where T : class
        {
            string currentPath = GetPath(modId, slot, saveFolder);
            string legacyCurrentPath = Path.Combine(ResolveWorld(saveFolder).StorageDirectory, BuildFileName(ResolveWorld(saveFolder), modId, slot, legacyFormat: true));

            foreach (string candidatePath in new[] { currentPath, legacyCurrentPath })
            {
                if (!File.Exists(candidatePath))
                    continue;

                using (var stream = File.OpenRead(candidatePath))
                using (var gzip = new GZipStream(stream, CompressionMode.Decompress))
                using (var reader = new StreamReader(gzip))
                {
                    string json = reader.ReadToEnd();
                    var envelope = JsonConvert.DeserializeObject<SidecarEnvelope<T>>(json);
                    return new SidecarLoadResult<T>
                    {
                        Payload = envelope?.Payload,
                        SchemaVersion = envelope?.SchemaVersion ?? 0,
                        UsedLegacyPath = string.Equals(candidatePath, legacyCurrentPath, StringComparison.OrdinalIgnoreCase),
                        SourcePath = candidatePath
                    };
                }
            }

            if (legacyLoader != null && legacyPaths != null)
            {
                foreach (string legacyPath in legacyPaths)
                {
                    if (string.IsNullOrWhiteSpace(legacyPath) || !File.Exists(legacyPath))
                        continue;

                    T payload = legacyLoader(legacyPath);
                    if (payload == null)
                        continue;

                    return new SidecarLoadResult<T>
                    {
                        Payload = payload,
                        SchemaVersion = 0,
                        UsedLegacyPath = true,
                        SourcePath = legacyPath
                    };
                }
            }

            return null;
        }

        private static string SanitizeKey(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "default";

            var chars = value.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (Array.IndexOf(Path.GetInvalidFileNameChars(), chars[i]) >= 0)
                    chars[i] = '_';
            }

            return new string(chars);
        }

        private static string BuildFileName(WorldIdentity world, string modId, string slot, bool legacyFormat)
        {
            string cleanModId = SanitizeKey(modId);
            string cleanSlot = SanitizeKey(slot);
            if (legacyFormat)
                return $"{cleanModId}.{cleanSlot}.json.gz";

            string stableKey = world?.StableKey ?? "default";
            if (string.Equals(cleanSlot, "state", StringComparison.OrdinalIgnoreCase))
                return $"WorldBox_{stableKey}_{cleanModId}.json.gz";

            return $"WorldBox_{stableKey}_{cleanModId}_{cleanSlot}.json.gz";
        }
    }
}
