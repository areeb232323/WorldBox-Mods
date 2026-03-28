using System;
using System.Collections.Generic;

namespace OceanBox.Core
{
    /// <summary>
    /// Serializable snapshot of OceanBox state for sidecar save files.
    /// </summary>
    [Serializable]
    public class OceanSaveData
    {
        public int Version = 3;
        public long SaveTimestamp;

        public List<TradeRouteSave> TradeRoutes = new List<TradeRouteSave>();
        public List<PirateCoveSave> PirateCoves = new List<PirateCoveSave>();
        public List<FishSchoolSave> FishSchools = new List<FishSchoolSave>();
        public List<ShipSaveData> Ships = new List<ShipSaveData>();
        public List<SeaCreatureSave> Sharks = new List<SeaCreatureSave>();
        public List<SeaCreatureSave> Whales = new List<SeaCreatureSave>();
        public List<KrakenSaveData> Krakens = new List<KrakenSaveData>();
        public List<StormSave> Storms = new List<StormSave>();
        public List<TsunamiSave> Tsunamis = new List<TsunamiSave>();
        public List<WhirlpoolSave> Whirlpools = new List<WhirlpoolSave>();
        public NPZDGridSave NPZDGrid;

        [Serializable]
        public class TradeRouteSave
        {
            public int OriginX, OriginY;
            public int DestX, DestY;
            public string KingdomId;
            public float TotalGoldTraded;
            public int EvaluationAge;
            public bool Active;
        }

        [Serializable]
        public class PirateCoveSave
        {
            public int X, Y;
            public float Plunder;
        }

        [Serializable]
        public class FishSchoolSave
        {
            public int X, Y;
            public int FishCount;
            public int MaxFish;
        }

        [Serializable]
        public class SeaCreatureSave
        {
            public int X, Y;
            public float Health;
        }

        [Serializable]
        public class ShipSaveData
        {
            public string ShipType;
            public int TileX, TileY;
            public float Health;
            public int CurrentCargo;
            public string KingdomId;
            public string State;
            // Trade ship specific
            public int OriginX, OriginY;
            public int DestX, DestY;
            public int TripsCompleted;
            // Pirate specific
            public int CoveX, CoveY;
            public float Plunder;
        }

        [Serializable]
        public class KrakenSaveData
        {
            public int TileX, TileY;
            public float Health;
            public bool IsSubmerged;
            public int RageLevel;
        }

        [Serializable]
        public class StormSave
        {
            public int CenterX, CenterY;
            public int Radius;
            public float Intensity;
            public int DirectionX, DirectionY;
            public int TicksRemaining;
            public int Age;
        }

        [Serializable]
        public class TsunamiSave
        {
            public int OriginX, OriginY;
            public float InitialEnergy;
            public float MaxDistance;
            public int ProcessedLayers;
        }

        [Serializable]
        public class WhirlpoolSave
        {
            public int CenterX, CenterY;
            public int Radius;
            public float PullStrength;
            public float DamagePerTick;
            public int Duration;
            public int TicksRemaining;
        }

        [Serializable]
        public class NPZDGridSave
        {
            public int Width, Height, CellSize;
            public List<SparseCellSave> Cells = new List<SparseCellSave>();
            public float[] Nutrients;
            public float[] Phytoplankton;
            public float[] Zooplankton;
            public float[] Detritus;
            public float[] Oxygen;
            public float[] FishBiomass;
            public float[] PredatorBiomass;
            public float[] Temperature;
            public float[] NutrientRunoff;
            public float[] MeanDepth;
            public float[] Stratification;
            public float[] TrendNutrients;
            public float[] TrendOxygen;
            public float[] TrendFishBiomass;
            public bool[] IsOcean;
            public bool[] IsCoastal;
            public bool[] IsDeadZone;
            public bool[] HasBloom;
            public bool[] HasStormInfluence;
            public bool[] HasTsunamiInfluence;
            public bool[] HasWhirlpoolInfluence;
            public int[] DepthClass;
        }

        [Serializable]
        public class SparseCellSave
        {
            public int X;
            public int Y;
            public float Nutrients;
            public float Phytoplankton;
            public float Zooplankton;
            public float Detritus;
            public float Oxygen;
            public float FishBiomass;
            public float PredatorBiomass;
            public float Temperature;
            public float NutrientRunoff;
            public float MeanDepth;
            public float Stratification;
            public float TrendNutrients;
            public float TrendOxygen;
            public float TrendFishBiomass;
            public bool IsOcean;
            public bool IsCoastal;
            public bool IsDeadZone;
            public bool HasBloom;
            public bool HasStormInfluence;
            public bool HasTsunamiInfluence;
            public bool HasWhirlpoolInfluence;
            public int DepthClass;
        }
    }
}
