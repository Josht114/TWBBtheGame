using System;
using System.Collections.Generic;
using Oil.Simulation;

namespace Oil.Negotiation
{
    public enum Approach
    {
        PlainTalk, PromiseSchool, PromiseRoad, PromiseWater, PromiseCrops,
        FamilyMan, Flattery, Pressure, RaiseOffer
    }

    /// <summary>Someone who has to be persuaded. Lines must not contain names; use the name table.</summary>
    [Serializable]
    public class PersonDef
    {
        /// <summary>Name-table id.</summary>
        public string id;
        public int interest;
        public int suspicion;
        public List<PromiseKind> needs = new List<PromiseKind>();
        /// <summary>One thing neighbours say, in the same order as <see cref="needs"/>.</summary>
        public List<string> needHints = new List<string>();
        public Approach intolerable;
        /// <summary>Selling also commits the player to the church bonus.</summary>
        public bool bringsChurchBonus;

        public string greeting;
        public string warmLine;
        public string coldLine;
        public string offendedLine;
        public string acceptLine;
        public string refuseLine;
    }
}
