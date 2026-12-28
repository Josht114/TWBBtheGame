using System;
using System.Collections.Generic;
using Oil.Simulation;

namespace Oil.Negotiation
{
    public enum PitchOutcome { Open, Accepted, Refused }

    public enum Reaction { Warm, Cold, Offended }

    /// <summary>
    /// One negotiation. There is no luck: what works depends on who you are talking to,
    /// and repeating yourself works half as well each time.
    /// Relationship costs are paid as soon as something is said, even if the deal fails.
    /// </summary>
    public class PitchSession
    {
        /// <summary>Below this, the boy refuses to be shown to landowners.</summary>
        public const int KinshipToHelp = 20;

        private readonly LandGame game;
        private readonly TractDef tract;
        private readonly PitchTuning tuning;
        private readonly Dictionary<Approach, int> uses = new Dictionary<Approach, int>();
        private readonly List<PromiseKind> promises = new List<PromiseKind>();

        public PersonDef Person { get; }
        public int Interest { get; private set; }
        public int Suspicion { get; private set; }
        public int ExchangesLeft { get; private set; }
        public long PriceCents { get; private set; }
        public PitchOutcome Outcome { get; private set; }
        public IReadOnlyList<PromiseKind> Promises => promises;

        private PitchSession(LandGame game, TractDef tract, PersonDef person, PitchTuning tuning, bool lowOffer)
        {
            this.game = game;
            this.tract = tract;
            this.tuning = tuning;
            Person = person;
            ExchangesLeft = tuning.exchanges;
            PriceCents = OpeningPrice(tract, tuning, lowOffer);
            Interest = Clamp(person.interest + (lowOffer ? tuning.lowOfferInterest : 0));
            // A town that has stopped trusting you starts every conversation warier.
            int distrust = Math.Max(0, 50 - game.State.townTrust) / 2;
            int preached = Math.Max(0, game.State.influence - 20) / 5;
            int history = game.TractState(tract).failedPitches * tuning.suspicionPerFailedPitch;
            // Always leave room for at least one exchange.
            Suspicion = Math.Min(tuning.suspicionToEnd - 10,
                Clamp(person.suspicion + distrust + preached + history + (lowOffer ? tuning.lowOfferSuspicion : 0)));
        }

        public static long OpeningPrice(TractDef tract, PitchTuning tuning, bool lowOffer) =>
            LandGame.Cents(tract.askingDollars) * (lowOffer ? tuning.lowOfferPercent : 100) / 100;

        /// <summary>Returns null if the owner will not talk yet or the player cannot afford the offer.</summary>
        public static PitchSession Begin(LandGame game, TractDef tract, PersonDef person, PitchTuning tuning, bool lowOffer)
        {
            if (!game.CanPitch(tract) || game.State.cashCents < OpeningPrice(tract, tuning, lowOffer)) return null;
            return new PitchSession(game, tract, person, tuning, lowOffer);
        }

        public static bool IsPromise(Approach approach, out PromiseKind kind)
        {
            switch (approach)
            {
                case Approach.PromiseSchool: kind = PromiseKind.School; return true;
                case Approach.PromiseRoad: kind = PromiseKind.Road; return true;
                case Approach.PromiseWater: kind = PromiseKind.Water; return true;
                case Approach.PromiseCrops: kind = PromiseKind.Crops; return true;
                default: kind = default; return false;
            }
        }

        public long PromiseCost(PromiseKind kind)
        {
            switch (kind)
            {
                case PromiseKind.School: return LandGame.Cents(tuning.schoolDollars);
                case PromiseKind.Road: return LandGame.Cents(tuning.roadDollars);
                case PromiseKind.Water: return LandGame.Cents(tuning.waterDollars);
                case PromiseKind.Crops: return LandGame.Cents(tuning.cropsDollars);
                default: return LandGame.Cents(game.Tuning.churchBonusDollars);
            }
        }

        public long RaiseCents => LandGame.Cents(tract.askingDollars) * tuning.raisePercent / 100;

        public bool CanUse(Approach approach)
        {
            if (Outcome != PitchOutcome.Open) return false;
            if (approach == Approach.PlainTalk) return game.State.contempt < tuning.contemptBlocksPlainTalk;
            if (approach == Approach.FamilyMan) return !game.State.sonAway && game.State.kinship >= KinshipToHelp;
            if (approach == Approach.RaiseOffer) return game.State.cashCents >= PriceCents + RaiseCents;
            return !IsPromise(approach, out PromiseKind kind) || !promises.Contains(kind);
        }

        public Reaction Use(Approach approach)
        {
            if (!CanUse(approach)) throw new InvalidOperationException($"{approach} is not available.");
            ExchangesLeft--;

            int interest = 0, suspicion = 0;
            if (IsPromise(approach, out PromiseKind kind))
            {
                promises.Add(kind);
                bool wanted = Person.needs.Contains(kind);
                interest = wanted ? tuning.promiseInterest : tuning.unwantedPromiseInterest;
                suspicion = wanted ? 0 : tuning.unwantedPromiseSuspicion;
            }
            switch (approach)
            {
                case Approach.PlainTalk:
                    interest = tuning.plainInterest;
                    suspicion = tuning.plainSuspicion;
                    break;
                case Approach.FamilyMan:
                    interest = tuning.familyInterest;
                    game.ChangeKinship(tuning.familyKinship);
                    break;
                case Approach.Flattery:
                    interest = tuning.flatteryInterest;
                    suspicion = tuning.flatterySuspicion;
                    break;
                case Approach.Pressure:
                    interest = tuning.pressureInterest;
                    suspicion = tuning.pressureSuspicion;
                    game.ChangeTrust(tuning.pressureTrust);
                    game.ChangeContempt(tuning.pressureContempt);
                    break;
                case Approach.RaiseOffer:
                    PriceCents += RaiseCents;
                    interest = tuning.raisePercent / tuning.raisePercentPerInterest;
                    break;
            }

            uses.TryGetValue(approach, out int timesUsed);
            uses[approach] = timesUsed + 1;
            // Money keeps its value when repeated; words do not.
            if (approach != Approach.RaiseOffer) interest >>= timesUsed;

            Reaction reaction = interest >= 10 || approach == Approach.RaiseOffer ? Reaction.Warm : Reaction.Cold;
            if (approach == Person.intolerable)
            {
                interest = tuning.intolerableInterest;
                suspicion = tuning.intolerableSuspicion;
                reaction = Reaction.Offended;
            }

            Interest = Clamp(Interest + interest);
            Suspicion = Clamp(Suspicion + suspicion);
            Resolve();
            return reaction;
        }

        /// <summary>Leaves without a deal. The owner remembers.</summary>
        public void WalkAway()
        {
            if (Outcome == PitchOutcome.Open) Refuse();
        }

        private void Resolve()
        {
            if (Suspicion >= tuning.suspicionToEnd) Refuse();
            else if (Interest >= tuning.interestToClose) Accept();
            else if (ExchangesLeft == 0) Refuse();
        }

        private void Accept()
        {
            if (!game.Acquire(tract, PriceCents)) throw new InvalidOperationException("An agreed price must be affordable.");
            Outcome = PitchOutcome.Accepted;
            foreach (PromiseKind kind in promises) game.AddPromise(kind, Person.id, PromiseCost(kind));
            if (Person.bringsChurchBonus)
                game.AddPromise(PromiseKind.ChurchBonus, "preacher", PromiseCost(PromiseKind.ChurchBonus));
        }

        private void Refuse()
        {
            Outcome = PitchOutcome.Refused;
            game.PitchFailed(tract);
        }

        private static int Clamp(int value) => Math.Max(0, Math.Min(100, value));
    }
}
