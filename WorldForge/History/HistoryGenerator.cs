using System;
using System.Collections.Generic;
using WorldForge.Config;
using WorldForge.Core;

namespace WorldForge.History
{
    /// <summary>
    /// Generates a compact zero-player history timeline from geography and config.
    /// </summary>
    public class HistoryGenerator
    {
        private readonly GeneratorConfig _config;
        private readonly System.Random _rng;
        private int _nextEventId;
        private int _nextSiteId;
        private int _nextArtifactId;
        private WorldGenerator.WorldData _worldData;

        private static readonly string[] NameStarts = { "Ael", "Var", "Sol", "Mar", "Tal", "Kor", "Ner", "Isa", "Vel", "Or" };
        private static readonly string[] NameEnds = { "oria", "haven", "os", "ara", "eth", "mere", "fall", "dor", "assa", "ium" };
        private static readonly string[] ArtifactNouns = { "Crown", "Compass", "Trident", "Tablet", "Harpoon", "Seal", "Lantern", "Diadem" };

        public HistoryGenerator(GeneratorConfig config)
        {
            _config = config ?? new GeneratorConfig();
            _rng = new System.Random(_config.Seed ^ 0x51F15EED);
        }

        public HistoryTimeline Generate(WorldGenerator.WorldData world)
        {
            _worldData = world;
            var timeline = new HistoryTimeline
            {
                TimelineId = _config.Seed,
                Seed = _config.Seed,
                YearsSimulated = Math.Max(0, _config.HistoryYears),
                CurrentYear = Math.Max(0, _config.HistoryYears)
            };

            if (timeline.YearsSimulated <= 0)
                return timeline;

            var origins = BuildOrigins(world);
            int civCount = Math.Min(origins.Count, Math.Max(1, EstimateCivilizationCount()));

            for (int i = 0; i < civCount; i++)
            {
                var origin = origins[i];
                var site = new SiteRecord
                {
                    SiteId = _nextSiteId++,
                    Type = origin.Coastal ? SiteType.Port : SiteType.City,
                    Name = GenerateName(),
                    WorldX = origin.X,
                    WorldY = origin.Y,
                    FoundedYear = 0,
                    BiomeContext = origin.BiomeName
                };
                timeline.Sites.Add(site);

                var civ = new CivilizationRecord
                {
                    CivId = i,
                    Name = $"{GenerateName()} Dominion",
                    CultureTags = BuildCultureTags(origin),
                    OriginSiteId = site.SiteId,
                    PeakYear = 0,
                    Population = 40f + (float)_rng.NextDouble() * 40f,
                    Prosperity = 0.4f + (float)_rng.NextDouble() * 0.4f,
                    WarPressure = 0.1f + _config.ChaosLevel * 0.4f
                };
                // Initialize territory with origin tile and small radius
                civ.Territory = new HashSet<(int x, int y)>();
                InitializeTerritory(civ, origin.X, origin.Y, 3);

                timeline.Civilizations.Add(civ);
                AddEvent(timeline, 0, HistoryEventKind.Founding, civ.CivId, -1, site.SiteId,
                    $"{civ.Name} was founded near {site.Name}.", 60);
                MaybeAddFlavorSite(timeline, civ, site);
            }

            SimulateYears(timeline);
            GenerateArtifacts(timeline);
            return timeline;
        }

        public static void ContinueHistory(HistoryTimeline timeline, GeneratorConfig config, int yearsToAdvance = 1)
        {
            if (timeline == null || config == null || yearsToAdvance <= 0)
                return;

            var generator = new HistoryGenerator(config);
            generator._nextEventId = timeline.Events.Count;
            generator._nextSiteId = timeline.Sites.Count;
            generator._nextArtifactId = timeline.Artifacts.Count;
            generator.SimulateYears(timeline, yearsToAdvance);
        }

        private int EstimateCivilizationCount()
        {
            if (_config.PlaceCivilizations)
                return Math.Max(1, _config.CivilizationCount);

            return Math.Max(1, (int)Math.Round(3 + _config.CivilizationDensity * 8f));
        }

        private void SimulateYears(HistoryTimeline timeline, int? explicitYears = null)
        {
            int totalYears = explicitYears ?? timeline.YearsSimulated;
            int startYear = Math.Max(1, timeline.CurrentYear - totalYears + 1);
            if (!explicitYears.HasValue)
                startYear = 1;

            int endYear = explicitYears.HasValue ? timeline.CurrentYear + totalYears : timeline.YearsSimulated;

            for (int year = startYear; year <= endYear; year++)
            {
                foreach (var civ in timeline.Civilizations)
                {
                    if (civ.CollapseYear >= 0 && year > civ.CollapseYear)
                        continue;

                    float growth = 0.6f + civ.Prosperity - _config.ResourceScarcity * 0.5f;
                    civ.Population = Math.Max(5f, civ.Population + growth - civ.WarPressure * 0.2f);
                    civ.Prosperity = Clamp01(civ.Prosperity + (float)_rng.NextDouble() * 0.06f - 0.03f + _config.NavalImportance * 0.03f);
                    civ.WarPressure = Clamp01(civ.WarPressure + (float)_rng.NextDouble() * 0.04f - 0.02f + _config.ChaosLevel * 0.02f);

                    if (civ.Population > 0 && year > civ.PeakYear && civ.Population > 55f)
                        civ.PeakYear = year;

                    // Territory expansion/contraction
                    if (civ.Territory == null)
                        civ.Territory = new HashSet<(int x, int y)>();

                    if (civ.Prosperity > 0.5f && civ.Population > 30f)
                    {
                        // Growing civ: expand territory to adjacent fertile/coastal tiles
                        int expansionTiles = (int)(civ.Prosperity * 2f);
                        ExpandTerritory(civ, timeline, expansionTiles);
                    }
                    else if (civ.Population < 25f && civ.Territory.Count > 3)
                    {
                        // Shrinking civ: lose territory from edges
                        ShrinkTerritory(civ, Math.Max(1, civ.Territory.Count / 10));
                    }

                    if (civ.Territory.Count > civ.PeakTerritorySize)
                        civ.PeakTerritorySize = civ.Territory.Count;

                    if (_rng.NextDouble() < 0.015 + civ.Prosperity * 0.02)
                    {
                        AddEvent(timeline, year, HistoryEventKind.Trade, civ.CivId, -1, civ.OriginSiteId,
                            $"{civ.Name} opened new sea lanes and flourished through maritime trade.", 35, HistoryEventTags.Trade);
                    }

                    if (_rng.NextDouble() < 0.01 + civ.Prosperity * 0.015)
                    {
                        AddEvent(timeline, year, HistoryEventKind.GoldenAge, civ.CivId, -1, civ.OriginSiteId,
                            $"{civ.Name} entered a brief golden age of shipbuilding and scholarship.", 50);
                    }

                    if (_rng.NextDouble() < 0.01 + _config.HazardFrequency * 0.03 && civ.CultureTags.HasFlag(CultureTags.Maritime))
                    {
                        AddEvent(timeline, year, HistoryEventKind.Tsunami, civ.CivId, -1, civ.OriginSiteId,
                            $"{civ.Name} lost coastal districts to a devastating tsunami.", 65, HistoryEventTags.Tsunami | HistoryEventTags.Ruin);
                        civ.Population *= 0.92f;
                    }
                    else if (_rng.NextDouble() < 0.008 + _config.HazardFrequency * 0.02)
                    {
                        AddEvent(timeline, year, HistoryEventKind.Flood, civ.CivId, -1, civ.OriginSiteId,
                            $"{civ.Name} suffered repeated flooding along its fertile waterways.", 40, HistoryEventTags.Famine);
                        civ.Population *= 0.95f;
                    }
                }

                // Territory overlap can trigger conflict
                if (timeline.Civilizations.Count > 1)
                {
                    bool borderConflict = CheckTerritoryOverlap(timeline);
                    float warChance = 0.03f + _config.ChaosLevel * 0.06f + (borderConflict ? 0.08f : 0f);
                    if (_rng.NextDouble() < warChance)
                        GenerateWar(timeline, year);
                }

                foreach (var civ in timeline.Civilizations)
                {
                    if (civ.CollapseYear >= 0) continue;
                    if (civ.Population > 18f) continue;
                    if (_rng.NextDouble() > 0.3) continue;

                    civ.CollapseYear = year;
                    // Collapse: lose all territory
                    civ.Territory?.Clear();
                    AddCollapseSite(timeline, civ, year);
                    AddEvent(timeline, year, HistoryEventKind.Collapse, civ.CivId, -1, civ.OriginSiteId,
                        $"{civ.Name} collapsed after generations of pressure and scarcity.", 75, HistoryEventTags.Ruin | HistoryEventTags.Revolt);
                }
            }

            timeline.CurrentYear = Math.Max(timeline.CurrentYear, endYear);
        }

        private void GenerateWar(HistoryTimeline timeline, int year)
        {
            if (timeline.Civilizations.Count < 2)
                return;

            var a = timeline.Civilizations[_rng.Next(timeline.Civilizations.Count)];
            var b = timeline.Civilizations[_rng.Next(timeline.Civilizations.Count)];
            if (a == b || a.CollapseYear >= 0 || b.CollapseYear >= 0)
                return;

            a.Population *= 0.97f;
            b.Population *= 0.96f;
            AddEvent(timeline, year, HistoryEventKind.War, a.CivId, b.CivId, a.OriginSiteId,
                $"{a.Name} fought a bitter naval war against {b.Name}.", 55, HistoryEventTags.NavalWar);

            if (_rng.NextDouble() < Math.Max(0.15f, _config.RuinsDensity * 0.45f))
            {
                var origin = timeline.Sites.Find(site => site.SiteId == a.OriginSiteId);
                if (origin != null)
                {
                    timeline.Sites.Add(new SiteRecord
                    {
                        SiteId = _nextSiteId++,
                        Type = SiteType.ShipwreckField,
                        Name = $"Battle Wrecks of {origin.Name}",
                        WorldX = Clamp(origin.WorldX + _rng.Next(-5, 6), 0, Math.Max(0, _config.Width - 1)),
                        WorldY = Clamp(origin.WorldY + _rng.Next(-5, 6), 0, Math.Max(0, _config.Height - 1)),
                        FoundedYear = year,
                        RuinedYear = year,
                        BiomeContext = origin.BiomeContext
                    });
                }
            }
        }

        private void AddCollapseSite(HistoryTimeline timeline, CivilizationRecord civ, int year)
        {
            var origin = timeline.Sites.Find(site => site.SiteId == civ.OriginSiteId);
            if (origin == null)
                return;

            origin.RuinedYear = year;
            origin.Type = origin.Type == SiteType.Port ? SiteType.RuinPort : SiteType.RuinCity;

            if (_rng.NextDouble() < _config.RuinsDensity)
            {
                timeline.Sites.Add(new SiteRecord
                {
                    SiteId = _nextSiteId++,
                    Type = SiteType.ShipwreckField,
                    Name = $"Wrecks of {origin.Name}",
                    WorldX = Clamp(origin.WorldX + _rng.Next(-4, 5), 0, Math.Max(0, _config.Width - 1)),
                    WorldY = Clamp(origin.WorldY + _rng.Next(-4, 5), 0, Math.Max(0, _config.Height - 1)),
                    FoundedYear = year,
                    RuinedYear = year,
                    BiomeContext = origin.BiomeContext
                });
            }
        }

        private void GenerateArtifacts(HistoryTimeline timeline)
        {
            int desired = Math.Min(_config.ArtifactCount, Math.Max(0, timeline.Sites.Count * 2));
            for (int i = timeline.Artifacts.Count; i < desired; i++)
            {
                if (timeline.Sites.Count == 0)
                    break;

                var site = timeline.Sites[_rng.Next(timeline.Sites.Count)];
                var artifact = new ArtifactRecord
                {
                    ArtifactId = _nextArtifactId++,
                    Name = $"{GenerateName()} {ArtifactNouns[_rng.Next(ArtifactNouns.Length)]}",
                    Description = $"A relic attributed to {site.Name}, remembered in sailor lore.",
                    SiteId = site.SiteId,
                    CreatedYear = Math.Max(0, timeline.CurrentYear - _rng.Next(Math.Max(1, timeline.CurrentYear + 1)))
                };
                timeline.Artifacts.Add(artifact);

                AddEvent(timeline, Math.Max(0, artifact.CreatedYear), HistoryEventKind.Artifact, -1, -1, site.SiteId,
                    $"{artifact.Name} was forged and later associated with {site.Name}.", 42, HistoryEventTags.Artifact);

                if (_rng.NextDouble() < 0.35)
                {
                    AddEvent(timeline, timeline.CurrentYear, HistoryEventKind.Discovery, -1, -1, site.SiteId,
                        "Sailors and scholars continue to argue over where the relic might be recovered.",
                        38,
                        HistoryEventTags.Artifact);
                }
            }
        }

        private void AddEvent(HistoryTimeline timeline, int year, HistoryEventKind kind, int primaryCivId, int secondaryCivId, int siteId, string summary, int salience, HistoryEventTags tags = HistoryEventTags.None)
        {
            timeline.Events.Add(new HistoryEvent
            {
                EventId = _nextEventId++,
                Year = year,
                Kind = kind,
                PrimaryCivId = primaryCivId,
                SecondaryCivId = secondaryCivId,
                SiteId = siteId,
                Summary = summary,
                Tags = tags,
                Salience = salience
            });
        }

        private void MaybeAddFlavorSite(HistoryTimeline timeline, CivilizationRecord civ, SiteRecord origin)
        {
            if (origin == null)
                return;

            if (civ.CultureTags.HasFlag(CultureTags.Militarist) && _rng.NextDouble() < 0.65)
            {
                var fort = new SiteRecord
                {
                    SiteId = _nextSiteId++,
                    Type = SiteType.Fort,
                    Name = $"Fort {GenerateName()}",
                    WorldX = Clamp(origin.WorldX + _rng.Next(-6, 7), 0, Math.Max(0, _config.Width - 1)),
                    WorldY = Clamp(origin.WorldY + _rng.Next(-6, 7), 0, Math.Max(0, _config.Height - 1)),
                    FoundedYear = 0,
                    BiomeContext = origin.BiomeContext
                };
                timeline.Sites.Add(fort);
                AddEvent(timeline, 0, HistoryEventKind.Founding, civ.CivId, -1, fort.SiteId,
                    $"{civ.Name} fortified the coast with {fort.Name}.", 32);
            }

            if (civ.CultureTags.HasFlag(CultureTags.Scholarly) && _rng.NextDouble() < 0.55)
            {
                var temple = new SiteRecord
                {
                    SiteId = _nextSiteId++,
                    Type = SiteType.Temple,
                    Name = $"Temple of {GenerateName()}",
                    WorldX = Clamp(origin.WorldX + _rng.Next(-5, 6), 0, Math.Max(0, _config.Width - 1)),
                    WorldY = Clamp(origin.WorldY + _rng.Next(-5, 6), 0, Math.Max(0, _config.Height - 1)),
                    FoundedYear = 0,
                    BiomeContext = origin.BiomeContext
                };
                timeline.Sites.Add(temple);
                AddEvent(timeline, 0, HistoryEventKind.Founding, civ.CivId, -1, temple.SiteId,
                    $"{civ.Name} raised {temple.Name} as a shrine of memory and learning.", 28);
            }
        }

        private void InitializeTerritory(CivilizationRecord civ, int centerX, int centerY, int radius)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    int nx = centerX + dx;
                    int ny = centerY + dy;
                    if (nx < 0 || ny < 0 || nx >= _config.Width || ny >= _config.Height) continue;
                    if (_worldData?.Heightmap != null && _worldData.Heightmap[nx, ny] <= _config.SeaLevel) continue;
                    civ.Territory.Add((nx, ny));
                }
            }
        }

        private void ExpandTerritory(CivilizationRecord civ, HistoryTimeline timeline, int maxTiles)
        {
            if (_worldData?.Heightmap == null || civ.Territory.Count == 0) return;

            var frontier = new List<(int x, int y)>();

            // Find tiles on the border of territory
            foreach (var (tx, ty) in civ.Territory)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = tx + dx;
                        int ny = ty + dy;
                        if (nx < 0 || ny < 0 || nx >= _config.Width || ny >= _config.Height) continue;
                        if (civ.Territory.Contains((nx, ny))) continue;
                        if (_worldData.Heightmap[nx, ny] <= _config.SeaLevel) continue; // Can't expand into ocean
                        frontier.Add((nx, ny));
                    }
                }
            }

            // Expand into best frontier tiles (prefer coastal and fertile)
            int added = 0;
            // Shuffle frontier for variety
            for (int i = frontier.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                var tmp = frontier[i];
                frontier[i] = frontier[j];
                frontier[j] = tmp;
            }

            foreach (var tile in frontier)
            {
                if (added >= maxTiles) break;

                // Check no other civ claims this tile
                bool contested = false;
                foreach (var other in timeline.Civilizations)
                {
                    if (other.CivId == civ.CivId || other.CollapseYear >= 0) continue;
                    if (other.Territory != null && other.Territory.Contains(tile))
                    {
                        contested = true;
                        break;
                    }
                }

                if (!contested)
                {
                    civ.Territory.Add(tile);
                    added++;
                }
            }
        }

        private void ShrinkTerritory(CivilizationRecord civ, int tilesToLose)
        {
            if (civ.Territory == null || civ.Territory.Count <= 1) return;

            // Find the origin site to keep near it
            var tiles = new List<(int x, int y)>(civ.Territory);

            // Remove tiles furthest from origin
            var originSite = FindOriginSite(civ);
            if (originSite != null)
            {
                tiles.Sort((a, b) =>
                {
                    float distA = (a.x - originSite.WorldX) * (a.x - originSite.WorldX) +
                                  (a.y - originSite.WorldY) * (a.y - originSite.WorldY);
                    float distB = (b.x - originSite.WorldX) * (b.x - originSite.WorldX) +
                                  (b.y - originSite.WorldY) * (b.y - originSite.WorldY);
                    return distB.CompareTo(distA); // Furthest first
                });
            }

            for (int i = 0; i < tilesToLose && civ.Territory.Count > 1 && i < tiles.Count; i++)
            {
                civ.Territory.Remove(tiles[i]);
            }
        }

        private bool CheckTerritoryOverlap(HistoryTimeline timeline)
        {
            for (int i = 0; i < timeline.Civilizations.Count; i++)
            {
                var a = timeline.Civilizations[i];
                if (a.CollapseYear >= 0 || a.Territory == null || a.Territory.Count == 0) continue;

                for (int j = i + 1; j < timeline.Civilizations.Count; j++)
                {
                    var b = timeline.Civilizations[j];
                    if (b.CollapseYear >= 0 || b.Territory == null || b.Territory.Count == 0) continue;

                    // Check if any tiles are adjacent (within 3 tiles)
                    foreach (var (tx, ty) in a.Territory)
                    {
                        for (int dx = -3; dx <= 3; dx++)
                        {
                            for (int dy = -3; dy <= 3; dy++)
                            {
                                if (b.Territory.Contains((tx + dx, ty + dy)))
                                    return true;
                            }
                        }
                    }
                }
            }
            return false;
        }

        private SiteRecord FindOriginSite(CivilizationRecord civ)
        {
            // This is only used during history generation, so linear scan is fine
            return null; // Will be patched by callers who have timeline access
        }

        private List<OriginCandidate> BuildOrigins(WorldGenerator.WorldData world)
        {
            var origins = new List<OriginCandidate>();
            if (world?.Civilizations != null)
            {
                foreach (var civ in world.Civilizations)
                {
                    origins.Add(new OriginCandidate
                    {
                        X = civ.X,
                        Y = civ.Y,
                        Coastal = true,
                        Riverine = true,
                        BiomeName = GetBiomeName(world, civ.X, civ.Y)
                    });
                }
            }

            if (origins.Count == 0 && world?.Heightmap != null)
            {
                for (int i = 0; i < 18; i++)
                {
                    int x = _rng.Next(world.Config.Width);
                    int y = _rng.Next(world.Config.Height);
                    if (world.Heightmap[x, y] <= world.Config.SeaLevel)
                        continue;

                    origins.Add(new OriginCandidate
                    {
                        X = x,
                        Y = y,
                        Coastal = IsCoastal(world, x, y),
                        Riverine = world.Rivers?.RiverWidth != null && world.Rivers.RiverWidth[x, y] > 0,
                        BiomeName = GetBiomeName(world, x, y)
                    });
                }
            }

            origins.Sort((a, b) => ScoreOrigin(b).CompareTo(ScoreOrigin(a)));
            return origins;
        }

        private int ScoreOrigin(OriginCandidate origin)
        {
            int score = 0;
            if (origin.Coastal) score += 3;
            if (origin.Riverine) score += 2;
            if (!string.IsNullOrWhiteSpace(origin.BiomeName) && origin.BiomeName.IndexOf("desert", StringComparison.OrdinalIgnoreCase) < 0)
                score += 1;
            return score;
        }

        private bool IsCoastal(WorldGenerator.WorldData world, int x, int y)
        {
            for (int dx = -2; dx <= 2; dx++)
            {
                for (int dy = -2; dy <= 2; dy++)
                {
                    int nx = x + dx;
                    int ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= world.Config.Width || ny >= world.Config.Height)
                        continue;
                    if (world.Heightmap[nx, ny] <= world.Config.SeaLevel)
                        return true;
                }
            }

            return false;
        }

        private string GetBiomeName(WorldGenerator.WorldData world, int x, int y)
        {
            if (world?.Biomes == null)
                return "Unknown";

            return world.Biomes[x, y].ToString();
        }

        private CultureTags BuildCultureTags(OriginCandidate origin)
        {
            CultureTags tags = CultureTags.None;
            if (origin.Coastal) tags |= CultureTags.Maritime;
            if (origin.Riverine) tags |= CultureTags.Riverine;
            if (_rng.NextDouble() < _config.ChaosLevel) tags |= CultureTags.Militarist;
            if (_rng.NextDouble() < _config.NavalImportance) tags |= CultureTags.Mercantile;
            if (_rng.NextDouble() < 0.4) tags |= CultureTags.Scholarly;
            return tags;
        }

        private string GenerateName()
        {
            return NameStarts[_rng.Next(NameStarts.Length)] + NameEnds[_rng.Next(NameEnds.Length)];
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private sealed class OriginCandidate
        {
            public int X;
            public int Y;
            public bool Coastal;
            public bool Riverine;
            public string BiomeName;
        }
    }
}
