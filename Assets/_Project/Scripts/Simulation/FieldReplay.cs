using System.Collections.Generic;

namespace Oil.Simulation
{
    /// <summary>
    /// Runs the player's own wells again from the first week to 1927. The final scene uses it
    /// to show what was happening under the holdout all along.
    /// </summary>
    public class FieldReplay
    {
        private readonly SimulationState past;
        private readonly SimulationTuning tuning;
        private readonly HashSet<int> companyCells;

        public OilField Field { get; }
        public int Week { get; private set; }
        public int TotalWeeks => past.week + past.skippedWeeks;
        public bool Finished => Week >= TotalWeeks;

        public FieldReplay(SimulationState state, LandMap map, SimulationTuning tuning)
        {
            past = state;
            this.tuning = tuning;
            Field = OilField.Generate(LandMap.Width, LandMap.Height, tuning.averageBarrelsPerCell, state.randomSeed);
            companyCells = Field.CompanyCells(state.wells, map.Holdout);
        }

        public void Step(int weeks)
        {
            for (int i = 0; i < weeks && !Finished; i++)
            {
                Week++;
                if (Week <= past.week)
                {
                    foreach (WellState well in past.wells)
                        if (well.RanIn(Week)) Field.Extract(well.x, well.y, tuning);
                }
                else
                {
                    foreach (int cell in companyCells) Field.Extract(cell % Field.width, cell / Field.width, tuning);
                }
                Field.Flow(tuning.flowPercent);
            }
        }

        public IEnumerable<(int x, int y)> ActiveWells()
        {
            if (Week <= past.week)
            {
                foreach (WellState well in past.wells)
                    if (well.RanIn(Week)) yield return (well.x, well.y);
            }
            else
            {
                foreach (int cell in companyCells) yield return (cell % Field.width, cell / Field.width);
            }
        }
    }
}
