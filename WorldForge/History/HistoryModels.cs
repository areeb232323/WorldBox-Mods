using System;
using System.Collections.Generic;

namespace WorldForge.History
{
    [Flags]
    public enum CultureTags
    {
        None = 0,
        Maritime = 1 << 0,
        Riverine = 1 << 1,
        Militarist = 1 << 2,
        Scholarly = 1 << 3,
        Mercantile = 1 << 4
    }

    public enum HistoryEventKind
    {
        Founding,
        Trade,
        War,
        GoldenAge,
        Flood,
        Tsunami,
        Collapse,
        Artifact,
        Discovery
    }

    [Flags]
    public enum HistoryEventTags
    {
        None = 0,
        NavalWar = 1 << 0,
        Famine = 1 << 1,
        Tsunami = 1 << 2,
        Revolt = 1 << 3,
        Trade = 1 << 4,
        Artifact = 1 << 5,
        Ruin = 1 << 6
    }

    public enum SiteType
    {
        City,
        Port,
        Fort,
        RuinCity,
        RuinPort,
        Temple,
        ShipwreckField
    }

    [Serializable]
    public class HistoryTimeline
    {
        public int TimelineId;
        public int Seed;
        public int YearsSimulated;
        public int CurrentYear;
        public List<HistoryEvent> Events = new List<HistoryEvent>();
        public List<CivilizationRecord> Civilizations = new List<CivilizationRecord>();
        public List<SiteRecord> Sites = new List<SiteRecord>();
        public List<ArtifactRecord> Artifacts = new List<ArtifactRecord>();
    }

    [Serializable]
    public class CivilizationRecord
    {
        public int CivId;
        public string Name;
        public CultureTags CultureTags;
        public int OriginSiteId;
        public int PeakYear;
        public int CollapseYear = -1;
        public float Population;
        public float Prosperity;
        public float WarPressure;
        public Dictionary<int, float> Relations = new Dictionary<int, float>();

        /// <summary>
        /// Territory tiles controlled by this civilization (runtime only, not serialized).
        /// Grows when the civ is prosperous, shrinks on collapse.
        /// </summary>
        [NonSerialized]
        public HashSet<(int x, int y)> Territory = new HashSet<(int x, int y)>();

        /// <summary>Peak territory size (for event generation — larger territory = more events).</summary>
        public int PeakTerritorySize;
    }

    [Serializable]
    public class HistoryEvent
    {
        public int EventId;
        public int Year;
        public HistoryEventKind Kind;
        public int PrimaryCivId;
        public int SecondaryCivId = -1;
        public int SiteId = -1;
        public string Summary;
        public HistoryEventTags Tags;
        public int Salience;
    }

    [Serializable]
    public class SiteRecord
    {
        public int SiteId;
        public SiteType Type;
        public string Name;
        public int WorldX;
        public int WorldY;
        public int FoundedYear;
        public int RuinedYear = -1;
        public string BiomeContext;
    }

    [Serializable]
    public class ArtifactRecord
    {
        public int ArtifactId;
        public string Name;
        public string Description;
        public int SiteId;
        public int CreatedYear;
    }
}
