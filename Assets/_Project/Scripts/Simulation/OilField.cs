using System;
using System.Collections.Generic;

namespace Oil.Simulation
{
    /// <summary>
    /// Oil under the land. Each week wells extract, then oil flows between neighbouring
    /// cells regardless of who owns them. Amounts are whole hundredths of a barrel, so
    /// oil is never created or lost and saves reload exactly.
    /// </summary>
    [Serializable]
    public class OilField
    {
        public const int UnitsPerBarrel = 100;

        public int width;
        public int height;
        public int[] units = Array.Empty<int>();

        public static OilField Uniform(int width, int height, int barrelsPerCell)
        {
            var field = new OilField { width = width, height = height, units = new int[width * height] };
            for (int i = 0; i < field.units.Length; i++) field.units[i] = barrelsPerCell * UnitsPerBarrel;
            return field;
        }

        /// <summary>Rich and poor areas chosen by seed, with the same overall average every time.</summary>
        public static OilField Generate(int width, int height, int averageBarrels, int seed)
        {
            var random = new Random(seed);
            const int pools = 7;
            var px = new double[pools];
            var py = new double[pools];
            for (int p = 0; p < pools; p++)
            {
                px[p] = random.NextDouble() * width;
                py[p] = random.NextDouble() * height;
            }

            var richness = new double[width * height];
            double total = 0;
            for (int i = 0; i < richness.Length; i++)
            {
                double value = 0.5;
                for (int p = 0; p < pools; p++)
                {
                    double dx = i % width - px[p], dy = i / width - py[p];
                    value += Math.Exp(-(dx * dx + dy * dy) / 14.0);
                }
                richness[i] = value;
                total += value;
            }

            var field = new OilField { width = width, height = height, units = new int[richness.Length] };
            double scale = (double)averageBarrels * UnitsPerBarrel * richness.Length / total;
            for (int i = 0; i < richness.Length; i++) field.units[i] = (int)(richness[i] * scale);
            return field;
        }

        public bool Contains(int x, int y) => x >= 0 && y >= 0 && x < width && y < height;

        public int BarrelsAt(int x, int y) => units[y * width + x] / UnitsPerBarrel;

        public long TotalUnits()
        {
            long total = 0;
            foreach (int amount in units) total += amount;
            return total;
        }

        public long UnitsIn(TractDef tract)
        {
            long total = 0;
            for (int y = tract.y; y < tract.y + tract.height; y++)
                for (int x = tract.x; x < tract.x + tract.width; x++)
                    total += units[y * width + x];
            return total;
        }

        /// <summary>Takes one week of oil from a cell and returns the units extracted.</summary>
        public int Extract(int x, int y, SimulationTuning tuning)
        {
            int index = y * width + x;
            int limit = (int)((long)units[index] * tuning.maxExtractPercent / 100);
            int amount = Math.Min(tuning.maxBarrelsPerWellWeek * UnitsPerBarrel, limit);
            units[index] -= amount;
            return amount;
        }

        /// <summary>Moves oil from fuller cells to emptier neighbours.</summary>
        public void Flow(int percent)
        {
            var next = (int[])units.Clone();
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int here = y * width + x;
                    if (x + 1 < width) Exchange(next, here, here + 1, percent);
                    if (y + 1 < height) Exchange(next, here, here + width, percent);
                }
            }
            units = next;
        }

        private void Exchange(int[] next, int a, int b, int percent)
        {
            int moved = (int)((long)(units[a] - units[b]) * percent / 100);
            next[a] -= moved;
            next[b] += moved;
        }

        /// <summary>
        /// Where the company pumps between the last played week and 1927: the player's
        /// working wells, and a ring of new ones round the holdout.
        /// </summary>
        public HashSet<int> CompanyCells(IEnumerable<WellState> wells, TractDef holdout)
        {
            var cells = new HashSet<int>();
            foreach (WellState well in wells)
                if (!well.capped) cells.Add(well.y * width + well.x);
            for (int y = holdout.y - 1; y <= holdout.y + holdout.height; y++)
                for (int x = holdout.x - 1; x <= holdout.x + holdout.width; x++)
                    if (Contains(x, y) && !holdout.Contains(x, y)) cells.Add(y * width + x);
            return cells;
        }

        public void SkipYears(int weeks, IEnumerable<WellState> wells, TractDef holdout, SimulationTuning tuning)
        {
            HashSet<int> cells = CompanyCells(wells, holdout);
            for (int week = 0; week < weeks; week++)
            {
                foreach (int cell in cells) Extract(cell % width, cell / width, tuning);
                Flow(tuning.flowPercent);
            }
        }
    }
}
