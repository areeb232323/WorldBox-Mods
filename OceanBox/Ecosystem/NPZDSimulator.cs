using System;
using System.Collections.Generic;

namespace OceanBox.Ecosystem
{
    /// <summary>
    /// NPZD (Nutrients-Phytoplankton-Zooplankton-Detritus) ocean ecosystem simulator.
    /// Uses explicit Euler integration on a coarse spatial grid.
    /// Each tick computes differential equations per cell, then applies 4-neighbor diffusion.
    ///
    /// Equations:
    ///   dN/dt = -uptake + remineralization + nutrient_runoff
    ///   dP/dt = growth(N,T) - grazing - mortality
    ///   dZ/dt = grazing_eff * grazing - mortality
    ///   dD/dt = dead_P + dead_Z + egestion - remineralization
    ///   dO2/dt = photosynthesis - respiration - decomposition + mixing*(O2_sat - O2)
    ///   dF/dt = fish_growth(P) - natural_mortality - harvest
    /// </summary>
    public class NPZDSimulator
    {
        private readonly OceanGrid _grid;
        private readonly NPZDParams _params;
        private OceanGrid.Cell[,] _buffer; // Double-buffer for diffusion

        /// <summary>
        /// Active cell set: only cells that need updating each tick.
        /// A cell is active if: near coast, near ships, has non-default state
        /// (bloom, dead zone, high fish), or was recently modified.
        /// </summary>
        private HashSet<int> _activeCells = new HashSet<int>();
        private bool _activeSetInitialized;

        /// <summary>
        /// Stagger group counter: splits active cells into 4 groups.
        /// Each NPZD tick only updates 1 group for effective 4x throughput reduction.
        /// </summary>
        private int _staggerGroup;
        private const int StaggerGroups = 4;

        public NPZDSimulator(OceanGrid grid, NPZDParams parameters)
        {
            _grid = grid;
            _params = parameters;
        }

        /// <summary>
        /// Marks a cell as active (needs updating). Call when ships enter,
        /// storms affect, or external changes happen to a cell.
        /// </summary>
        public void MarkActive(int cx, int cy)
        {
            if (cx < 0 || cx >= _grid.Width || cy < 0 || cy >= _grid.Height) return;
            _activeCells.Add(cx * _grid.Height + cy);
        }

        /// <summary>
        /// Initializes the active set with all ocean cells that have non-default state.
        /// Called once on first Step() or after grid reinitialization.
        /// </summary>
        private void InitializeActiveSet()
        {
            _activeCells.Clear();
            int w = _grid.Width;
            int h = _grid.Height;

            for (int cx = 0; cx < w; cx++)
            {
                for (int cy = 0; cy < h; cy++)
                {
                    var cell = _grid.Cells[cx, cy];
                    if (!cell.IsOcean) continue;

                    // All ocean cells are initially active; they'll be pruned
                    // once they reach steady state
                    _activeCells.Add(cx * h + cy);
                }
            }

            _activeSetInitialized = true;
        }

        /// <summary>
        /// Runs one NPZD simulation tick. Uses active set to skip steady-state cells
        /// and staggered groups (4-way) to spread computation across ticks.
        /// </summary>
        public void Step()
        {
            if (_grid.Cells == null) return;

            int w = _grid.Width;
            int h = _grid.Height;

            if (!_activeSetInitialized)
                InitializeActiveSet();

            // Allocate diffusion buffer on first use or size change
            if (_buffer == null || _buffer.GetLength(0) != w || _buffer.GetLength(1) != h)
                _buffer = new OceanGrid.Cell[w, h];

            float dt = _params.DtClamp;
            int currentGroup = _staggerGroup;
            _staggerGroup = (_staggerGroup + 1) % StaggerGroups;

            // Phase 1: Local reactions — only active cells in current stagger group
            var cellsToDeactivate = new List<int>();

            for (int cx = 0; cx < w; cx++)
            {
                for (int cy = 0; cy < h; cy++)
                {
                    var cell = _grid.Cells[cx, cy];
                    if (!cell.IsOcean)
                    {
                        _buffer[cx, cy] = cell;
                        continue;
                    }

                    int cellKey = cx * h + cy;

                    // Stagger: only process cells in current group
                    if (cellKey % StaggerGroups != currentGroup)
                    {
                        _buffer[cx, cy] = _grid.Cells[cx, cy];
                        continue;
                    }

                    // Active set check: skip cells not in active set
                    if (!_activeCells.Contains(cellKey))
                    {
                        _buffer[cx, cy] = cell;
                        continue;
                    }

                    float N = cell.Nutrients;
                    float P = cell.Phytoplankton;
                    float Z = cell.Zooplankton;
                    float D = cell.Detritus;
                    float O2 = cell.Oxygen;
                    float F = cell.FishBiomass;
                    float R = cell.PredatorBiomass;
                    float T = cell.Temperature;
                    float stratification = cell.Stratification;
                    float verticalMixing = _params.VerticalMixingCoefficient * (1f - stratification) * (1f + cell.MeanDepth * 0.5f);
                    float deepNutrientInput = cell.MeanDepth * verticalMixing * _params.DeepNutrientReservoirRate;
                    // Upwelling zones get a significant nutrient boost from deep water
                    float upwellingBoost = cell.IsUpwelling ? _params.DeepNutrientReservoirRate * 0.6f : 0f;
                    float lightAvailability = Math.Max(0.6f, 1.05f - cell.MeanDepth * 0.35f);
                    float coastalRunoffBonus = cell.IsCoastal ? 1.15f : 1f;

                    // Phytoplankton growth: Michaelis-Menten nutrient limitation * temperature Gaussian
                    float nutrientLimit = N / (N + _params.NutrientHalfSaturation);
                    float tempEffect = (float)Math.Exp(-0.5 * Math.Pow((T - _params.OptimalTemperature) / _params.TemperatureRange, 2));
                    float growth = _params.MaxGrowthRate * nutrientLimit * tempEffect * lightAvailability * P;

                    // Zooplankton grazing on phytoplankton
                    float grazing = _params.MaxGrazingRate * (P / (P + _params.GrazingHalfSaturation)) * Z;

                    // Mortality
                    float pMort = _params.PhytoplanktonMortality * P;
                    float zMort = _params.ZooplanktonMortality * Z;
                    float fMort = _params.FishNaturalMortality * F;

                    // Remineralization: D -> N
                    float remin = _params.RemineralizationRate * D;

                    // Egestion: fraction of grazing that goes to D
                    float egestion = _params.EgestionRate * grazing;

                    // Fish growth from phytoplankton/zooplankton availability
                    float fishGrowth = _params.FishGrowthRate * (P / (P + _params.FishGrowthHalfSat)) * _params.FishFoodEfficiency * F;
                    float predatorGrowth = Math.Max(0f, (F / (F + _params.FishGrowthHalfSat * 1.4f)) * 0.06f * (1f + cell.MeanDepth * 0.4f));
                    float predatorMortality = 0.03f * R;
                    float predatorPressure = R * 0.025f;

                    // NPZD differential equations
                    float dN = (-growth + remin + cell.NutrientRunoff * coastalRunoffBonus + cell.PollutionLoad + deepNutrientInput + upwellingBoost) * dt;
                    float dP = (growth - grazing - pMort) * dt;
                    float dZ = (_params.GrazingEfficiency * grazing - egestion - zMort) * dt;
                    float dD = (pMort + zMort + fMort + egestion - remin) * dt;
                    float dF = (fishGrowth - fMort - predatorPressure) * dt; // harvest applied externally
                    float dR = (predatorGrowth - predatorMortality) * dt;

                    // Oxygen dynamics
                    float photosynthesis = _params.PhotosynthesisO2Rate * growth;
                    float respiration = _params.RespirationO2Rate * (Z + F + R * 0.8f);
                    float decomposition = _params.DecompositionO2Rate * D;
                    float o2Mixing = (_params.O2MixingCoefficient + verticalMixing) * (_params.O2Saturation - O2);
                    float dO2 = (photosynthesis - respiration - decomposition + o2Mixing) * dt;

                    // Apply changes and clamp to >= 0
                    float nextN = Math.Max(0, N + dN);
                    float nextO2 = Math.Max(0, O2 + dO2);
                    float nextF = Math.Max(0, F + dF);
                    cell.Nutrients = Math.Max(0, N + dN);
                    cell.Phytoplankton = Math.Max(0, P + dP);
                    cell.Zooplankton = Math.Max(0, Z + dZ);
                    cell.Detritus = Math.Max(0, D + dD);
                    cell.Oxygen = Math.Max(0, O2 + dO2);
                    cell.FishBiomass = Math.Max(0, F + dF);
                    cell.PredatorBiomass = Math.Max(0, R + dR);
                    cell.TrendNutrients = nextN - N;
                    cell.TrendOxygen = nextO2 - O2;
                    cell.TrendFishBiomass = nextF - F;
                    cell.HasStormInfluence = false;
                    cell.HasTsunamiInfluence = false;
                    cell.HasWhirlpoolInfluence = false;

                    // Dead zone detection
                    cell.IsDeadZone = cell.Oxygen < _params.DeadZoneO2Threshold;
                    if (cell.IsDeadZone)
                    {
                        // Kill fish and zooplankton in dead zones
                        cell.FishBiomass *= 0.95f;
                        cell.Zooplankton *= 0.95f;
                        cell.PredatorBiomass *= 0.97f;
                    }

                    // Phytoplankton bloom detection
                    cell.HasBloom = cell.Phytoplankton > 5.0f;
                    float stratificationTarget = Clamp01(0.12f + cell.MeanDepth * 0.65f + Math.Max(0f, T - _params.OptimalTemperature) * 0.02f - (cell.IsCoastal ? 0.18f : 0f));
                    cell.Stratification += (stratificationTarget - cell.Stratification) * _params.StratificationRelaxation;
                    cell.Stratification = Clamp01(cell.Stratification);

                    cell.LastUpdatedTick = Environment.TickCount;
                    _buffer[cx, cy] = cell;

                    // Active set management: if cell changed significantly, keep active
                    // and mark neighbors as active too
                    float totalDelta = Math.Abs(cell.TrendNutrients) + Math.Abs(cell.TrendOxygen) +
                                       Math.Abs(cell.TrendFishBiomass);
                    bool isSignificant = totalDelta > 0.01f || cell.IsDeadZone || cell.HasBloom ||
                                         cell.IsCoastal || cell.HasStormInfluence || cell.HasTsunamiInfluence ||
                                         cell.HasWhirlpoolInfluence;

                    if (isSignificant)
                    {
                        // Mark 4 neighbors as active for next tick
                        int[] ndx = { -1, 1, 0, 0 };
                        int[] ndy = { 0, 0, -1, 1 };
                        for (int nd = 0; nd < 4; nd++)
                        {
                            int ncx = cx + ndx[nd];
                            int ncy = cy + ndy[nd];
                            if (ncx >= 0 && ncx < w && ncy >= 0 && ncy < h)
                                _activeCells.Add(ncx * h + ncy);
                        }
                    }
                    else
                    {
                        // Cell is stable — candidate for deactivation
                        cellsToDeactivate.Add(cellKey);
                    }
                }
            }

            // Prune stable cells from active set (only prune if they've been stable)
            foreach (var key in cellsToDeactivate)
                _activeCells.Remove(key);

            // Phase 2: 4-neighbor diffusion (runs on ALL active ocean cells for consistency)
            for (int cx = 0; cx < w; cx++)
            {
                for (int cy = 0; cy < h; cy++)
                {
                    if (!_buffer[cx, cy].IsOcean) continue;

                    float sumN = 0, sumP = 0, sumZ = 0, sumD = 0, sumO2 = 0, sumF = 0, sumR = 0;
                    int neighbors = 0;

                    // 4 cardinal neighbors
                    int[] dx = { -1, 1, 0, 0 };
                    int[] dy = { 0, 0, -1, 1 };
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = cx + dx[d];
                        int ny = cy + dy[d];
                        if (nx < 0 || nx >= w || ny < 0 || ny >= h) continue;
                        if (!_buffer[nx, ny].IsOcean) continue;

                        sumN += _buffer[nx, ny].Nutrients - _buffer[cx, cy].Nutrients;
                        sumP += _buffer[nx, ny].Phytoplankton - _buffer[cx, cy].Phytoplankton;
                        sumZ += _buffer[nx, ny].Zooplankton - _buffer[cx, cy].Zooplankton;
                        sumD += _buffer[nx, ny].Detritus - _buffer[cx, cy].Detritus;
                        sumO2 += _buffer[nx, ny].Oxygen - _buffer[cx, cy].Oxygen;
                        sumF += _buffer[nx, ny].FishBiomass - _buffer[cx, cy].FishBiomass;
                        sumR += _buffer[nx, ny].PredatorBiomass - _buffer[cx, cy].PredatorBiomass;
                        neighbors++;
                    }

                    if (neighbors > 0)
                    {
                        float diff = _params.DiffusionCoefficient *
                                     (1f - _buffer[cx, cy].Stratification * _params.StratificationDiffusionPenalty);
                        var cell = _grid.Cells[cx, cy];
                        cell.Nutrients = Math.Max(0, _buffer[cx, cy].Nutrients + diff * sumN);
                        cell.Phytoplankton = Math.Max(0, _buffer[cx, cy].Phytoplankton + diff * sumP);
                        cell.Zooplankton = Math.Max(0, _buffer[cx, cy].Zooplankton + diff * sumZ);
                        cell.Detritus = Math.Max(0, _buffer[cx, cy].Detritus + diff * sumD);
                        cell.Oxygen = Math.Max(0, _buffer[cx, cy].Oxygen + diff * sumO2);
                        cell.FishBiomass = Math.Max(0, _buffer[cx, cy].FishBiomass + diff * sumF);
                        cell.PredatorBiomass = Math.Max(0, _buffer[cx, cy].PredatorBiomass + diff * sumR);
                        cell.IsDeadZone = _buffer[cx, cy].IsDeadZone;
                        cell.HasBloom = _buffer[cx, cy].HasBloom;
                        cell.Temperature = _buffer[cx, cy].Temperature;
                        cell.NutrientRunoff = _buffer[cx, cy].NutrientRunoff;
                        cell.MeanDepth = _buffer[cx, cy].MeanDepth;
                        cell.Stratification = _buffer[cx, cy].Stratification;
                        cell.TrendNutrients = _buffer[cx, cy].TrendNutrients;
                        cell.TrendOxygen = _buffer[cx, cy].TrendOxygen;
                        cell.TrendFishBiomass = _buffer[cx, cy].TrendFishBiomass;
                        cell.PollutionLoad = _buffer[cx, cy].PollutionLoad;
                        cell.LastUpdatedTick = _buffer[cx, cy].LastUpdatedTick;
                        cell.IsUpwelling = _buffer[cx, cy].IsUpwelling;
                        cell.HasStormInfluence = _buffer[cx, cy].HasStormInfluence;
                        cell.HasTsunamiInfluence = _buffer[cx, cy].HasTsunamiInfluence;
                        cell.HasWhirlpoolInfluence = _buffer[cx, cy].HasWhirlpoolInfluence;
                        cell.DepthClass = _buffer[cx, cy].DepthClass;
                        cell.IsOcean = _buffer[cx, cy].IsOcean;
                        cell.IsCoastal = _buffer[cx, cy].IsCoastal;
                        cell.CellGridX = _buffer[cx, cy].CellGridX;
                        cell.CellGridY = _buffer[cx, cy].CellGridY;
                        _grid.Cells[cx, cy] = cell;
                    }
                    else
                    {
                        _grid.Cells[cx, cy] = _buffer[cx, cy];
                    }
                }
            }
        }

        /// <summary>
        /// Applies fishing harvest to a grid cell, reducing FishBiomass.
        /// Called by FishingSystem when boats catch fish.
        /// </summary>
        public void ApplyHarvest(int tileX, int tileY, float amount)
        {
            var (cx, cy) = _grid.TileToCell(tileX, tileY);
            if (cx < 0 || cx >= _grid.Width || cy < 0 || cy >= _grid.Height) return;

            var cell = _grid.Cells[cx, cy];
            if (!cell.IsOcean) return;
            cell.FishBiomass = Math.Max(0, cell.FishBiomass - amount);
            _grid.Cells[cx, cy] = cell;
        }

        /// <summary>
        /// Updates nutrient runoff for coastal cells near cities.
        /// Called periodically by OceanManager.
        /// </summary>
        public void UpdateCityRunoff(int tileX, int tileY, int population)
        {
            var (cx, cy) = _grid.TileToCell(tileX, tileY);
            if (cx < 0 || cx >= _grid.Width || cy < 0 || cy >= _grid.Height) return;

            var cell = _grid.Cells[cx, cy];
            if (!cell.IsOcean) return;
            cell.NutrientRunoff = _params.BaseNutrientRunoff + population * _params.CityPopulationRunoffFactor;
            // Pollution load scales with population: larger cities pollute more
            cell.PollutionLoad = population * _params.PollutionPerPop;
            _grid.Cells[cx, cy] = cell;
        }

        private static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }
    }
}
