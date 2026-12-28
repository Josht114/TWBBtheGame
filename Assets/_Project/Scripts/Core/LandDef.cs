using System.Collections.Generic;
using Oil.Negotiation;
using Oil.Simulation;
using UnityEngine;

namespace Oil.Core
{
    /// <summary>The oil country: its properties, the people to persuade, and all balance numbers.</summary>
    [CreateAssetMenu(menuName = "Oil/Land")]
    public class LandDef : ScriptableObject
    {
        [SerializeField] private SimulationTuning tuning = new SimulationTuning();
        [SerializeField] private PitchTuning pitchTuning = new PitchTuning();
        [SerializeField] private List<TractDef> tracts = new List<TractDef>();
        [SerializeField] private List<PersonDef> people = new List<PersonDef>();

        public SimulationTuning Tuning => tuning;
        public PitchTuning PitchTuning => pitchTuning;
        public IReadOnlyList<TractDef> Tracts => tracts;
        public IReadOnlyList<PersonDef> People => people;

        public LandGame CreateGame(SimulationState state) => new LandGame(state, new LandMap(tracts), tuning);

        /// <summary>The person to persuade for a tract, or null if it is not sold by pitch.</summary>
        public PersonDef PersonFor(TractDef tract) => people.Find(p => p.id == tract.ownerId);
    }
}
