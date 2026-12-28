using System.Collections.Generic;

namespace Oil.Simulation
{
    public enum WeekEventKind { PromiseBroken, BonusNowDue, LoanTaken, HoldoutSeepDry, HoldoutPoolGone }

    public struct WeekEvent
    {
        public WeekEventKind kind;
        public PromiseState promise;
    }

    /// <summary>What happened in one week. Carries no text: the interface words it.</summary>
    public class WeekReport
    {
        public int week;
        public int barrels;
        public long incomeCents;
        public long costCents;
        public long repaidCents;
        public readonly List<WeekEvent> events = new List<WeekEvent>();

        public void Add(WeekEventKind kind, PromiseState promise = null) =>
            events.Add(new WeekEvent { kind = kind, promise = promise });
    }
}
