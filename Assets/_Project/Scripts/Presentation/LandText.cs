using Oil.Core;
using Oil.Negotiation;
using Oil.Simulation;

namespace Oil.Presentation
{
    /// <summary>Words for the weekly loop. The simulation reports events; this phrases them.</summary>
    public class LandText
    {
        private readonly NameTable names;

        public LandText(NameTable names) => this.names = names;

        public static string Money(long cents) => (cents < 0 ? "-$" : "$") + (System.Math.Abs(cents) / 100).ToString("N0");

        public string Promise(PromiseState promise)
        {
            string person = names.Get(promise.personId);
            return promise.kind == PromiseKind.ChurchBonus
                ? $"The church bonus for {person}"
                : $"{PromiseNoun(promise.kind)}, promised to {person}";
        }

        public static string PromiseNoun(PromiseKind kind)
        {
            switch (kind)
            {
                case PromiseKind.School: return "A school";
                case PromiseKind.Road: return "A road";
                case PromiseKind.Water: return "A water well";
                case PromiseKind.Crops: return "Irrigated fields";
                default: return "A church bonus";
            }
        }

        public string Event(WeekEvent weekEvent)
        {
            switch (weekEvent.kind)
            {
                case WeekEventKind.BonusNowDue:
                    return $"Oil is flowing. {names.Get(weekEvent.promise.personId)} expects the church's money by week {weekEvent.promise.dueWeek}.";
                case WeekEventKind.PromiseBroken:
                    return $"Broken promise. {Promise(weekEvent.promise)}. People are talking.";
                case WeekEventKind.LoanTaken:
                    return "You were out of money. A lender covered you, on hard terms.";
                case WeekEventKind.HoldoutSeepDry:
                    return $"The seep by {names.Get("holdout")}'s fence has dried up.";
                default:
                    return $"{names.Get("holdout")} says the black pool his father found is gone. He blames the dry year.";
            }
        }

        public string Trust(int trust)
        {
            string town = names.Get("town");
            if (trust >= 75) return $"{town} tips its hat to you.";
            if (trust >= 50) return $"{town} is polite.";
            if (trust >= 25) return $"{town} goes quiet when you walk in.";
            return $"{town} crosses the street.";
        }

        public string Influence(int influence)
        {
            string preacher = names.Get("preacher");
            if (influence >= 60) return $"{preacher}'s church is full, and it prays about you.";
            if (influence >= 35) return $"{preacher}'s church is growing.";
            return $"{preacher} preaches to a few families.";
        }

        public string Son(SimulationState state) =>
            state.sonAway ? $"{names.Get("son")} is at the school in San Francisco." : Kinship(state.kinship);

        private string Kinship(int kinship)
        {
            string son = names.Get("son");
            if (kinship >= 70) return $"{son} walks beside you.";
            if (kinship >= 40) return $"{son} walks a step behind.";
            if (kinship >= PitchSession.KinshipToHelp) return $"{son} watches from the wagon.";
            return $"{son} won't look at you.";
        }

        public string ApproachLabel(Approach approach, PitchSession pitch, LandGame game)
        {
            if (PitchSession.IsPromise(approach, out PromiseKind kind))
                return $"Promise: {PromiseNoun(kind).ToLowerInvariant()} ({Money(pitch.PromiseCost(kind))})";
            switch (approach)
            {
                case Approach.PlainTalk: return pitch.CanUse(approach) || pitch.Outcome != PitchOutcome.Open
                    ? "Talk plainly" : "<s>Talk plainly</s>";
                case Approach.FamilyMan: return $"Bring {names.Get("son")} forward";
                case Approach.Flattery: return "Flatter";
                case Approach.Pressure: return "Press hard";
                default: return $"Raise the offer (+{Money(pitch.RaiseCents)})";
            }
        }
    }
}
