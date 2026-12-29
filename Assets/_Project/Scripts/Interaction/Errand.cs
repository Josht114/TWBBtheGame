using System;
using System.Collections.Generic;
using System.Linq;

namespace Oil.Interaction
{
    public enum DeedKind { Go, Take, Use, Look }

    /// <summary>One thing the player can do somewhere: go there, pick something up, use it, or look.</summary>
    public class Deed
    {
        public DeedKind Kind;
        public string Place;
        public string Label;
        /// <summary>What is taken, or needed in the hands. Null for bare hands.</summary>
        public string Item;
        /// <summary>How many times it has to be used, such as swings of a pick.</summary>
        public int Times = 1;
        /// <summary>How the body moves.</summary>
        public string Motion = "";
        /// <summary>What is noticed on looking.</summary>
        public string Text;

        public int Count { get; internal set; }
        public bool Done => Count >= Times;
        public bool Needed => Kind != DeedKind.Look;
    }

    /// <summary>
    /// What there is to do in a scene, in any order the hands allow. Nothing here can be failed:
    /// one thing is carried at a time, and somewhere to go comes after everything else.
    /// </summary>
    public class Errand
    {
        private readonly List<Deed> deeds = new List<Deed>();

        /// <summary>What is being carried, or null. It is kept from one errand to the next.</summary>
        public string Holding { get; private set; }
        public bool Finished => deeds.All(d => d.Done || !d.Needed);
        public IEnumerable<Deed> Available => deeds.Where(CanDo);

        public void Add(Deed deed) => deeds.Add(deed);

        /// <summary>Forgets what is left to do, but not what is being carried.</summary>
        public void Clear() => deeds.Clear();

        public void Carry(string item) => Holding = item;

        private bool CanDo(Deed deed)
        {
            if (deed.Done) return false;
            switch (deed.Kind)
            {
                case DeedKind.Take: return Holding == null;
                case DeedKind.Use: return deed.Item == null || deed.Item == Holding;
                case DeedKind.Go: return deeds.All(d => d.Done || !d.Needed || d.Kind == DeedKind.Go);
                default: return true;
            }
        }

        /// <summary>Does it once.</summary>
        public void Do(Deed deed)
        {
            if (!CanDo(deed)) throw new InvalidOperationException($"Cannot do '{deed.Label}' now.");
            deed.Count++;
            if (!deed.Done) return;
            if (deed.Kind == DeedKind.Take) Holding = deed.Item;
            if (deed.Kind == DeedKind.Use && deed.Item != null && UsedUp(deed.Item)) Holding = null;
        }

        /// <summary>A single tool lasts until its last job. When there are several of a thing, each is used once.</summary>
        private bool UsedUp(string item) =>
            deeds.Count(d => d.Kind == DeedKind.Take && d.Item == item) > 1
            || !deeds.Any(d => d.Kind == DeedKind.Use && d.Item == item && !d.Done);
    }
}
