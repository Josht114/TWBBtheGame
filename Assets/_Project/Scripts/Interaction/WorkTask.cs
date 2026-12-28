using System;

namespace Oil.Interaction
{
    /// <summary>One frame of player input for physical work, whatever device it came from.</summary>
    public struct WorkInput
    {
        public float x;
        public float y;
        public bool pressed;
        public bool held;
    }

    /// <summary>
    /// Hands-on work. Tasks can go badly but can never be lost: mistakes are counted
    /// and the story decides what they cost.
    /// </summary>
    public abstract class WorkTask
    {
        public float Progress { get; protected set; }
        public int Mistakes { get; protected set; }
        public bool Done => Progress >= 1f;

        /// <summary>Position of the moving marker, 0 to 1, or negative if the task has none.</summary>
        public virtual float Marker => -1f;
        public virtual float BandStart => 0f;
        public virtual float BandEnd => 0f;
        public abstract string Hint { get; }

        public void Tick(float seconds, WorkInput input)
        {
            if (!Done) Work(seconds, input);
        }

        protected abstract void Work(float seconds, WorkInput input);

        protected void Add(float amount) => Progress = Math.Max(0f, Math.Min(1f, Progress + amount));

        /// <param name="amount">Pulls for haul, seconds for drill and hold, hits for rig.</param>
        public static WorkTask Create(string verb, float amount, bool noTiming)
        {
            if (noTiming) return new PressTask();
            switch (verb)
            {
                case "haul": return new HaulTask(amount);
                case "drill": return new DrillTask(amount);
                case "rig": return new RigTask(amount);
                case "hold": return new HoldTask(amount);
                default: throw new ArgumentException($"Unknown work '{verb}'.");
            }
        }
    }

    /// <summary>The no-timing version of any work: three presses, at your own pace.</summary>
    public class PressTask : WorkTask
    {
        public override string Hint => "Press Interact";

        protected override void Work(float seconds, WorkInput input)
        {
            if (input.pressed) Add(0.34f);
        }
    }

    /// <summary>Alternate left and right. Rushing burns out your grip and you slide back.</summary>
    public class HaulTask : WorkTask
    {
        private const float RestedGap = 0.22f;
        private readonly float pulls;
        private int lastSide;
        private bool centred = true;
        private float sincePull = 1f;

        public float Grip { get; private set; } = 1f;
        public override float Marker => Grip;
        public override float BandStart => 0.25f;
        public override float BandEnd => 1f;
        public override string Hint => "Alternate left and right. Don't rush.";

        public HaulTask(float pulls) => this.pulls = pulls;

        protected override void Work(float seconds, WorkInput input)
        {
            sincePull += seconds;
            Grip = Math.Min(1f, Grip + seconds * 0.35f);
            int side = input.x > 0.5f ? 1 : input.x < -0.5f ? -1 : 0;
            if (side == 0) { centred = true; return; }
            if (!centred && side == lastSide) return;
            centred = false;
            if (side == lastSide) return;
            lastSide = side;
            Grip -= sincePull < RestedGap ? 0.3f : 0.1f;
            sincePull = 0f;
            if (Grip <= 0f)
            {
                Grip = 0.6f;
                Mistakes++;
                Add(-1f / pulls);
            }
            else Add(1f / pulls);
        }
    }

    /// <summary>Keep the pressure inside a band that drifts. Outside it, something breaks.</summary>
    public class DrillTask : WorkTask
    {
        private const float BandWidth = 0.3f;
        private const float SecondsToBreak = 1.5f;
        private readonly float seconds;
        private float pressure = 0.5f;
        private float time;
        private float outside;

        public override float Marker => pressure;
        public override float BandStart => 0.35f + 0.25f * (float)Math.Sin(time * 0.7f);
        public override float BandEnd => BandStart + BandWidth;
        public override string Hint => "Up and down to hold the pressure in the band.";

        public DrillTask(float seconds) => this.seconds = seconds;

        protected override void Work(float elapsed, WorkInput input)
        {
            time += elapsed;
            // Left alone, pressure creeps up.
            pressure = Math.Max(0f, Math.Min(1f, pressure + (input.y * 0.7f + 0.08f) * elapsed));
            if (pressure >= BandStart && pressure <= BandEnd)
            {
                outside = 0f;
                Add(elapsed / seconds);
                return;
            }
            outside += elapsed;
            if (outside < SecondsToBreak) return;
            outside = 0f;
            Mistakes++;
            // Damage costs the story something, but the work still moves on.
            Add(0.08f);
        }
    }

    /// <summary>Press while the marker crosses the window.</summary>
    public class RigTask : WorkTask
    {
        private readonly float hits;
        private float time;

        public override float Marker => 0.5f + 0.5f * (float)Math.Sin(time * 2.2f);
        public override float BandStart => 0.40f;
        public override float BandEnd => 0.64f;
        public override string Hint => "Press Interact inside the window.";

        public RigTask(float hits) => this.hits = hits;

        protected override void Work(float seconds, WorkInput input)
        {
            time += seconds;
            if (!input.pressed) return;
            if (Marker >= BandStart && Marker <= BandEnd) Add(1f / hits);
            else Mistakes++;
        }
    }

    /// <summary>Hold on. Letting go loses ground.</summary>
    public class HoldTask : WorkTask
    {
        private readonly float seconds;
        public override string Hint => "Hold Interact";

        public HoldTask(float seconds) => this.seconds = seconds;

        protected override void Work(float elapsed, WorkInput input) =>
            Add(input.held ? elapsed / seconds : -0.5f * elapsed / seconds);
    }
}
